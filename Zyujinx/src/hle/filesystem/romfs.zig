// RomFS file system implementation for Nintendo Switch
// Ported from LibHac and Ryujinx.HLE.FileSystem

const std = @import("std");
const vfs = @import("vfs.zig");

/// RomFS header structure
pub const RomFsHeader = packed struct {
    header_size: u64,
    dir_hash_table_offset: u64,
    dir_hash_table_size: u64,
    dir_meta_table_offset: u64,
    dir_meta_table_size: u64,
    file_hash_table_offset: u64,
    file_hash_table_size: u64,
    file_meta_table_offset: u64,
    file_meta_table_size: u64,
    data_offset: u64,
};

/// Directory entry in RomFS metadata
pub const DirectoryEntry = packed struct {
    parent: u32,
    sibling: u32,
    child: u32,
    file: u32,
    hash: u32,
    name_size: u32,
    // name follows immediately after this structure
};

/// File entry in RomFS metadata
pub const FileEntry = packed struct {
    parent: u32,
    sibling: u32,
    data_offset: u64,
    data_size: u64,
    hash: u32,
    name_size: u32,
    // name follows immediately after this structure
};

/// RomFS file system implementation
pub const RomFs = struct {
    allocator: std.mem.Allocator,
    data: []const u8,
    header: RomFsHeader,
    dir_hash_table: []const u8,
    dir_meta_table: []const u8,
    file_hash_table: []const u8,
    file_meta_table: []const u8,
    data_offset: u64,

    pub fn init(allocator: std.mem.Allocator, data: []const u8) !*RomFs {
        if (data.len < @sizeOf(RomFsHeader)) {
            return error.InvalidRomFs;
        }

        const header = @as(*const RomFsHeader, @ptrCast(@alignCast(data.ptr))).*;

        // Validate header
        if (header.header_size != @sizeOf(RomFsHeader)) {
            return error.InvalidRomFsHeader;
        }

        const self = try allocator.create(RomFs);
        errdefer allocator.destroy(self);

        self.* = .{
            .allocator = allocator,
            .data = data,
            .header = header,
            .dir_hash_table = data[header.dir_hash_table_offset..][0..header.dir_hash_table_size],
            .dir_meta_table = data[header.dir_meta_table_offset..][0..header.dir_meta_table_size],
            .file_hash_table = data[header.file_hash_table_offset..][0..header.file_hash_table_size],
            .file_meta_table = data[header.file_meta_table_offset..][0..header.file_meta_table_size],
            .data_offset = header.data_offset,
        };

        return self;
    }

    pub fn deinit(self: *RomFs) void {
        self.allocator.destroy(self);
    }

    /// Calculate hash for a name (used in hash tables)
    fn calculateHash(parent: u32, name: []const u8) u32 {
        var hash: u32 = parent ^ 123456789;
        for (name) |byte| {
            hash = (hash >> 5) | (hash << 27);
            hash ^= byte;
        }
        return hash;
    }

    /// Find a directory entry by name
    fn findDirectory(self: *const RomFs, parent: u32, name: []const u8) ?u32 {
        const hash = calculateHash(parent, name);
        const hash_table_entry = hash % (self.header.dir_hash_table_size / 4);

        if (self.dir_hash_table.len < (hash_table_entry + 1) * 4) {
            return null;
        }

        var entry_offset = std.mem.readInt(u32, self.dir_hash_table[hash_table_entry * 4 ..][0..4], .little);

        while (entry_offset != 0xFFFFFFFF) {
            if (entry_offset >= self.dir_meta_table.len) break;

            const entry = @as(*const DirectoryEntry, @ptrCast(@alignCast(&self.dir_meta_table[entry_offset]))).*;

            if (entry.parent == parent) {
                const entry_name_offset = entry_offset + @sizeOf(DirectoryEntry);
                if (entry_name_offset + entry.name_size > self.dir_meta_table.len) break;

                const entry_name = self.dir_meta_table[entry_name_offset..][0..entry.name_size];
                if (std.mem.eql(u8, entry_name, name)) {
                    return entry_offset;
                }
            }

            entry_offset = entry.sibling;
        }

        return null;
    }

    /// Find a file entry by name
    fn findFile(self: *const RomFs, parent: u32, name: []const u8) ?u32 {
        const hash = calculateHash(parent, name);
        const hash_table_entry = hash % (self.header.file_hash_table_size / 4);

        if (self.file_hash_table.len < (hash_table_entry + 1) * 4) {
            return null;
        }

        var entry_offset = std.mem.readInt(u32, self.file_hash_table[hash_table_entry * 4 ..][0..4], .little);

        while (entry_offset != 0xFFFFFFFF) {
            if (entry_offset >= self.file_meta_table.len) break;

            const entry = @as(*const FileEntry, @ptrCast(@alignCast(&self.file_meta_table[entry_offset]))).*;

            if (entry.parent == parent) {
                const entry_name_offset = entry_offset + @sizeOf(FileEntry);
                if (entry_name_offset + entry.name_size > self.file_meta_table.len) break;

                const entry_name = self.file_meta_table[entry_name_offset..][0..entry.name_size];
                if (std.mem.eql(u8, entry_name, name)) {
                    return entry_offset;
                }
            }

            entry_offset = entry.sibling;
        }

        return null;
    }

    /// Resolve a path to a directory or file entry
    pub fn resolvePath(self: *const RomFs, path: []const u8) !struct { is_file: bool, offset: u32 } {
        var current_dir: u32 = 0; // Root directory

        // Split path and navigate
        var iter = std.mem.tokenizeScalar(u8, path, '/');

        while (iter.next()) |component| {
            // Check if this is the last component
            const is_last = iter.peek() == null;

            if (is_last) {
                // Try to find as file first
                if (self.findFile(current_dir, component)) |file_offset| {
                    return .{ .is_file = true, .offset = file_offset };
                }
            }

            // Try to find as directory
            if (self.findDirectory(current_dir, component)) |dir_offset| {
                current_dir = dir_offset;
            } else {
                return error.PathNotFound;
            }
        }

        // If we get here, the path points to a directory
        return .{ .is_file = false, .offset = current_dir };
    }

    /// Open a file from the RomFS
    pub fn openFile(self: *const RomFs, path: []const u8) !RomFsFile {
        const resolved = try self.resolvePath(path);
        if (!resolved.is_file) {
            return error.NotAFile;
        }

        const entry = @as(*const FileEntry, @ptrCast(@alignCast(&self.file_meta_table[resolved.offset]))).*;

        return RomFsFile{
            .romfs = self,
            .data_offset = entry.data_offset,
            .data_size = entry.data_size,
            .position = 0,
        };
    }

    /// Get file size
    pub fn getFileSize(self: *const RomFs, path: []const u8) !u64 {
        const resolved = try self.resolvePath(path);
        if (!resolved.is_file) {
            return error.NotAFile;
        }

        const entry = @as(*const FileEntry, @ptrCast(@alignCast(&self.file_meta_table[resolved.offset]))).*;
        return entry.data_size;
    }
};

