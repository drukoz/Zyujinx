// memory_manager.zig - High-level memory management with virtual address mapping

const std = @import("std");
const types = @import("types.zig");
const platform = @import("platform.zig");
const MemoryBlock = @import("memory_block.zig").MemoryBlock;

const MemoryPermission = types.MemoryPermission;
const MemoryAllocationFlags = types.MemoryAllocationFlags;
const MemoryMapFlags = types.MemoryMapFlags;
const MemoryError = types.MemoryError;
const MemoryRange = types.MemoryRange;

/// Memory attribute flags (matches Switch SVC MemoryAttribute)
pub const MemoryAttribute = packed struct(u32) {
    locked: bool = false,
    ipc_locked: bool = false,
    device_mapped: bool = false,
    uncached: bool = false,
    _padding: u28 = 0,
};

/// Page table entry representing a memory mapping
const PageTableEntry = struct {
    physical_address: u64,
    size: u64,
    permission: MemoryPermission,
    attribute: MemoryAttribute,
    block: ?*MemoryBlock,

    fn init(pa: u64, size: u64, perm: MemoryPermission, block: ?*MemoryBlock) PageTableEntry {
        return .{
            .physical_address = pa,
            .size = size,
            .permission = perm,
            .attribute = .{},
            .block = block,
        };
    }
};

