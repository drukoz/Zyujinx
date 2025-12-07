const std = @import("std");
const crypto = std.crypto;
const aes = crypto.core.aes;
const log = std.log.scoped(.KeyStore);

const keyblob_max = 6;
const master_key_count = 32;
const block_len = 16;
const cmac_rb: u8 = 0x87;

/// Convert an NCA key generation value to the matching master key revision.
pub fn toMasterKeyRevision(key_generation: u8) u8 {
    return if (key_generation == 0) 0 else key_generation - 1;
}

/// Keystore for Switch encryption keys
pub const KeyStore = struct {
    allocator: std.mem.Allocator,
    keys: std.StringHashMap([16]u8), // 128-bit keys
    keys_256: std.StringHashMap([32]u8), // 256-bit keys
    raw: std.StringHashMap([]u8), // variable-length blobs

    pub fn init(allocator: std.mem.Allocator) KeyStore {
        return .{
            .allocator = allocator,
            .keys = std.StringHashMap([16]u8).init(allocator),
            .keys_256 = std.StringHashMap([32]u8).init(allocator),
            .raw = std.StringHashMap([]u8).init(allocator),
        };
    }

    pub fn deinit(self: *KeyStore) void {
        var key_iter = self.keys.keyIterator();
        while (key_iter.next()) |key| {
            self.allocator.free(key.*);
        }
        self.keys.deinit();

        var key_iter_256 = self.keys_256.keyIterator();
        while (key_iter_256.next()) |key| {
            self.allocator.free(key.*);
        }
        self.keys_256.deinit();

        var raw_iter = self.raw.iterator();
        while (raw_iter.next()) |entry| {
            self.allocator.free(entry.key_ptr.*);
            self.allocator.free(entry.value_ptr.*);
        }
        self.raw.deinit();
    }

    /// Load keys from prod.keys file
    pub fn loadFromFile(self: *KeyStore, path: []const u8) !void {
        const file = try std.fs.cwd().openFile(path, .{});
        defer file.close();

        var buf_reader = std.io.bufferedReader(file.reader());
        var reader = buf_reader.reader();

        var line_buf: [2048]u8 = undefined; // Large buffer for long key values
        while (true) {
            const line = reader.readUntilDelimiterOrEof(&line_buf, '\n') catch |err| {
                if (err == error.StreamTooLong) {
                    reader.skipUntilDelimiterOrEof('\n') catch break;
                    continue;
                }
                return err;
            } orelse break;

            if (line.len == 0 or line[0] == '#') continue;

            var iter = std.mem.splitScalar(u8, line, '=');
            const key_name = std.mem.trim(u8, iter.next() orelse continue, " \t\r");
            const key_value = std.mem.trim(u8, iter.next() orelse continue, " \t\r");
            if (key_value.len % 2 != 0) continue;

            const byte_len = key_value.len / 2;
            switch (byte_len) {
                16 => {
                    var key: [16]u8 = undefined;
                    _ = try std.fmt.hexToBytes(&key, key_value);
                    try self.setKey16(key_name, key);
                },
                32 => {
                    var key: [32]u8 = undefined;
                    _ = try std.fmt.hexToBytes(&key, key_value);
                    try self.setKey32(key_name, key);
                },
                else => {
                    const value_bytes = try self.allocator.alloc(u8, byte_len);
                    errdefer self.allocator.free(value_bytes);
                    _ = try std.fmt.hexToBytes(value_bytes, key_value);
                    try self.setRaw(key_name, value_bytes);
                },
            }
        }

        try self.populateDerivedKeys();
    }

    /// Get a 128-bit key by name
    pub fn getKey(self: *const KeyStore, name: []const u8) ?[16]u8 {
        return self.keys.get(name);
    }

    /// Get a 256-bit key by name
    pub fn getKey256(self: *const KeyStore, name: []const u8) ?[32]u8 {
        return self.keys_256.get(name);
    }

    /// Get header key (for NCA header decryption)
    pub fn getHeaderKey(self: *const KeyStore) ?[32]u8 {
        return self.getKey256("header_key");
    }

    /// Get a raw blob by name
    pub fn getRaw(self: *const KeyStore, name: []const u8) ?[]const u8 {
        return self.raw.get(name);
    }

    fn populateDerivedKeys(self: *KeyStore) !void {
        try self.deriveKeyBlobKeys();
        try self.decryptKeyBlobs();
        try self.deriveMasterKeys();
        try self.derivePerGenerationKeys();
        try self.deriveHeaderKeys();
    }

    pub fn getKaek(self: *const KeyStore, key_generation: u8, key_index: u8) ?[16]u8 {
        const domain = switch (key_index & 0x3) {
            0 => "application",
            1 => "ocean",
            2 => "system",
            else => return null,
        };

        const master_revision: u8 = if (key_generation == 0) 0 else key_generation - 1;

        var buf: [64]u8 = undefined;
        const key_name = std.fmt.bufPrint(&buf, "key_area_key_{s}_{x:0>2}", .{ domain, master_revision }) catch return null;
        if (self.getKey(key_name)) |key| {
            return key;
        }

        log.debug("Missing key_area entry '{s}'", .{key_name});
        return null;
    }

    fn deriveKeyBlobKeys(self: *KeyStore) !void {
        const secure_boot_key = self.getKey("secure_boot_key") orelse {
            log.debug("secure_boot_key missing; skipping keyblob key derivation", .{});
            return;
        };
        const tsec_key = self.getKey("tsec_key") orelse {
            log.debug("tsec_key missing; skipping keyblob key derivation", .{});
            return;
        };

        const mac_source_opt = self.getKey("keyblob_mac_key_source");
        var mac_source: [16]u8 = undefined;
        const has_mac = if (mac_source_opt) |value| blk: {
            mac_source = value;
            break :blk !isAllZero(mac_source);
        } else false;

        var derived_count: usize = 0;
        var name_buf: [32]u8 = undefined;
        for (0..keyblob_max) |idx| {
            const source_name = std.fmt.bufPrint(&name_buf, "keyblob_key_source_{:0>2}", .{idx}) catch continue;
            const source = self.getKey(source_name) orelse continue;
            if (isAllZero(source)) continue;

            var stage1: [16]u8 = undefined;
            aes.Aes128.initDec(tsec_key).decrypt(&stage1, &source);

            var blob_key: [16]u8 = undefined;
            aes.Aes128.initDec(stage1).decrypt(&blob_key, &secure_boot_key);

            const key_name = std.fmt.bufPrint(&name_buf, "keyblob_key_{:0>2}", .{idx}) catch continue;
            try self.setKey16(key_name, blob_key);
            derived_count += 1;

            if (has_mac) {
                var mac_key: [16]u8 = undefined;
                aes.Aes128.initDec(blob_key).decrypt(&mac_key, &mac_source);
                const mac_name = std.fmt.bufPrint(&name_buf, "keyblob_mac_key_{:0>2}", .{idx}) catch continue;
                try self.setKey16(mac_name, mac_key);
            }
        }

        if (derived_count > 0) {
            log.info("Derived {d} keyblob keys", .{derived_count});
        }
    }

    fn decryptKeyBlobs(self: *KeyStore) !void {
        var derived_count: usize = 0;
        var name_buf: [32]u8 = undefined;
        for (0..keyblob_max) |idx| {
            const blob_key_name = std.fmt.bufPrint(&name_buf, "keyblob_key_{:0>2}", .{idx}) catch continue;
            const blob_key = self.getKey(blob_key_name) orelse continue;

            const enc_name = std.fmt.bufPrint(&name_buf, "encrypted_keyblob_{:0>2}", .{idx}) catch continue;
            const encrypted = self.getRaw(enc_name) orelse continue;
            if (encrypted.len != 176) {
                log.warn("encrypted_keyblob_{d:0>2} has unexpected size {d}", .{ idx, encrypted.len });
                continue;
            }

            const cmac_expected = encrypted[0..16];
            const counter_slice = encrypted[16..32];
            const cipher_payload = encrypted[32..];

            if (self.getKey(std.fmt.bufPrint(&name_buf, "keyblob_mac_key_{:0>2}", .{idx}) catch continue)) |mac_key| {
                var cmac_actual: [16]u8 = undefined;
                calculateAesCmac(&cmac_actual, mac_key, encrypted[16..]);
                if (!std.mem.eql(u8, cmac_actual[0..], cmac_expected)) {
                    log.warn("Keyblob MAC {:0>2} mismatch; continuing with decrypted payload", .{idx});
                }
            }

            var counter: [16]u8 = undefined;
            @memcpy(counter[0..], counter_slice);

            var decrypted: [144]u8 = undefined;
            aesCtrXor(blob_key, &counter, cipher_payload, decrypted[0..decrypted.len]);

            var master_kek: [16]u8 = undefined;
            @memcpy(master_kek[0..], decrypted[0..16]);
            const master_kek_name = std.fmt.bufPrint(&name_buf, "master_kek_{:0>2}", .{idx}) catch continue;
            try self.setKey16(master_kek_name, master_kek);

            var package1_key: [16]u8 = undefined;
            @memcpy(package1_key[0..], decrypted[128..144]);
            const package1_name = std.fmt.bufPrint(&name_buf, "package1_key_{:0>2}", .{idx}) catch continue;
            try self.setKey16(package1_name, package1_key);

            derived_count += 1;
        }

        if (derived_count > 0) {
            log.info("Decrypted {d} keyblob entries", .{derived_count});
        }
    }

    fn deriveMasterKeys(self: *KeyStore) !void {
        const master_key_source = self.getKey("master_key_source") orelse {
            log.debug("master_key_source missing; skipping master key derivation", .{});
            return;
        };

        var derived_count: usize = 0;
        var name_buf: [32]u8 = undefined;
        for (0..master_key_count) |idx| {
            const kek_name = std.fmt.bufPrint(&name_buf, "master_kek_{:0>2}", .{idx}) catch continue;
            const master_kek = self.getKey(kek_name) orelse continue;

            const master_key_name = std.fmt.bufPrint(&name_buf, "master_key_{:0>2}", .{idx}) catch continue;
            if (self.keys.contains(master_key_name)) continue;

            var master_key: [16]u8 = undefined;
            aes.Aes128.initDec(master_kek).decrypt(&master_key, &master_key_source);
            try self.setKey16(master_key_name, master_key);
            derived_count += 1;
        }

        if (derived_count > 0) {
            log.info("Derived {d} master_key entries", .{derived_count});
        }
    }

    fn derivePerGenerationKeys(self: *KeyStore) !void {
        const aes_kek_gen_source = self.getKey("aes_kek_generation_source") orelse {
            log.debug("aes_kek_generation_source missing; skipping per-generation key derivation", .{});
            return;
        };
        const aes_key_gen_source = self.getKey("aes_key_generation_source") orelse {
            log.debug("aes_key_generation_source missing; skipping per-generation key derivation", .{});
            return;
        };

        const has_app_source = self.getKey("key_area_key_application_source");
        const has_ocean_source = self.getKey("key_area_key_ocean_source");
        const has_system_source = self.getKey("key_area_key_system_source");
        const has_title_kek = self.getKey("titlekek_source");
        const has_package2 = self.getKey("package2_key_source");

        var derived_count: usize = 0;
        var name_buf: [64]u8 = undefined;
        for (0..master_key_count) |idx| {
            const master_key_name = std.fmt.bufPrint(&name_buf, "master_key_{:0>2}", .{idx}) catch continue;
            const master_key = self.getKey(master_key_name) orelse continue;

            // Derive key_area_key_application
            if (has_app_source) |app_source| {
                const kaek_name = std.fmt.bufPrint(&name_buf, "key_area_key_application_{x:0>2}", .{idx}) catch continue;
                var kaek: [16]u8 = undefined;
                generateKek(master_key, app_source, &kaek, aes_kek_gen_source, aes_key_gen_source);
                try self.setKey16(kaek_name, kaek);
                derived_count += 1;
            }

            // Derive key_area_key_ocean
            if (has_ocean_source) |ocean_source| {
                const kaek_name = std.fmt.bufPrint(&name_buf, "key_area_key_ocean_{x:0>2}", .{idx}) catch continue;
                var kaek: [16]u8 = undefined;
                generateKek(master_key, ocean_source, &kaek, aes_kek_gen_source, aes_key_gen_source);
                try self.setKey16(kaek_name, kaek);
                derived_count += 1;
            }

            // Derive key_area_key_system
            if (has_system_source) |system_source| {
                const kaek_name = std.fmt.bufPrint(&name_buf, "key_area_key_system_{x:0>2}", .{idx}) catch continue;
                var kaek: [16]u8 = undefined;
                generateKek(master_key, system_source, &kaek, aes_kek_gen_source, aes_key_gen_source);
                try self.setKey16(kaek_name, kaek);
                derived_count += 1;
            }

            // Derive titlekek
            if (has_title_kek) |title_kek_source| {
                const titlekek_name = std.fmt.bufPrint(&name_buf, "titlekek_{:0>2}", .{idx}) catch continue;
                var titlekek: [16]u8 = undefined;
                aes.Aes128.initDec(master_key).decrypt(&titlekek, &title_kek_source);
                try self.setKey16(titlekek_name, titlekek);
                derived_count += 1;
            }

            // Derive package2_key
            if (has_package2) |package2_source| {
                const package2_name = std.fmt.bufPrint(&name_buf, "package2_key_{:0>2}", .{idx}) catch continue;
                var package2_key: [16]u8 = undefined;
                aes.Aes128.initDec(master_key).decrypt(&package2_key, &package2_source);
                try self.setKey16(package2_name, package2_key);
                derived_count += 1;
            }
        }

        if (derived_count > 0) {
            log.info("Derived {d} per-generation keys", .{derived_count});
        }
    }

    fn deriveHeaderKeys(self: *KeyStore) !void {
        const header_key_source = self.getKey256("header_key_source") orelse {
            log.debug("header_key_source missing; skipping header key derivation", .{});
            return;
        };
        const header_kek_source = self.getKey("header_kek_source") orelse {
            log.warn("header_kek_source missing; cannot derive header keys", .{});
            return;
        };
        const aes_kek_gen_source = self.getKey("aes_kek_generation_source") orelse {
            log.warn("aes_kek_generation_source missing; cannot derive header keys", .{});
            return;
        };
        const aes_key_gen_source = self.getKey("aes_key_generation_source") orelse {
            log.warn("aes_key_generation_source missing; cannot derive header keys", .{});
            return;
        };

        var derived_count: usize = 0;
        var name_buf: [32]u8 = undefined;
        for (0..master_key_count) |idx| {
            const master_key_name = std.fmt.bufPrint(&name_buf, "master_key_{:0>2}", .{idx}) catch continue;
            const master_key = self.getKey(master_key_name) orelse continue;

            const header_name = std.fmt.bufPrint(&name_buf, "header_key_{:0>2}", .{idx}) catch continue;

            var kek: [16]u8 = undefined;
            generateKek(master_key, header_kek_source, &kek, aes_kek_gen_source, aes_key_gen_source);

            var block0: [16]u8 = undefined;
            var block1: [16]u8 = undefined;
            @memcpy(block0[0..], header_key_source[0..16]);
            @memcpy(block1[0..], header_key_source[16..32]);

            var out0: [16]u8 = undefined;
            var out1: [16]u8 = undefined;
            aes.Aes128.initDec(kek).decrypt(&out0, &block0);
            aes.Aes128.initDec(kek).decrypt(&out1, &block1);

            var header_key: [32]u8 = undefined;
            @memcpy(header_key[0..16], out0[0..]);
            @memcpy(header_key[16..32], out1[0..]);
            try self.setKey32(header_name, header_key);

            if (idx == 0 and !self.keys_256.contains("header_key")) {
                try self.setKey32("header_key", header_key);
            }

            derived_count += 1;
        }

        if (derived_count > 0) {
            log.info("Derived {d} header_key entries", .{derived_count});
        }
    }

    fn setKey16(self: *KeyStore, name: []const u8, value: [16]u8) !void {
        if (self.keys.getPtr(name)) |ptr| {
            ptr.* = value;
            return;
        }

        const owned_name = try self.allocator.dupe(u8, name);
        errdefer self.allocator.free(owned_name);
        try self.keys.put(owned_name, value);
    }

    fn setKey32(self: *KeyStore, name: []const u8, value: [32]u8) !void {
        if (self.keys_256.getPtr(name)) |ptr| {
            ptr.* = value;
            return;
        }

        const owned_name = try self.allocator.dupe(u8, name);
        errdefer self.allocator.free(owned_name);
        try self.keys_256.put(owned_name, value);
    }

    fn setRaw(self: *KeyStore, name: []const u8, value_owned: []u8) !void {
        if (self.raw.getPtr(name)) |ptr| {
            self.allocator.free(ptr.*);
            ptr.* = value_owned;
            return;
        }

        const owned_name = try self.allocator.dupe(u8, name);
        errdefer self.allocator.free(owned_name);
        try self.raw.put(owned_name, value_owned);
    }
};

