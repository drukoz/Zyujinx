// Memory utilities - wrappers and helpers for memory operations
// Equivalent to Ryujinx.Common.Memory utilities

const std = @import("std");

/// Memory owner wrapper - manages ownership of allocated memory
pub fn MemoryOwner(comptime T: type) type {
    return struct {
        const Self = @This();

        data: []T,
        allocator: std.mem.Allocator,

        pub fn init(allocator: std.mem.Allocator, size: usize) !Self {
            const data = try allocator.alloc(T, size);
            return .{ .data = data, .allocator = allocator };
        }

        pub fn deinit(self: Self) void {
            self.allocator.free(self.data);
        }

        pub fn slice(self: Self) []T {
            return self.data;
        }

        pub fn len(self: Self) usize {
            return self.data.len;
        }
    };
}

/// Span owner - similar to MemoryOwner but for byte spans
pub const SpanOwner = struct {
    data: []u8,
    allocator: std.mem.Allocator,

    pub fn init(allocator: std.mem.Allocator, size: usize) !SpanOwner {
        const data = try allocator.alloc(u8, size);
        return .{ .data = data, .allocator = allocator };
    }

    pub fn deinit(self: SpanOwner) void {
        self.allocator.free(self.data);
    }

    pub fn span(self: SpanOwner) []u8 {
        return self.data;
    }

    pub fn len(self: SpanOwner) usize {
        return self.data.len;
    }
};

/// Box wrapper - similar to C# Box<T>
pub fn Box(comptime T: type) type {
    return struct {
        const Self = @This();

        value: *T,
        allocator: std.mem.Allocator,

        pub fn init(allocator: std.mem.Allocator, value: T) !Self {
            const ptr = try allocator.create(T);
            ptr.* = value;
            return .{ .value = ptr, .allocator = allocator };
        }

        pub fn deinit(self: Self) void {
            self.allocator.destroy(self.value);
        }

        pub fn get(self: Self) *T {
            return self.value;
        }

        pub fn set(self: Self, value: T) void {
            self.value.* = value;
        }
    };
}

/// Array pointer wrapper
pub fn ArrayPtr(comptime T: type) type {
    return struct {
        const Self = @This();

        ptr: [*]T,
        len: usize,

        pub fn init(data: []T) Self {
            return .{ .ptr = data.ptr, .len = data.len };
        }

        pub fn slice(self: Self) []T {
            return self.ptr[0..self.len];
        }

        pub fn at(self: Self, index: usize) *T {
            std.debug.assert(index < self.len);
            return &self.ptr[index];
        }
    };
}

/// Struct to byte array helpers
pub const StructHelpers = struct {
    /// Convert struct to bytes
    pub fn toBytes(comptime T: type, value: *const T) []const u8 {
        const bytes = @as([*]const u8, @ptrCast(value));
        return bytes[0..@sizeOf(T)];
    }

    /// Convert bytes to struct
    pub fn fromBytes(comptime T: type, bytes: []const u8) !T {
        if (bytes.len < @sizeOf(T)) {
            return error.InsufficientBytes;
        }
        return std.mem.bytesToValue(T, bytes[0..@sizeOf(T)]);
    }

    /// Convert struct array to byte array
    pub fn arrayToBytes(comptime T: type, values: []const T) []const u8 {
        const bytes = @as([*]const u8, @ptrCast(values.ptr));
        return bytes[0..(values.len * @sizeOf(T))];
    }

    /// Convert byte array to struct array
    pub fn bytesToArray(comptime T: type, bytes: []const u8) []const T {
        const count = bytes.len / @sizeOf(T);
        const ptr = @as([*]const T, @ptrCast(@alignCast(bytes.ptr)));
        return ptr[0..count];
    }
};

/// Memory comparison utilities
pub const MemoryCompare = struct {
    /// Compare two memory regions
    pub fn compare(a: []const u8, b: []const u8) std.math.Order {
        const min_len = @min(a.len, b.len);
        const result = std.mem.order(u8, a[0..min_len], b[0..min_len]);
        if (result != .eq) return result;

        return std.math.order(a.len, b.len);
    }

    /// Check if two memory regions are equal
    pub fn equal(a: []const u8, b: []const u8) bool {
        return std.mem.eql(u8, a, b);
    }

    /// Find first occurrence of byte
    pub fn indexOf(haystack: []const u8, needle: u8) ?usize {
        return std.mem.indexOfScalar(u8, haystack, needle);
    }

    /// Find last occurrence of byte
    pub fn lastIndexOf(haystack: []const u8, needle: u8) ?usize {
        return std.mem.lastIndexOfScalar(u8, haystack, needle);
    }
};

/// Circular buffer for efficient ring buffer operations
pub fn CircularBuffer(comptime T: type) type {
    return struct {
        const Self = @This();

        buffer: []T,
        allocator: std.mem.Allocator,
        read_pos: usize = 0,
        write_pos: usize = 0,
        count: usize = 0,

        pub fn init(allocator: std.mem.Allocator, cap: usize) !Self {
            const buffer = try allocator.alloc(T, cap);
            return .{
                .buffer = buffer,
                .allocator = allocator,
            };
        }

        pub fn deinit(self: Self) void {
            self.allocator.free(self.buffer);
        }

        pub fn capacity(self: Self) usize {
            return self.buffer.len;
        }

        pub fn size(self: Self) usize {
            return self.count;
        }

        pub fn isEmpty(self: Self) bool {
            return self.count == 0;
        }

        pub fn isFull(self: Self) bool {
            return self.count == self.buffer.len;
        }

        pub fn push(self: *Self, item: T) !void {
            if (self.isFull()) {
                return error.BufferFull;
            }

            self.buffer[self.write_pos] = item;
            self.write_pos = (self.write_pos + 1) % self.buffer.len;
            self.count += 1;
        }

        pub fn pop(self: *Self) !T {
            if (self.isEmpty()) {
                return error.BufferEmpty;
            }

            const item = self.buffer[self.read_pos];
            self.read_pos = (self.read_pos + 1) % self.buffer.len;
            self.count -= 1;
            return item;
        }

        pub fn peek(self: Self) !T {
            if (self.isEmpty()) {
                return error.BufferEmpty;
            }
            return self.buffer[self.read_pos];
        }

        pub fn clear(self: *Self) void {
            self.read_pos = 0;
            self.write_pos = 0;
            self.count = 0;
        }
    };
}

test "MemoryOwner" {
    var owner = try MemoryOwner(u32).init(std.testing.allocator, 10);
    defer owner.deinit();

    try std.testing.expectEqual(@as(usize, 10), owner.len());

    owner.data[0] = 42;
    try std.testing.expectEqual(@as(u32, 42), owner.slice()[0]);
}

test "CircularBuffer" {
    var buf = try CircularBuffer(u32).init(std.testing.allocator, 4);
    defer buf.deinit();

    try buf.push(1);
    try buf.push(2);
    try buf.push(3);

    try std.testing.expectEqual(@as(u32, 1), try buf.pop());
    try std.testing.expectEqual(@as(u32, 2), try buf.pop());

    try buf.push(4);
    try buf.push(5);

    try std.testing.expectEqual(@as(u32, 3), try buf.pop());
    try std.testing.expectEqual(@as(u32, 4), try buf.pop());
}