/// Memory Manager for Switch virtual memory
/// Handles virtual-to-physical address translation and memory mapping
pub const MemoryManager = struct {
    allocator: std.mem.Allocator,
    page_table: std.AutoHashMap(u64, PageTableEntry),
    backing_blocks: std.ArrayList(*MemoryBlock),
    page_size: u64,

    pub fn init(allocator: std.mem.Allocator) !*MemoryManager {
        const mgr = try allocator.create(MemoryManager);
        errdefer allocator.destroy(mgr);

        mgr.* = MemoryManager{
            .allocator = allocator,
            .page_table = std.AutoHashMap(u64, PageTableEntry).init(allocator),
            .backing_blocks = std.ArrayList(*MemoryBlock).init(allocator),
            .page_size = platform.getPageSize(),
        };

        return mgr;
    }

    pub fn deinit(self: *MemoryManager) void {
        // Free all backing blocks
        for (self.backing_blocks.items) |block| {
            block.deinit();
        }
        self.backing_blocks.deinit();
        self.page_table.deinit();
        self.allocator.destroy(self);
    }

    /// Allocates and returns a new memory block
    pub fn createBlock(self: *MemoryManager, size: u64, flags: MemoryAllocationFlags) !*MemoryBlock {
        const block = try MemoryBlock.init(self.allocator, size, flags);
        try self.backing_blocks.append(block);
        return block;
    }

    /// Maps a virtual memory range to a physical memory range
    pub fn map(
        self: *MemoryManager,
        va: u64,
        pa: u64,
        size: u64,
        permission: MemoryPermission,
        flags: MemoryMapFlags,
    ) !void {
        _ = flags; // Reserved for future use

        // Align to page boundaries
        const aligned_va = std.mem.alignBackward(u64, va, self.page_size);
        const aligned_size = std.mem.alignForward(u64, size + (va - aligned_va), self.page_size);

        // Create page table entry
        const entry = PageTableEntry.init(pa, aligned_size, permission, null);

        // Insert into page table
        try self.page_table.put(aligned_va, entry);
    }

    /// Maps a virtual memory range backed by a memory block
    pub fn mapBlock(
        self: *MemoryManager,
        va: u64,
        block: *MemoryBlock,
        block_offset: u64,
        size: u64,
        permission: MemoryPermission,
    ) !void {
        const aligned_va = std.mem.alignBackward(u64, va, self.page_size);
        const aligned_size = std.mem.alignForward(u64, size + (va - aligned_va), self.page_size);

        // Map each page in the region
        var current_va = aligned_va;
        var current_offset = block_offset;
        const end_va = aligned_va + aligned_size;

        while (current_va < end_va) {
            const entry = PageTableEntry.init(current_offset, self.page_size, permission, block);
            try self.page_table.put(current_va, entry);

            current_va += self.page_size;
            current_offset += self.page_size;
        }
    }

    /// Unmaps a previously mapped range of virtual memory
    pub fn unmap(self: *MemoryManager, va: u64, size: u64) !void {
        const aligned_va = std.mem.alignBackward(u64, va, self.page_size);
        const aligned_size = std.mem.alignForward(u64, size + (va - aligned_va), self.page_size);

        var current_va = aligned_va;
        const end_va = aligned_va + aligned_size;

        while (current_va < end_va) {
            _ = self.page_table.remove(current_va);
            current_va += self.page_size;
        }
    }

    /// Changes protection on an existing mapping
    pub fn reprotect(self: *MemoryManager, va: u64, size: u64, permission: MemoryPermission) !void {
        const aligned_va = std.mem.alignBackward(u64, va, self.page_size);
        const aligned_size = std.mem.alignForward(u64, size + (va - aligned_va), self.page_size);

        var current_va = aligned_va;
        const end_va = aligned_va + aligned_size;

        while (current_va < end_va) {
            if (self.page_table.getPtr(current_va)) |entry| {
                entry.permission = permission;

                // Apply protection to backing block if present
                if (entry.block) |block| {
                    try block.reprotect(entry.physical_address, entry.size, permission, true);
                }
            }
            current_va += self.page_size;
        }
    }

    /// Sets memory attributes for a region
    pub fn setAttributes(self: *MemoryManager, va: u64, size: u64, mask: u32, attribute: u32) !void {
        const aligned_va = std.mem.alignBackward(u64, va, self.page_size);
        const aligned_size = std.mem.alignForward(u64, size + (va - aligned_va), self.page_size);

        var current_va = aligned_va;
        const end_va = aligned_va + aligned_size;

        while (current_va < end_va) {
            if (self.page_table.getPtr(current_va)) |entry| {
                // Apply mask and set attributes
                const current: u32 = @bitCast(entry.attribute);
                const masked = current & ~mask;
                const new_value = masked | (attribute & mask);
                entry.attribute = @bitCast(new_value);
            }
            current_va += self.page_size;
        }
    }

    /// Gets memory attributes for a page
    pub fn getAttributes(self: *MemoryManager, va: u64) ?MemoryAttribute {
        const entry = self.lookupPage(va) orelse return null;
        return entry.attribute;
    }

    /// Reads data from a virtual address
    pub fn read(self: *MemoryManager, comptime T: type, va: u64) !T {
        const entry = self.lookupPage(va) orelse return MemoryError.InvalidRegion;

        if (!entry.permission.read) {
            return MemoryError.ProtectionFailed;
        }

        if (entry.block) |block| {
            const offset = entry.physical_address + (va - self.getPageAddress(va));
            return try block.read(T, offset);
        }

        // Direct physical memory access
        const ptr: *const T = @ptrFromInt(entry.physical_address + (va - self.getPageAddress(va)));
        return ptr.*;
    }

    /// Reads bytes from a virtual address
    pub fn readBytes(self: *MemoryManager, va: u64, buffer: []u8) !void {
        const entry = self.lookupPage(va) orelse return MemoryError.InvalidRegion;

        if (!entry.permission.read) {
            return MemoryError.ProtectionFailed;
        }

        if (entry.block) |block| {
            const offset = entry.physical_address + (va - self.getPageAddress(va));
            return try block.readBytes(offset, buffer);
        }

        // Direct physical memory access
        const src: [*]const u8 = @ptrFromInt(entry.physical_address + (va - self.getPageAddress(va)));
        @memcpy(buffer, src[0..buffer.len]);
    }

    /// Writes data to a virtual address
    pub fn write(self: *MemoryManager, comptime T: type, va: u64, value: T) !void {
        const entry = self.lookupPage(va) orelse return MemoryError.InvalidRegion;

        if (!entry.permission.write) {
            return MemoryError.ProtectionFailed;
        }

        if (entry.block) |block| {
            const offset = entry.physical_address + (va - self.getPageAddress(va));
            return try block.write(T, offset, value);
        }

        // Direct physical memory access
        const ptr: *T = @ptrFromInt(entry.physical_address + (va - self.getPageAddress(va)));
        ptr.* = value;
    }

    /// Writes bytes to a virtual address
    pub fn writeBytes(self: *MemoryManager, va: u64, data: []const u8) !void {
        const entry = self.lookupPage(va) orelse return MemoryError.InvalidRegion;

        if (!entry.permission.write) {
            return MemoryError.ProtectionFailed;
        }

        if (entry.block) |block| {
            const offset = entry.physical_address + (va - self.getPageAddress(va));
            return try block.writeBytes(offset, data);
        }

        // Direct physical memory access
        const dst: [*]u8 = @ptrFromInt(entry.physical_address + (va - self.getPageAddress(va)));
        @memcpy(dst[0..data.len], data);
    }

    /// Checks if a virtual address is mapped
    pub fn isMapped(self: *MemoryManager, va: u64) bool {
        return self.lookupPage(va) != null;
    }

    /// Checks if a virtual address range is fully mapped
    pub fn isRangeMapped(self: *MemoryManager, va: u64, size: u64) bool {
        const aligned_va = std.mem.alignBackward(u64, va, self.page_size);
        const aligned_size = std.mem.alignForward(u64, size + (va - aligned_va), self.page_size);

        var current_va = aligned_va;
        const end_va = aligned_va + aligned_size;

        while (current_va < end_va) {
            if (!self.isMapped(current_va)) {
                return false;
            }
            current_va += self.page_size;
        }

        return true;
    }

    /// Looks up page table entry for a virtual address
    fn lookupPage(self: *MemoryManager, va: u64) ?PageTableEntry {
        const page_va = self.getPageAddress(va);
        return self.page_table.get(page_va);
    }

    /// Gets the page-aligned address for a virtual address
    fn getPageAddress(self: *MemoryManager, va: u64) u64 {
        return std.mem.alignBackward(u64, va, self.page_size);
    }

    /// Maps a buffer from client process into this (server) process address space
    /// This is used for IPC buffer sharing between processes
    /// Returns the server-side virtual address where the buffer was mapped
    ///
    /// Based on Ryujinx KPageTableBase.MapBufferFromClientProcess implementation
    ///
    /// Parameters match C# signature:
    /// - size: Buffer size
    /// - src (client_addr): Source address in client process
    /// - srcPageTable (client_mm): Client's memory manager
    /// - permission: Memory permissions for the mapping
    /// - state: IPC memory state (IpcBuffer0/1/3)
    /// - send: Whether this is a send buffer (affects reprotection)
    pub fn mapBufferFromClientProcess(
        self: *MemoryManager,
        client_mm: *MemoryManager,
        client_addr: u64,
        size: u64,
        permission: MemoryPermission,
        state: u8, // IPC memory state
        send: bool, // Is send buffer (not receive)
    ) !u64 {
        _ = state; // Reserved for future use in permission masking
        _ = send; // Reserved for future use in reprotection behavior
        // Step 1: Reprotect client process pages
        // In real implementation, this changes client's memory permissions to prevent access
        // during IPC to ensure data consistency. For emulation, we validate the range exists.
        if (!client_mm.isRangeMapped(client_addr, size)) {
            return MemoryError.InvalidRegion;
        }

        // Align addresses to page boundaries
        const aligned_client_addr = std.mem.alignBackward(u64, client_addr, self.page_size);
        const aligned_size = std.mem.alignForward(u64, size + (client_addr - aligned_client_addr), self.page_size);

        // Step 2: Get physical pages backing client's buffer
        // In the real kernel, this would retrieve the actual physical page addresses
        // For emulation, we read the client's data directly
        const buffer = try self.allocator.alloc(u8, size);
        defer self.allocator.free(buffer);

        try client_mm.readBytes(client_addr, buffer);

        // Step 3: Allocate server virtual address and map shared pages
        // Real kernel maps the same physical pages into both address spaces
        // For emulation, we create a new backing block with copied data
        const ipc_buffer_base: u64 = 0x8000000000; // Dedicated IPC buffer region
        const server_addr = ipc_buffer_base + @as(u64, @intCast(self.page_table.count())) * 0x100000;

        const block = try self.createBlock(aligned_size, .{});
        try block.writeBytes(0, buffer);

        // Map into server address space with requested permissions
        try self.mapBlock(server_addr, block, 0, aligned_size, permission);

        // Step 4: Update IPC attributes on client pages
        // Mark client buffer as IPC-locked to prevent modifications
        const attr_mask: u32 = 0x00000002; // IPC_LOCKED bit
        const attr_value: u32 = 0x00000002;
        client_mm.setAttributes(aligned_client_addr, aligned_size, attr_mask, attr_value) catch {};

        // Return the non-aligned server address (matching offset into page)
        return server_addr + (client_addr - aligned_client_addr);
    }

    /// Unmaps an IPC buffer that was previously mapped from client process
    /// This reverses the MapBufferFromClientProcess operation
    pub fn unmapIpcBuffer(self: *MemoryManager, server_addr: u64, size: u64) !void {
        // Align to page boundaries
        const aligned_addr = std.mem.alignBackward(u64, server_addr, self.page_size);
        const aligned_size = std.mem.alignForward(u64, size + (server_addr - aligned_addr), self.page_size);

        // Unmap from server address space
        try self.unmap(aligned_addr, aligned_size);
    }

    /// Restores client buffer after IPC completes
    /// Clears IPC-locked attribute and restores original permissions
    pub fn restoreClientIpcBuffer(self: *MemoryManager, client_addr: u64, size: u64) void {
        // Align to page boundaries
        const aligned_addr = std.mem.alignBackward(u64, client_addr, self.page_size);
        const aligned_size = std.mem.alignForward(u64, size + (client_addr - aligned_addr), self.page_size);

        // Clear IPC_LOCKED attribute
        const attr_mask: u32 = 0x00000002;
        const attr_value: u32 = 0x00000000;
        self.setAttributes(aligned_addr, aligned_size, attr_mask, attr_value) catch {};
    }
};

