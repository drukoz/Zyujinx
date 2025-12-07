const std = @import("std");
const crypto = std.crypto;
const aes = crypto.core.aes;
const Aes128EncryptCtx = aes.AesEncryptCtx(aes.Aes128);
const Allocator = std.mem.Allocator;
const KeyStore = @import("keys.zig").KeyStore;
const IStorage = @import("storage.zig").IStorage;
const SubStorage = @import("storage.zig").SubStorage;
const MemoryStorage = @import("storage.zig").MemoryStorage;
const CachedStorage = @import("storage.zig").CachedStorage;
const ConcatenationStorage = @import("storage.zig").ConcatenationStorage;
const FileStorage = @import("storage.zig").FileStorage;
const NcaFsHeader = @import("nca_fs_header.zig").NcaFsHeader;
const NcaHashType = @import("nca_fs_header.zig").NcaHashType;
const NcaFormatType = @import("nca_fs_header.zig").NcaFormatType;
const IntegrityCheckLevel = @import("integrity.zig").IntegrityCheckLevel;
const PartitionFileSystem = @import("filesystem.zig").PartitionFileSystem;
const RomFs = @import("filesystem.zig").RomFs;
const NcaHeader = @import("header.zig").NcaHeader;
const log = std.log.scoped(.nca);
const AesXtsContext = @import("aes_xts.zig").AesXtsContext;
const EncryptionType = @import("header.zig").EncryptionType;
const SectionInfo = @import("header.zig").SectionInfo;
const resolveKeyGeneration = @import("header.zig").resolveKeyGeneration;
const hasRightsId = @import("header.zig").hasRightsId;
const toMasterKeyRevision = @import("keys.zig").toMasterKeyRevision;

const FileSystems = union(enum) {
    pfs0: *PartitionFileSystem,
    romfs: void,

    pub fn deinit(self: FileSystems) void {
        switch (self) {
            .pfs0 => |fs| fs.deinit(),
            .romfs => {},
        }
    }
};

