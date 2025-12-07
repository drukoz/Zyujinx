// Virtual File System abstraction for Nintendo Switch emulation
// Ported from Ryujinx.HLE.FileSystem

const std = @import("std");

/// File open modes matching Nintendo Switch semantics
pub const OpenMode = packed struct {
    read: bool = false,
    write: bool = false,
    append: bool = false,

    pub fn isValid(self: OpenMode) bool {
        return self.read or self.write or self.append;
    }
};

/// Directory open modes
pub const OpenDirectoryMode = enum(u32) {
    directories = 1,
    files = 2,
    all = 3,
};

/// File attributes
pub const FileAttributes = packed struct {
    is_directory: bool = false,
    is_archive: bool = false,
    reserved: u30 = 0,
};

/// Directory entry information
pub const DirectoryEntry = struct {
    name: [0x300]u8,
    name_len: usize,
    attributes: FileAttributes,
    file_size: u64,

    pub fn init(name: []const u8, attributes: FileAttributes, file_size: u64) DirectoryEntry {
        var entry = DirectoryEntry{
            .name = undefined,
            .name_len = @min(name.len, 0x300),
            .attributes = attributes,
            .file_size = file_size,
        };
        @memcpy(entry.name[0..entry.name_len], name[0..entry.name_len]);
        return entry;
    }

    pub fn getName(self: *const DirectoryEntry) []const u8 {
        return self.name[0..self.name_len];
    }
};

/// Virtual file interface
pub const VirtualFile = struct {
    ptr: *anyopaque,
    vtable: *const VTable,

    pub const VTable = struct {
        read: *const fn (ptr: *anyopaque, offset: u64, buffer: []u8) anyerror!usize,
        write: *const fn (ptr: *anyopaque, offset: u64, buffer: []const u8) anyerror!usize,
        getSize: *const fn (ptr: *anyopaque) anyerror!u64,
        setSize: *const fn (ptr: *anyopaque, size: u64) anyerror!void,
        flush: *const fn (ptr: *anyopaque) anyerror!void,
        close: *const fn (ptr: *anyopaque) void,
    };

    pub fn read(self: VirtualFile, offset: u64, buffer: []u8) !usize {
        return self.vtable.read(self.ptr, offset, buffer);
    }

    pub fn write(self: VirtualFile, offset: u64, buffer: []const u8) !usize {
        return self.vtable.write(self.ptr, offset, buffer);
    }

    pub fn getSize(self: VirtualFile) !u64 {
        return self.vtable.getSize(self.ptr);
    }

    pub fn setSize(self: VirtualFile, size: u64) !void {
        return self.vtable.setSize(self.ptr, size);
    }

    pub fn flush(self: VirtualFile) !void {
        return self.vtable.flush(self.ptr);
    }

    pub fn close(self: VirtualFile) void {
        self.vtable.close(self.ptr);
    }
};

/// Virtual directory interface
pub const VirtualDirectory = struct {
    ptr: *anyopaque,
    vtable: *const VTable,

    pub const VTable = struct {
        readEntries: *const fn (ptr: *anyopaque, buffer: []DirectoryEntry) anyerror!usize,
        getEntryCount: *const fn (ptr: *anyopaque) anyerror!u64,
        close: *const fn (ptr: *anyopaque) void,
    };

    pub fn readEntries(self: VirtualDirectory, buffer: []DirectoryEntry) !usize {
        return self.vtable.readEntries(self.ptr, buffer);
    }

    pub fn getEntryCount(self: VirtualDirectory) !u64 {
        return self.vtable.getEntryCount(self.ptr);
    }

    pub fn close(self: VirtualDirectory) void {
        self.vtable.close(self.ptr);
    }
};

