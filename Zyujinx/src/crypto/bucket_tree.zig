const std = @import("std");
const Allocator = std.mem.Allocator;
const IStorage = @import("storage.zig").IStorage;

/// BucketTree - Nintendo's tree structure for managing sparse data and compression
pub const BucketTree = struct {
    allocator: Allocator,
    node_storage: IStorage,
    entry_storage: IStorage,
    node_size: u64,
    entry_size: u64,
    entry_count: u32,
    offset_count: u32,
    entry_set_count: u32,

    const Self = @This();
    const NodeSize: u64 = 0x4000; // 16KB per node
    const NodeHeaderSize: u64 = 16;
    const OffsetNodeSize: u64 = 8;
    const EntrySetHeaderSize: u64 = 16;

    pub const Header = extern struct {
        magic: u32, // "BKTR"
        version: u32,
        entry_count: u32,
        offset_count: u32,

        pub fn verify(self: *const Header) bool {
            return self.magic == 0x52544B42; // "BKTR" little-endian
        }
    };

    pub const NodeHeader = extern struct {
        index: u32,
        count: u32,
        offset: u64,
    };

    pub const OffsetEntry = extern struct {
        virtual_offset: u64,
    };

    pub const EntrySetHeader = extern struct {
        index: u32,
        count: u32,
        end_offset: u64,
    };

    pub fn init(
        allocator: Allocator,
        node_storage: IStorage,
        entry_storage: IStorage,
        entry_count: u32,
    ) !BucketTree {
        const node_size = queryNodeStorageSize(entry_count);
        const entry_size = queryEntryStorageSize(entry_count);

        // Calculate offset count and entry set count
        const entries_per_node: u32 = @intCast((NodeSize - EntrySetHeaderSize) / 16);
        const offset_count = (entry_count + entries_per_node - 1) / entries_per_node;
        const entry_set_count = offset_count;

        return .{
            .allocator = allocator,
            .node_storage = node_storage,
            .entry_storage = entry_storage,
            .node_size = node_size,
            .entry_size = entry_size,
            .entry_count = entry_count,
            .offset_count = offset_count,
            .entry_set_count = entry_set_count,
        };
    }

    pub fn deinit(self: *Self) void {
        self.node_storage.deinit();
        self.entry_storage.deinit();
    }

    /// Find entry for given offset
    pub fn findEntry(self: *Self, offset: u64, entry_out: []u8) !u64 {
        if (self.entry_count == 0) return error.NoEntries;

        // Binary search through nodes
        const entry_set_index = try self.findEntrySet(offset);

        // Read entry set
        const entry_set_offset = entry_set_index * NodeSize;
        var entry_set_data = try self.allocator.alloc(u8, NodeSize);
        defer self.allocator.free(entry_set_data);

        try self.entry_storage.read(entry_set_offset, entry_set_data);

        const set_header = std.mem.bytesToValue(EntrySetHeader, entry_set_data[0..@sizeOf(EntrySetHeader)]);

        // Binary search within entry set
        var left: u32 = 0;
        var right: u32 = set_header.count;
        var found_index: u32 = 0;

        while (left < right) {
            const mid = (left + right) / 2;
            const entry_offset = EntrySetHeaderSize + mid * entry_out.len;
            const entry_data = entry_set_data[entry_offset..][0..entry_out.len];

            const entry_virtual_offset = std.mem.readInt(u64, entry_data[0..8], .little);

            if (entry_virtual_offset <= offset) {
                found_index = mid;
                left = mid + 1;
            } else {
                right = mid;
            }
        }

        const found_entry_offset = EntrySetHeaderSize + found_index * entry_out.len;
        @memcpy(entry_out, entry_set_data[found_entry_offset..][0..entry_out.len]);

        return found_index;
    }

    fn findEntrySet(self: *Self, offset: u64) !u32 {
        // Read offset nodes
        _ = (self.offset_count + 0x1FF) / 0x200;

        var node_buffer = try self.allocator.alloc(u8, NodeSize);
        defer self.allocator.free(node_buffer);

        try self.node_storage.read(0, node_buffer);

        const node_header = std.mem.bytesToValue(NodeHeader, node_buffer[0..@sizeOf(NodeHeader)]);

        // Binary search through offset entries
        var left: u32 = 0;
        var right: u32 = node_header.count;
        var found_index: u32 = 0;

        while (left < right) {
            const mid = (left + right) / 2;
            const offset_entry_pos = NodeHeaderSize + mid * @sizeOf(OffsetEntry);
            const entry = std.mem.bytesToValue(OffsetEntry, node_buffer[offset_entry_pos..][0..@sizeOf(OffsetEntry)]);

            if (entry.virtual_offset <= offset) {
                found_index = mid;
                left = mid + 1;
            } else {
                right = mid;
            }
        }

        return found_index;
    }
};