pub const Nca = struct {
    const Self = @This();

    allocator: std.mem.Allocator,
    keystore: *KeyStore,
    storage: IStorage,
    header: NcaHeader,
    decrypted_header: [0xC00]u8,
    fs_headers: [4]?NcaFsHeader,

    pub fn init(allocator: std.mem.Allocator, keystore: *KeyStore, storage: IStorage) !*Nca {
                        const self = try allocator.create(Nca);
        errdefer allocator.destroy(self);

        // Read and decrypt header.
        var encrypted_header: [0xC00]u8 = undefined;
        try storage.read(0, &encrypted_header);

        var decrypted_header: [0xC00]u8 = undefined;
        try decryptHeader(keystore, &encrypted_header, &decrypted_header);

        const header = std.mem.bytesToValue(NcaHeader, decrypted_header[0..0x400]);

        // Decrypt FS headers
        var fs_headers: [4]?NcaFsHeader = .{ null, null, null, null };
        for (0..4) |i| {
            if (header.hasSection(@intCast(i))) {
                const encrypted_fs = encrypted_header[0x400 + i * 0x200 ..][0..0x200];
                var decrypted_fs: [0x200]u8 = undefined;
                try decryptSectionHeader(keystore, encrypted_fs, &decrypted_fs, @intCast(i));
                fs_headers[i] = std.mem.bytesToValue(NcaFsHeader, &decrypted_fs);
            }
        }

        self.* = .{
            .allocator = allocator,
            .keystore = keystore,
            .storage = storage,
            .header = header,
            .decrypted_header = decrypted_header,
            .fs_headers = fs_headers,
        };

        return self;
    }

    pub fn deinit(self: *Nca) void {
        self.storage.vtable.deinit(self.storage.ptr);
        self.allocator.destroy(self);
    }

    /// Get section info (offset and size)
    pub fn getSectionInfo(self: *const Self, index: u8) ?SectionInfo {
        return self.header.getSectionInfo(index);
    }

    /// Check if section exists
    pub fn hasSection(self: *const Self, index: u8) bool {
        return self.header.hasSection(index);
    }

    /// Get FS header for section
    pub fn getFsHeader(self: *const Self, index: u8) ?*const NcaFsHeader {
        if (index >= 4) return null;
        if (self.fs_headers[index]) |*hdr| {
            return hdr;
        }
        return null;
    }

    /// Open raw storage for a section (decrypted if needed)
    pub fn openRawStorage(self: *Nca, index: u32) !IStorage {
        if (index > 3) return error.InvalidSection;
        const section_index: u8 = @intCast(index);
        const fs_header = self.getFsHeader(section_index) orelse return error.InvalidSection;
        const section = self.header.getSection(section_index);

        var sub = try self.allocator.create(SubStorage);
        errdefer self.allocator.destroy(sub);
        sub.* = SubStorage.init(self.storage, section.offset, section.size, false);

        return self.openDecryptedStorage(sub.asStorage(), section_index, fs_header, section);
    }

    /// Open storage with integrity verification
    pub fn openStorage(self: *Nca, index: u32, integrity_level: IntegrityCheckLevel) !IStorage {
        if (index > 3) return error.InvalidSection;
        const section_index: u8 = @intCast(index);
        const fs_header = self.getFsHeader(section_index) orelse return error.InvalidSection;

        const raw_storage = try self.openRawStorage(@as(u32, section_index));
        errdefer raw_storage.deinit();

        return self.createVerificationStorage(raw_storage, fs_header, integrity_level);
    }

    /// Open file system for section (PFS0 or RomFS)
    pub fn openFileSystem(self: *Nca, index: u32, integrity_level: IntegrityCheckLevel) !FileSystems {
        if (index > 3) return error.InvalidSection;
        const section_index: u8 = @intCast(index);
        const fs_header = self.getFsHeader(section_index) orelse return error.InvalidSection;

        const storage = try self.openStorage(@as(u32, section_index), integrity_level);

        const format_type = std.meta.intToEnum(NcaFormatType, fs_header.format_type) catch {
            log.err("Section {d} uses unknown format type 0x{X:0>2}", .{ section_index, fs_header.format_type });
            return error.UnsupportedFormat;
        };

        switch (format_type) {
            .pfs0 => {
                const pfs = try PartitionFileSystem.init(self.allocator, storage);
                return .{ .pfs0 = pfs };
            },
            .romfs => {
                @panic("TODO: romfs");
            },
            else => {
                log.err("Section {d} uses unsupported format type {d}", .{ section_index, fs_header.format_type });
                return error.UnsupportedFormat;
            },
        }
    }

    fn openDecryptedStorage(self: *Nca, base: IStorage, index: u8, fs_header: *const NcaFsHeader, section: SectionInfo) !IStorage {
        const encryption_type = std.meta.intToEnum(EncryptionType, fs_header.encryption_type) catch {
            log.err("Section {d} uses unknown encryption type 0x{X:0>2}", .{ index, fs_header.encryption_type });
            return error.UnsupportedEncryption;
        };

        switch (encryption_type) {
            .none => return base,
            .auto => {
                log.debug("Section {d} encryption type AUTO -> defaulting to AES-XTS", .{index});
                @panic("TODO: aes-xts");
            },
            .aes_xts => @panic("TODO: aes-xts"),
            .aes_ctr => {
                const ctr_storage = try self.openAesCtrStorage(base, index, fs_header, section.offset);
                errdefer ctr_storage.deinit();

                const cached_storage = try CachedStorage.init(self.allocator, ctr_storage, 0x4000, 16, true);
                return cached_storage.asStorage();
            },
            .aes_ctr_ex => @panic("TODO: aes-ctr-ex"),
        }
    }

    fn openAesCtrStorage(self: *Nca, base: IStorage, index: u8, fs_header: *const NcaFsHeader, section_offset: u64) !IStorage {
        _ = index;
        const key = try decryptKeySlot(self.keystore, &self.header, 2) orelse return error.MissingCtrKey;
        const upper_counter = fs_header.getCtrUpperCounter();
        const ctr_storage = try AesCtrStorage.init(self.allocator, base, &key, upper_counter, section_offset);
        return ctr_storage.asStorage();
    }

    fn createVerificationStorage(
        _: *Nca,
        base: IStorage,
        _: *const NcaFsHeader,
        integrity_level: IntegrityCheckLevel,
    ) !IStorage {
        if (integrity_level != .none) {
            log.warn("Integrity verification not yet implemented; returning raw storage", .{});
        }
        return base;
    }
};

