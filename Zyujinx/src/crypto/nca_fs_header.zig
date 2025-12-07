const std = @import("std");

/// NCA FS Header (0x200 bytes per section)
pub const NcaFsHeader = extern struct {
    version: u16,
    format_type: u8,
    hash_type: u8,
    encryption_type: u8,
    metadata_hash_type: u8,
    reserved_1: [2]u8,

    // Hash info unions
    hash_info: [0xF8]u8,

    // Patch info (0x100-0x13F)
    patch_info: NcaPatchInfo,

    // Generation and spare ID (0x140-0x147)
    generation: u32,
    secure_value: u32,

    // Sparse info (0x148-0x17F)
    sparse_info: NcaSparseInfo,

    // Compression info (0x180-0x1BF)
    compression_info: NcaCompressionInfo,

    // Metadata hash data size (0x1C0-0x1C7)
    metadata_hash_data_size: u64,

    // Reserved/padding to reach 0x200
    reserved_2: [0x48]u8,

    pub const SIZE = 0x200;

    /// Get the hash info as SHA256 integrity info
    pub fn getIntegrityInfoSha256(self: *const NcaFsHeader) *const NcaFsIntegrityInfoSha256 {
        return @ptrCast(@alignCast(&self.hash_info));
    }

    /// Get the hash info as IVFC integrity info
    pub fn getIntegrityInfoIvfc(self: *const NcaFsHeader) *const NcaFsIntegrityInfoIvfc {
        return @ptrCast(@alignCast(&self.hash_info));
    }

    /// Check if this section has a patch/relocation tree
    pub fn isPatchSection(self: *const NcaFsHeader) bool {
        return self.patch_info.relocation_tree_size != 0;
    }

    /// Check if this section has sparse storage
    pub fn hasSparseLayer(self: *const NcaFsHeader) bool {
        return self.sparse_info.generation != 0;
    }

    /// Check if this section has compression
    pub fn hasCompressionLayer(self: *const NcaFsHeader) bool {
        return self.compression_info.table_offset != 0 and self.compression_info.table_size != 0;
    }

    /// Get the upper 64 bits of the AES-CTR counter (generation | secure value)
    pub fn getCtrUpperCounter(self: *const NcaFsHeader) u64 {
        return (@as(u64, self.secure_value) << 32) | @as(u64, self.generation);
    }
};

/// SHA256 integrity info (for PartitionFS)
pub const NcaFsIntegrityInfoSha256 = extern struct {
    master_hash: [0x20]u8,
    block_size: u32,
    always_2: u32,
    hash_table_offset: u64,
    hash_table_size: u64,
    pfs0_offset: u64,
    pfs0_size: u64,
    reserved: [0xB4]u8, // Increased by 4 bytes since we removed magic field

    pub fn getLevelOffset(self: *const NcaFsIntegrityInfoSha256, level: u8) u64 {
        return switch (level) {
            0 => self.hash_table_offset,
            1 => self.pfs0_offset,
            else => 0,
        };
    }

    pub fn getLevelSize(self: *const NcaFsIntegrityInfoSha256, level: u8) u64 {
        return switch (level) {
            0 => self.hash_table_size,
            1 => self.pfs0_size,
            else => 0,
        };
    }
};

/// IVFC integrity info (for RomFS)
pub const NcaFsIntegrityInfoIvfc = extern struct {
    magic: u32, // "IVFC"
    version: u32,
    master_hash_size: u32,
    level_count: u32,
    level_info: [6]IvfcLevelInfo,
    signature_salt: [0x20]u8,
    master_hash: [0x20]u8,
    reserved: [0x18]u8,

    pub const IvfcLevelInfo = extern struct {
        offset: u64,
        size: u64,
        block_size: u32,
        reserved: u32,
    };

    pub fn getLevelOffset(self: *const NcaFsIntegrityInfoIvfc, level: usize) u64 {
        if (level >= self.level_count) return 0;
        return self.level_info[level].offset;
    }

    pub fn getLevelSize(self: *const NcaFsIntegrityInfoIvfc, level: usize) u64 {
        if (level >= self.level_count) return 0;
        return self.level_info[level].size;
    }

    pub fn getLevelBlockSize(self: *const NcaFsIntegrityInfoIvfc, level: usize) u32 {
        if (level >= self.level_count) return 0;
        return self.level_info[level].block_size;
    }
};