/// RomFS file handle
pub const RomFsFile = struct {
    romfs: *const RomFs,
    data_offset: u64,
    data_size: u64,
    position: u64,

    pub fn read(self: *RomFsFile, buffer: []u8) !usize {
        const bytes_remaining = self.data_size - self.position;
        const bytes_to_read = @min(buffer.len, bytes_remaining);

        if (bytes_to_read == 0) {
            return 0;
        }

        const file_data_start = self.romfs.data_offset + self.data_offset + self.position;
        const file_data_end = file_data_start + bytes_to_read;

        if (file_data_end > self.romfs.data.len) {
            return error.ReadBeyondEnd;
        }

        @memcpy(buffer[0..bytes_to_read], self.romfs.data[file_data_start..file_data_end]);
        self.position += bytes_to_read;

        return bytes_to_read;
    }

    pub fn seek(self: *RomFsFile, position: u64) !void {
        if (position > self.data_size) {
            return error.SeekBeyondEnd;
        }
        self.position = position;
    }

    pub fn getSize(self: *const RomFsFile) u64 {
        return self.data_size;
    }

    pub fn getPosition(self: *const RomFsFile) u64 {
        return self.position;
    }
};

/// Directory entry metadata for iteration
pub const DirectoryEntryInfo = struct {
    name: []const u8,
    is_directory: bool,
    size: u64, // 0 for directories
};

