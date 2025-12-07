const std = @import("std");
const Allocator = std.mem.Allocator;
const log = std.log.scoped(.Storage);

/// Storage interface - abstraction over different storage types (file, memory, encrypted, etc.)
pub const IStorage = struct {
    ptr: *anyopaque,
    vtable: *const VTable,

    pub const VTable = struct {
        read: *const fn (ptr: *anyopaque, offset: u64, buffer: []u8) anyerror!void,
        write: *const fn (ptr: *anyopaque, offset: u64, data: []const u8) anyerror!void,
        getSize: *const fn (ptr: *anyopaque) anyerror!u64,
        flush: *const fn (ptr: *anyopaque) anyerror!void,
        deinit: *const fn (ptr: *anyopaque) void,
    };

    pub fn read(self: IStorage, offset: u64, buffer: []u8) !void {
        return self.vtable.read(self.ptr, offset, buffer);
    }

    pub fn write(self: IStorage, offset: u64, data: []const u8) !void {
        return self.vtable.write(self.ptr, offset, data);
    }

    pub fn getSize(self: IStorage) !u64 {
        return self.vtable.getSize(self.ptr);
    }

    pub fn flush(self: IStorage) !void {
        return self.vtable.flush(self.ptr);
    }

    pub fn deinit(self: IStorage) void {
        self.vtable.deinit(self.ptr);
    }
};

/// SubStorage - a slice of another storage
pub const SubStorage = struct {
    base_storage: IStorage,
    offset: u64,
    size: u64,
    owns_base: bool,

    const Self = @This();

    pub fn init(base_storage: IStorage, offset: u64, size: u64, owns_base: bool) SubStorage {
        if (size == 0) {
            log.warn("SubStorage.init: Creating zero-size SubStorage at offset=0x{X}", .{offset});
        }
        return .{
            .base_storage = base_storage,
            .offset = offset,
            .size = size,
            .owns_base = owns_base,
        };
    }

    pub fn asStorage(self: *Self) IStorage {
        return .{
            .ptr = self,
            .vtable = &.{
                .read = readImpl,
                .write = writeImpl,
                .getSize = getSizeImpl,
                .flush = flushImpl,
                .deinit = deinitImpl,
            },
        };
    }

    fn readImpl(ptr: *anyopaque, offset: u64, buffer: []u8) !void {
        const self: *Self = @ptrCast(@alignCast(ptr));
        if (offset + buffer.len > self.size) {
            log.err("SubStorage.read: OutOfBounds - offset=0x{X} buffer.len=0x{X} size=0x{X} (base_offset=0x{X})", .{
                offset,
                buffer.len,
                self.size,
                self.offset,
            });
            return error.OutOfBounds;
        }
        return self.base_storage.read(self.offset + offset, buffer);
    }

    fn writeImpl(ptr: *anyopaque, offset: u64, data: []const u8) !void {
        const self: *Self = @ptrCast(@alignCast(ptr));
        if (offset + data.len > self.size) return error.OutOfBounds;
        return self.base_storage.write(self.offset + offset, data);
    }

    fn getSizeImpl(ptr: *anyopaque) !u64 {
        const self: *Self = @ptrCast(@alignCast(ptr));
        return self.size;
    }

    fn flushImpl(ptr: *anyopaque) !void {
        const self: *Self = @ptrCast(@alignCast(ptr));
        return self.base_storage.flush();
    }

    fn deinitImpl(ptr: *anyopaque) void {
        const self: *Self = @ptrCast(@alignCast(ptr));
        if (self.owns_base) {
            self.base_storage.deinit();
        }
    }
};

/// MemoryStorage - storage backed by a byte array
pub const MemoryStorage = struct {
    data: []const u8,
    owns_data: bool,
    allocator: ?Allocator,

    const Self = @This();

    pub fn init(data: []const u8, owns_data: bool, allocator: ?Allocator) MemoryStorage {
        return .{
            .data = data,
            .owns_data = owns_data,
            .allocator = allocator,
        };
    }

    pub fn asStorage(self: *Self) IStorage {
        return .{
            .ptr = self,
            .vtable = &.{
                .read = readImpl,
                .write = writeImpl,
                .getSize = getSizeImpl,
                .flush = flushImpl,
                .deinit = deinitImpl,
            },
        };
    }

    fn readImpl(ptr: *anyopaque, offset: u64, buffer: []u8) !void {
        const self: *Self = @ptrCast(@alignCast(ptr));
        if (offset + buffer.len > self.data.len) return error.OutOfBounds;
        @memcpy(buffer, self.data[offset..][0..buffer.len]);
    }

    fn writeImpl(_: *anyopaque, _: u64, _: []const u8) !void {
        return error.ReadOnly;
    }

    fn getSizeImpl(ptr: *anyopaque) !u64 {
        const self: *Self = @ptrCast(@alignCast(ptr));
        return self.data.len;
    }

    fn flushImpl(_: *anyopaque) !void {}

    fn deinitImpl(ptr: *anyopaque) void {
        const self: *Self = @ptrCast(@alignCast(ptr));
        if (self.owns_data and self.allocator != null) {
            self.allocator.?.free(self.data);
        }
    }
};

