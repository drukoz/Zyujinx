// Game Loader for NRO (Homebrew) and NSP (Commercial) formats
// Parses headers, loads code/data, sets up memory for execution
// Tier 2 Component - Actually loads games!

const std = @import("std");
const Allocator = std.mem.Allocator;
const crypto = @import("crypto");
const KeyStore = crypto.KeyStore;
const NcaDecryptor = crypto.NcaDecryptor;
const NcaHeader = crypto.NcaHeader;

/// NRO (Nintendo Relocatable Object) format - Homebrew executables
pub const NroHeader = extern struct {
    _pad: u32,
    mod_offset: u32, // Module header offset
    _pad2: u64,

    magic: u32, // "NRO0"
    version: u32,
    size: u32, // Total file size
    flags: u32,

    // Segment info
    text_offset: u32,
    text_size: u32,
    ro_offset: u32,
    ro_size: u32,
    data_offset: u32,
    data_size: u32,
    bss_size: u32,

    _pad3: u32,
    build_id: [32]u8,
    _pad4: u32,

    // DSO/MOD offsets (unused for now)
    dso_mod_offset: u32,

    pub const MAGIC = 0x304F524E; // "NRO0"

    pub fn isValid(self: *const NroHeader) bool {
        return self.magic == MAGIC;
    }
};

/// NRO asset section (ASET) - Contains icon, control data
pub const NroAssetHeader = extern struct {
    magic: u32, // "ASET"
    version: u32,
    icon_offset: u64,
    icon_size: u64,
    nacp_offset: u64,
    nacp_size: u64,
    romfs_offset: u64,
    romfs_size: u64,

    pub const MAGIC = 0x54455341; // "ASET"
};

/// NSP (Nintendo Submission Package) - Commercial games
pub const NspHeader = struct {
    // NSP is actually a PFS0 archive
    pfs0_magic: u32, // "PFS0"
    num_files: u32,
    string_table_size: u32,
    _reserved: u32,

    pub const MAGIC = 0x30534650; // "PFS0"
};

/// PFS0 file entry
pub const Pfs0FileEntry = extern struct {
    offset: u64,
    size: u64,
    string_table_offset: u32,
    _reserved: u32,
};

/// Loaded game executable
pub const LoadedGame = struct {
    allocator: Allocator,

    // Memory regions
    text_section: []u8, // Executable code
    ro_section: []u8, // Read-only data
    data_section: []u8, // Read-write data
    bss_section: []u8, // Zero-initialized data

    // Metadata
    name: []const u8,
    title_id: u64,
    version: u32,
    is_homebrew: bool,

    // Entry point
    entry_point: u64,

    pub fn deinit(self: *LoadedGame) void {
        self.allocator.free(self.text_section);
        self.allocator.free(self.ro_section);
        self.allocator.free(self.data_section);
        self.allocator.free(self.bss_section);
        self.allocator.free(self.name);
    }
};

