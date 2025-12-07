// Save data management for Nintendo Switch emulation
// Ported from LibHac and Ryujinx.HLE.FileSystem

const std = @import("std");
const vfs = @import("vfs.zig");

// Import crypto module properly
const crypto_module = @import("crypto");
const AesXtsContext = crypto_module.AesXtsContext;

/// Save data encryption mode
pub const EncryptionMode = enum {
    none, // No encryption (dev/debug saves)
    aes_xts, // AES-XTS encryption (retail saves)
};

/// Save data journal for atomic commits
pub const SaveDataJournal = struct {
    allocator: std.mem.Allocator,
    journal_path: []const u8,
    entries: std.ArrayList(JournalEntry),
    active: bool,

    const JournalEntry = struct {
        operation: Operation,
        path: []const u8,
        offset: u64,
        size: u64,
        data: ?[]const u8,

        const Operation = enum {
            write,
            delete,
            create,
        };
    };

    pub fn init(allocator: std.mem.Allocator, journal_path: []const u8) !*SaveDataJournal {
        const self = try allocator.create(SaveDataJournal);
        self.* = .{
            .allocator = allocator,
            .journal_path = try allocator.dupe(u8, journal_path),
            .entries = std.ArrayList(JournalEntry).init(allocator),
            .active = false,
        };
        return self;
    }

    pub fn deinit(self: *SaveDataJournal) void {
        for (self.entries.items) |entry| {
            self.allocator.free(entry.path);
            if (entry.data) |data| {
                self.allocator.free(data);
            }
        }
        self.entries.deinit();
        self.allocator.free(self.journal_path);
        self.allocator.destroy(self);
    }

    pub fn begin(self: *SaveDataJournal) !void {
        if (self.active) return error.JournalAlreadyActive;
        self.active = true;
    }

    pub fn commit(self: *SaveDataJournal) !void {
        if (!self.active) return error.JournalNotActive;

        // In a real implementation, we'd apply all journal entries
        // For now, just clear and mark inactive
        for (self.entries.items) |entry| {
            self.allocator.free(entry.path);
            if (entry.data) |data| {
                self.allocator.free(data);
            }
        }
        self.entries.clearRetainingCapacity();
        self.active = false;
    }

    pub fn rollback(self: *SaveDataJournal) void {
        if (!self.active) return;

        // Clear entries without applying them
        for (self.entries.items) |entry| {
            self.allocator.free(entry.path);
            if (entry.data) |data| {
                self.allocator.free(data);
            }
        }
        self.entries.clearRetainingCapacity();
        self.active = false;
    }

    pub fn logWrite(self: *SaveDataJournal, path: []const u8, offset: u64, data: []const u8) !void {
        if (!self.active) return error.JournalNotActive;

        const owned_path = try self.allocator.dupe(u8, path);
        const owned_data = try self.allocator.dupe(u8, data);

        try self.entries.append(.{
            .operation = .write,
            .path = owned_path,
            .offset = offset,
            .size = data.len,
            .data = owned_data,
        });
    }
};

/// Save data space identifier
pub const SaveDataSpaceId = enum(u8) {
    system = 0,
    user = 1,
    sd_system = 2,
    temporary = 3,
    sd_cache = 4,
    safe_mode = 5,
};

/// Save data type
pub const SaveDataType = enum(u8) {
    system = 0,
    account = 1,
    bcat = 2,
    device = 3,
    temporary = 4,
    cache = 5,
    system_bcat = 6,
};

/// Save data flags
pub const SaveDataFlags = packed struct {
    keep_after_resetting_system_save_data_without_user_save_data: bool = false,
    keep_after_ref_count_decremented: bool = false,
    need_secure_delete: bool = false,
    reserved: u29 = 0,
};

/// Save data creation info
pub const SaveDataCreationInfo = struct {
    save_data_size: u64,
    journal_size: u64,
    available_size: u64,
    owner_id: u64,
    flags: SaveDataFlags,
    space_id: SaveDataSpaceId,
};

/// Save data attribute
pub const SaveDataAttribute = struct {
    program_id: u64,
    user_id: u128,
    save_data_id: u64,
    save_type: SaveDataType,
    rank: u8,
    index: u16,
};

/// Save data extra data
pub const SaveDataExtraData = struct {
    attribute: SaveDataAttribute,
    owner_id: u64,
    timestamp: i64,
    flags: SaveDataFlags,
    data_size: u64,
    journal_size: u64,
    commit_id: u64,
};

/// Save data information
pub const SaveDataInfo = struct {
    save_data_id: u64,
    space_id: SaveDataSpaceId,
    save_type: SaveDataType,
    user_id: u128,
    save_data_index: u16,
    program_id: u64,
    size: u64,
    rank: u8,
};