/// CachedStorage - caches recently accessed sectors
pub const CachedStorage = struct {
    base_storage: IStorage,
    sector_size: usize,
    cache_entries: usize,
    cache: []CacheEntry,
    allocator: Allocator,
    owns_base: bool,

    const Self = @This();

    const CacheEntry = struct {
        sector: u64,
        data: []u8,
        valid: bool,
        dirty: bool,
    };

    pub fn init(allocator: Allocator, base_storage: IStorage, sector_size: usize, cache_entries: usize, owns_base: bool) !*CachedStorage {
        const self = try allocator.create(CachedStorage);
        const cache = try allocator.alloc(CacheEntry, cache_entries);

        for (cache) |*entry| {
            entry.* = .{
                .sector = 0,
                .data = try allocator.alloc(u8, sector_size),
                .valid = false,
                .dirty = false,
            };
        }

        self.* = .{
            .base_storage = base_storage,
            .sector_size = sector_size,
            .cache_entries = cache_entries,
            .cache = cache,
            .allocator = allocator,
            .owns_base = owns_base,
        };

        return self;
    }

    pub fn asStorage(self: *Self) IStorage {
        return .{
            .ptr = self,
            .vtable = &.{
                .read = readImpl,
                .write = writeImpl,
                .getSize = getSizeImpl,
                .flush = flushImpl,
                .deinit = deinitImpl,
            },
        };
    }

    fn readImpl(ptr: *anyopaque, offset: u64, buffer: []u8) !void {
        const self: *Self = @ptrCast(@alignCast(ptr));

        var remaining = buffer;
        var current_offset = offset;

        while (remaining.len > 0) {
            const sector = current_offset / self.sector_size;
            const sector_offset = current_offset % self.sector_size;
            const bytes_in_sector = @min(remaining.len, self.sector_size - sector_offset);

            const entry = try self.getCacheEntry(sector);
            @memcpy(remaining[0..bytes_in_sector], entry.data[sector_offset..][0..bytes_in_sector]);

            remaining = remaining[bytes_in_sector..];
            current_offset += bytes_in_sector;
        }
    }

    fn writeImpl(ptr: *anyopaque, offset: u64, data: []const u8) !void {
        const self: *Self = @ptrCast(@alignCast(ptr));

        var remaining = data;
        var current_offset = offset;

        while (remaining.len > 0) {
            const sector = current_offset / self.sector_size;
            const sector_offset = current_offset % self.sector_size;
            const bytes_in_sector = @min(remaining.len, self.sector_size - sector_offset);

            const entry = try self.getCacheEntry(sector);
            @memcpy(entry.data[sector_offset..][0..bytes_in_sector], remaining[0..bytes_in_sector]);
            entry.dirty = true;

            remaining = remaining[bytes_in_sector..];
            current_offset += bytes_in_sector;
        }
    }

    fn getSizeImpl(ptr: *anyopaque) !u64 {
        const self: *Self = @ptrCast(@alignCast(ptr));
        return self.base_storage.getSize();
    }

    pub fn flush(self: *Self) !void {
        for (self.cache) |*entry| {
            if (entry.valid and entry.dirty) {
                const offset = entry.sector * self.sector_size;
                try self.base_storage.write(offset, entry.data);
                entry.dirty = false;
            }
        }

        try self.base_storage.flush();
    }

    fn flushImpl(ptr: *anyopaque) !void {
        const self: *Self = @ptrCast(@alignCast(ptr));
        try self.flush();
    }

    fn deinitImpl(ptr: *anyopaque) void {
        const self: *Self = @ptrCast(@alignCast(ptr));

        self.flush() catch {};

        for (self.cache) |*entry| {
            self.allocator.free(entry.data);
        }
        self.allocator.free(self.cache);

        if (self.owns_base) {
            self.base_storage.deinit();
        }

        self.allocator.destroy(self);
    }

    fn getCacheEntry(self: *Self, sector: u64) !*CacheEntry {
        // Simple LRU-like replacement: use modulo for now
        const cache_index = sector % self.cache_entries;
        var entry = &self.cache[cache_index];

        if (entry.valid and entry.sector == sector) {
            return entry;
        }

        // Flush if dirty
        if (entry.valid and entry.dirty) {
            const offset = entry.sector * self.sector_size;
            try self.base_storage.write(offset, entry.data);
            entry.dirty = false;
        }

        // Load new sector
        const offset = sector * self.sector_size;
        try self.base_storage.read(offset, entry.data);
        entry.sector = sector;
        entry.valid = true;
        entry.dirty = false;

        return entry;
    }
};