fn processAesCtr(self: *AesCtrStorage, offset_in_section: u64, buffer: []u8) void {
    var processed: usize = 0;

    while (processed < buffer.len) {
        const relative_offset = offset_in_section + @as(u64, @intCast(processed));
        const absolute_offset = self.section_base_offset + relative_offset;
        const block_index = absolute_offset >> 4;
        const start_in_block = @as(usize, @intCast(absolute_offset & 0xF));

        var counter_buf: [16]u8 = undefined;
        std.mem.writeInt(u64, counter_buf[0..8], self.upper_counter, .big);
        std.mem.writeInt(u64, counter_buf[8..16], block_index, .big);

        var keystream: [16]u8 = undefined;
        self.cipher.encrypt(&keystream, &counter_buf);

        const max_chunk = 16 - start_in_block;
        const bytes_available = buffer.len - processed;
        const chunk_len = @min(bytes_available, max_chunk);

        for (0..chunk_len) |i| {
            buffer[processed + i] ^= keystream[start_in_block + i];
        }

        processed += chunk_len;
    }
}

const AesCtrStorage = struct {
    const Self = @This();
    const vtable = IStorage.VTable{
        .read = readImpl,
        .write = writeImpl,
        .getSize = getSizeImpl,
        .flush = flushImpl,
        .deinit = deinitImpl,
    };

    allocator: std.mem.Allocator,
    base_storage: IStorage,
    cipher: Aes128EncryptCtx,
    upper_counter: u64,
    section_base_offset: u64,

    fn init(allocator: std.mem.Allocator, base: IStorage, key: *const [16]u8, upper_counter: u64, section_offset: u64) !*Self {
        const self = try allocator.create(Self);
        errdefer allocator.destroy(self);

        self.* = .{
            .allocator = allocator,
            .base_storage = base,
            .cipher = aes.Aes128.initEnc(key.*),
            .upper_counter = upper_counter,
            .section_base_offset = section_offset,
        };
        return self;
    }

    fn deinitImpl(ptr: *anyopaque) void {
        const self: *Self = @ptrCast(@alignCast(ptr));
        self.base_storage.deinit();
        self.allocator.destroy(self);
    }

    pub fn asStorage(self: *Self) IStorage {
        return .{ .ptr = self, .vtable = &vtable };
    }

    fn readImpl(ptr: *anyopaque, offset: u64, buffer: []u8) anyerror!void {
        const self: *Self = @ptrCast(@alignCast(ptr));
        const size = try self.base_storage.getSize();
        if (offset + buffer.len > size) {
            return error.OutOfBounds;
        }

        try self.base_storage.read(offset, buffer);
        processAesCtr(self, offset, buffer);
    }

    fn writeImpl(ptr: *anyopaque, offset: u64, buffer: []const u8) anyerror!void {
        _ = ptr;
        _ = offset;
        _ = buffer;
        return error.Unsupported;
    }

    fn getSizeImpl(ptr: *anyopaque) anyerror!u64 {
        const self: *Self = @ptrCast(@alignCast(ptr));
        return self.base_storage.getSize();
    }

    fn flushImpl(ptr: *anyopaque) anyerror!void {
        _ = ptr;
        return;
    }
};

const AesXtsStorage = struct {
    const Self = @This();
    const vtable = IStorage.VTable{
        .read = readImpl,
        .write = writeImpl,
        .getSize = getSizeImpl,
        .flush = flushImpl,
        .deinit = deinitImpl,
    };

    allocator: std.mem.Allocator,
    base_storage: IStorage,
    dev_key: [16]u8,
    size: u64,
    sector_size: u32,

    fn deinitImpl(ptr: *anyopaque) void {
        const self: *Self = @ptrCast(@alignCast(ptr));
        self.allocator.destroy(self);
    }

    pub fn asStorage(self: *Self) IStorage {
        return .{ .ptr = self, .vtable = &vtable };
    }

    fn readImpl(ptr: *anyopaque, offset: u64, buffer: []u8) anyerror!void {
        _ = ptr;
        _ = offset;
        _ = buffer;
        @panic("TODO: AesXtsStorage read");
    }

    fn writeImpl(ptr: *anyopaque, offset: u64, buffer: []const u8) anyerror!void {
        _ = ptr;
        _ = offset;
        _ = buffer;
        return error.Unsupported;
    }

    fn getSizeImpl(ptr: *anyopaque) anyerror!u64 {
        const self: *Self = @ptrCast(@alignCast(ptr));
        return self.size;
    }

    fn flushImpl(ptr: *anyopaque) anyerror!void {
        _ = ptr;
        return;
    }
};

