// Shared memory kernel object
// Based on Ryujinx's KSharedMemory

const std = @import("std");
const Allocator = std.mem.Allocator;
const memory = @import("memory");
const MemoryBlock = memory.MemoryBlock;
const MemoryPermission = memory.MemoryPermission;

/// Shared memory object that can be mapped into multiple processes
pub const KSharedMemory = struct {
    allocator: Allocator,
    backing_block: *MemoryBlock,
    size: u64,
    owner_permission: MemoryPermission,
    user_permission: MemoryPermission,

    /// Initialize a new shared memory object
    pub fn init(
        allocator: Allocator,
        size: u64,
        owner_permission: MemoryPermission,
        user_permission: MemoryPermission,
    ) !*KSharedMemory {
        // Validate permissions
        if (!owner_permission.isValid() or !user_permission.isValid()) {
            return error.InvalidPermission;
        }

        // Allocate the shared memory object
        const shared_mem = try allocator.create(KSharedMemory);
        errdefer allocator.destroy(shared_mem);

        // Create backing memory block
        const block = try MemoryBlock.init(allocator, size, .{});
        errdefer block.deinit();

        shared_mem.* = KSharedMemory{
            .allocator = allocator,
            .backing_block = block,
            .size = size,
            .owner_permission = owner_permission,
            .user_permission = user_permission,
        };

        return shared_mem;
    }

    /// Deinitialize the shared memory object
    pub fn deinit(self: *KSharedMemory) void {
        self.backing_block.deinit();
        self.allocator.destroy(self);
    }

    /// Get the backing memory block
    pub fn getBlock(self: *KSharedMemory) *MemoryBlock {
        return self.backing_block;
    }

    /// Get the size of the shared memory
    pub fn getSize(self: *KSharedMemory) u64 {
        return self.size;
    }

    /// Get permission for the owner process
    pub fn getOwnerPermission(self: *KSharedMemory) MemoryPermission {
        return self.owner_permission;
    }

    /// Get permission for user processes
    pub fn getUserPermission(self: *KSharedMemory) MemoryPermission {
        return self.user_permission;
    }

    /// Validate that the requested permission is allowed
    pub fn validatePermission(self: *KSharedMemory, is_owner: bool, requested: MemoryPermission) bool {
        const allowed = if (is_owner) self.owner_permission else self.user_permission;

        // Check that requested permissions don't exceed allowed permissions
        if (requested.read and !allowed.read) return false;
        if (requested.write and !allowed.write) return false;
        if (requested.execute and !allowed.execute) return false;

        return true;
    }
};

test "KSharedMemory init and deinit" {
    const allocator = std.testing.allocator;

    const owner_perm = MemoryPermission.read_write;
    const user_perm = MemoryPermission.read_only;

    const shared_mem = try KSharedMemory.init(allocator, 0x1000, owner_perm, user_perm);
    defer shared_mem.deinit();

    try std.testing.expectEqual(@as(u64, 0x1000), shared_mem.getSize());
}

test "KSharedMemory permission validation" {
    const allocator = std.testing.allocator;

    const owner_perm = MemoryPermission.read_write;
    const user_perm = MemoryPermission.read_only;

    const shared_mem = try KSharedMemory.init(allocator, 0x1000, owner_perm, user_perm);
    defer shared_mem.deinit();

    // Owner should be able to request read-write
    try std.testing.expect(shared_mem.validatePermission(true, MemoryPermission.read_write));

    // User should be able to request read-only
    try std.testing.expect(shared_mem.validatePermission(false, MemoryPermission.read_only));

    // User should NOT be able to request write
    try std.testing.expect(!shared_mem.validatePermission(false, MemoryPermission.read_write));
}
