// virtual_memory_manager.zig - Interface for virtual memory management

const std = @import("std");
const types = @import("types.zig");
const MemoryManager = @import("memory_manager.zig").MemoryManager;

const MemoryPermission = types.MemoryPermission;
const MemoryMapFlags = types.MemoryMapFlags;
const MemoryRange = types.MemoryRange;
const HostMemoryRange = types.HostMemoryRange;

/// Virtual memory manager interface for emulated system memory
/// This provides the abstraction layer between guest virtual addresses
/// and host memory management
pub const VirtualMemoryManager = struct {
    memory_manager: *MemoryManager,

    pub fn init(memory_manager: *MemoryManager) VirtualMemoryManager {
        return .{ .memory_manager = memory_manager };
    }

    /// Maps virtual memory to physical memory
    pub fn map(self: VirtualMemoryManager, va: u64, pa: u64, size: u64, flags: MemoryMapFlags) !void {
        try self.memory_manager.map(va, pa, size, MemoryPermission.read_write, flags);
    }

    /// Maps virtual memory to host pointer (foreign mapping)
    pub fn mapForeign(self: VirtualMemoryManager, va: u64, host_ptr: usize, size: u64) !void {
        // Treat host pointer as physical address for direct mapping
        try self.memory_manager.map(va, host_ptr, size, MemoryPermission.read_write, .{});
    }

    /// Unmaps virtual memory
    pub fn unmap(self: VirtualMemoryManager, va: u64, size: u64) !void {
        try self.memory_manager.unmap(va, size);
    }

    /// Reads typed data from virtual address
    pub fn read(self: VirtualMemoryManager, comptime T: type, va: u64) !T {
        return try self.memory_manager.read(T, va);
    }

    /// Reads bytes from virtual address
    pub fn readBytes(self: VirtualMemoryManager, va: u64, buffer: []u8) !void {
        try self.memory_manager.readBytes(va, buffer);
    }

    /// Writes typed data to virtual address
    pub fn write(self: VirtualMemoryManager, comptime T: type, va: u64, value: T) !void {
        try self.memory_manager.write(T, va, value);
    }

    /// Writes bytes to virtual address
    pub fn writeBytes(self: VirtualMemoryManager, va: u64, data: []const u8) !void {
        try self.memory_manager.writeBytes(va, data);
    }

    /// Fills memory region with value
    pub fn fill(self: VirtualMemoryManager, va: u64, size: u64, value: u8) !void {
        // Fill in chunks to avoid large allocations
        const chunk_size = 4096;
        var buffer: [chunk_size]u8 = undefined;
        @memset(&buffer, value);

        var offset: u64 = 0;
        while (offset < size) {
            const write_size = @min(chunk_size, size - offset);
            try self.memory_manager.writeBytes(va + offset, buffer[0..write_size]);
            offset += write_size;
        }
    }

    /// Checks if virtual address is mapped
    pub fn isMapped(self: VirtualMemoryManager, va: u64) bool {
        return self.memory_manager.isMapped(va);
    }

    /// Checks if virtual address range is mapped
    pub fn isRangeMapped(self: VirtualMemoryManager, va: u64, size: u64) bool {
        return self.memory_manager.isRangeMapped(va, size);
    }

    /// Reprotects a virtual memory region
    pub fn reprotect(self: VirtualMemoryManager, va: u64, size: u64, permission: MemoryPermission) !void {
        try self.memory_manager.reprotect(va, size, permission);
    }

    /// Gets physical regions for a virtual address range
    /// Returns null if any part is unmapped
    pub fn getPhysicalRegions(
        self: VirtualMemoryManager,
        allocator: std.mem.Allocator,
        va: u64,
        size: u64,
    ) !?[]MemoryRange {
        // Check if the entire range is mapped
        if (!self.isRangeMapped(va, size)) {
            return null;
        }

        var regions = std.ArrayList(MemoryRange).init(allocator);
        errdefer regions.deinit();

        const page_size = self.memory_manager.page_size;
        const aligned_va = std.mem.alignBackward(u64, va, page_size);
        const aligned_end = std.mem.alignForward(u64, va + size, page_size);

        var current_va = aligned_va;
        var current_range: ?MemoryRange = null;

        // Iterate through pages and collect contiguous physical regions
        while (current_va < aligned_end) {
            const entry = self.memory_manager.page_table.get(current_va) orelse {
                current_va += page_size;
                continue;
            };

            const pa = entry.physical_address;
            const page_offset = if (current_va == aligned_va) (va - aligned_va) else 0;
            const remaining_in_page = page_size - page_offset;
            const remaining_total = aligned_end - current_va;
            const chunk_size = @min(remaining_in_page, remaining_total);

            if (current_range) |*range| {
                // Check if we can extend the current range
                if (range.address + range.size == pa + page_offset) {
                    range.size += chunk_size;
                } else {
                    // Start a new range
                    try regions.append(range.*);
                    current_range = MemoryRange{
                        .address = pa + page_offset,
                        .size = chunk_size,
                    };
                }
            } else {
                // Start the first range
                current_range = MemoryRange{
                    .address = pa + page_offset,
                    .size = chunk_size,
                };
            }

            current_va += page_size;
        }

        // Add the last range if it exists
        if (current_range) |range| {
            try regions.append(range);
        }

        return try regions.toOwnedSlice();
    }

    /// Gets host memory regions for a virtual address range
    pub fn getHostRegions(
        self: VirtualMemoryManager,
        allocator: std.mem.Allocator,
        va: u64,
        size: u64,
    ) !?[]HostMemoryRange {
        // Check if the entire range is mapped
        if (!self.isRangeMapped(va, size)) {
            return null;
        }

        var regions = std.ArrayList(HostMemoryRange).init(allocator);
        errdefer regions.deinit();

        const page_size = self.memory_manager.page_size;
        const aligned_va = std.mem.alignBackward(u64, va, page_size);
        const aligned_end = std.mem.alignForward(u64, va + size, page_size);

        var current_va = aligned_va;
        var current_range: ?HostMemoryRange = null;

        // Iterate through pages and collect contiguous host memory regions
        while (current_va < aligned_end) {
            const entry = self.memory_manager.page_table.get(current_va) orelse {
                current_va += page_size;
                continue;
            };

            const page_offset = if (current_va == aligned_va) (va - aligned_va) else 0;
            const remaining_in_page = page_size - page_offset;
            const remaining_total = aligned_end - current_va;
            const chunk_size = @min(remaining_in_page, remaining_total);

            // Get host pointer - either from block or direct physical address
            const host_ptr: usize = if (entry.block) |block| blk: {
                const ptr = try block.getPointer(entry.physical_address + page_offset);
                break :blk @intFromPtr(ptr);
            } else entry.physical_address + page_offset;

            if (current_range) |*range| {
                // Check if we can extend the current range
                if (range.pointer + range.size == host_ptr) {
                    range.size += chunk_size;
                } else {
                    // Start a new range
                    try regions.append(range.*);
                    current_range = HostMemoryRange{
                        .pointer = host_ptr,
                        .size = chunk_size,
                    };
                }
            } else {
                // Start the first range
                current_range = HostMemoryRange{
                    .pointer = host_ptr,
                    .size = chunk_size,
                };
            }

            current_va += page_size;
        }

        // Add the last range if it exists
        if (current_range) |range| {
            try regions.append(range);
        }

        return try regions.toOwnedSlice();
    }
};

test "VirtualMemoryManager basic operations" {
    const testing = std.testing;
    const mgr = try MemoryManager.init(testing.allocator);
    defer mgr.deinit();

    const vmm = VirtualMemoryManager.init(mgr);

    const va: u64 = 0x100000;
    const pa: u64 = 0x200000;
    const size: u64 = 4096;

    try vmm.map(va, pa, size, .{});
    try testing.expect(vmm.isMapped(va));

    try vmm.unmap(va, size);
    try testing.expect(!vmm.isMapped(va));
}
