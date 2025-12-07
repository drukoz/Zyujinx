const std = @import("std");

pub const AesXtsContext = struct {
    const Self = @This();

    key1: [16]u8,
    key2: [16]u8,

    pub fn init(key: [32]u8) Self {
        var self: Self = undefined;
        @memcpy(&self.key1, key[0..16]);
        @memcpy(&self.key2, key[16..32]);
        return self;
    }

    pub fn decryptSector(self: *const Self, data: []u8, sector_index: u64) void {
        std.debug.assert(data.len % 16 == 0);

        const cipher_data = std.crypto.core.aes.Aes128.initDec(self.key1);
        const cipher_tweak = std.crypto.core.aes.Aes128.initEnc(self.key2);

        var tweak: [16]u8 = undefined;
        fillTweak(&tweak, sector_index);

        var T: [16]u8 = undefined;
        cipher_tweak.encrypt(&T, &tweak);

        var offset: usize = 0;
        while (offset < data.len) : (offset += 16) {
            var block: [16]u8 = undefined;
            @memcpy(&block, data[offset .. offset + 16]);

            for (0..16) |i| {
                block[i] ^= T[i];
            }

            var processed: [16]u8 = undefined;
            cipher_data.decrypt(&processed, &block);

            for (0..16) |i| {
                processed[i] ^= T[i];
            }

            @memcpy(data[offset .. offset + 16], &processed);

            galoisMultiply(&T);
        }
    }
};

fn fillTweak(tweak: *[16]u8, sector_index: u64) void {
    // LibHac uses big-endian sector index (fills from MSB down)
    @memset(tweak, 0);
    std.mem.writeInt(u64, tweak[8..16], sector_index, .big);
}

fn galoisMultiply(T: *[16]u8) void {
    // GF(2^128) multiply by x using LibHac semantics:
    // Treat buffer as two u64 values in little-endian
    const lo = std.mem.readInt(u64, T[0..8], .little);
    const hi = std.mem.readInt(u64, T[8..16], .little);
    
    // Extract carry from MSB of high u64
    const carry = @as(u64, @intCast((hi >> 63) & 1));
    
    // Shift left: hi gets carry from lo, lo shifts and conditionally XORs reduction
    const new_hi = (hi << 1) | (lo >> 63);
    const new_lo = (lo << 1) ^ (carry * 0x87);
    
    std.mem.writeInt(u64, T[0..8], new_lo, .little);
    std.mem.writeInt(u64, T[8..16], new_hi, .little);
}

pub fn xtsTestKey() [32]u8 {
    return [_]u8{
        0x00, 0x01, 0x02, 0x03, 0x04, 0x05, 0x06, 0x07, 0x08, 0x09, 0x0A, 0x0B, 0x0C, 0x0D, 0x0E, 0x0F,
        0x10, 0x11, 0x12, 0x13, 0x14, 0x15, 0x16, 0x17, 0x18, 0x19, 0x1A, 0x1B, 0x1C, 0x1D, 0x1E, 0x1F,
    };
}

pub fn fillSequential(data: []u8) void {
    for (0..data.len) |i| {
        data[i] = @intCast(i & 0xFF);
    }
}

pub fn xtsEncryptForTest(key: [32]u8, data: []u8, sector_index: u64) void {
    std.debug.assert(data.len % 16 == 0);

    var key1: [16]u8 = undefined;
    var key2: [16]u8 = undefined;
    @memcpy(&key1, key[0..16]);
    @memcpy(&key2, key[16..32]);

    const cipher_data = std.crypto.core.aes.Aes128.initEnc(key1);
    const cipher_tweak = std.crypto.core.aes.Aes128.initEnc(key2);

    var tweak: [16]u8 = undefined;
    fillTweak(&tweak, sector_index);

    var T: [16]u8 = undefined;
    cipher_tweak.encrypt(&T, &tweak);

    var offset: usize = 0;
    while (offset < data.len) : (offset += 16) {
        var block: [16]u8 = undefined;
        @memcpy(&block, data[offset .. offset + 16]);

        for (0..16) |i| {
            block[i] ^= T[i];
        }

        var processed: [16]u8 = undefined;
        cipher_data.encrypt(&processed, &block);

        for (0..16) |i| {
            processed[i] ^= T[i];
        }

        @memcpy(data[offset .. offset + 16], &processed);

        galoisMultiply(&T);
    }
}

test "galoisMultiply matches GF(2^128) reference" {
    var tweak = [_]u8{
        0x00, 0x11, 0x22, 0x33, 0x44, 0x55, 0x66, 0x77,
        0x88, 0x99, 0xAA, 0xBB, 0xCC, 0xDD, 0xEE, 0xFF,
    };

    var actual = tweak;
    galoisMultiply(&actual);

    var value = std.mem.readInt(u128, tweak[0..], .little);
    const top_bit = ((value >> 127) & 1) == 1;
    value = value << 1;
    if (top_bit) {
        value ^= 0x87;
    }

    var expected: [16]u8 = undefined;
    std.mem.writeInt(u128, expected[0..], value, .little);

    try std.testing.expectEqualSlices(u8, expected[0..], actual[0..]);
}