/// Virtual file system interface
pub const VirtualFileSystem = struct {
    ptr: *anyopaque,
    vtable: *const VTable,

    pub const VTable = struct {
        openFile: *const fn (ptr: *anyopaque, path: []const u8, mode: OpenMode) anyerror!VirtualFile,
        openDirectory: *const fn (ptr: *anyopaque, path: []const u8, mode: OpenDirectoryMode) anyerror!VirtualDirectory,
        createFile: *const fn (ptr: *anyopaque, path: []const u8, size: u64) anyerror!void,
        createDirectory: *const fn (ptr: *anyopaque, path: []const u8) anyerror!void,
        deleteFile: *const fn (ptr: *anyopaque, path: []const u8) anyerror!void,
        deleteDirectory: *const fn (ptr: *anyopaque, path: []const u8) anyerror!void,
        renameFile: *const fn (ptr: *anyopaque, old_path: []const u8, new_path: []const u8) anyerror!void,
        renameDirectory: *const fn (ptr: *anyopaque, old_path: []const u8, new_path: []const u8) anyerror!void,
        getFileTimeStamps: *const fn (ptr: *anyopaque, path: []const u8) anyerror!FileTimeStamps,
        getEntryType: *const fn (ptr: *anyopaque, path: []const u8) anyerror!EntryType,
    };

    pub fn openFile(self: VirtualFileSystem, path: []const u8, mode: OpenMode) !VirtualFile {
        return self.vtable.openFile(self.ptr, path, mode);
    }

    pub fn openDirectory(self: VirtualFileSystem, path: []const u8, mode: OpenDirectoryMode) !VirtualDirectory {
        return self.vtable.openDirectory(self.ptr, path, mode);
    }

    pub fn createFile(self: VirtualFileSystem, path: []const u8, size: u64) !void {
        return self.vtable.createFile(self.ptr, path, size);
    }

    pub fn createDirectory(self: VirtualFileSystem, path: []const u8) !void {
        return self.vtable.createDirectory(self.ptr, path);
    }

    pub fn deleteFile(self: VirtualFileSystem, path: []const u8) !void {
        return self.vtable.deleteFile(self.ptr, path);
    }

    pub fn deleteDirectory(self: VirtualFileSystem, path: []const u8) !void {
        return self.vtable.deleteDirectory(self.ptr, path);
    }

    pub fn renameFile(self: VirtualFileSystem, old_path: []const u8, new_path: []const u8) !void {
        return self.vtable.renameFile(self.ptr, old_path, new_path);
    }

    pub fn renameDirectory(self: VirtualFileSystem, old_path: []const u8, new_path: []const u8) !void {
        return self.vtable.renameDirectory(self.ptr, old_path, new_path);
    }

    pub fn getFileTimeStamps(self: VirtualFileSystem, path: []const u8) !FileTimeStamps {
        return self.vtable.getFileTimeStamps(self.ptr, path);
    }

    pub fn getEntryType(self: VirtualFileSystem, path: []const u8) !EntryType {
        return self.vtable.getEntryType(self.ptr, path);
    }
};

/// File timestamps
pub const FileTimeStamps = struct {
    created: i64,
    accessed: i64,
    modified: i64,
};

/// Entry type (file or directory)
pub const EntryType = enum {
    file,
    directory,
};

/// Host file implementation
const HostFile = struct {
    allocator: std.mem.Allocator,
    file: std.fs.File,
    mode: OpenMode,

    pub fn toVirtualFile(self: *HostFile) VirtualFile {
        return .{
            .ptr = self,
            .vtable = &.{
                .read = readImpl,
                .write = writeImpl,
                .getSize = getSizeImpl,
                .setSize = setSizeImpl,
                .flush = flushImpl,
                .close = closeImpl,
            },
        };
    }

    fn readImpl(ptr: *anyopaque, offset: u64, buffer: []u8) !usize {
        const self: *HostFile = @ptrCast(@alignCast(ptr));
        if (!self.mode.read) {
            return error.NotOpenForReading;
        }
        try self.file.seekTo(offset);
        return try self.file.read(buffer);
    }

    fn writeImpl(ptr: *anyopaque, offset: u64, buffer: []const u8) !usize {
        const self: *HostFile = @ptrCast(@alignCast(ptr));
        if (!self.mode.write and !self.mode.append) {
            return error.NotOpenForWriting;
        }
        if (!self.mode.append) {
            try self.file.seekTo(offset);
        }
        return try self.file.write(buffer);
    }

    fn getSizeImpl(ptr: *anyopaque) !u64 {
        const self: *HostFile = @ptrCast(@alignCast(ptr));
        const stat = try self.file.stat();
        return stat.size;
    }

    fn setSizeImpl(ptr: *anyopaque, size: u64) !void {
        const self: *HostFile = @ptrCast(@alignCast(ptr));
        if (!self.mode.write and !self.mode.append) {
            return error.NotOpenForWriting;
        }
        try self.file.setEndPos(size);
    }

    fn flushImpl(ptr: *anyopaque) !void {
        const self: *HostFile = @ptrCast(@alignCast(ptr));
        try self.file.sync();
    }

    fn closeImpl(ptr: *anyopaque) void {
        const self: *HostFile = @ptrCast(@alignCast(ptr));
        self.file.close();
        self.allocator.destroy(self);
    }
};

