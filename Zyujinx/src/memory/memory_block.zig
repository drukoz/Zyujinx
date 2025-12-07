// memory_block.zig - Contiguous memory block management

const std = @import("std");
const types = @import("types.zig");
const platform = @import("platform.zig");

const MemoryPermission = types.MemoryPermission;
const MemoryAllocationFlags = types.MemoryAllocationFlags;
const MemoryError = types.MemoryError;
const MemoryConstants = types.MemoryConstants;

/// Represents a contiguous block of physical guest memory
pub const MemoryBlock = struct {
    pointer: ?[*]u8,
    size: u64,
    uses_shared_memory: bool,
    is_mirror: bool,
    view_compatible: bool,
    for_jit: bool,
    shared_memory: ?*anyopaque,
    allocator: std.mem.Allocator,

    /// Creates a new memory block with specified size and flags
    pub fn init(allocator: std.mem.Allocator, size: u64, flags: MemoryAllocationFlags) !*MemoryBlock {
        const block = try allocator.create(MemoryBlock);
        errdefer allocator.destroy(block);

        block.* = MemoryBlock{
            .pointer = null,
            .size = size,
            .uses_shared_memory = false,
            .is_mirror = false,
            .view_compatible = false,
            .for_jit = false,
            .shared_memory = null,
            .allocator = allocator,
        };

        if (flags.mirrorable) {
            // Create shared memory for mirroring
            const shared_mem = try platform.createSharedMemory(size, flags.reserve);
            block.shared_memory = shared_mem;
            block.uses_shared_memory = true;

            if (!flags.no_map) {
                block.pointer = try platform.mapSharedMemory(shared_mem, size);
            }
        } else if (flags.reserve) {
            block.view_compatible = flags.view_compatible;
            block.for_jit = flags.jit;
            const addr = try platform.reserve(size, flags.jit, flags.view_compatible);
            block.pointer = @ptrFromInt(addr);
        } else {
            block.for_jit = flags.jit;
            const addr = try platform.allocate(size, flags.jit);
            block.pointer = @ptrFromInt(addr);
        }

        return block;
    }

    /// Creates a mirror block sharing backing storage
    pub fn createMirror(self: *MemoryBlock, allocator: std.mem.Allocator) !*MemoryBlock {
        if (self.shared_memory == null) {
            return MemoryError.NotSupported;
        }

        const mirror = try allocator.create(MemoryBlock);
        errdefer allocator.destroy(mirror);

        const ptr = try platform.mapSharedMemory(self.shared_memory.?, self.size);

        mirror.* = MemoryBlock{
            .pointer = ptr,
            .size = self.size,
            .uses_shared_memory = true,
            .is_mirror = true,
            .view_compatible = false,
            .for_jit = false,
            .shared_memory = self.shared_memory,
            .allocator = allocator,
        };

        return mirror;
    }

    /// Commits a previously reserved memory region
    pub fn commit(self: *MemoryBlock, offset: u64, size: u64) !void {
        const ptr = try self.getPointerInternal(offset, size);
        try platform.commit(@intFromPtr(ptr), size, self.for_jit);
    }

    /// Decommits a memory region
    pub fn decommit(self: *MemoryBlock, offset: u64, size: u64) !void {
        const ptr = try self.getPointerInternal(offset, size);
        try platform.decommit(@intFromPtr(ptr), size);
    }

    /// Maps a view from another memory block
    pub fn mapView(
        self: *MemoryBlock,
        src_block: *MemoryBlock,
        src_offset: u64,
        dst_offset: u64,
        size: u64,
    ) !void {
        if (src_block.shared_memory == null) {
            return MemoryError.NotSupported;
        }

        const dst_ptr = try self.getPointerInternal(dst_offset, size);
        try platform.mapView(
            src_block.shared_memory.?,
            src_offset,
            @intFromPtr(dst_ptr),
            size,
        );
    }

    /// Unmaps a previously mapped view
    pub fn unmapView(
        self: *MemoryBlock,
        src_block: *MemoryBlock,
        offset: u64,
        size: u64,
    ) !void {
        const ptr = try self.getPointerInternal(offset, size);
        try platform.unmapView(
            src_block.shared_memory.?,
            @intFromPtr(ptr),
            size,
        );
    }

    /// Changes memory protection for a region
    pub fn reprotect(
        self: *MemoryBlock,
        offset: u64,
        size: u64,
        permission: MemoryPermission,
        throw_on_fail: bool,
    ) !void {
        const ptr = try self.getPointerInternal(offset, size);
        const result = platform.reprotect(
            @intFromPtr(ptr),
            size,
            permission,
            self.view_compatible,
        );

        if (!result and throw_on_fail) {
            return MemoryError.ProtectionFailed;
        }
    }

    /// Reads data from memory block
    pub fn read(self: *MemoryBlock, comptime T: type, offset: u64) !T {
        const ptr = try self.getPointerInternal(offset, @sizeOf(T));
        return @as(*align(1) const T, @ptrCast(ptr)).*;
    }

    /// Reads bytes from memory block
    pub fn readBytes(self: *MemoryBlock, offset: u64, buffer: []u8) !void {
        const span = try self.getSpan(offset, buffer.len);
        @memcpy(buffer, span);
    }

    /// Writes data to memory block
    pub fn write(self: *MemoryBlock, comptime T: type, offset: u64, value: T) !void {
        const ptr = try self.getPointerInternal(offset, @sizeOf(T));
        @as(*align(1) T, @ptrCast(ptr)).* = value;
    }

    /// Writes bytes to memory block
    pub fn writeBytes(self: *MemoryBlock, offset: u64, data: []const u8) !void {
        const span = try self.getSpan(offset, data.len);
        @memcpy(span, data);
    }

    /// Copies data within the memory block
    pub fn copy(self: *MemoryBlock, dst_offset: u64, src_offset: u64, size: u64) !void {
        const max_chunk_size: u64 = MemoryConstants.max_chunk_size;
        var offset: u64 = 0;

        while (offset < size) {
            const copy_size = @min(max_chunk_size, size - offset);
            const src_span = try self.getSpan(src_offset + offset, copy_size);
            const dst_span = try self.getSpan(dst_offset + offset, copy_size);
            @memcpy(dst_span, src_span);
            offset += copy_size;
        }
    }

    /// Fills a memory region with a value
    pub fn fill(self: *MemoryBlock, offset: u64, size: u64, value: u8) !void {
        const max_chunk_size: u64 = MemoryConstants.max_chunk_size;
        var sub_offset: u64 = 0;

        while (sub_offset < size) {
            const copy_size = @min(max_chunk_size, size - sub_offset);
            const span = try self.getSpan(offset + sub_offset, copy_size);
            @memset(span, value);
            sub_offset += copy_size;
        }
    }

    /// Gets a mutable slice of the memory region
    pub fn getSpan(self: *MemoryBlock, offset: u64, size: u64) ![]u8 {
        const ptr = try self.getPointerInternal(offset, size);
        return ptr[0..size];
    }

    /// Gets a const slice of the memory region
    pub fn getConstSpan(self: *MemoryBlock, offset: u64, size: u64) ![]const u8 {
        const ptr = try self.getPointerInternal(offset, size);
        return ptr[0..size];
    }

    /// Gets the raw pointer to a memory region
    pub fn getPointer(self: *MemoryBlock, offset: u64, size: u64) ![*]u8 {
        return try self.getPointerInternal(offset, size);
    }

    /// Internal pointer validation and retrieval
    fn getPointerInternal(self: *MemoryBlock, offset: u64, size: u64) ![*]u8 {
        const ptr = self.pointer orelse return MemoryError.Disposed;

        const end_offset = offset +% size;
        if (end_offset > self.size or end_offset < offset) {
            return MemoryError.InvalidRegion;
        }

        return ptr + offset;
    }

    /// Frees the memory block
    pub fn deinit(self: *MemoryBlock) void {
        if (self.pointer) |ptr| {
            if (self.uses_shared_memory) {
                platform.unmapSharedMemory(@intFromPtr(ptr), self.size);
            } else {
                _ = platform.free(@intFromPtr(ptr), self.size);
            }
            self.pointer = null;
        }

        if (!self.is_mirror) {
            if (self.shared_memory) |shared_mem| {
                platform.destroySharedMemory(shared_mem);
                self.shared_memory = null;
            }
        }

        self.allocator.destroy(self);
    }

    /// Gets the system page size
    pub fn getPageSize() u64 {
        return platform.getPageSize();
    }

    /// Checks if the specified flags are supported on current platform
    pub fn supportsFlags(flags: MemoryAllocationFlags) bool {
        if (flags.view_compatible) {
            return platform.supportsViewCompatible();
        }
        return true;
    }
};

test "MemoryBlock basic allocation" {
    const testing = std.testing;
    const allocator = testing.allocator;

    const size: u64 = 4096;
    const block = try MemoryBlock.init(allocator, size, .{});
    defer block.deinit();

    try testing.expect(block.pointer != null);
    try testing.expectEqual(size, block.size);
}

test "MemoryBlock read/write" {
    const testing = std.testing;
    const allocator = testing.allocator;

    const block = try MemoryBlock.init(allocator, 4096, .{});
    defer block.deinit();

    // Write value
    try block.write(u64, 0, 0xDEADBEEF);

    // Read it back
    const value = try block.read(u64, 0);
    try testing.expectEqual(@as(u64, 0xDEADBEEF), value);
}

test "MemoryBlock fill" {
    const testing = std.testing;
    const allocator = testing.allocator;

    const block = try MemoryBlock.init(allocator, 4096, .{});
    defer block.deinit();

    try block.fill(0, 1024, 0xAA);

    var buffer: [1024]u8 = undefined;
    try block.readBytes(0, &buffer);

    for (buffer) |byte| {
        try testing.expectEqual(@as(u8, 0xAA), byte);
    }
}