fn isAllZero(value: [16]u8) bool {
    return std.mem.allEqual(u8, value[0..], 0);
}

fn calculateAesCmac(out: *[16]u8, key: [16]u8, data: []const u8) void {
    const cipher = aes.Aes128.initEnc(key);
    const zero_block = [_]u8{0} ** block_len;

    var l: [16]u8 = undefined;
    cipher.encrypt(&l, &zero_block);

    var k1 = l;
    cmacDbl(&k1);

    var k2 = k1;
    cmacDbl(&k2);

    const n: usize = if (data.len == 0) 1 else (data.len + block_len - 1) / block_len;
    const last_complete = data.len != 0 and (data.len % block_len == 0);

    var state: [16]u8 = [_]u8{0} ** block_len;

    var offset: usize = 0;
    var buffer: [16]u8 = undefined;
    var block_idx: usize = 0;
    while (block_idx + 1 < n) : (block_idx += 1) {
        @memcpy(buffer[0..], data[offset .. offset + block_len]);
        xorInPlace(&buffer, &state);
        cipher.encrypt(&state, &buffer);
        offset += block_len;
    }

    @memset(&buffer, 0);
    if (last_complete) {
        if (data.len != 0) {
            @memcpy(buffer[0..], data[offset .. offset + block_len]);
        }
        xorInPlace(&buffer, &k1);
    } else {
        if (data.len != 0) {
            const remaining = data.len - offset;
            @memcpy(buffer[0..remaining], data[offset..]);
            buffer[remaining] = 0x80;
        } else {
            buffer[0] = 0x80;
        }
        xorInPlace(&buffer, &k2);
    }

    xorInPlace(&buffer, &state);
    cipher.encrypt(out, &buffer);
}