/// Save data manager
pub const SaveDataManager = struct {
    allocator: std.mem.Allocator,
    save_data_root: []const u8,
    saves: std.AutoHashMap(u64, SaveDataInfo),

    pub fn init(allocator: std.mem.Allocator, save_data_root: []const u8) !*SaveDataManager {
        const self = try allocator.create(SaveDataManager);
        errdefer allocator.destroy(self);

        self.* = .{
            .allocator = allocator,
            .save_data_root = try allocator.dupe(u8, save_data_root),
            .saves = std.AutoHashMap(u64, SaveDataInfo).init(allocator),
        };

        // Ensure save data root exists
        std.fs.makeDirAbsolute(save_data_root) catch |err| {
            if (err != error.PathAlreadyExists) {
                return err;
            }
        };

        return self;
    }

    pub fn deinit(self: *SaveDataManager) void {
        self.saves.deinit();
        self.allocator.free(self.save_data_root);
        self.allocator.destroy(self);
    }

    /// Create a new save data
    pub fn createSaveData(
        self: *SaveDataManager,
        attribute: SaveDataAttribute,
        creation_info: SaveDataCreationInfo,
    ) !u64 {
        // Generate save data ID
        const save_data_id = attribute.save_data_id;

        // Build save data path
        const save_path = try std.fmt.allocPrint(
            self.allocator,
            "{s}/{x:0>16}",
            .{ self.save_data_root, save_data_id },
        );
        defer self.allocator.free(save_path);

        // Create directory
        try std.fs.makeDirAbsolute(save_path);

        // Store save data info
        const info = SaveDataInfo{
            .save_data_id = save_data_id,
            .space_id = creation_info.space_id,
            .save_type = attribute.save_type,
            .user_id = attribute.user_id,
            .save_data_index = attribute.index,
            .program_id = attribute.program_id,
            .size = creation_info.save_data_size,
            .rank = attribute.rank,
        };

        try self.saves.put(save_data_id, info);

        // Write extra data
        try self.writeExtraData(save_data_id, SaveDataExtraData{
            .attribute = attribute,
            .owner_id = creation_info.owner_id,
            .timestamp = std.time.timestamp(),
            .flags = creation_info.flags,
            .data_size = creation_info.save_data_size,
            .journal_size = creation_info.journal_size,
            .commit_id = 0,
        });

        return save_data_id;
    }

    /// Delete save data
    pub fn deleteSaveData(self: *SaveDataManager, save_data_id: u64) !void {
        const save_path = try std.fmt.allocPrint(
            self.allocator,
            "{s}/{x:0>16}",
            .{ self.save_data_root, save_data_id },
        );
        defer self.allocator.free(save_path);

        // Delete directory recursively
        try std.fs.deleteTreeAbsolute(save_path);

        // Remove from map
        _ = self.saves.remove(save_data_id);
    }

    /// Get save data path
    pub fn getSaveDataPath(self: *SaveDataManager, save_data_id: u64) ![]u8 {
        return try std.fmt.allocPrint(
            self.allocator,
            "{s}/{x:0>16}",
            .{ self.save_data_root, save_data_id },
        );
    }

    /// Read extra data for a save
    pub fn readExtraData(self: *SaveDataManager, save_data_id: u64) !SaveDataExtraData {
        const extra_data_path = try std.fmt.allocPrint(
            self.allocator,
            "{s}/{x:0>16}/.extra",
            .{ self.save_data_root, save_data_id },
        );
        defer self.allocator.free(extra_data_path);

        const file = try std.fs.openFileAbsolute(extra_data_path, .{});
        defer file.close();

        var extra_data: SaveDataExtraData = undefined;
        const bytes_read = try file.readAll(std.mem.asBytes(&extra_data));

        if (bytes_read != @sizeOf(SaveDataExtraData)) {
            return error.InvalidExtraData;
        }

        return extra_data;
    }

    /// Write extra data for a save
    pub fn writeExtraData(self: *SaveDataManager, save_data_id: u64, extra_data: SaveDataExtraData) !void {
        const extra_data_path = try std.fmt.allocPrint(
            self.allocator,
            "{s}/{x:0>16}/.extra",
            .{ self.save_data_root, save_data_id },
        );
        defer self.allocator.free(extra_data_path);

        const file = try std.fs.createFileAbsolute(extra_data_path, .{});
        defer file.close();

        try file.writeAll(std.mem.asBytes(&extra_data));
    }

    /// Mount a save data as a file system
    pub fn mountSaveData(self: *SaveDataManager, save_data_id: u64) !vfs.VirtualFileSystem {
        const save_path = try self.getSaveDataPath(save_data_id);
        defer self.allocator.free(save_path);

        // Check if save exists
        const info = self.saves.get(save_data_id) orelse return error.SaveDataNotFound;
        _ = info;

        // Create host file system for this save
        const host_fs = try vfs.HostFileSystem.init(self.allocator, save_path);
        return host_fs.toVFS();
    }

    /// Get all save data in a space
    pub fn getAllSaves(self: *SaveDataManager, space_id: SaveDataSpaceId) ![]SaveDataInfo {
        var list = std.ArrayList(SaveDataInfo).init(self.allocator);
        errdefer list.deinit();

        var iter = self.saves.valueIterator();
        while (iter.next()) |info| {
            if (info.space_id == space_id) {
                try list.append(info.*);
            }
        }

        return try list.toOwnedSlice();
    }

    /// Open save data iterator
    pub fn openSaveDataIterator(self: *SaveDataManager, space_id: SaveDataSpaceId) !SaveDataIterator {
        const saves = try self.getAllSaves(space_id);
        return SaveDataIterator{
            .saves = saves,
            .index = 0,
            .allocator = self.allocator,
        };
    }
};