/// Host directory implementation
const HostDirectory = struct {
    allocator: std.mem.Allocator,
    dir: std.fs.Dir,
    mode: OpenDirectoryMode,
    iterator: ?std.fs.Dir.Iterator,

    pub fn toVirtualDirectory(self: *HostDirectory) VirtualDirectory {
        return .{
            .ptr = self,
            .vtable = &.{
                .readEntries = readEntriesImpl,
                .getEntryCount = getEntryCountImpl,
                .close = closeImpl,
            },
        };
    }

    fn readEntriesImpl(ptr: *anyopaque, buffer: []DirectoryEntry) !usize {
        const self: *HostDirectory = @ptrCast(@alignCast(ptr));

        if (self.iterator == null) {
            self.iterator = self.dir.iterate();
        }

        var count: usize = 0;
        while (count < buffer.len) {
            const entry = try self.iterator.?.next() orelse break;

            // Filter based on mode
            const should_include = switch (self.mode) {
                .directories => entry.kind == .directory,
                .files => entry.kind == .file,
                .all => entry.kind == .file or entry.kind == .directory,
            };

            if (!should_include) continue;

            const stat = blk: {
                const file = self.dir.openFile(entry.name, .{}) catch |err| {
                    if (entry.kind == .directory) {
                        break :blk null;
                    }
                    return err;
                };
                defer file.close();
                break :blk try file.stat();
            };

            const file_size = if (stat) |s| s.size else 0;

            buffer[count] = DirectoryEntry.init(
                entry.name,
                .{
                    .is_directory = entry.kind == .directory,
                    .is_archive = false,
                },
                file_size,
            );
            count += 1;
        }

        return count;
    }

    fn getEntryCountImpl(ptr: *anyopaque) !u64 {
        const self: *HostDirectory = @ptrCast(@alignCast(ptr));
        var iter = self.dir.iterate();
        var count: u64 = 0;

        while (try iter.next()) |entry| {
            const should_include = switch (self.mode) {
                .directories => entry.kind == .directory,
                .files => entry.kind == .file,
                .all => entry.kind == .file or entry.kind == .directory,
            };

            if (should_include) {
                count += 1;
            }
        }

        return count;
    }

    fn closeImpl(ptr: *anyopaque) void {
        const self: *HostDirectory = @ptrCast(@alignCast(ptr));
        self.dir.close();
        self.allocator.destroy(self);
    }
};