/// Legacy decryptor API (kept for backward compatibility)
pub const NcaDecryptor = struct {
    keystore: *const KeyStore,

    pub fn init(keystore: *const KeyStore) NcaDecryptor {
        return .{ .keystore = keystore };
    }

    /// Legacy: Decrypt NCA header (first 0xC00 bytes)
    pub fn decryptHeader(self: *const NcaDecryptor, encrypted: []const u8, decrypted: []u8) !void {
        return decryptHeaderImpl(self.keystore, encrypted, decrypted);
    }

    /// Legacy: Decrypt NCA section data (for backward compatibility)
    pub fn decryptSectionData(
        self: *const NcaDecryptor,
        nca_header: *const NcaHeader,
        fs_header: []const u8,
        section_index: u8,
        section_offset: u64,
        data: []u8,
    ) !void {
        if (fs_header.len < 0x200) {
            log.err("Section {d} FS header too small (0x{x} bytes)", .{ section_index, fs_header.len });
            return error.InvalidFsHeader;
        }

        if (section_index >= 4 or !nca_header.hasSection(section_index)) {
            log.warn("Requested decryption for absent section {d}", .{section_index});
            return;
        }

        const raw_encryption = fs_header[0x04];
        const encryption_type = std.meta.intToEnum(EncryptionType, raw_encryption) catch {
            log.err("Section {d} uses unknown encryption type 0x{X:0>2}", .{ section_index, raw_encryption });
            return error.UnsupportedEncryption;
        };

        switch (encryption_type) {
            .none => {
                log.debug("Section {d} marked as unencrypted", .{section_index});
                return;
            },
            .aes_xts, .auto => {
                if (encryption_type == .auto) {
                    log.debug("Section {d} encryption type AUTO -> defaulting to AES-XTS", .{section_index});
                }

                const key0_opt = try decryptKeySlot(self.keystore, nca_header, 0);
                const key1_opt = try decryptKeySlot(self.keystore, nca_header, 1);

                if (key0_opt == null and key1_opt == null) {
                    log.debug("Section {d} has no AES-XTS keys (treat as plain)", .{section_index});
                    return;
                }

                if (key0_opt == null or key1_opt == null) {
                    log.err(
                        "Incomplete AES-XTS key pair (slot0_ok={}, slot1_ok={})",
                        .{ key0_opt != null, key1_opt != null },
                    );
                    return error.IncompleteXtsKey;
                }

                var xts_key: [32]u8 = undefined;
                @memcpy(xts_key[0..16], &key0_opt.?);
                @memcpy(xts_key[16..32], &key1_opt.?);

                const xts = AesXtsContext.init(xts_key);

                const sector_size: u64 = 0x200;
                if (data.len % sector_size != 0) {
                    log.warn("Section data size 0x{X} not aligned to sector size 0x{X}", .{ data.len, sector_size });
                }

                var offset: usize = 0;
                var sector: u64 = 0;
                var sectors_decrypted: u64 = 0;

                while (offset < data.len) {
                    const remaining = data.len - offset;
                    const chunk_size = @min(sector_size, remaining);

                    const decrypt_size = (chunk_size / 16) * 16;
                    if (decrypt_size > 0) {
                        xts.decryptSector(data[offset .. offset + decrypt_size], sector);
                        sectors_decrypted += 1;
                    }

                    offset += sector_size;
                    sector += 1;
                }

                log.info(
                    "Decrypted section {d} using AES-XTS: 0x{X} bytes, {d} total sectors, {d} sectors processed",
                    .{ section_index, data.len, sector, sectors_decrypted },
                );
            },
            .aes_ctr => {
                const ctr_key_opt = try decryptKeySlot(self.keystore, nca_header, 2);
                const ctr_key = ctr_key_opt orelse {
                    log.err("Section {d} requires AES-CTR key but key slot 2 is empty", .{section_index});
                    return error.MissingCtrKey;
                };

                const counter_offset = 0x140;
                const upper_counter = std.mem.readInt(u64, fs_header[counter_offset .. counter_offset + 8], .little);

                processAesCtr_legacy(data, ctr_key, upper_counter, section_offset);

                log.info(
                    "Decrypted section {d} using AES-CTR: 0x{X} bytes (base offset 0x{X}, counter_hi=0x{X})",
                    .{ section_index, data.len, section_offset, upper_counter },
                );
            },
            .aes_ctr_ex => {
                log.err("Section {d} uses unsupported AES-CTR-Ex encryption", .{section_index});
                return error.UnsupportedEncryption;
            },
        }
    }
};

