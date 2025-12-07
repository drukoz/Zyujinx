// Transfer memory kernel object
// Based on Ryujinx's KTransferMemory

const std = @import("std");
const Allocator = std.mem.Allocator;
const memory = @import("memory");
const MemoryPermission = memory.MemoryPermission;

/// Transfer memory state
pub const TransferMemoryState = enum {
    created,
    mapped,
    unmapped,
};

/// Transfer memory object used for IPC and temporary memory sharing
pub const KTransferMemory = struct {
    allocator: Allocator,
    address: u64,
    size: u64,
    permission: MemoryPermission,
    state: TransferMemoryState,
    owner_pid: u64,

    /// Initialize a new transfer memory object
    pub fn init(
        allocator: Allocator,
        address: u64,
        size: u64,
        permission: MemoryPermission,
        owner_pid: u64,
    ) !*KTransferMemory {
        // Validate permission
        if (!permission.isValid()) {
            return error.InvalidPermission;
        }

        // Validate address and size alignment
        if (!std.mem.isAligned(address, 0x1000) or !std.mem.isAligned(size, 0x1000)) {
            return error.InvalidAlignment;
        }

        const transfer_mem = try allocator.create(KTransferMemory);
        transfer_mem.* = KTransferMemory{
            .allocator = allocator,
            .address = address,
            .size = size,
            .permission = permission,
            .state = .created,
            .owner_pid = owner_pid,
        };

        return transfer_mem;
    }

    /// Deinitialize the transfer memory object
    pub fn deinit(self: *KTransferMemory) void {
        self.allocator.destroy(self);
    }

    /// Get the source address of the transfer memory
    pub fn getAddress(self: *KTransferMemory) u64 {
        return self.address;
    }

    /// Get the size of the transfer memory
    pub fn getSize(self: *KTransferMemory) u64 {
        return self.size;
    }

    /// Get the permission for the transfer memory
    pub fn getPermission(self: *KTransferMemory) MemoryPermission {
        return self.permission;
    }

    /// Get the current state
    pub fn getState(self: *KTransferMemory) TransferMemoryState {
        return self.state;
    }

    /// Mark as mapped
    pub fn markMapped(self: *KTransferMemory) !void {
        if (self.state != .created and self.state != .unmapped) {
            return error.InvalidState;
        }
        self.state = .mapped;
    }

    /// Mark as unmapped
    pub fn markUnmapped(self: *KTransferMemory) !void {
        if (self.state != .mapped) {
            return error.InvalidState;
        }
        self.state = .unmapped;
    }

    /// Check if the transfer memory belongs to the given process
    pub fn isOwnedBy(self: *KTransferMemory, pid: u64) bool {
        return self.owner_pid == pid;
    }

    /// Validate that the requested permission is allowed
    pub fn validatePermission(self: *KTransferMemory, requested: MemoryPermission) bool {
        // Check that requested permissions don't exceed allowed permissions
        if (requested.read and !self.permission.read) return false;
        if (requested.write and !self.permission.write) return false;
        if (requested.execute and !self.permission.execute) return false;

        return true;
    }
};

test "KTransferMemory init and deinit" {
    const allocator = std.testing.allocator;

    const perm = MemoryPermission.read_only;
    const transfer_mem = try KTransferMemory.init(allocator, 0x100000, 0x1000, perm, 1);
    defer transfer_mem.deinit();

    try std.testing.expectEqual(@as(u64, 0x100000), transfer_mem.getAddress());
    try std.testing.expectEqual(@as(u64, 0x1000), transfer_mem.getSize());
    try std.testing.expectEqual(TransferMemoryState.created, transfer_mem.getState());
}

test "KTransferMemory state transitions" {
    const allocator = std.testing.allocator;

    const perm = MemoryPermission.read_only;
    const transfer_mem = try KTransferMemory.init(allocator, 0x100000, 0x1000, perm, 1);
    defer transfer_mem.deinit();

    // Should start in created state
    try std.testing.expectEqual(TransferMemoryState.created, transfer_mem.getState());

    // Should be able to mark as mapped
    try transfer_mem.markMapped();
    try std.testing.expectEqual(TransferMemoryState.mapped, transfer_mem.getState());

    // Should be able to mark as unmapped
    try transfer_mem.markUnmapped();
    try std.testing.expectEqual(TransferMemoryState.unmapped, transfer_mem.getState());

    // Should be able to remap
    try transfer_mem.markMapped();
    try std.testing.expectEqual(TransferMemoryState.mapped, transfer_mem.getState());
}

test "KTransferMemory ownership check" {
    const allocator = std.testing.allocator;

    const perm = MemoryPermission.read_only;
    const transfer_mem = try KTransferMemory.init(allocator, 0x100000, 0x1000, perm, 42);
    defer transfer_mem.deinit();

    try std.testing.expect(transfer_mem.isOwnedBy(42));
    try std.testing.expect(!transfer_mem.isOwnedBy(43));
}