/// Calculate node storage size for BucketTree
pub fn queryNodeStorageSize(entry_count: u32) u64 {
    if (entry_count == 0) return 0;
    const node_size: u64 = 0x4000; // 16 KB per node
    const entries_per_node: u64 = 0x3FF; // Max entries per offset node
    const node_count = (entry_count + entries_per_node - 1) / entries_per_node;
    return node_count * node_size;
}

/// Calculate entry storage size for BucketTree
pub fn queryEntryStorageSize(entry_count: u32) u64 {
    const entry_size: u64 = 0x10; // 16 bytes per entry
    return @as(u64, entry_count) * entry_size;
}

/// IndirectStorage - handles sparse data with indirection table
pub const IndirectStorage = struct {
    allocator: Allocator,
    bucket_tree: BucketTree,
    data_storage: [2]?IStorage,

    const Self = @This();

    pub const Entry = extern struct {
        virtual_offset: u64,
        physical_offset: u64,
        storage_index: u32,
        reserved: u32,
    };

    pub const NodeSize = BucketTree.NodeSize;

    pub fn init(
        allocator: Allocator,
        node_storage: IStorage,
        entry_storage: IStorage,
        entry_count: u32,
    ) !*IndirectStorage {
        const self = try allocator.create(IndirectStorage);

        self.* = .{
            .allocator = allocator,
            .bucket_tree = try BucketTree.init(allocator, node_storage, entry_storage, entry_count),
            .data_storage = .{ null, null },
        };

        return self;
    }

    pub fn deinit(self: *Self) void {
        self.bucket_tree.deinit();
        for (self.data_storage) |maybe_storage| {
            if (maybe_storage) |storage| {
                storage.deinit();
            }
        }
        self.allocator.destroy(self);
    }

    pub fn setStorage(self: *Self, index: usize, storage: IStorage) void {
        if (index < 2) {
            self.data_storage[index] = storage;
        }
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
            var entry_data: [@sizeOf(Entry)]u8 = undefined;
            _ = try self.bucket_tree.findEntry(current_offset, &entry_data);

            const entry = std.mem.bytesToValue(Entry, &entry_data);

            const offset_in_entry = current_offset - entry.virtual_offset;
            const storage = self.data_storage[entry.storage_index] orelse return error.StorageNotSet;

            const read_offset = entry.physical_offset + offset_in_entry;
            const bytes_to_read = @min(remaining.len, @as(usize, @intCast(entry.physical_offset - read_offset)));

            try storage.read(read_offset, remaining[0..bytes_to_read]);

            remaining = remaining[bytes_to_read..];
            current_offset += bytes_to_read;
        }
    }

    fn writeImpl(_: *anyopaque, _: u64, _: []const u8) !void {
        return error.ReadOnly;
    }

    fn getSizeImpl(
        ptr: *anyopaque,
    ) !u64 {
        const self: *Self = @ptrCast(@alignCast(ptr));
        return self.bucket_tree.entry_storage.getSize();
    }

    fn flushImpl(_: *anyopaque) !void {}

    fn deinitImpl(ptr: *anyopaque) void {
        const self: *Self = @ptrCast(@alignCast(ptr));
        self.deinit();
    }

    pub fn queryNodeStorageSizeWrapper(entry_count: u32) u64 {
        return queryNodeStorageSize(entry_count);
    }

    pub fn queryEntryStorageSizeWrapper(entry_count: u32) u64 {
        return queryEntryStorageSize(entry_count);
    }
};