/// Decrypt NCA header (first 0xC00 bytes)
/// The header uses AES-XTS with header_key
fn decryptHeaderImpl(keystore: *const KeyStore, encrypted: []const u8, decrypted: []u8) !void {
    if (encrypted.len < 0xC00) return error.BufferTooSmall;
    if (decrypted.len < 0xC00) return error.BufferTooSmall;

    var tried_header_key = false;
    var iter = keystore.keys_256.iterator();
    const encrypted_header = encrypted[0..0xC00];

    while (iter.next()) |entry| {
        const name = entry.key_ptr.*;
        if (!std.mem.startsWith(u8, name, "header_key")) continue;
        if (std.mem.endsWith(u8, name, "_source")) continue;

        tried_header_key = true;
        log.debug("Trying header key '{s}'", .{name});

        @memcpy(decrypted[0..0xC00], encrypted_header);

        const xts = AesXtsContext.init(entry.value_ptr.*);

        // Decrypt the first two sectors (0x000-0x3FF) to expose the NCA magic
        // and version fields. If this fails, the current key is not valid.
        xts.decryptSector(decrypted[0x000..0x200], 0);
        xts.decryptSector(decrypted[0x200..0x400], 1);

        // Debug: print what we got after decryption
        log.debug("After decrypting first 2 sectors: [{X:0>2} {X:0>2} {X:0>2} {X:0>2}] at offset 0x200", .{
            decrypted[0x200],
            decrypted[0x201],
            decrypted[0x202],
            decrypted[0x203],
        });

        if (!hasHeaderMagic(decrypted[0..0x400])) {
            log.debug("Header key '{s}' missing magic after initial sectors", .{name});
            continue;
        }

        const version = getHeaderVersion(decrypted[0..0x400]) orelse {
            log.debug("Header key '{s}' produced invalid header version", .{name});
            continue;
        };

        switch (version) {
            2 => {
                var offset: usize = 0x400;
                while (offset < 0xC00) : (offset += 0x200) {
                    xts.decryptSector(decrypted[offset .. offset + 0x200], 0);
                }
            },
            3 => {
                var sector: u64 = 2;
                var offset: usize = 0x400;
                while (offset < 0xC00) : ({
                    offset += 0x200;
                    sector += 1;
                }) {
                    xts.decryptSector(decrypted[offset .. offset + 0x200], sector);
                }
            },
            else => {
                // Older NCAs (e.g. version 0) may stick to the same tweak per block.
                var offset: usize = 0x400;
                while (offset < 0xC00) : (offset += 0x200) {
                    xts.decryptSector(decrypted[offset .. offset + 0x200], 0);
                }
            },
        }

        if (isHeaderDecrypted(decrypted[0..0xC00])) {
            std.log.info("[NcaDecryptor] Header decrypted using AES-XTS (key '{s}')", .{name});
            return;
        }

        log.debug("Header key '{s}' did not match", .{name});
    }

    if (!tried_header_key) {
        log.err("No header_key entries available in keystore", .{});
        return error.MissingHeaderKey;
    }

    log.err("All header_key candidates failed to decrypt NCA header", .{});
    return error.HeaderKeyMismatch;
}