/// Game loader
pub const GameLoader = struct {
    const Self = @This();

    allocator: Allocator,

    pub fn init(allocator: Allocator) Self {
        return .{ .allocator = allocator };
    }

    /// Load NRO homebrew executable
    pub fn loadNro(self: *Self, file_path: []const u8) !LoadedGame {
        // Open file
        const file = try std.fs.cwd().openFile(file_path, .{});
        defer file.close();

        // Read header
        var header: NroHeader = undefined;
        _ = try file.readAll(std.mem.asBytes(&header));

        if (!header.isValid()) {
            return error.InvalidNroHeader;
        }

        std.debug.print("Loading NRO: {s}\n", .{file_path});
        std.debug.print("  Size: {} bytes\n", .{header.size});
        std.debug.print("  Text: 0x{X} ({} bytes)\n", .{ header.text_offset, header.text_size });
        std.debug.print("  RO:   0x{X} ({} bytes)\n", .{ header.ro_offset, header.ro_size });
        std.debug.print("  Data: 0x{X} ({} bytes)\n", .{ header.data_offset, header.data_size });
        std.debug.print("  BSS:  {} bytes\n", .{header.bss_size});

        // Allocate sections
        const text = try self.allocator.alloc(u8, header.text_size);
        errdefer self.allocator.free(text);

        const ro = try self.allocator.alloc(u8, header.ro_size);
        errdefer self.allocator.free(ro);

        const data = try self.allocator.alloc(u8, header.data_size);
        errdefer self.allocator.free(data);

        const bss = try self.allocator.alloc(u8, header.bss_size);
        errdefer self.allocator.free(bss);
        @memset(bss, 0); // BSS is zero-initialized

        // Read sections
        try file.seekTo(header.text_offset);
        _ = try file.readAll(text);

        try file.seekTo(header.ro_offset);
        _ = try file.readAll(ro);

        try file.seekTo(header.data_offset);
        _ = try file.readAll(data);

        // Extract name from path
        const name = blk: {
            var it = std.mem.splitBackwardsScalar(u8, file_path, '/');
            const filename = it.first();
            break :blk try self.allocator.dupe(u8, filename);
        };

        return .{
            .allocator = self.allocator,
            .text_section = text,
            .ro_section = ro,
            .data_section = data,
            .bss_section = bss,
            .name = name,
            .title_id = 0, // Homebrew doesn't have title ID
            .version = header.version,
            .is_homebrew = true,
            .entry_point = 0x80, // Standard NRO entry point
        };
    }

    /// Load NSP commercial game package
    pub fn loadNsp(self: *Self, file_path: []const u8, keystore: *const KeyStore) !LoadedGame {
        std.debug.print("Loading NSP: {s}\n", .{file_path});

        // Open NSP file
        const file = try std.fs.cwd().openFile(file_path, .{});
        defer file.close();

        // Read PFS0 header
        var pfs0_header: NspHeader = undefined;
        _ = try file.readAll(std.mem.asBytes(&pfs0_header));

        if (pfs0_header.pfs0_magic != NspHeader.MAGIC) {
            std.debug.print("Invalid PFS0 magic: 0x{X}\n", .{pfs0_header.pfs0_magic});
            return error.InvalidNspFormat;
        }

        std.debug.print("  PFS0 files: {}\n", .{pfs0_header.num_files});

        // Read file entries
        const entries = try self.allocator.alloc(Pfs0FileEntry, pfs0_header.num_files);
        defer self.allocator.free(entries);

        for (entries) |*entry| {
            _ = try file.readAll(std.mem.asBytes(entry));
        }

        // Read string table for filenames
        const string_table = try self.allocator.alloc(u8, pfs0_header.string_table_size);
        defer self.allocator.free(string_table);
        _ = try file.readAll(string_table);

        // Calculate data offset (after header, entries, and string table)
        const data_offset = @sizeOf(NspHeader) +
            (pfs0_header.num_files * @sizeOf(Pfs0FileEntry)) +
            pfs0_header.string_table_size;

        // Find the main program NCA (usually has ".nca" extension and is the largest)
        var main_nca_index: ?usize = null;
        var max_size: u64 = 0;

        for (entries, 0..) |entry, i| {
            const name_offset = entry.string_table_offset;
            if (name_offset >= string_table.len) continue;

            const name_end = std.mem.indexOfScalarPos(u8, string_table, name_offset, 0) orelse string_table.len;
            const name = string_table[name_offset..name_end];

            std.debug.print("  File {}: {s} (size: {} bytes, offset: 0x{X})\n", .{ i, name, entry.size, entry.offset });

            if (std.mem.endsWith(u8, name, ".nca") and entry.size > max_size) {
                max_size = entry.size;
                main_nca_index = i;
            }
        }

        if (main_nca_index == null) {
            std.debug.print("No NCA files found in NSP\n", .{});
            return error.NoNcaFound;
        }

        std.debug.print("  Selected main NCA at index {}\n", .{main_nca_index.?});

        // Load and decrypt the main NCA
        const nca_entry = entries[main_nca_index.?];
        const nca_file_offset = data_offset + nca_entry.offset;

        return try self.loadNcaFromFile(file, nca_file_offset, nca_entry.size, keystore);
    }

    /// Load NCA from file and extract executable
    fn loadNcaFromFile(self: *Self, file: std.fs.File, offset: u64, size: u64, keystore: *const KeyStore) !LoadedGame {
        _ = size; // File size parameter reserved for validation

        // Read NCA header (first 0xC00 bytes)
        const header_size = 0xC00;
        const encrypted_header = try self.allocator.alloc(u8, header_size);
        defer self.allocator.free(encrypted_header);

        try file.seekTo(offset);
        _ = try file.readAll(encrypted_header);

        // Decrypt header
        const decrypted_header = try self.allocator.alloc(u8, header_size);
        defer self.allocator.free(decrypted_header);

        const decryptor = NcaDecryptor.init(keystore);
        try decryptor.decryptHeader(encrypted_header, decrypted_header);

        // Parse header
        const nca_header: *const NcaHeader = @ptrCast(@alignCast(decrypted_header.ptr + 0x200));

        if (!std.mem.eql(u8, nca_header.magic[0..3], "NCA")) {
            std.debug.print("Invalid NCA magic after decryption\n", .{});
            return error.InvalidNcaHeader;
        }

        std.debug.print("  NCA Title ID: 0x{X:0>16}\n", .{nca_header.title_id});
        std.debug.print("  NCA Content Type: {}\n", .{nca_header.content_type});

        // Find ExeFS section (usually section 0 for program NCAs)
        var exefs_section: ?struct { offset: u64, size: u64 } = null;
        for (0..4) |i| {
            if (nca_header.getSectionInfo(@intCast(i))) |section| {
                std.debug.print("  Section {}: offset=0x{X}, size=0x{X}\n", .{ i, section.offset, section.size });
                if (i == 0) { // Assume section 0 is ExeFS for program NCAs
                    exefs_section = section;
                }
            }
        }

        if (exefs_section == null) {
            std.debug.print("No ExeFS section found\n", .{});
            return error.NoExeFsSection;
        }

        // Locate FS header for section 0 (0x200 bytes at offset 0x400)
        const fs_header_offset = 0x400;
        const fs_header = decrypted_header[fs_header_offset..][0..0x200];
        const fs_encryption_type = fs_header[0x04];
        std.debug.print("  FS header encryption_type: 0x{X:0>2}\n", .{fs_encryption_type});

        // Read encrypted ExeFS section data
        const exefs = exefs_section.?;
        const exefs_data = try self.allocator.alloc(u8, @intCast(exefs.size));
        errdefer self.allocator.free(exefs_data);

        try file.seekTo(offset + exefs.offset);
        const bytes_read = try file.readAll(exefs_data);

        if (bytes_read != exefs_data.len) {
            std.debug.print("Failed to read complete ExeFS section: read 0x{X}/0x{X} bytes\n", .{ bytes_read, exefs_data.len });
            return error.IncompleteRead;
        }

        // Decrypt ExeFS section data using the declared encryption mode
        std.debug.print("  Decrypting ExeFS section (section 0) at offset 0x{X}\n", .{exefs.offset});
        try decryptor.decryptSectionData(nca_header, fs_header, 0, exefs.offset, exefs_data);

        std.debug.print("  ExeFS decrypted successfully: {} bytes\n", .{exefs_data.len});

        // Extract name from NCA title ID
        const name = blk: {
            const name_buf = try self.allocator.alloc(u8, 32);
            _ = try std.fmt.bufPrint(name_buf, "Game_0x{X:0>16}", .{nca_header.title_id});
            break :blk name_buf;
        };

        return .{
            .allocator = self.allocator,
            .text_section = exefs_data,
            .ro_section = try self.allocator.alloc(u8, 0),
            .data_section = try self.allocator.alloc(u8, 0),
            .bss_section = try self.allocator.alloc(u8, 0x100000), // 1MB BSS
            .name = name,
            .title_id = nca_header.title_id,
            .version = 0,
            .is_homebrew = false,
            .entry_point = 0x80,
        };
    }

    /// Detect file type from magic
    pub fn detectFormat(file_path: []const u8) !enum { NRO, NSP, Unknown } {
        const file = try std.fs.cwd().openFile(file_path, .{});
        defer file.close();

        // Check NRO magic at offset 0x10
        try file.seekTo(0x10);
        var nro_magic: u32 = undefined;
        _ = try file.readAll(std.mem.asBytes(&nro_magic));

        if (nro_magic == NroHeader.MAGIC) {
            return .NRO;
        }

        // NSP has PFS0 magic at start (offset 0)
        try file.seekTo(0);
        var pfs0_magic: u32 = undefined;
        _ = try file.readAll(std.mem.asBytes(&pfs0_magic));

        if (pfs0_magic == NspHeader.MAGIC) {
            return .NSP;
        }

        return .Unknown;
    }

    /// Auto-detect and load game
    pub fn loadGame(self: *Self, file_path: []const u8) !LoadedGame {
        const format = try detectFormat(file_path);

        return switch (format) {
            .NRO => try self.loadNro(file_path),
            .NSP => try self.loadNsp(file_path),
            .Unknown => error.UnknownFormat,
        };
    }
};

