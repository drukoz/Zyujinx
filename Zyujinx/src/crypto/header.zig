const std = @import("std");

pub const MediaUnitSize: u64 = 0x200;

pub const SectionEntry = extern struct {
    media_start_offset: u32,
    media_end_offset: u32,
    reserved: [8]u8,

    pub fn isPresent(self: *const SectionEntry) bool {
        return self.media_start_offset != 0 or self.media_end_offset != 0;
    }

    pub fn startByteOffset(self: *const SectionEntry) u64 {
        return @as(u64, self.media_start_offset) * MediaUnitSize;
    }

    pub fn endByteOffset(self: *const SectionEntry) u64 {
        return @as(u64, self.media_end_offset) * MediaUnitSize;
    }

    pub fn sizeBytes(self: *const SectionEntry) u64 {
        const start = self.startByteOffset();
        const end = self.endByteOffset();
        return if (end > start) end - start else 0;
    }
};

pub const NcaHeader = extern struct {
    fixed_key_signature: [0x100]u8,
    npdm_signature: [0x100]u8,
    magic: [4]u8,
    distribution_type: u8,
    content_type: u8,
    key_generation_1: u8,
    key_area_key_index: u8,
    nca_size: u64,
    title_id: u64,
    content_index: u32,
    sdk_version: u32,
    crypto_type: u8,
    key_generation_2: u8,
    reserved_1: [14]u8,
    rights_id: [16]u8,
    section_entries: [4]SectionEntry,
    section_hashes: [4][0x20]u8,
    encrypted_keys: [4][0x10]u8,
    reserved_2: [0xC0]u8,

    pub fn hasSection(self: *const NcaHeader, index: u8) bool {
        if (index >= self.section_entries.len) return false;
        return self.section_entries[index].isPresent();
    }

    pub fn getSection(self: *const NcaHeader, index: u8) SectionInfo {
        const entry = self.section_entries[index];
        return .{
            .offset = entry.startByteOffset(),
            .size = entry.sizeBytes(),
        };
    }

    pub fn getSectionInfo(self: *const NcaHeader, index: u8) ?SectionInfo {
        if (!self.hasSection(index)) return null;
        return self.getSection(index);
    }
};

pub const Header = extern struct {
    bytes: [0xC00]u8,
};

pub const SectionInfo = struct {
    offset: u64,
    size: u64,
};

pub const EncryptionType = enum(u8) {
    none = 0,
    auto = 1,
    aes_xts = 2,
    aes_ctr = 3,
    aes_ctr_ex = 4,
};

pub fn resolveKeyGeneration(header: *const NcaHeader) u8 {
    if (header.key_generation_2 != 0) {
        return header.key_generation_2;
    }
    return header.key_generation_1;
}

pub fn hasRightsId(header: *const NcaHeader) bool {
    return !std.mem.allEqual(u8, header.rights_id[0..], 0);
}

comptime {
    if (@sizeOf(NcaHeader) != 0x400) {
        @compileError("NcaHeader size mismatch: expected 0x400, got " ++
            std.fmt.comptimePrint("0x{X}", .{@sizeOf(NcaHeader)}));
    }
}