/// Decrypt NCA section header (0x200 bytes)
fn decryptSectionHeader(keystore: *const KeyStore, encrypted: []const u8, decrypted: []u8, section_index: u8) !void {
    if (encrypted.len < 0x200) return error.BufferTooSmall;
    if (decrypted.len < 0x200) return error.BufferTooSmall;

    log.debug("Decrypting FS header {}, encrypted[0..16] = {X:0>2}", .{ section_index, std.fmt.fmtSliceHexLower(encrypted[0..16]) });

    // Try to find a valid header key
    var iter = keystore.keys_256.iterator();
    while (iter.next()) |entry| {
        const name = entry.key_ptr.*;
        if (!std.mem.startsWith(u8, name, "header_key")) continue;
        if (std.mem.endsWith(u8, name, "_source")) continue;

        @memcpy(decrypted[0..0x200], encrypted[0..0x200]);

        const xts = AesXtsContext.init(entry.value_ptr.*);

        // Decrypt the section header
        // Each FS header is at sector (2 + section_index) in the full 0xC00 header
        // Sectors 0-1 are the main header (0x000-0x400)
        // Sectors 2-5 are FS headers 0-3 (0x400-0xC00)
        const sector_index: u64 = 2 + @as(u64, section_index);
        log.debug("FS header {} using sector index {}", .{ section_index, sector_index });
        xts.decryptSector(decrypted[0..0x200], sector_index);

        log.debug("FS header {} decrypted[0..16] = {X:0>2}", .{ section_index, std.fmt.fmtSliceHexLower(decrypted[0..16]) });

        // Parse first few fields to verify decryption
        const version = std.mem.readInt(u16, decrypted[0..2], .little);
        const format_type = decrypted[2];
        const hash_type = decrypted[3];
        const encryption_type = decrypted[4];
        log.debug("FS header {}: version={}, format_type={}, hash_type={}, encryption_type={}", .{
            section_index,
            version,
            format_type,
            hash_type,
            encryption_type,
        });

        // We assume the decryption succeeded if we used the same header key
        // that worked for the main header
        return;
    }

    return error.MissingHeaderKey;
}

fn hasHeaderMagic(data: []const u8) bool {
    if (data.len < 0x204) return false;
    return std.mem.eql(u8, data[0x200..0x203], "NCA");
}

fn getHeaderVersion(data: []const u8) ?u8 {
    if (data.len < 0x204) return null;
    const version_char = data[0x203];
    if (version_char < '0' or version_char > '9') return null;
    return @intCast(version_char - '0');
}

fn isHeaderDecrypted(data: []const u8) bool {
    if (data.len < 0x204) return false;

    const magic = data[0x200..0x203];
    if (!std.mem.eql(u8, magic, "NCA")) return false;

    const version_char = data[0x203];
    return version_char == '0' or version_char == '2' or version_char == '3';
}

fn decryptHeader(keystore: *const KeyStore, encrypted: []const u8, decrypted: []u8) !void {
    return decryptHeaderImpl(keystore, encrypted, decrypted);
}

fn decryptKeySlot(keystore: *const KeyStore, header: *const NcaHeader, slot: u8) !?[16]u8 {
    if (slot >= header.encrypted_keys.len) return error.InvalidKeySlot;

    if (hasRightsId(header)) {
        log.err("Rights ID NCAs require title key support (not implemented)", .{});
        return error.TitleKeyRequired;
    }

    const encrypted = header.encrypted_keys[slot];
    if (std.mem.allEqual(u8, encrypted[0..], 0)) {
        return null;
    }

    const key_generation = resolveKeyGeneration(header);
    const kaek = keystore.getKaek(key_generation, header.key_area_key_index) orelse {
        log.err(
            "Missing key_area key index={d} generation={d}",
            .{ header.key_area_key_index, key_generation },
        );
        return error.MissingKaek;
    };

    var result: [16]u8 = undefined;
    aes.Aes128.initDec(kaek).decrypt(&result, &encrypted);

    log.debug(
        "Decrypted key slot {d} using generation={d} (rev={d}) index={d}",
        .{ slot, key_generation, toMasterKeyRevision(key_generation), header.key_area_key_index },
    );

    return result;
}

/// Check if NCA header is decrypted (magic should be "NCA3" or "NCA2")
fn checkHeaderDecrypted(data: []const u8) bool {
    return isHeaderDecrypted(data);
}

