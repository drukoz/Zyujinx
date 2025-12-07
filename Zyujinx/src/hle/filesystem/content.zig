// Content management for Nintendo Switch emulation
// Handles NCAs, titles, and content installation
// Ported from Ryujinx.HLE.FileSystem.ContentManager

const std = @import("std");
const vfs = @import("vfs.zig");
const crypto = @import("crypto");
const KeyStore = crypto.KeyStore;
const NcaDecryptor = crypto.NcaDecryptor;

/// Content type identifier
pub const ContentType = enum(u8) {
    meta = 0,
    program = 1,
    data = 2,
    control = 3,
    html_document = 4,
    legal_information = 5,
    delta_fragment = 6,
};

/// Title ID type
pub const TitleId = u64;

/// Content ID (SHA256 hash, first 16 bytes)
pub const ContentId = [16]u8;

/// Content metadata
pub const ContentMetaData = struct {
    title_id: TitleId,
    version: u32,
    content_type: ContentType,
    install_type: InstallType,
};

/// Install type
pub const InstallType = enum(u8) {
    full = 0,
    fragment = 1,
    update = 7,
};

/// Location entry for content
pub const LocationEntry = struct {
    content_path: []const u8,
    title_id: TitleId,
    content_id: ContentId,
    content_type: ContentType,
};

/// Content storage identifier
pub const StorageId = enum(u8) {
    none = 0,
    host = 1,
    gamecard = 2,
    nand_system = 3,
    nand_user = 4,
    sd_card = 5,
};