fn cmacDbl(block: *[16]u8) void {
    const carry = (block.*[0] & 0x80) != 0;
    var prev_carry: u8 = 0;
    for (0..block_len) |idx| {
        const next_carry: u8 = if ((block.*[idx] & 0x80) != 0) 1 else 0;
        const shifted = (@as(u16, block.*[idx]) << 1) & 0xff;
        const with_carry = shifted | @as(u16, prev_carry);
        block.*[idx] = @intCast(with_carry);
        prev_carry = next_carry;
    }
    if (carry) {
        block.*[block_len - 1] ^= cmac_rb;
    }
}

fn xorInPlace(target: *[16]u8, other: *const [16]u8) void {
    for (0..block_len) |idx| {
        target.*[idx] ^= other.*[idx];
    }
}

fn aesCtrXor(key: [16]u8, counter: *[16]u8, input: []const u8, output: []u8) void {
    const cipher = aes.Aes128.initEnc(key);
    var offset: usize = 0;
    while (offset < input.len) {
        var keystream: [16]u8 = undefined;
        cipher.encrypt(&keystream, counter);

        const chunk = @min(block_len, input.len - offset);
        for (0..chunk) |i| {
            output[offset + i] = input[offset + i] ^ keystream[i];
        }

        incrementCounter(counter);
        offset += chunk;
    }
}

