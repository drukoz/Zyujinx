const std = @import("std");
const Allocator = std.mem.Allocator;
const IStorage = @import("storage.zig").IStorage;

/// PartitionFileSystem (PFS0) - Nintendo's simple filesystem format
pub const PartitionFileSystem = struct {
    allocator: Allocator,
    storage: IStorage,
    header: Header,
    entries: []FileEntry,
    string_table: []u8,

    const Self = @This();

    pub const Header = extern struct {
        magic: [4]u8, // "PFS0"
        file_count: u32,
        string_table_size: u32,
        reserved: u32,
    };

    pub const FileEntry = extern struct {
        offset: u64,
        size: u64,
        string_table_offset: u32,
        reserved: u32,
    };

    pub fn init(allocator: Allocator, storage: IStorage) !*PartitionFileSystem {
        const self = try allocator.create(PartitionFileSystem);
        errdefer allocator.destroy(self);

        // Read header
        var header_data: [@sizeOf(Header)]u8 = undefined;
        try storage.read(0, &header_data);
        const header = std.mem.bytesToValue(Header, &header_data);

        // Verify magic
        if (!std.mem.eql(u8, &header.magic, "PFS0")) {
            const log = std.log.scoped(.PartitionFileSystem);
            log.err("Invalid PFS0 magic: got '{s}' (bytes: {X:0>2}), expected 'PFS0'", .{ header.magic, std.fmt.fmtSliceHexLower(&header.magic) });
            return error.InvalidPfs0Magic;
        }

        // Read file entries
        const entries = try allocator.alloc(FileEntry, header.file_count);
        errdefer allocator.free(entries);

        const entries_offset = @sizeOf(Header);
        const entries_size = header.file_count * @sizeOf(FileEntry);
        var entries_data = try allocator.alloc(u8, entries_size);
        defer allocator.free(entries_data);

        try storage.read(entries_offset, entries_data);

        for (0..header.file_count) |i| {
            const entry_offset = i * @sizeOf(FileEntry);
            entries[i] = std.mem.bytesToValue(FileEntry, entries_data[entry_offset..][0..@sizeOf(FileEntry)]);
        }

        // Read string table
        const string_table = try allocator.alloc(u8, header.string_table_size);
        errdefer allocator.free(string_table);

        const string_table_offset = entries_offset + entries_size;
        try storage.read(string_table_offset, string_table);

        self.* = .{
            .allocator = allocator,
            .storage = storage,
            .header = header,
            .entries = entries,
            .string_table = string_table,
        };

        return self;
    }

    pub fn deinit(self: *Self) void {
        self.allocator.free(self.entries);
        self.allocator.free(self.string_table);
        self.storage.deinit();
        self.allocator.destroy(self);
    }

    /// Get file count
    pub fn getFileCount(self: *const Self) u32 {
        return self.header.file_count;
    }

    /// Get file name by index
    pub fn getFileName(self: *const Self, index: u32) ?[]const u8 {
        if (index >= self.header.file_count) return null;

        const entry = self.entries[index];
        const name_offset = entry.string_table_offset;

        // Find null terminator
        var name_len: usize = 0;
        while (name_offset + name_len < self.string_table.len) : (name_len += 1) {
            if (self.string_table[name_offset + name_len] == 0) break;
        }

        return self.string_table[name_offset..][0..name_len];
    }

    /// Find file by name
    pub fn findFile(self: *const Self, name: []const u8) ?u32 {
        for (0..self.header.file_count) |i| {
            const file_name = self.getFileName(@intCast(i)) orelse continue;
            if (std.mem.eql(u8, file_name, name)) {
                return @intCast(i);
            }
        }
        return null;
    }

    /// Get file entry by index
    pub fn getFileEntry(self: *const Self, index: u32) ?FileEntry {
        if (index >= self.header.file_count) return null;
        return self.entries[index];
    }

    /// Open file storage by index
    pub fn openFile(self: *Self, index: u32) !IStorage {
        const entry = self.getFileEntry(index) orelse return error.FileNotFound;

        const data_offset = @sizeOf(Header) +
            self.header.file_count * @sizeOf(FileEntry) +
            self.header.string_table_size;

        const SubStorage = @import("storage.zig").SubStorage;
        var sub = try self.allocator.create(SubStorage);
        sub.* = SubStorage.init(self.storage, data_offset + entry.offset, entry.size, false);
        return sub.asStorage();
    }

    /// Open file storage by name
    pub fn openFileByName(self: *Self, name: []const u8) !IStorage {
        const index = self.findFile(name) orelse return error.FileNotFound;
        return self.openFile(index);
    }
};