/// RomFS directory iterator
pub const RomFsDirectoryIterator = struct {
    romfs: *const RomFs,
    allocator: std.mem.Allocator,
    current_dir_offset: u32,
    current_file_offset: u32,
    entries: std.ArrayList(DirectoryEntryInfo),
    index: usize,

    pub fn init(allocator: std.mem.Allocator, romfs: *const RomFs, path: []const u8) !RomFsDirectoryIterator {
        var iter = RomFsDirectoryIterator{
            .romfs = romfs,
            .allocator = allocator,
            .current_dir_offset = 0,
            .current_file_offset = 0xFFFFFFFF,
            .entries = std.ArrayList(DirectoryEntryInfo).init(allocator),
            .index = 0,
        };

        // Resolve the directory path
        const resolved = romfs.resolvePath(path) catch {
            // If path doesn't exist, create empty iterator
            return iter;
        };

        if (resolved.is_file) {
            return error.NotADirectory;
        }

        // Get the directory entry
        const dir_entry = @as(*const DirectoryEntry, @ptrCast(@alignCast(&romfs.dir_meta_table[resolved.offset]))).*;

        // Iterate through child directories
        var child_dir_offset = dir_entry.child;
        while (child_dir_offset != 0xFFFFFFFF) {
            if (child_dir_offset >= romfs.dir_meta_table.len) break;

            const child_entry = @as(*const DirectoryEntry, @ptrCast(@alignCast(&romfs.dir_meta_table[child_dir_offset]))).*;

            const name_offset = child_dir_offset + @sizeOf(DirectoryEntry);
            if (name_offset + child_entry.name_size > romfs.dir_meta_table.len) break;

            const name = romfs.dir_meta_table[name_offset..][0..child_entry.name_size];
            const owned_name = try allocator.dupe(u8, name);

            try iter.entries.append(.{
                .name = owned_name,
                .is_directory = true,
                .size = 0,
            });

            child_dir_offset = child_entry.sibling;
        }

        // Iterate through files in this directory
        var file_offset = dir_entry.file;
        while (file_offset != 0xFFFFFFFF) {
            if (file_offset >= romfs.file_meta_table.len) break;

            const file_entry = @as(*const FileEntry, @ptrCast(@alignCast(&romfs.file_meta_table[file_offset]))).*;

            const name_offset = file_offset + @sizeOf(FileEntry);
            if (name_offset + file_entry.name_size > romfs.file_meta_table.len) break;

            const name = romfs.file_meta_table[name_offset..][0..file_entry.name_size];
            const owned_name = try allocator.dupe(u8, name);

            try iter.entries.append(.{
                .name = owned_name,
                .is_directory = false,
                .size = file_entry.data_size,
            });

            file_offset = file_entry.sibling;
        }

        return iter;
    }

    pub fn deinit(self: *RomFsDirectoryIterator) void {
        for (self.entries.items) |entry| {
            self.allocator.free(entry.name);
        }
        self.entries.deinit();
    }

    pub fn next(self: *RomFsDirectoryIterator) ?DirectoryEntryInfo {
        if (self.index >= self.entries.items.len) {
            return null;
        }
        const entry = self.entries.items[self.index];
        self.index += 1;
        return entry;
    }

    pub fn reset(self: *RomFsDirectoryIterator) void {
        self.index = 0;
    }

    pub fn count(self: *const RomFsDirectoryIterator) usize {
        return self.entries.items.len;
    }
};