/// SparseStorage - handles sparse data with physical/virtual mapping
pub const SparseStorage = struct {
    allocator: Allocator,
    bucket_tree: ?BucketTree,
    data_storage: ?IStorage,
    virtual_size: u64,

    const Self = @This();

    pub const Entry = extern struct {
        virtual_offset: u64,
        physical_offset: u64,
        size: u64,
        reserved: u64,
    };

    pub fn init(allocator: Allocator) *SparseStorage {
        const self = allocator.create(SparseStorage) catch unreachable;
        self.* = .{
            .allocator = allocator,
            .bucket_tree = null,
            .data_storage = null,
            .virtual_size = 0,
        };
        return self;
    }

    pub fn initWithSize(allocator: Allocator, size: u64) *SparseStorage {
        const self = init(allocator);
        self.virtual_size = size;
        return self;
    }

    pub fn initializeWithTree(
        self: *Self,
        node_storage: IStorage,
        entry_storage: IStorage,
        entry_count: u32,
    ) !void {
        self.bucket_tree = try BucketTree.init(self.allocator, node_storage, entry_storage, entry_count);
    }

    pub fn setDataStorage(self: *Self, storage: IStorage) void {
        self.data_storage = storage;
    }

    pub fn deinit(self: *Self) void {
        if (self.bucket_tree) |*tree| {
            tree.deinit();
        }
        if (self.data_storage) |storage| {
            storage.deinit();
        }
        self.allocator.destroy(self);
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

        if (self.bucket_tree == null or self.data_storage == null) {
            // No sparse data - return zeros
            @memset(buffer, 0);
            return;
        }

        var remaining = buffer;
        var current_offset = offset;

        while (remaining.len > 0) {
            var entry_data: [@sizeOf(Entry)]u8 = undefined;
            const entry_index = self.bucket_tree.?.findEntry(current_offset, &entry_data) catch {
                // No entry found - sparse region, fill with zeros
                @memset(remaining, 0);
                return;
            };

            const entry = std.mem.bytesToValue(Entry, &entry_data);

            if (entry.physical_offset == std.math.maxInt(u64)) {
                // Sparse region - fill with zeros
                const bytes_in_entry = @min(remaining.len, @as(usize, @intCast(entry.size)));
                @memset(remaining[0..bytes_in_entry], 0);
                remaining = remaining[bytes_in_entry..];
                current_offset += bytes_in_entry;
            } else {
                // Physical data exists
                const offset_in_entry = current_offset - entry.virtual_offset;
                const storage = self.data_storage.?;
                const read_offset = entry.physical_offset + offset_in_entry;
                const bytes_to_read = @min(remaining.len, @as(usize, @intCast(entry.size - offset_in_entry)));

                try storage.read(read_offset, remaining[0..bytes_to_read]);

                remaining = remaining[bytes_to_read..];
                current_offset += bytes_to_read;
            }

            _ = entry_index;
        }
    }

    fn writeImpl(_: *anyopaque, _: u64, _: []const u8) !void {
        return error.ReadOnly;
    }

    fn getSizeImpl(ptr: *anyopaque) !u64 {
        const self: *Self = @ptrCast(@alignCast(ptr));
        return self.virtual_size;
    }

    fn flushImpl(_: *anyopaque) !void {}

    fn deinitImpl(ptr: *anyopaque) void {
        const self: *Self = @ptrCast(@alignCast(ptr));
        self.deinit();
    }
};