fn incrementCounter(counter: *[16]u8) void {
    var i: isize = block_len - 1;
    while (i >= 0) : (i -= 1) {
        const idx: usize = @intCast(i);
        counter.*[idx] +%= 1;
        if (counter.*[idx] != 0) break;
    }
}

fn generateKek(base_key: [16]u8, src: [16]u8, dest: *[16]u8, kek_seed: [16]u8, key_seed: [16]u8) void {
    var step1: [16]u8 = undefined;
    var step2: [16]u8 = undefined;
    aes.Aes128.initDec(base_key).decrypt(&step1, &kek_seed);
    aes.Aes128.initDec(step1).decrypt(&step2, &src);
    if (isAllZero(key_seed)) {
        dest.* = step2;
    } else {
        var local_seed = key_seed;
        aes.Aes128.initDec(step2).decrypt(dest, &local_seed);
    }
}

test "header key derivation matches known master_key_00" {
    const expected_hex = "aeaab1ca08adf9bef12991f369e3c567d6881e4e4a6a47a51f6e4877062d542d";
    const header_key_source_hex = "5a3ed84fdec0d82631f7e25d197bf5d01c9b7bfaf628183d71f64d73f150b9d2";
    const header_kek_source_hex = "1f12913a4acbf00d4cde3af6d523882a";
    const master_key_hex = "c2caaff089b9aed55694876055271c7d";
    const aes_kek_gen_source_hex = "4d870986c45d20722fba1053da92e8a9";
    const aes_key_gen_source_hex = "89615ee05c31b6805fe58f3da24f7aa8";

    const allocator = std.testing.allocator;
    var keystore = KeyStore.init(allocator);
    defer keystore.deinit();

    var expected: [32]u8 = undefined;
    _ = try std.fmt.hexToBytes(&expected, expected_hex);

    var header_key_source: [32]u8 = undefined;
    _ = try std.fmt.hexToBytes(&header_key_source, header_key_source_hex);
    try keystore.setKey32("header_key_source", header_key_source);

    var header_kek_source: [16]u8 = undefined;
    _ = try std.fmt.hexToBytes(&header_kek_source, header_kek_source_hex);
    try keystore.setKey16("header_kek_source", header_kek_source);

    var master_key: [16]u8 = undefined;
    _ = try std.fmt.hexToBytes(&master_key, master_key_hex);
    try keystore.setKey16("master_key_00", master_key);

    var aes_kek_gen_source: [16]u8 = undefined;
    _ = try std.fmt.hexToBytes(&aes_kek_gen_source, aes_kek_gen_source_hex);
    try keystore.setKey16("aes_kek_generation_source", aes_kek_gen_source);

    var aes_key_gen_source: [16]u8 = undefined;
    _ = try std.fmt.hexToBytes(&aes_key_gen_source, aes_key_gen_source_hex);
    try keystore.setKey16("aes_key_generation_source", aes_key_gen_source);

    try keystore.populateDerivedKeys();

    const derived = keystore.getKey256("header_key_00") orelse return error.MissingHeaderKey;
    try std.testing.expectEqualSlices(u8, expected[0..], derived[0..]);
}