// AES-CTR helper functions
fn initCtrCounter(upper_counter: u64, section_offset: u64) [16]u8 {
    var counter = std.mem.zeroes([16]u8);
    // Upper 64 bits: upper_counter
    std.mem.writeInt(u64, counter[0..8], upper_counter, .big);
    // Lower 64 bits: section_offset / 16 (initial block offset)
    std.mem.writeInt(u64, counter[8..16], @as(u64, @intCast(section_offset >> 4)), .big);
    return counter;
}

fn updateCtrCounter(counter: *[16]u8, absolute_offset: u64) void {
    // Calculate block index
    const block_index = absolute_offset >> 4;

    // Write block index into lower 64 bits (bytes 8-15) directly
    // This REPLACES the value, not adds to it
    std.mem.writeInt(u64, counter.*[8..16], block_index, .big);
}

fn processAesCtr_legacy(data: []u8, key: [16]u8, upper_counter: u64, absolute_offset: u64) void {
    const cipher = aes.Aes128.initEnc(key);

    // The 128-bit counter is composed of:
    // - 64 bits: upper_counter (from FS header, big-endian)
    // - 64 bits: block_index (absolute_offset / 16, big-endian)
    var counter_state: [16]u8 = undefined;
    std.mem.writeInt(u64, counter_state[0..8], upper_counter, .big);

    var cursor: usize = 0;
    while (cursor < data.len) {
        const current_offset = absolute_offset + @as(u64, cursor);
        const block_index = current_offset >> 4;
        const start_in_block = @as(usize, @intCast(current_offset & 0xF));

        // Update lower 64 bits of counter with the current block index
        std.mem.writeInt(u64, counter_state[8..16], block_index, .big);

        // Encrypt the counter to get the keystream for this block
        var keystream: [16]u8 = undefined;
        cipher.encrypt(&keystream, &counter_state);

        // XOR the data with the generated keystream
        var i = start_in_block;
        while (i < 16 and cursor < data.len) : ({
            i += 1;
            cursor += 1;
        }) {
            data[cursor] ^= keystream[i];
        }
    }
}

const xtsTestKey = @import("aes_xts.zig").xtsTestKey;
const fillSequential = @import("aes_xts.zig").fillSequential;
const xtsEncryptForTest = @import("aes_xts.zig").xtsEncryptForTest;

test "AesXtsContext decrypts reference sector 0" {
    const key = xtsTestKey();
    var plain: [0x200]u8 = undefined;
    fillSequential(plain[0..]);

    var cipher = plain;
    xtsEncryptForTest(key, cipher[0..], 0);

    var ctx = AesXtsContext.init(key);
    ctx.decryptSector(cipher[0..], 0);

    try std.testing.expectEqualSlices(u8, plain[0..], cipher[0..]);
}

test "AesXtsContext decrypts reference sector 1" {
    const key = xtsTestKey();
    var plain: [0x200]u8 = undefined;
    fillSequential(plain[0..]);

    var cipher = plain;
    xtsEncryptForTest(key, cipher[0..], 1);

    var ctx = AesXtsContext.init(key);
    ctx.decryptSector(cipher[0..], 1);

    try std.testing.expectEqualSlices(u8, plain[0..], cipher[0..]);
}

test "NcaDecryptor AES-CTR produces expected keystream for zero key" {
    var buffer = std.mem.zeroes([16]u8);
    const zero_key = std.mem.zeroes([16]u8);
    const expected = [_]u8{
        0x66, 0xE9, 0x4B, 0xD4,
        0xEF, 0x8A, 0x2C, 0x3B,
        0x88, 0x4C, 0xFA, 0x59,
        0xCA, 0x34, 0x2B, 0x2E,
    };

    processAesCtr_legacy(buffer[0..], zero_key, 0, 0);

    try std.testing.expectEqualSlices(u8, expected[0..], buffer[0..]);
}
comptime {
    // Verify header size
    if (@sizeOf(NcaHeader) != 0x400) {
        @compileError("NcaHeader size mismatch: expected 0x400, got " ++ std.fmt.comptimePrint("0x{X}", .{@sizeOf(NcaHeader)}));
    }
}
