const std = @import("std");
const crypto = std.crypto;
const Sha256 = crypto.hash.sha2.Sha256;
const IStorage = @import("storage.zig").IStorage;
const MemoryStorage = @import("storage.zig").MemoryStorage;
const Allocator = std.mem.Allocator;

/// Integrity check level
pub const IntegrityCheckLevel = enum {
    none, // No integrity checking
    error_on_invalid, // Check and error if hash mismatch
    ignore_on_invalid, // Check but only warn on mismatch
};

/// Storage type for integrity verification
pub const IntegrityStorageType = enum {
    romfs,
    partition_fs,
    save,
};

/// Information for one level of integrity verification
pub const IntegrityVerificationInfo = struct {
    storage: IStorage,
    block_size: u64,
    storage_type: IntegrityStorageType,
};

/// Hierarchical integrity verification storage
/// Implements Nintendo's hierarchical hash verification (IVFC and SHA256)
pub const HierarchicalIntegrityVerificationStorage = struct {
    allocator: Allocator,
    levels: []IntegrityVerificationInfo,
    data_level: usize,
    check_level: IntegrityCheckLevel,
    buffer: []u8,
    buffer_block: ?u64,
    validation_errors: u64,

    const Self = @This();

    /// Initialize hierarchical integrity verification
    /// levels[0] should contain the master hash
    /// levels[1..n-1] are hash levels
    /// levels[n] is the actual data
    pub fn init(
        allocator: Allocator,
        levels: []const IntegrityVerificationInfo,
        check_level: IntegrityCheckLevel,
    ) !*HierarchicalIntegrityVerificationStorage {
        if (levels.len < 2) return error.InvalidLevelCount;

        const self = try allocator.create(HierarchicalIntegrityVerificationStorage);
        const levels_copy = try allocator.alloc(IntegrityVerificationInfo, levels.len);
        @memcpy(levels_copy, levels);

        // Data is always the last level
        const data_level = levels.len - 1;
        const buffer_size = levels_copy[data_level].block_size;
        const buffer = try allocator.alloc(u8, buffer_size);

        self.* = .{
            .allocator = allocator,
            .levels = levels_copy,
            .data_level = data_level,
            .check_level = check_level,
            .buffer = buffer,
            .buffer_block = null,
            .validation_errors = 0,
        };

        return self;
    }

    pub fn deinit(self: *Self) void {
        for (self.levels) |level| {
            level.storage.deinit();
        }
        self.allocator.free(self.levels);
        self.allocator.free(self.buffer);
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

        if (self.check_level == .none) {
            // No integrity checking - direct read
            return self.levels[self.data_level].storage.read(offset, buffer);
        }

        const data_level = &self.levels[self.data_level];
        const block_size = data_level.block_size;

        var remaining = buffer;
        var current_offset = offset;

        while (remaining.len > 0) {
            const block_index = current_offset / block_size;
            const block_offset = current_offset % block_size;
            const bytes_in_block = @min(remaining.len, block_size - block_offset);

            // Read and verify block
            try self.readBlock(block_index);

            // Copy to output
            @memcpy(
                remaining[0..bytes_in_block],
                self.buffer[block_offset..][0..bytes_in_block],
            );

            remaining = remaining[bytes_in_block..];
            current_offset += bytes_in_block;
        }
    }

    fn writeImpl(_: *anyopaque, _: u64, _: []const u8) !void {
        // Integrity verification storage is read-only
        return error.ReadOnly;
    }

    fn getSizeImpl(ptr: *anyopaque) !u64 {
        const self: *Self = @ptrCast(@alignCast(ptr));
        return self.levels[self.data_level].storage.getSize();
    }

    fn flushImpl(ptr: *anyopaque) !void {
        const self: *Self = @ptrCast(@alignCast(ptr));
        return self.levels[self.data_level].storage.flush();
    }

    fn deinitImpl(ptr: *anyopaque) void {
        const self: *Self = @ptrCast(@alignCast(ptr));
        self.deinit();
    }

    /// Read and verify a block
    fn readBlock(self: *Self, block_index: u64) !void {
        // Check if already in buffer
        if (self.buffer_block != null and self.buffer_block.? == block_index) {
            return;
        }

        const data_level = &self.levels[self.data_level];
        const block_size = data_level.block_size;
        const block_offset = block_index * block_size;

        // Read the data block
        const data_storage = data_level.storage;
        const data_size = try data_storage.getSize();
        const bytes_to_read = @min(block_size, data_size - block_offset);

        if (bytes_to_read == 0) return error.OutOfBounds;

        try data_storage.read(block_offset, self.buffer[0..bytes_to_read]);

        // Zero-fill remainder if partial block
        if (bytes_to_read < block_size) {
            @memset(self.buffer[bytes_to_read..], 0);
        }

        // Verify integrity by walking up the hash tree
        try self.verifyBlock(block_index);

        self.buffer_block = block_index;
    }

    /// Verify block integrity by checking hashes up the tree
    fn verifyBlock(self: *Self, block_index: u64) !void {
        // Start from data level and work up
        var current_block = block_index;
        var current_level = self.data_level;

        while (current_level > 0) : (current_level -= 1) {
            const hash_level = &self.levels[current_level - 1];
            const data_level = &self.levels[current_level];

            // Calculate which hash block contains this block's hash
            const hashes_per_block = hash_level.block_size / 0x20; // SHA256 = 32 bytes
            const hash_block_index = current_block / hashes_per_block;
            const hash_index_in_block = current_block % hashes_per_block;

            // Read the hash block
            const hash_block_offset = hash_block_index * hash_level.block_size;
            var hash_block = try self.allocator.alloc(u8, hash_level.block_size);
            defer self.allocator.free(hash_block);

            try hash_level.storage.read(hash_block_offset, hash_block);

            // Get expected hash
            const expected_hash = hash_block[hash_index_in_block * 0x20 ..][0..0x20];

            // Compute actual hash of current data
            var actual_hash: [32]u8 = undefined;
            const data_to_hash = if (current_level == self.data_level)
                self.buffer[0..data_level.block_size]
            else
                hash_block; // For higher levels, we hash the hash block itself

            Sha256.hash(data_to_hash, &actual_hash, .{});

            // Compare hashes
            if (!std.mem.eql(u8, expected_hash, &actual_hash)) {
                self.validation_errors += 1;

                if (self.check_level == .error_on_invalid) {
                    std.log.err(
                        "Integrity check failed at level {d}, block {d}",
                        .{ current_level, current_block },
                    );
                    return error.IntegrityVerificationFailed;
                } else {
                    std.log.warn(
                        "Integrity check failed at level {d}, block {d} (ignored)",
                        .{ current_level, current_block },
                    );
                }
            }

            // Move up to next level
            current_block = hash_block_index;
        }

        // Verify against master hash (level 0)
        if (self.levels.len > 1) {
            const master_hash_storage = self.levels[0].storage;
            var master_hash: [32]u8 = undefined;
            try master_hash_storage.read(0, &master_hash);

            // Compute hash of first hash block
            const first_hash_level = &self.levels[1];
            const first_hash_block = try self.allocator.alloc(u8, first_hash_level.block_size);
            defer self.allocator.free(first_hash_block);

            try first_hash_level.storage.read(0, first_hash_block);

            var computed_master: [32]u8 = undefined;
            Sha256.hash(first_hash_block, &computed_master, .{});

            if (!std.mem.eql(u8, &master_hash, &computed_master)) {
                self.validation_errors += 1;

                if (self.check_level == .error_on_invalid) {
                    std.log.err("Master hash verification failed", .{});
                    return error.IntegrityVerificationFailed;
                } else {
                    std.log.warn("Master hash verification failed (ignored)", .{});
                }
            }
        }
    }

    /// Get number of validation errors encountered
    pub fn getValidationErrors(self: *const Self) u64 {
        return self.validation_errors;
    }
};