/// Content manager
pub const ContentManager = struct {
    allocator: std.mem.Allocator,
    content_storage_path: []const u8,
    content_map: std.AutoHashMap(TitleId, ContentMetaData),
    location_entries: std.ArrayList(LocationEntry),
    keystore: ?*const KeyStore,

    pub fn init(allocator: std.mem.Allocator, content_storage_path: []const u8, keystore: ?*const KeyStore) !*ContentManager {
        std.log.info("[ContentManager] Initializing with path: {s}", .{content_storage_path});

        const self = try allocator.create(ContentManager);
        errdefer allocator.destroy(self);

        const path_copy = try allocator.dupe(u8, content_storage_path);
        errdefer allocator.free(path_copy);

        self.* = .{
            .allocator = allocator,
            .content_storage_path = path_copy,
            .content_map = std.AutoHashMap(TitleId, ContentMetaData).init(allocator),
            .location_entries = std.ArrayList(LocationEntry).init(allocator),
            .keystore = keystore,
        };

        // Ensure content storage path exists
        std.log.info("[ContentManager] Creating directory: {s}", .{content_storage_path});
        std.fs.makeDirAbsolute(content_storage_path) catch |err| {
            std.log.err("[ContentManager] Failed to create directory: {}", .{err});
            if (err != error.PathAlreadyExists) {
                return err;
            }
        };

        // Scan for existing content
        try self.scanContent();

        return self;
    }

    pub fn deinit(self: *ContentManager) void {
        for (self.location_entries.items) |entry| {
            self.allocator.free(entry.content_path);
        }
        self.location_entries.deinit();
        self.content_map.deinit();
        self.allocator.free(self.content_storage_path);
        // Note: Caller is responsible for destroying the ContentManager pointer
    }

    /// Scan content storage for installed content
    fn scanContent(self: *ContentManager) !void {
        // Open content directory
        var dir = std.fs.openDirAbsolute(self.content_storage_path, .{ .iterate = true }) catch |err| {
            if (err == error.FileNotFound) {
                return; // No content yet
            }
            return err;
        };
        defer dir.close();

        // Iterate through content directories
        var iter = dir.iterate();
        while (try iter.next()) |entry| {
            if (entry.kind != .directory) continue;

            // Parse title ID from directory name (hex format)
            const title_id = std.fmt.parseInt(TitleId, entry.name, 16) catch continue;

            // Open title directory
            var title_dir = dir.openDir(entry.name, .{ .iterate = true }) catch continue;
            defer title_dir.close();

            // Iterate through NCA files in the title directory
            var nca_iter = title_dir.iterate();
            while (try nca_iter.next()) |nca_entry| {
                if (nca_entry.kind != .file) continue;
                if (!std.mem.endsWith(u8, nca_entry.name, ".nca")) continue;

                // Parse content ID from filename (first 32 hex chars)
                if (nca_entry.name.len < 32) continue;
                var content_id: ContentId = undefined;
                for (0..16) |i| {
                    const hex_byte = nca_entry.name[i * 2 .. i * 2 + 2];
                    content_id[i] = std.fmt.parseInt(u8, hex_byte, 16) catch continue;
                }

                // Read NCA header to determine content type
                const nca_file = title_dir.openFile(nca_entry.name, .{}) catch continue;
                defer nca_file.close();

                var header: NcaHeader = undefined;
                const bytes_read = nca_file.read(std.mem.asBytes(&header)) catch continue;
                if (bytes_read < @sizeOf(NcaHeader)) continue;

                // Verify NCA magic
                if (!std.mem.eql(u8, &header.magic, "NCA3") and !std.mem.eql(u8, &header.magic, "NCA2")) continue;

                // Determine content type from NCA header
                const content_type: ContentType = switch (header.content_type) {
                    0 => .program,
                    1 => .meta,
                    2 => .control,
                    3 => .data,
                    4 => .html_document,
                    5 => .legal_information,
                    6 => .delta_fragment,
                    else => continue,
                };

                // Build absolute path to content file
                const content_path = try std.fmt.allocPrint(
                    self.allocator,
                    "{s}/{s}/{s}",
                    .{ self.content_storage_path, entry.name, nca_entry.name },
                );

                // Register the content
                self.registerContent(title_id, content_id, content_type, content_path) catch {
                    self.allocator.free(content_path);
                    continue;
                };

                // Store metadata if this is a meta content
                if (content_type == .meta) {
                    // Parse version from meta NCA
                    const version = self.parseMetaVersion(nca_file) catch 0;

                    try self.content_map.put(title_id, .{
                        .title_id = title_id,
                        .version = version,
                        .content_type = content_type,
                        .install_type = .full,
                    });
                }
            }
        }
    }

    /// Parse version from meta NCA file
    fn parseMetaVersion(self: *ContentManager, file: std.fs.File) !u32 {
        _ = self;

        // Read NCA header
        try file.seekTo(0);
        var header: NcaHeader = undefined;
        const bytes_read = try file.read(std.mem.asBytes(&header));
        if (bytes_read < @sizeOf(NcaHeader)) {
            return error.InvalidNcaHeader;
        }

        // Verify it's a meta NCA
        if (header.content_type != 1) { // 1 = meta
            return error.NotMetaNca;
        }

        // Find the PFS0 section (usually section 0 for meta NCAs)
        var pfs0_offset: u64 = 0;
        var pfs0_size: u64 = 0;

        for (header.section_entries, 0..) |section_entry, i| {
            if (section_entry.media_start_offset == 0) continue;

            // For meta NCAs, the CNMT is in the first valid section
            pfs0_offset = @as(u64, section_entry.media_start_offset) * 0x200;
            pfs0_size = @as(u64, section_entry.media_end_offset - section_entry.media_start_offset) * 0x200;

            // Read section header for this section
            const section_header_offset = @sizeOf(NcaHeader) - (4 * @sizeOf(NcaSectionHeader)) + (i * @sizeOf(NcaSectionHeader));
            try file.seekTo(section_header_offset);
            var section_header: NcaSectionHeader = undefined;
            _ = try file.read(std.mem.asBytes(&section_header));

            if (section_header.fs_type == 1) { // PFS0
                break;
            }
        }

        if (pfs0_offset == 0) {
            return error.NoPfs0Section;
        }

        // Read PFS0 header
        try file.seekTo(pfs0_offset);
        var pfs0_header: Pfs0Header = undefined;
        _ = try file.read(std.mem.asBytes(&pfs0_header));

        if (!std.mem.eql(u8, &pfs0_header.magic, "PFS0")) {
            return error.InvalidPfs0Magic;
        }

        // Find CNMT file in PFS0
        // PFS0 layout: header, file entries, string table, file data
        const file_entry_size = @sizeOf(Pfs0FileEntry);
        const string_table_offset = pfs0_offset + @sizeOf(Pfs0Header) +
            (@as(u64, pfs0_header.num_files) * file_entry_size);

        for (0..pfs0_header.num_files) |i| {
            const entry_offset = pfs0_offset + @sizeOf(Pfs0Header) + (i * file_entry_size);
            try file.seekTo(entry_offset);

            var entry: Pfs0FileEntry = undefined;
            _ = try file.read(std.mem.asBytes(&entry));

            // Read filename from string table
            try file.seekTo(string_table_offset + entry.name_offset);
            var name_buf: [256]u8 = undefined;
            const name_read = try file.read(&name_buf);
            const name_len = std.mem.indexOfScalar(u8, name_buf[0..name_read], 0) orelse name_read;
            const filename = name_buf[0..name_len];

            // Check if this is a CNMT file
            if (std.mem.endsWith(u8, filename, ".cnmt") or std.mem.endsWith(u8, filename, ".cnmt.nca")) {
                // Read CNMT data
                const cnmt_offset = pfs0_offset + @sizeOf(Pfs0Header) +
                    (@as(u64, pfs0_header.num_files) * file_entry_size) +
                    pfs0_header.string_table_size + entry.data_offset;

                try file.seekTo(cnmt_offset);
                var cnmt_header: CnmtHeader = undefined;
                _ = try file.read(std.mem.asBytes(&cnmt_header));

                return cnmt_header.version;
            }
        }

        return error.CnmtNotFound;
    }

    /// Register content
    pub fn registerContent(
        self: *ContentManager,
        title_id: TitleId,
        content_id: ContentId,
        content_type: ContentType,
        content_path: []const u8,
    ) !void {
        const owned_path = try self.allocator.dupe(u8, content_path);
        errdefer self.allocator.free(owned_path);

        try self.location_entries.append(.{
            .content_path = owned_path,
            .title_id = title_id,
            .content_id = content_id,
            .content_type = content_type,
        });
    }

    /// Get content path by title ID and content type
    pub fn getContentPath(
        self: *const ContentManager,
        title_id: TitleId,
        content_type: ContentType,
    ) ?[]const u8 {
        for (self.location_entries.items) |entry| {
            if (entry.title_id == title_id and entry.content_type == content_type) {
                return entry.content_path;
            }
        }
        return null;
    }

    /// Check if content exists
    pub fn hasContent(self: *const ContentManager, title_id: TitleId, content_type: ContentType) bool {
        return self.getContentPath(title_id, content_type) != null;
    }

    /// Get application control data
    pub fn getApplicationControlData(
        self: *const ContentManager,
        title_id: TitleId,
    ) !?[]u8 {
        const control_path = self.getContentPath(title_id, .control) orelse return null;

        const file = try std.fs.openFileAbsolute(control_path, .{});
        defer file.close();

        const file_size = (try file.stat()).size;
        const buffer = try self.allocator.alloc(u8, file_size);
        errdefer self.allocator.free(buffer);

        _ = try file.readAll(buffer);
        return buffer;
    }

    /// Install content from a path
    pub fn installContent(
        self: *ContentManager,
        source_path: []const u8,
        storage_id: StorageId,
    ) !TitleId {
        _ = storage_id; // Will be used for determining install location

        // Open source file to check format
        const source_file = try std.fs.openFileAbsolute(source_path, .{});
        defer source_file.close();

        std.log.info("[ContentManager] Opened file, checking magic...", .{});

        // Read first 4 bytes to check if it's PFS0 (NSP) or NCA
        var magic: [4]u8 = undefined;
        const bytes_read = try source_file.read(&magic);
        std.log.info("[ContentManager] Read {d} bytes: 0x{X:0>2} 0x{X:0>2} 0x{X:0>2} 0x{X:0>2} ('{c}{c}{c}{c}')", .{
            bytes_read,
            magic[0],
            magic[1],
            magic[2],
            magic[3],
            if (std.ascii.isPrint(magic[0])) magic[0] else '.',
            if (std.ascii.isPrint(magic[1])) magic[1] else '.',
            if (std.ascii.isPrint(magic[2])) magic[2] else '.',
            if (std.ascii.isPrint(magic[3])) magic[3] else '.',
        });

        if (std.mem.eql(u8, &magic, "PFS0")) {
            // This is an NSP file - extract all NCAs from it
            std.log.info("[ContentManager] Detected NSP file, extracting NCAs...", .{});
            // Close the check file and pass the path to installNsp to open fresh
            return try self.installNsp(source_path);
        } else {
            // This is a single NCA file
            std.log.info("[ContentManager] Detected NCA file", .{});
            return try self.installNca(source_path);
        }
    }

    /// Install a single NCA file
    fn installNca(
        self: *ContentManager,
        source_path: []const u8,
    ) !TitleId {
        // Open the NCA file
        const source_file = try std.fs.openFileAbsolute(source_path, .{});
        defer source_file.close();

        // Read and verify NCA header
        var header: NcaHeader = undefined;
        const bytes_read = try source_file.read(std.mem.asBytes(&header));
        if (bytes_read < @sizeOf(NcaHeader)) {
            return error.InvalidNcaHeader;
        }

        // Verify NCA magic
        if (!std.mem.eql(u8, &header.magic, "NCA3") and !std.mem.eql(u8, &header.magic, "NCA2")) {
            return error.InvalidNcaMagic;
        }

        const title_id = header.title_id;

        // Determine content type
        const content_type: ContentType = switch (header.content_type) {
            0 => .program,
            1 => .meta,
            2 => .control,
            3 => .data,
            4 => .html_document,
            5 => .legal_information,
            6 => .delta_fragment,
            else => return error.InvalidContentType,
        };

        // Create title directory
        const title_dir_path = try std.fmt.allocPrint(
            self.allocator,
            "{s}/{x:0>16}",
            .{ self.content_storage_path, title_id },
        );
        defer self.allocator.free(title_dir_path);

        std.fs.makeDirAbsolute(title_dir_path) catch |err| {
            if (err != error.PathAlreadyExists) {
                return err;
            }
        };

        // Generate content ID from file hash (simplified: use first 16 bytes of title_id as placeholder)
        var content_id: ContentId = undefined;
        std.mem.writeInt(u64, content_id[0..8], title_id, .little);
        std.mem.writeInt(u64, content_id[8..16], @as(u64, @intCast(@intFromEnum(content_type))), .little);

        // Build destination path
        const filename = std.fs.path.basename(source_path);
        const dest_path = try std.fmt.allocPrint(
            self.allocator,
            "{s}/{s}",
            .{ title_dir_path, filename },
        );
        defer self.allocator.free(dest_path);

        // Copy file to content storage
        try std.fs.copyFileAbsolute(source_path, dest_path, .{});

        // Register the installed content
        const owned_dest_path = try self.allocator.dupe(u8, dest_path);
        errdefer self.allocator.free(owned_dest_path);

        try self.location_entries.append(.{
            .content_path = owned_dest_path,
            .title_id = title_id,
            .content_id = content_id,
            .content_type = content_type,
        });

        // Store metadata
        try self.content_map.put(title_id, .{
            .title_id = title_id,
            .version = 0, // Could be parsed from meta if available
            .content_type = content_type,
            .install_type = .full,
        });

        return title_id;
    }

    /// Install an NSP file (PFS0 archive containing multiple NCAs)
    fn installNsp(
        self: *ContentManager,
        source_path: []const u8,
    ) !TitleId {
        // Open the NSP file fresh
        std.log.info("[ContentManager] installNsp: Opening file: {s}", .{source_path});
        const source_file = try std.fs.openFileAbsolute(source_path, .{});
        defer source_file.close();

        const file_size = try source_file.getEndPos();
        std.log.info("[ContentManager] installNsp: File size = {d} bytes", .{file_size});

        // Read PFS0 header bytes
        var header_bytes: [16]u8 = undefined; // Pfs0Header is 16 bytes
        const bytes_read = try source_file.readAll(&header_bytes);

        if (bytes_read < 16) {
            std.log.err("[ContentManager] Failed to read PFS0 header: only read {d} of 16 bytes", .{bytes_read});
            return error.IncompleteRead;
        }

        std.log.info("[ContentManager] Header bytes: {X:0>2} {X:0>2} {X:0>2} {X:0>2} | {X:0>2} {X:0>2} {X:0>2} {X:0>2} | {X:0>2} {X:0>2} {X:0>2} {X:0>2} | {X:0>2} {X:0>2} {X:0>2} {X:0>2}", .{
            header_bytes[0],  header_bytes[1],  header_bytes[2],  header_bytes[3],
            header_bytes[4],  header_bytes[5],  header_bytes[6],  header_bytes[7],
            header_bytes[8],  header_bytes[9],  header_bytes[10], header_bytes[11],
            header_bytes[12], header_bytes[13], header_bytes[14], header_bytes[15],
        });

        // Parse header manually
        const magic = header_bytes[0..4].*;
        const num_files = std.mem.readInt(u32, header_bytes[4..8], .little);
        const string_table_size = std.mem.readInt(u32, header_bytes[8..12], .little);
        const reserved = std.mem.readInt(u32, header_bytes[12..16], .little);

        std.log.info("[ContentManager] Magic: '{c}{c}{c}{c}', Files: {d}, String table: {d}, Reserved: {d}", .{
            magic[0],  magic[1],          magic[2], magic[3],
            num_files, string_table_size, reserved,
        });

        if (!std.mem.eql(u8, &magic, "PFS0")) {
            std.log.err("[ContentManager] Invalid PFS0 magic! Expected 'PFS0'", .{});
            return error.InvalidPfs0Magic;
        }

        const pfs0_header = Pfs0Header{
            .magic = magic,
            .num_files = num_files,
            .string_table_size = string_table_size,
            .reserved = reserved,
        };

        std.log.info("[ContentManager] NSP contains {d} files", .{pfs0_header.num_files});

        var primary_title_id: TitleId = 0;
        const file_entry_size = @sizeOf(Pfs0FileEntry);
        const string_table_offset = @sizeOf(Pfs0Header) + (pfs0_header.num_files * file_entry_size);
        const data_base_offset = string_table_offset + pfs0_header.string_table_size;

        // Extract each NCA from the NSP
        var i: u32 = 0;
        while (i < pfs0_header.num_files) : (i += 1) {
            // Read file entry
            const entry_offset = @sizeOf(Pfs0Header) + (i * file_entry_size);
            try source_file.seekTo(entry_offset);

            var entry: Pfs0FileEntry = undefined;
            _ = try source_file.read(std.mem.asBytes(&entry));

            // Read filename from string table
            try source_file.seekTo(string_table_offset + entry.name_offset);
            var filename_buf: [256]u8 = undefined;
            const filename_read = try source_file.read(&filename_buf);

            // Find null terminator
            var filename_len: usize = 0;
            while (filename_len < filename_read and filename_buf[filename_len] != 0) : (filename_len += 1) {}
            const filename = filename_buf[0..filename_len];

            std.log.info("[ContentManager]   File {d}/{d}: {s} ({d} bytes)", .{
                i + 1,
                pfs0_header.num_files,
                filename,
                entry.data_size,
            });

            // Only process .nca files
            if (!std.mem.endsWith(u8, filename, ".nca")) {
                std.log.info("[ContentManager]     Skipping non-NCA file", .{});
                continue;
            }

            // Read NCA header to get title ID
            const nca_offset = data_base_offset + entry.data_offset;
            try source_file.seekTo(nca_offset);

            // Try to decrypt and parse NCA header
            var title_id: TitleId = 0;
            var content_type: ContentType = .data;

            if (self.keystore) |ks| {
                // Read encrypted header (first 0xC00 bytes)
                try source_file.seekTo(nca_offset);
                var encrypted_header: [0xC00]u8 = undefined;
                const header_read = try source_file.readAll(&encrypted_header);

                if (header_read == 0xC00) {
                    // Try to decrypt
                    const decryptor = NcaDecryptor.init(ks);
                    var decrypted_header: [0xC00]u8 = undefined;

                    decryptor.decryptHeader(&encrypted_header, &decrypted_header) catch |err| {
                        std.log.warn("[ContentManager]     Failed to decrypt NCA header: {}", .{err});
                        title_id = if (primary_title_id == 0) 0x0100000000010000 else primary_title_id;
                    };

                    // Check if decryption succeeded
                    if (title_id == 0 and decrypted_header.len >= 0x410) {
                        const header_offset = 0x200;
                        const header_end = header_offset + 0x210; // enough to read title id/content type
                        const header_slice = decrypted_header[header_offset..header_end];
                        const nca_magic = header_slice[0..4];
                        if (std.mem.eql(u8, nca_magic, "NCA3") or std.mem.eql(u8, nca_magic, "NCA2")) {
                            std.log.info("[ContentManager]     Successfully decrypted NCA header!", .{});

                            // Parse title ID at header offset 0x18 (0x200 + 0x18 overall)
                            title_id = std.mem.readInt(u64, header_slice[0x18..0x20], .little);

                            // Parse content type byte at header offset 0x5 (0x200 + 0x5 overall)
                            const ct = header_slice[0x5];
                            content_type = switch (ct) {
                                0 => .program,
                                1 => .meta,
                                2 => .control,
                                3 => .data,
                                4 => .html_document,
                                5 => .legal_information,
                                6 => .delta_fragment,
                                else => .data,
                            };

                            std.log.info("[ContentManager]     Title ID: 0x{X:0>16}, Type: {s}", .{ title_id, @tagName(content_type) });
                        } else {
                            std.log.warn(
                                "[ContentManager]     Decryption failed, magic is: 0x{X:0>2}{X:0>2}{X:0>2}{X:0>2}",
                                .{ nca_magic[0], nca_magic[1], nca_magic[2], nca_magic[3] },
                            );
                            title_id = if (primary_title_id == 0) 0x0100000000010000 else primary_title_id;
                        }
                    } else if (title_id == 0) {
                        title_id = if (primary_title_id == 0) 0x0100000000010000 else primary_title_id;
                    }
                } else {
                    std.log.warn("[ContentManager]     Failed to read full NCA header", .{});
                    title_id = if (primary_title_id == 0) 0x0100000000010000 else primary_title_id;
                }
            } else {
                std.log.warn("[ContentManager]     No keystore available, cannot decrypt NCA", .{});
                title_id = if (primary_title_id == 0) 0x0100000000010000 else primary_title_id;
            }

            if (primary_title_id == 0) {
                primary_title_id = title_id;
            }

            std.log.info("[ContentManager]     Title ID: 0x{X:0>16}", .{title_id});

            // Create title directory
            const title_dir_path = try std.fmt.allocPrint(
                self.allocator,
                "{s}/{x:0>16}",
                .{ self.content_storage_path, title_id },
            );
            defer self.allocator.free(title_dir_path);

            std.fs.makeDirAbsolute(title_dir_path) catch |err| {
                if (err != error.PathAlreadyExists) {
                    return err;
                }
            };

            // Write NCA to destination
            const dest_path = try std.fmt.allocPrint(
                self.allocator,
                "{s}/{s}",
                .{ title_dir_path, filename },
            );
            defer self.allocator.free(dest_path);

            std.log.info("[ContentManager]     Extracting to: {s}", .{dest_path});

            // Extract the NCA file
            const dest_file = try std.fs.createFileAbsolute(dest_path, .{});
            defer dest_file.close();

            // Copy data in chunks
            try source_file.seekTo(nca_offset);
            var remaining = entry.data_size;
            var buffer: [1024 * 1024]u8 = undefined; // 1MB buffer

            while (remaining > 0) {
                const chunk_size = @min(remaining, buffer.len);
                const read_size = try source_file.read(buffer[0..chunk_size]);
                if (read_size == 0) break;

                try dest_file.writeAll(buffer[0..read_size]);
                remaining -= read_size;
            }

            // Register the extracted NCA
            var content_id: ContentId = undefined;
            std.mem.writeInt(u64, content_id[0..8], title_id, .little);
            std.mem.writeInt(u64, content_id[8..16], @as(u64, @intCast(@intFromEnum(content_type))), .little);

            const owned_dest_path = try self.allocator.dupe(u8, dest_path);
            errdefer self.allocator.free(owned_dest_path);

            try self.location_entries.append(.{
                .content_path = owned_dest_path,
                .title_id = title_id,
                .content_id = content_id,
                .content_type = content_type,
            });

            // Store metadata
            try self.content_map.put(title_id, .{
                .title_id = title_id,
                .version = 0,
                .content_type = content_type,
                .install_type = .full,
            });
        }

        if (primary_title_id == 0) {
            return error.NoValidNCAsFound;
        }

        std.log.info("[ContentManager] NSP extraction complete, primary title ID: 0x{X:0>16}", .{primary_title_id});
        return primary_title_id;
    }

    /// Delete content
    pub fn deleteContent(self: *ContentManager, title_id: TitleId) !void {
        // Remove from location entries
        var i: usize = 0;
        while (i < self.location_entries.items.len) {
            if (self.location_entries.items[i].title_id == title_id) {
                const entry = self.location_entries.swapRemove(i);
                self.allocator.free(entry.content_path);
            } else {
                i += 1;
            }
        }

        // Remove from content map
        _ = self.content_map.remove(title_id);

        // Delete from storage
        const title_path = try std.fmt.allocPrint(
            self.allocator,
            "{s}/{x:0>16}",
            .{ self.content_storage_path, title_id },
        );
        defer self.allocator.free(title_path);

        std.fs.deleteTreeAbsolute(title_path) catch |err| {
            if (err != error.FileNotFound) {
                return err;
            }
        };
    }

    /// Get list of installed titles
    pub fn getInstalledTitles(self: *const ContentManager) ![]TitleId {
        var title_set = std.AutoHashMap(TitleId, void).init(self.allocator);
        defer title_set.deinit();

        for (self.location_entries.items) |entry| {
            try title_set.put(entry.title_id, {});
        }

        var titles = try self.allocator.alloc(TitleId, title_set.count());
        var i: usize = 0;
        var iter = title_set.keyIterator();
        while (iter.next()) |title_id| {
            titles[i] = title_id.*;
            i += 1;
        }

        return titles;
    }
};