/// RomFS - Nintendo's read-only filesystem
pub const RomFs = struct {
    allocator: Allocator,
    storage: IStorage,
    header: Header,
    dir_hash_table: []u8,
    dir_meta_table: []u8,
    file_hash_table: []u8,
    file_meta_table: []u8,
    file_data_offset: u64,

    const Self = @This();

    pub const Header = extern struct {
        header_size: u64,
        dir_hash_table_offset: u64,
        dir_hash_table_size: u64,
        dir_meta_table_offset: u64,
        dir_meta_table_size: u64,
        file_hash_table_offset: u64,
        file_hash_table_size: u64,
        file_meta_table_offset: u64,
        file_meta_table_size: u64,
        file_data_offset: u64,
    };

    pub const DirectoryEntry = extern struct {
        parent: u32,
        sibling: u32,
        child_dir: u32,
        child_file: u32,
        hash: u32,
        name_length: u32,
        // name follows immediately after in metadata table
    };

    pub const FileEntry = extern struct {
        parent: u32,
        sibling: u32,
        offset: u64,
        size: u64,
        hash: u32,
        name_length: u32,
        // name follows immediately after in metadata table
    };

    pub fn init(allocator: Allocator, storage: IStorage) !*RomFs {
        const self = try allocator.create(RomFs);
        errdefer allocator.destroy(self);

        // Read header
        var header_data: [@sizeOf(Header)]u8 = undefined;
        try storage.read(0, &header_data);
        const header = std.mem.bytesToValue(Header, &header_data);

        // Read directory hash table
        const dir_hash_table = try allocator.alloc(u8, header.dir_hash_table_size);
        errdefer allocator.free(dir_hash_table);
        try storage.read(header.dir_hash_table_offset, dir_hash_table);

        // Read directory metadata table
        const dir_meta_table = try allocator.alloc(u8, header.dir_meta_table_size);
        errdefer allocator.free(dir_meta_table);
        try storage.read(header.dir_meta_table_offset, dir_meta_table);

        // Read file hash table
        const file_hash_table = try allocator.alloc(u8, header.file_hash_table_size);
        errdefer allocator.free(file_hash_table);
        try storage.read(header.file_hash_table_offset, file_hash_table);

        // Read file metadata table
        const file_meta_table = try allocator.alloc(u8, header.file_meta_table_size);
        errdefer allocator.free(file_meta_table);
        try storage.read(header.file_meta_table_offset, file_meta_table);

        self.* = .{
            .allocator = allocator,
            .storage = storage,
            .header = header,
            .dir_hash_table = dir_hash_table,
            .dir_meta_table = dir_meta_table,
            .file_hash_table = file_hash_table,
            .file_meta_table = file_meta_table,
            .file_data_offset = header.file_data_offset,
        };

        return self;
    }

    pub fn deinit(self: *Self) void {
        self.allocator.free(self.dir_hash_table);
        self.allocator.free(self.dir_meta_table);
        self.allocator.free(self.file_hash_table);
        self.allocator.free(self.file_meta_table);
        self.storage.deinit();
        self.allocator.destroy(self);
    }

    /// Calculate hash for RomFS lookup
    fn calculatePathHash(parent: u32, path: []const u8) u32 {
        var hash: u32 = parent ^ 123456789;
        for (path) |c| {
            hash = (hash >> 5) | (hash << 27);
            hash ^= c;
        }
        return hash;
    }

    /// Find file by path
    pub fn findFile(self: *const Self, path: []const u8) ?FileEntry {
        // Start from root directory (offset 0)
        var current_dir: u32 = 0;

        var path_iter = std.mem.splitScalar(u8, path, '/');
        var parent_dir: u32 = 0;

        while (path_iter.next()) |component| {
            if (component.len == 0) continue;

            // Check if this is the last component (file)
            const is_last = path_iter.peek() == null;

            if (is_last) {
                // Search for file in current directory
                return self.findFileInDir(parent_dir, component);
            } else {
                // Search for subdirectory
                const dir_entry = self.findDirInDir(parent_dir, component) orelse return null;
                parent_dir = current_dir;
                current_dir = dir_entry.child_dir;
            }
        }

        return null;
    }

    fn findFileInDir(self: *const Self, parent_dir: u32, name: []const u8) ?FileEntry {
        const hash = calculatePathHash(parent_dir, name);
        const bucket = hash % (self.file_hash_table.len / 4);
        var file_offset = std.mem.readInt(u32, self.file_hash_table[bucket * 4 ..][0..4], .little);

        const invalid_offset = 0xFFFFFFFF;
        while (file_offset != invalid_offset and file_offset < self.file_meta_table.len) {
            const entry = std.mem.bytesToValue(FileEntry, self.file_meta_table[file_offset..][0..@sizeOf(FileEntry)]);

            if (entry.parent == parent_dir) {
                const name_offset = file_offset + @sizeOf(FileEntry);
                const entry_name = self.file_meta_table[name_offset..][0..entry.name_length];

                if (std.mem.eql(u8, entry_name, name)) {
                    return entry;
                }
            }

            file_offset = entry.sibling;
        }

        return null;
    }

    fn findDirInDir(self: *const Self, parent_dir: u32, name: []const u8) ?DirectoryEntry {
        const hash = calculatePathHash(parent_dir, name);
        const bucket = hash % (self.dir_hash_table.len / 4);
        var dir_offset = std.mem.readInt(u32, self.dir_hash_table[bucket * 4 ..][0..4], .little);

        const invalid_offset = 0xFFFFFFFF;
        while (dir_offset != invalid_offset and dir_offset < self.dir_meta_table.len) {
            const entry = std.mem.bytesToValue(DirectoryEntry, self.dir_meta_table[dir_offset..][0..@sizeOf(DirectoryEntry)]);

            if (entry.parent == parent_dir) {
                const name_offset = dir_offset + @sizeOf(DirectoryEntry);
                const entry_name = self.dir_meta_table[name_offset..][0..entry.name_length];

                if (std.mem.eql(u8, entry_name, name)) {
                    return entry;
                }
            }

            dir_offset = entry.sibling;
        }

        return null;
    }

    /// Open file storage by path
    pub fn openFile(self: *Self, path: []const u8) !IStorage {
        const entry = self.findFile(path) orelse return error.FileNotFound;

        const SubStorage = @import("storage.zig").SubStorage;
        var sub = try self.allocator.create(SubStorage);
        sub.* = SubStorage.init(
            self.storage,
            self.file_data_offset + entry.offset,
            entry.size,
            false,
        );
        return sub.asStorage();
    }
};