/// Patch info for AES-CTR-Ex encrypted sections
pub const NcaPatchInfo = extern struct {
    relocation_tree_offset: u64,
    relocation_tree_size: u64,
    relocation_tree_header: [0x10]u8, // BucketTree.Header
    encryption_tree_offset: u64,
    encryption_tree_size: u64,
    encryption_tree_header: [0x10]u8, // BucketTree.Header
};

/// Sparse info for sparse storage
pub const NcaSparseInfo = extern struct {
    meta_header: [0x10]u8, // BucketTree.Header
    physical_offset: u64,
    generation: u64,
    reserved: [0x10]u8,

    pub fn getPhysicalSize(self: *const NcaSparseInfo) u64 {
        const bucket_header = std.mem.bytesToValue(BucketTreeHeader, &self.meta_header);
        return bucket_header.end_offset;
    }

    pub fn getMetaOffset(self: *const NcaSparseInfo) u64 {
        return self.physical_offset;
    }

    pub fn getMetaSize(self: *const NcaSparseInfo) u64 {
        const bucket_header = std.mem.bytesToValue(BucketTreeHeader, &self.meta_header);
        const node_size = queryNodeStorageSize(bucket_header.entry_count);
        const entry_size = queryEntryStorageSize(bucket_header.entry_count);
        return node_size + entry_size;
    }

    pub fn makeAesCtrUpperIv(self: *const NcaSparseInfo, base_iv: [16]u8) [16]u8 {
        var result = base_iv;
        const gen_le = std.mem.nativeToLittle(u64, self.generation);
        const gen_bytes = std.mem.asBytes(&gen_le);
        for (0..8) |i| {
            result[i] = gen_bytes[i];
        }
        return result;
    }
};

/// Compression info
pub const NcaCompressionInfo = extern struct {
    table_header: [0x10]u8, // BucketTree.Header
    table_offset: u64,
    table_size: u64,
    reserved: [0x18]u8,
};

/// BucketTree header structure
pub const BucketTreeHeader = extern struct {
    magic: u32, // Should be "BKTR"
    version: u32,
    entry_count: u32,
    reserved: u32,

    pub fn verify(self: *const BucketTreeHeader) bool {
        return self.magic == 0x52544B42; // "BKTR" in little-endian
    }
};

/// Calculate node storage size for BucketTree
pub fn queryNodeStorageSize(entry_count: u32) u64 {
    if (entry_count == 0) return 0;
    const node_size: u64 = 0x4000; // 16 KB per node
    const entries_per_node: u64 = 0x3FF; // Max entries per node
    const node_count = (entry_count + entries_per_node - 1) / entries_per_node;
    return node_count * node_size;
}

/// Calculate entry storage size for BucketTree
pub fn queryEntryStorageSize(entry_count: u32) u64 {
    const entry_size: u64 = 0x10; // 16 bytes per entry
    return @as(u64, entry_count) * entry_size;
}

/// Hash type enumeration
pub const NcaHashType = enum(u8) {
    auto = 0,
    none = 1,
    hierarchical_sha256 = 2,
    hierarchical_integrity = 3,
    auto_sha3 = 4,
    hierarchical_sha3_256 = 5,
    hierarchical_integrity_sha3 = 6,
    _,
};

/// Format type enumeration
pub const NcaFormatType = enum(u8) {
    romfs = 0,
    pfs0 = 1,
    _,
};

/// Encryption type (duplicated from nca.zig for convenience)
pub const NcaEncryptionType = enum(u8) {
    auto = 0,
    none = 1,
    aes_xts = 2,
    aes_ctr = 3,
    aes_ctr_ex = 4,
    aes_ctr_skip_layer_hash = 5,
    aes_ctr_ex_skip_layer_hash = 6,
    _,
};

comptime {
    // Verify sizes
    if (@sizeOf(NcaFsHeader) != 0x200) {
        @compileError("NcaFsHeader size mismatch: expected 0x200, got " ++
            std.fmt.comptimePrint("0x{X}", .{@sizeOf(NcaFsHeader)}));
    }
}