/// NCA (Nintendo Content Archive) header structure
pub const NcaHeader = struct {
    fixed_key_sig: [0x100]u8, // RSA-PSS signature over header with fixed key
    npdm_sig: [0x100]u8, // RSA-PSS signature over header with key in NPDM
    magic: [4]u8, // "NCA3" or "NCA2" or "NCA0"
    distribution_type: u8, // 0 = system, 1 = gamecard
    content_type: u8, // 0 = program, 1 = meta, 2 = control, 3 = manual, 4 = data, 5 = publicdata
    key_generation_1: u8, // Key generation (lower revision)
    key_area_key_index: u8, // KAEK index
    nca_size: u64, // Entire archive size
    title_id: u64, // Title ID
    content_index: u32, // Content index
    sdk_version: u32, // SDK version (BCD encoded)
    crypto_type: u8, // Crypto type selector
    key_generation_2: u8, // Secondary key generation (higher revision)
    reserved_1: [14]u8,
    rights_id: [16]u8, // Rights ID (for titlekey crypto)
    section_entries: [4]NcaSectionEntry, // Section entries (0x30 bytes each)
    section_hashes: [4][0x20]u8, // SHA256 hashes for each section header
    encrypted_keys: [4][0x10]u8, // Encrypted AES-XTS keys for each section
    reserved_2: [0xC0]u8,
    section_headers: [4]NcaSectionHeader, // Section headers (0x200 bytes each)
};