/// Iterator for save data
pub const SaveDataIterator = struct {
    saves: []SaveDataInfo,
    index: usize,
    allocator: std.mem.Allocator,

    pub fn next(self: *SaveDataIterator) ?SaveDataInfo {
        if (self.index >= self.saves.len) {
            return null;
        }
        const info = self.saves[self.index];
        self.index += 1;
        return info;
    }

    pub fn deinit(self: *SaveDataIterator) void {
        self.allocator.free(self.saves);
    }
};

/// Encrypted save data wrapper
pub const EncryptedSaveData = struct {
    allocator: std.mem.Allocator,
    underlying_path: []const u8,
    encryption_mode: EncryptionMode,
    key: [32]u8, // AES-256 key
    journal: ?*SaveDataJournal,

    pub fn init(
        allocator: std.mem.Allocator,
        save_data_id: u64,
        underlying_path: []const u8,
        program_id: u64,
        user_id: u128,
    ) !*EncryptedSaveData {
        const self = try allocator.create(EncryptedSaveData);

        // Derive encryption key from program_id, user_id, and save_data_id
        var key: [32]u8 = undefined;
        try deriveSaveDataKeyInternal(&key, program_id, user_id, save_data_id);

        // Create journal for atomic operations
        const journal_path = try std.fmt.allocPrint(
            allocator,
            "{s}/.journal",
            .{underlying_path},
        );
        defer allocator.free(journal_path);

        const journal = try SaveDataJournal.init(allocator, journal_path);

        self.* = .{
            .allocator = allocator,
            .underlying_path = try allocator.dupe(u8, underlying_path),
            .encryption_mode = .aes_xts,
            .key = key,
            .journal = journal,
        };

        return self;
    }

    pub fn deinit(self: *EncryptedSaveData) void {
        if (self.journal) |journal| {
            journal.deinit();
        }
        self.allocator.free(self.underlying_path);
        self.allocator.destroy(self);
    }

    /// Encrypt a block of save data
    pub fn encryptBlock(
        self: *const EncryptedSaveData,
        plaintext: []const u8,
        ciphertext: []u8,
        sector_index: u64,
    ) !void {
        if (self.encryption_mode == .none) {
            @memcpy(ciphertext, plaintext);
            return;
        }

        // Use AES-XTS encryption
        const xts_context = AesXtsContext{
            .key1 = self.key[0..16].*,
            .key2 = self.key[16..32].*,
        };

        // Encrypt (same as decrypt, XTS is symmetric for en/decryption)
        try xts_context.decryptSector(ciphertext, plaintext, sector_index);
    }

    /// Decrypt a block of save data
    pub fn decryptBlock(
        self: *const EncryptedSaveData,
        ciphertext: []const u8,
        plaintext: []u8,
        sector_index: u64,
    ) !void {
        if (self.encryption_mode == .none) {
            @memcpy(plaintext, ciphertext);
            return;
        }

        // Use AES-XTS decryption
        const xts_context = AesXtsContext{
            .key1 = self.key[0..16].*,
            .key2 = self.key[16..32].*,
        };

        try xts_context.decryptSector(plaintext, ciphertext, sector_index);
    }

    /// Begin atomic transaction
    pub fn beginTransaction(self: *EncryptedSaveData) !void {
        if (self.journal) |journal| {
            try journal.begin();
        }
    }

    /// Commit atomic transaction
    pub fn commitTransaction(self: *EncryptedSaveData) !void {
        if (self.journal) |journal| {
            try journal.commit();
        }
    }

    /// Rollback atomic transaction
    pub fn rollbackTransaction(self: *EncryptedSaveData) void {
        if (self.journal) |journal| {
            journal.rollback();
        }
    }

    /// Read encrypted file
    pub fn readFile(
        self: *const EncryptedSaveData,
        path: []const u8,
        offset: u64,
        buffer: []u8,
    ) !usize {
        // Build full path
        const full_path = try std.fmt.allocPrint(
            self.allocator,
            "{s}/{s}",
            .{ self.underlying_path, path },
        );
        defer self.allocator.free(full_path);

        // Open file
        const file = try std.fs.openFileAbsolute(full_path, .{});
        defer file.close();

        // Seek to offset
        try file.seekTo(offset);

        // Read encrypted data
        const bytes_read = try file.read(buffer);

        if (self.encryption_mode != .none and bytes_read > 0) {
            // Decrypt in-place
            const sector_index = offset / 0x4000; // 16KB sectors
            const sector_offset = offset % 0x4000;

            // For simplicity, decrypt the whole buffer
            // In a real implementation, we'd handle partial sectors
            if (sector_offset == 0 and bytes_read % 16 == 0) {
                var temp_buffer: [0x4000]u8 = undefined;
                var remaining = bytes_read;
                var current_sector = sector_index;
                var buf_offset: usize = 0;

                while (remaining > 0) {
                    const chunk_size = @min(remaining, 0x4000);
                    try self.decryptBlock(
                        buffer[buf_offset..][0..chunk_size],
                        temp_buffer[0..chunk_size],
                        current_sector,
                    );
                    @memcpy(buffer[buf_offset..][0..chunk_size], temp_buffer[0..chunk_size]);

                    buf_offset += chunk_size;
                    remaining -= chunk_size;
                    current_sector += 1;
                }
            }
        }

        return bytes_read;
    }

    /// Write encrypted file
    pub fn writeFile(
        self: *EncryptedSaveData,
        path: []const u8,
        offset: u64,
        data: []const u8,
    ) !void {
        // Log to journal if active
        if (self.journal) |journal| {
            if (journal.active) {
                try journal.logWrite(path, offset, data);
            }
        }

        // Build full path
        const full_path = try std.fmt.allocPrint(
            self.allocator,
            "{s}/{s}",
            .{ self.underlying_path, path },
        );
        defer self.allocator.free(full_path);

        // Open file for writing
        const file = try std.fs.createFileAbsolute(full_path, .{ .truncate = false });
        defer file.close();

        // Seek to offset
        try file.seekTo(offset);

        // Encrypt data if needed
        if (self.encryption_mode != .none) {
            const sector_index = offset / 0x4000;
            const sector_offset = offset % 0x4000;

            if (sector_offset == 0 and data.len % 16 == 0) {
                // Encrypt and write
                var encrypted_buffer: [0x4000]u8 = undefined;
                var remaining = data.len;
                var current_sector = sector_index;
                var data_offset: usize = 0;

                while (remaining > 0) {
                    const chunk_size = @min(remaining, 0x4000);
                    try self.encryptBlock(
                        data[data_offset..][0..chunk_size],
                        encrypted_buffer[0..chunk_size],
                        current_sector,
                    );
                    try file.writeAll(encrypted_buffer[0..chunk_size]);

                    data_offset += chunk_size;
                    remaining -= chunk_size;
                    current_sector += 1;
                }
                return;
            }
        }

        // No encryption or unaligned write, write directly
        try file.writeAll(data);
    }
};