/// Host file system implementation backed by std.fs
pub const HostFileSystem = struct {
    allocator: std.mem.Allocator,
    base_path: []const u8,

    pub fn init(allocator: std.mem.Allocator, base_path: []const u8) !*HostFileSystem {
        const self = try allocator.create(HostFileSystem);
        self.* = .{
            .allocator = allocator,
            .base_path = try allocator.dupe(u8, base_path),
        };
        return self;
    }

    pub fn deinit(self: *HostFileSystem) void {
        self.allocator.free(self.base_path);
        self.allocator.destroy(self);
    }

    pub fn toVFS(self: *HostFileSystem) VirtualFileSystem {
        return .{
            .ptr = self,
            .vtable = &.{
                .openFile = openFileImpl,
                .openDirectory = openDirectoryImpl,
                .createFile = createFileImpl,
                .createDirectory = createDirectoryImpl,
                .deleteFile = deleteFileImpl,
                .deleteDirectory = deleteDirectoryImpl,
                .renameFile = renameFileImpl,
                .renameDirectory = renameDirectoryImpl,
                .getFileTimeStamps = getFileTimeStampsImpl,
                .getEntryType = getEntryTypeImpl,
            },
        };
    }

    fn getFullPath(self: *HostFileSystem, path: []const u8) ![]u8 {
        // Remove leading slashes
        var clean_path = path;
        while (clean_path.len > 0 and (clean_path[0] == '/' or clean_path[0] == '\\')) {
            clean_path = clean_path[1..];
        }

        // Join base path with requested path
        return std.fs.path.join(self.allocator, &[_][]const u8{ self.base_path, clean_path });
    }

    fn openFileImpl(ptr: *anyopaque, path: []const u8, mode: OpenMode) !VirtualFile {
        const self: *HostFileSystem = @ptrCast(@alignCast(ptr));
        const full_path = try self.getFullPath(path);
        defer self.allocator.free(full_path);

        if (!mode.isValid()) {
            return error.InvalidOpenMode;
        }

        const flags = std.fs.File.OpenFlags{
            .mode = if (mode.read and mode.write) .read_write else if (mode.write) .write_only else .read_only,
        };

        const file = try std.fs.openFileAbsolute(full_path, flags);

        if (mode.append) {
            try file.seekFromEnd(0);
        }

        const host_file = try self.allocator.create(HostFile);
        host_file.* = .{
            .allocator = self.allocator,
            .file = file,
            .mode = mode,
        };

        return host_file.toVirtualFile();
    }

    fn openDirectoryImpl(ptr: *anyopaque, path: []const u8, mode: OpenDirectoryMode) !VirtualDirectory {
        const self: *HostFileSystem = @ptrCast(@alignCast(ptr));
        const full_path = try self.getFullPath(path);
        defer self.allocator.free(full_path);

        const dir = try std.fs.openDirAbsolute(full_path, .{ .iterate = true });

        const host_dir = try self.allocator.create(HostDirectory);
        host_dir.* = .{
            .allocator = self.allocator,
            .dir = dir,
            .mode = mode,
            .iterator = null,
        };

        return host_dir.toVirtualDirectory();
    }

    fn createFileImpl(ptr: *anyopaque, path: []const u8, size: u64) !void {
        const self: *HostFileSystem = @ptrCast(@alignCast(ptr));
        const full_path = try self.getFullPath(path);
        defer self.allocator.free(full_path);

        const file = try std.fs.createFileAbsolute(full_path, .{});
        defer file.close();

        if (size > 0) {
            try file.setEndPos(size);
        }
    }

    fn createDirectoryImpl(ptr: *anyopaque, path: []const u8) !void {
        const self: *HostFileSystem = @ptrCast(@alignCast(ptr));
        const full_path = try self.getFullPath(path);
        defer self.allocator.free(full_path);

        try std.fs.makeDirAbsolute(full_path);
    }

    fn deleteFileImpl(ptr: *anyopaque, path: []const u8) !void {
        const self: *HostFileSystem = @ptrCast(@alignCast(ptr));
        const full_path = try self.getFullPath(path);
        defer self.allocator.free(full_path);

        try std.fs.deleteFileAbsolute(full_path);
    }

    fn deleteDirectoryImpl(ptr: *anyopaque, path: []const u8) !void {
        const self: *HostFileSystem = @ptrCast(@alignCast(ptr));
        const full_path = try self.getFullPath(path);
        defer self.allocator.free(full_path);

        try std.fs.deleteDirAbsolute(full_path);
    }

    fn renameFileImpl(ptr: *anyopaque, old_path: []const u8, new_path: []const u8) !void {
        const self: *HostFileSystem = @ptrCast(@alignCast(ptr));
        const old_full = try self.getFullPath(old_path);
        defer self.allocator.free(old_full);
        const new_full = try self.getFullPath(new_path);
        defer self.allocator.free(new_full);

        try std.fs.renameAbsolute(old_full, new_full);
    }

    fn renameDirectoryImpl(ptr: *anyopaque, old_path: []const u8, new_path: []const u8) !void {
        const self: *HostFileSystem = @ptrCast(@alignCast(ptr));
        const old_full = try self.getFullPath(old_path);
        defer self.allocator.free(old_full);
        const new_full = try self.getFullPath(new_path);
        defer self.allocator.free(new_full);

        try std.fs.renameAbsolute(old_full, new_full);
    }

    fn getFileTimeStampsImpl(ptr: *anyopaque, path: []const u8) !FileTimeStamps {
        const self: *HostFileSystem = @ptrCast(@alignCast(ptr));
        const full_path = try self.getFullPath(path);
        defer self.allocator.free(full_path);

        const file = try std.fs.openFileAbsolute(full_path, .{});
        defer file.close();

        const stat = try file.stat();
        return FileTimeStamps{
            .created = @intCast(stat.ctime),
            .accessed = @intCast(stat.atime),
            .modified = @intCast(stat.mtime),
        };
    }

    fn getEntryTypeImpl(ptr: *anyopaque, path: []const u8) !EntryType {
        const self: *HostFileSystem = @ptrCast(@alignCast(ptr));
        const full_path = try self.getFullPath(path);
        defer self.allocator.free(full_path);

        const file = try std.fs.openFileAbsolute(full_path, .{});
        defer file.close();

        const stat = try file.stat();
        return switch (stat.kind) {
            .file => .file,
            .directory => .directory,
            else => error.UnsupportedFileType,
        };
    }
};