/// Memory layout manager for loaded game
pub const GameMemoryLayout = struct {
    const Self = @This();

    // Nintendo Switch address space layout
    pub const CODE_BASE: u64 = 0x0000_0000_7100_0000;
    pub const HEAP_BASE: u64 = 0x0000_0000_8000_0000;
    pub const ALIAS_BASE: u64 = 0x0000_0000_9000_0000;
    pub const ASLR_BASE: u64 = 0x0000_0000_7100_0000;

    game: *LoadedGame,
    code_address: u64,
    heap_address: u64,
    heap_size: usize,

    pub fn init(game: *LoadedGame) Self {
        return .{
            .game = game,
            .code_address = CODE_BASE,
            .heap_address = HEAP_BASE,
            .heap_size = 128 * 1024 * 1024, // 128MB heap
        };
    }

    /// Get virtual address for code section
    pub fn getTextAddress(self: *const Self) u64 {
        return self.code_address;
    }

    /// Get virtual address for RO section
    pub fn getRoAddress(self: *const Self) u64 {
        return self.code_address + self.game.text_section.len;
    }

    /// Get virtual address for data section
    pub fn getDataAddress(self: *const Self) u64 {
        return self.code_address + self.game.text_section.len + self.game.ro_section.len;
    }

    /// Get virtual address for BSS section
    pub fn getBssAddress(self: *const Self) u64 {
        return self.getDataAddress() + self.game.data_section.len;
    }

    /// Get entry point virtual address
    pub fn getEntryPoint(self: *const Self) u64 {
        return self.code_address + self.game.entry_point;
    }

    /// Get total code size
    pub fn getTotalCodeSize(self: *const Self) usize {
        return self.game.text_section.len +
            self.game.ro_section.len +
            self.game.data_section.len +
            self.game.bss_section.len;
    }
};