/// NCA section table entry
pub const NcaSectionEntry = struct {
    media_start_offset: u32, // Offset in media units (0x200 bytes)
    media_end_offset: u32, // End offset in media units
    reserved: [8]u8,
};

/// NCA section header
pub const NcaSectionHeader = struct {
    version: u16,
    fs_type: u8, // 0 = RomFS, 1 = PFS0
    hash_type: u8, // 2 = SHA256, 3 = IVFC (RomFS)
    encryption_type: u8, // 1 = None, 2 = AES-XTS, 3 = AES-CTR, 4 = AES-CTR-EX
    metadata_hash_type: u8,
    reserved: [2]u8,
    fs_info: FsInfo,
    hash_info: HashInfo,
    pfs0_superblock: Pfs0Superblock,
};

/// Filesystem info union (varies by fs_type)
pub const FsInfo = struct {
    data: [0xF8]u8,
};

/// Hash info union (varies by hash_type)
pub const HashInfo = struct {
    data: [0xF8]u8,
};

/// PFS0 superblock
pub const Pfs0Superblock = struct {
    master_hash: [0x20]u8, // SHA256 master hash
    block_size: u32, // Hash block size
    always_2: u32, // Always 2
    hash_table_offset: u64, // Offset to hash table
    hash_table_size: u64, // Size of hash table
    pfs0_offset: u64, // Offset to PFS0 header
    pfs0_size: u64, // Size of PFS0
    reserved: [0xB0]u8,
};

