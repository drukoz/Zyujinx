// Object pool implementation - equivalent to ObjectPool<T>
// Provides efficient object reuse with optional size limits

const std = @import("std");

/// Generic object pool with configurable size limit
pub fn ObjectPool(comptime T: type) type {
    return struct {
        const Self = @This();

        allocator: std.mem.Allocator,
        items: std.ArrayList(*T),
        factory: *const fn (std.mem.Allocator) anyerror!*T,
        max_size: ?usize,

        pub fn init(
            allocator: std.mem.Allocator,
            factory: *const fn (std.mem.Allocator) anyerror!*T,
            max_size: ?usize,
        ) Self {
            return .{
                .allocator = allocator,
                .items = std.ArrayList(*T).init(allocator),
                .factory = factory,
                .max_size = max_size,
            };
        }

        pub fn deinit(self: *Self) void {
            // Free all pooled objects
            for (self.items.items) |item| {
                self.allocator.destroy(item);
            }
            self.items.deinit();
        }

        /// Allocate an object from the pool or create a new one
        pub fn allocate(self: *Self) !*T {
            if (self.items.items.len > 0) {
                return self.items.pop() orelse unreachable;
            }
            return try self.factory(self.allocator);
        }

        /// Return an object to the pool
        pub fn release(self: *Self, obj: *T) !void {
            if (self.max_size) |max| {
                if (self.items.items.len >= max) {
                    self.allocator.destroy(obj);
                    return;
                }
            }
            try self.items.append(obj);
        }

        /// Clear the pool, freeing all objects
        pub fn clear(self: *Self) void {
            for (self.items.items) |item| {
                self.allocator.destroy(item);
            }
            self.items.clearRetainingCapacity();
        }

        /// Get current pool size
        pub fn size(self: Self) usize {
            return self.items.items.len;
        }
    };
}

/// Simple memory pool for fixed-size allocations
pub const MemoryPool = struct {
    allocator: std.mem.Allocator,
    block_size: usize,
    blocks: std.ArrayList([]u8),

    pub fn init(allocator: std.mem.Allocator, block_size: usize) MemoryPool {
        return .{
            .allocator = allocator,
            .block_size = block_size,
            .blocks = std.ArrayList([]u8).init(allocator),
        };
    }

    pub fn deinit(self: *MemoryPool) void {
        for (self.blocks.items) |block| {
            self.allocator.free(block);
        }
        self.blocks.deinit();
    }

    pub fn allocate(self: *MemoryPool) ![]u8 {
        if (self.blocks.items.len > 0) {
            return self.blocks.pop() orelse unreachable;
        }
        return try self.allocator.alloc(u8, self.block_size);
    }

    pub fn release(self: *MemoryPool, block: []u8) !void {
        std.debug.assert(block.len == self.block_size);
        try self.blocks.append(block);
    }

    pub fn clear(self: *MemoryPool) void {
        for (self.blocks.items) |block| {
            self.allocator.free(block);
        }
        self.blocks.clearRetainingCapacity();
    }
};

/// Thread-local array storage (equivalent to ThreadStaticArray)
pub fn ThreadStaticArray(comptime T: type, comptime size: usize) type {
    return struct {
        threadlocal var array: [size]T = undefined;
        threadlocal var initialized: bool = false;

        pub fn get() *[size]T {
            if (!initialized) {
                @memset(&array, std.mem.zeroes(T));
                initialized = true;
            }
            return &array;
        }

        pub fn reset() void {
            @memset(&array, std.mem.zeroes(T));
        }
    };
}

test "ObjectPool basic operations" {
    const TestStruct = struct {
        value: i32,
    };

    const factory = struct {
        fn create(allocator: std.mem.Allocator) !*TestStruct {
            const obj = try allocator.create(TestStruct);
            obj.* = .{ .value = 42 };
            return obj;
        }
    }.create;

    var pool = ObjectPool(TestStruct).init(std.testing.allocator, factory, 10);
    defer pool.deinit();

    const obj1 = try pool.allocate();
    try std.testing.expectEqual(@as(i32, 42), obj1.value);

    try pool.release(obj1);
    try std.testing.expectEqual(@as(usize, 1), pool.size());

    const obj2 = try pool.allocate();
    try std.testing.expectEqual(obj1, obj2);

    // Clean up the object that's not in the pool
    std.testing.allocator.destroy(obj2);
}

test "MemoryPool" {
    var pool = MemoryPool.init(std.testing.allocator, 256);
    defer pool.deinit();

    const block1 = try pool.allocate();
    try std.testing.expectEqual(@as(usize, 256), block1.len);

    try pool.release(block1);

    const block2 = try pool.allocate();
    try std.testing.expectEqual(block1.ptr, block2.ptr);

    // Clean up the block that's not in the pool
    std.testing.allocator.free(block2);
}