// Tests
const testing = std.testing;

test "NroHeader: magic validation" {
    var header: NroHeader = std.mem.zeroes(NroHeader);
    try testing.expect(!header.isValid());

    header.magic = NroHeader.MAGIC;
    try testing.expect(header.isValid());
}

test "GameMemoryLayout: address calculation" {
    var game = LoadedGame{
        .allocator = testing.allocator,
        .text_section = try testing.allocator.alloc(u8, 0x1000),
        .ro_section = try testing.allocator.alloc(u8, 0x800),
        .data_section = try testing.allocator.alloc(u8, 0x400),
        .bss_section = try testing.allocator.alloc(u8, 0x200),
        .name = try testing.allocator.dupe(u8, "test.nro"),
        .title_id = 0,
        .version = 0,
        .is_homebrew = true,
        .entry_point = 0x80,
    };
    defer game.deinit();

    const layout = GameMemoryLayout.init(&game);

    try testing.expectEqual(GameMemoryLayout.CODE_BASE, layout.getTextAddress());
    try testing.expectEqual(GameMemoryLayout.CODE_BASE + 0x1000, layout.getRoAddress());
    try testing.expectEqual(GameMemoryLayout.CODE_BASE + 0x1000 + 0x800, layout.getDataAddress());
    try testing.expectEqual(GameMemoryLayout.CODE_BASE + 0x80, layout.getEntryPoint());
}

test "GameLoader: format detection" {
    // This test would need actual NRO/NSP files
    // Skipping for now
}