/// Derive save data encryption key from key seed and save ID (public API for tests)
pub fn deriveSaveDataKey(key_seed: *const [16]u8, save_id: u64) [32]u8 {
    var key: [32]u8 = undefined;

    var hasher = std.crypto.hash.sha2.Sha256.init(.{});
    hasher.update(key_seed);

    var save_id_bytes: [8]u8 = undefined;
    std.mem.writeInt(u64, &save_id_bytes, save_id, .little);
    hasher.update(&save_id_bytes);

    hasher.final(&key);
    return key;
}

/// Derive save data encryption key (internal function)
/// Uses a simplified key derivation (real Switch uses complex key hierarchy)
fn deriveSaveDataKeyInternal(
    key: *[32]u8,
    program_id: u64,
    user_id: u128,
    save_data_id: u64,
) !void {
    // Simplified key derivation: hash of program_id + user_id + save_data_id
    // Real implementation would use Nintendo's key derivation functions

    var hasher = std.crypto.hash.sha2.Sha256.init(.{});

    // Add program ID
    var program_id_bytes: [8]u8 = undefined;
    std.mem.writeInt(u64, &program_id_bytes, program_id, .little);
    hasher.update(&program_id_bytes);

    // Add user ID
    var user_id_bytes: [16]u8 = undefined;
    std.mem.writeInt(u128, &user_id_bytes, user_id, .little);
    hasher.update(&user_id_bytes);

    // Add save data ID
    var save_id_bytes: [8]u8 = undefined;
    std.mem.writeInt(u64, &save_id_bytes, save_data_id, .little);
    hasher.update(&save_id_bytes);

    // Add a constant salt
    hasher.update("ZYUJINX_SAVE_ENCRYPTION_V1");

    hasher.final(key);
}