/// Recursively traverse a directory tree
pub const RomFsRecursiveIterator = struct {
    allocator: std.mem.Allocator,
    romfs: *const RomFs,
    stack: std.ArrayList([]const u8), // Stack of directory paths to visit
    current_iter: ?RomFsDirectoryIterator,
    current_path: []const u8,

    pub fn init(allocator: std.mem.Allocator, romfs: *const RomFs, root_path: []const u8) !RomFsRecursiveIterator {
        var stack = std.ArrayList([]const u8).init(allocator);
        const owned_root = try allocator.dupe(u8, root_path);
        try stack.append(owned_root);

        return RomFsRecursiveIterator{
            .allocator = allocator,
            .romfs = romfs,
            .stack = stack,
            .current_iter = null,
            .current_path = "",
        };
    }

    pub fn deinit(self: *RomFsRecursiveIterator) void {
        if (self.current_iter) |*iter| {
            iter.deinit();
        }
        for (self.stack.items) |path| {
            self.allocator.free(path);
        }
        self.stack.deinit();
        if (self.current_path.len > 0) {
            self.allocator.free(self.current_path);
        }
    }

    pub fn next(self: *RomFsRecursiveIterator) !?struct { path: []const u8, info: DirectoryEntryInfo } {
        while (true) {
            // If we have a current iterator, try to get next entry
            if (self.current_iter) |*iter| {
                if (iter.next()) |entry| {
                    // If it's a directory, add to stack for later traversal
                    if (entry.is_directory) {
                        const child_path = try std.fmt.allocPrint(
                            self.allocator,
                            "{s}/{s}",
                            .{ self.current_path, entry.name },
                        );
                        try self.stack.append(child_path);
                    }

                    // Return full path + entry info
                    const full_path = if (self.current_path.len == 0)
                        try self.allocator.dupe(u8, entry.name)
                    else
                        try std.fmt.allocPrint(
                            self.allocator,
                            "{s}/{s}",
                            .{ self.current_path, entry.name },
                        );

                    return .{ .path = full_path, .info = entry };
                } else {
                    // Current directory exhausted, clean up
                    iter.deinit();
                    self.current_iter = null;
                    if (self.current_path.len > 0) {
                        self.allocator.free(self.current_path);
                        self.current_path = "";
                    }
                }
            }

            // No current iterator, pop next directory from stack
            if (self.stack.items.len == 0) {
                return null; // All done
            }

            self.current_path = self.stack.pop();
            self.current_iter = RomFsDirectoryIterator.init(
                self.allocator,
                self.romfs,
                self.current_path,
            ) catch |err| {
                // If we can't open this directory, skip it
                self.allocator.free(self.current_path);
                self.current_path = "";
                if (err == error.NotADirectory) {
                    continue;
                }
                return err;
            };
        }
    }
};

/// Wildcard pattern matching (glob-style)
pub fn matchPattern(name: []const u8, pattern: []const u8) bool {
    return matchPatternImpl(name, pattern, 0, 0);
}

fn matchPatternImpl(name: []const u8, pattern: []const u8, name_idx: usize, pattern_idx: usize) bool {
    // End of pattern
    if (pattern_idx >= pattern.len) {
        return name_idx >= name.len;
    }

    // End of name
    if (name_idx >= name.len) {
        // Check if remaining pattern is all '*'
        for (pattern[pattern_idx..]) |c| {
            if (c != '*') return false;
        }
        return true;
    }

    const p = pattern[pattern_idx];
    const n = name[name_idx];

    if (p == '*') {
        // Try matching '*' with zero or more characters
        return matchPatternImpl(name, pattern, name_idx + 1, pattern_idx) or // Match one char
            matchPatternImpl(name, pattern, name_idx, pattern_idx + 1); // Match zero chars
    } else if (p == '?' or p == n) {
        // '?' matches any single char, or exact match
        return matchPatternImpl(name, pattern, name_idx + 1, pattern_idx + 1);
    } else {
        return false;
    }
}

/// Search for files matching a pattern
pub fn findFiles(
    allocator: std.mem.Allocator,
    romfs: *const RomFs,
    root_path: []const u8,
    pattern: []const u8,
) ![][]const u8 {
    var results = std.ArrayList([]const u8).init(allocator);
    errdefer {
        for (results.items) |path| {
            allocator.free(path);
        }
        results.deinit();
    }

    var iter = try RomFsRecursiveIterator.init(allocator, romfs, root_path);
    defer iter.deinit();

    while (try iter.next()) |entry| {
        defer allocator.free(entry.path);

        if (!entry.info.is_directory and matchPattern(entry.info.name, pattern)) {
            const owned_path = try allocator.dupe(u8, entry.path);
            try results.append(owned_path);
        }
    }

    return try results.toOwnedSlice();
}