test "memory manager init" {
    const testing = std.testing;
    const mgr = try MemoryManager.init(testing.allocator);
    defer mgr.deinit();

    try testing.expect(mgr.page_size >= 4096);
}

test "memory manager map/unmap" {
    const testing = std.testing;
    const mgr = try MemoryManager.init(testing.allocator);
    defer mgr.deinit();

    const va: u64 = 0x10000;
    const pa: u64 = 0x20000;
    const size: u64 = 4096;

    try mgr.map(va, pa, size, MemoryPermission.read_write, .{});

    try testing.expect(mgr.isMapped(va));
    try testing.expect(mgr.isRangeMapped(va, size));

    try mgr.unmap(va, size);
    try testing.expect(!mgr.isMapped(va));
}

test "memory manager block mapping" {
    const testing = std.testing;
    const mgr = try MemoryManager.init(testing.allocator);
    defer mgr.deinit();

    const block = try mgr.createBlock(8192, .{});

    // Write to block
    try block.write(u64, 0, 0xCAFEBABE);

    // Map block to virtual address
    const va: u64 = 0x100000;
    try mgr.mapBlock(va, block, 0, 8192, MemoryPermission.read_write);

    // Read through virtual address
    const value = try mgr.read(u64, va);
    try testing.expectEqual(@as(u64, 0xCAFEBABE), value);
}