/// ConcatenationStorage - concatenates multiple storages
pub const ConcatenationStorage = struct {
    segments: []Segment,
    total_size: u64,
    allocator: Allocator,

    const Self = @This();

    pub const Segment = struct {
        storage: IStorage,
        offset: u64,
        size: u64,
    };

    pub fn init(allocator: Allocator, segments: []const Segment) !*ConcatenationStorage {
        const self = try allocator.create(ConcatenationStorage);
        const segments_copy = try allocator.alloc(Segment, segments.len);
        @memcpy(segments_copy, segments);

        var total_size: u64 = 0;
        for (segments_copy) |seg| {
            total_size = @max(total_size, seg.offset + seg.size);
        }

        self.* = .{
            .segments = segments_copy,
            .total_size = total_size,
            .allocator = allocator,
        };

        return self;
    }

    pub fn asStorage(self: *Self) IStorage {
        return .{
            .ptr = self,
            .vtable = &.{
                .read = readImpl,
                .write = writeImpl,
                .getSize = getSizeImpl,
                .flush = flushImpl,
                .deinit = deinitImpl,
            },
        };
    }

    fn readImpl(ptr: *anyopaque, offset: u64, buffer: []u8) !void {
        const self: *Self = @ptrCast(@alignCast(ptr));

        for (self.segments) |seg| {
            if (offset >= seg.offset and offset < seg.offset + seg.size) {
                const seg_offset = offset - seg.offset;
                const available = seg.size - seg_offset;
                const to_read = @min(buffer.len, available);

                try seg.storage.read(seg_offset, buffer[0..to_read]);

                if (to_read < buffer.len) {
                    // Continue with next segment
                    try self.asStorage().read(offset + to_read, buffer[to_read..]);
                }
                return;
            }
        }

        // Reading from gap - fill with zeros
        @memset(buffer, 0);
    }

    fn writeImpl(ptr: *anyopaque, offset: u64, data: []const u8) !void {
        const self: *Self = @ptrCast(@alignCast(ptr));

        for (self.segments) |seg| {
            if (offset >= seg.offset and offset < seg.offset + seg.size) {
                const seg_offset = offset - seg.offset;
                const available = seg.size - seg_offset;
                const to_write = @min(data.len, available);

                try seg.storage.write(seg_offset, data[0..to_write]);

                if (to_write < data.len) {
                    try self.asStorage().write(offset + to_write, data[to_write..]);
                }
                return;
            }
        }

        return error.WriteToGap;
    }

    fn getSizeImpl(ptr: *anyopaque) !u64 {
        const self: *Self = @ptrCast(@alignCast(ptr));
        return self.total_size;
    }

    fn flushImpl(ptr: *anyopaque) !void {
        const self: *Self = @ptrCast(@alignCast(ptr));
        for (self.segments) |seg| {
            try seg.storage.flush();
        }
    }

    fn deinitImpl(ptr: *anyopaque) void {
        const self: *Self = @ptrCast(@alignCast(ptr));
        for (self.segments) |seg| {
            seg.storage.deinit();
        }
        self.allocator.free(self.segments);
        self.allocator.destroy(self);
    }
};

/// FileStorage - wraps a file
pub const FileStorage = struct {
    file: std.fs.File,
    size: u64,
    owns_file: bool,

    const Self = @This();

    pub fn init(file: std.fs.File, owns_file: bool) !FileStorage {
        const size = try file.getEndPos();
        return .{
            .file = file,
            .size = size,
            .owns_file = owns_file,
        };
    }

    pub fn asStorage(self: *Self) IStorage {
        return .{
            .ptr = self,
            .vtable = &.{
                .read = readImpl,
                .write = writeImpl,
                .getSize = getSizeImpl,
                .flush = flushImpl,
                .deinit = deinitImpl,
            },
        };
    }

    fn readImpl(ptr: *anyopaque, offset: u64, buffer: []u8) !void {
        const self: *Self = @ptrCast(@alignCast(ptr));
        const bytes_read = try self.file.preadAll(buffer, offset);
        if (bytes_read != buffer.len) return error.UnexpectedEof;
    }

    fn writeImpl(ptr: *anyopaque, offset: u64, data: []const u8) !void {
        const self: *Self = @ptrCast(@alignCast(ptr));
        try self.file.pwriteAll(data, offset);
    }

    fn getSizeImpl(ptr: *anyopaque) !u64 {
        const self: *Self = @ptrCast(@alignCast(ptr));
        return self.size;
    }

    fn flushImpl(ptr: *anyopaque) !void {
        const self: *Self = @ptrCast(@alignCast(ptr));
        try self.file.sync();
    }

    fn deinitImpl(ptr: *anyopaque) void {
        const self: *Self = @ptrCast(@alignCast(ptr));
        if (self.owns_file) {
            self.file.close();
        }
    }
};