/// Helper to create IVFC verification storage for RomFS
pub fn createIvfcVerificationStorage(
    allocator: Allocator,
    master_hash: [32]u8,
    data_storage: IStorage,
    level_offsets: []const u64,
    _: []const u64,
    level_block_sizes: []const u32,
    check_level: IntegrityCheckLevel,
) !*HierarchicalIntegrityVerificationStorage {
    const level_count = level_offsets.len + 1; // +1 for master hash level

    var levels = try allocator.alloc(IntegrityVerificationInfo, level_count);
    errdefer allocator.free(levels);

    // Level 0: Master hash
    var master_storage = try allocator.create(MemoryStorage);
    const master_data = try allocator.alloc(u8, 32);
    @memcpy(master_data, &master_hash);
    master_storage.* = MemoryStorage.init(master_data, true, allocator);

    levels[0] = .{
        .storage = master_storage.asStorage(),
        .block_size = 0,
        .storage_type = .romfs,
    };

    // Hash levels and data level
    for (1..level_count) |i| {
        const level_idx = i - 1;
        levels[i] = .{
            .storage = data_storage, // All reference the same base storage
            .block_size = level_block_sizes[level_idx],
            .storage_type = .romfs,
        };
    }

    return HierarchicalIntegrityVerificationStorage.init(allocator, levels, check_level);
}

/// Helper to create SHA256 verification storage for PartitionFS
pub fn createSha256VerificationStorage(
    allocator: Allocator,
    master_hash: [32]u8,
    hash_table_storage: IStorage,
    data_storage: IStorage,
    block_size: u32,
    check_level: IntegrityCheckLevel,
) !*HierarchicalIntegrityVerificationStorage {
    var levels = try allocator.alloc(IntegrityVerificationInfo, 3);
    errdefer allocator.free(levels);

    // Level 0: Master hash
    var master_storage = try allocator.create(MemoryStorage);
    const master_data = try allocator.alloc(u8, 32);
    @memcpy(master_data, &master_hash);
    master_storage.* = MemoryStorage.init(master_data, true, allocator);

    levels[0] = .{
        .storage = master_storage.asStorage(),
        .block_size = 0,
        .storage_type = .partition_fs,
    };

    // Level 1: Hash table
    levels[1] = .{
        .storage = hash_table_storage,
        .block_size = @intCast(try hash_table_storage.getSize()),
        .storage_type = .partition_fs,
    };

    // Level 2: Data
    levels[2] = .{
        .storage = data_storage,
        .block_size = block_size,
        .storage_type = .partition_fs,
    };

    return HierarchicalIntegrityVerificationStorage.init(allocator, levels, check_level);
}