/// PFS0 (Partition FS) header
pub const Pfs0Header = struct {
    magic: [4]u8, // "PFS0"
    num_files: u32,
    string_table_size: u32,
    reserved: u32,
};

/// PFS0 file entry
pub const Pfs0FileEntry = struct {
    data_offset: u64, // Offset from end of string table
    data_size: u64,
    name_offset: u32, // Offset in string table
    reserved: u32,
};

/// CNMT (Content Meta) header
pub const CnmtHeader = struct {
    title_id: u64,
    version: u32,
    content_meta_type: u8, // 0x80 = Application, 0x81 = Patch, 0x82 = AddOnContent, etc.
    reserved_1: u8,
    extended_header_size: u16,
    content_count: u16,
    content_meta_count: u16,
    content_meta_attributes: u8,
    storage_id: u8,
    content_install_type: u8,
    install_state: u8,
    required_download_system_version: u64,
    reserved_2: u32,
};

/// CNMT content entry
pub const CnmtContentEntry = struct {
    hash: [0x20]u8, // SHA256 hash
    nca_id: [16]u8, // Content ID
    size: [6]u8, // File size (48-bit)
    content_type: u8,
    id_offset: u8,
};

/// CNMT content meta type
pub const ContentMetaType = enum(u8) {
    system_program = 0x01,
    system_data = 0x02,
    system_update = 0x03,
    boot_image_package = 0x04,
    boot_image_package_safe = 0x05,
    application = 0x80,
    patch = 0x81,
    add_on_content = 0x82,
    delta = 0x83,
    data_patch = 0x84,
};
