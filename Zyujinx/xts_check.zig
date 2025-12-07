const std = @import("std");
const crypto = std.crypto;
const aes = crypto.core.aes;

const AesXtsContext = struct {
    cipher1_dec: aes.AesDecryptCtx(aes.Aes128),
    cipher2_enc: aes.AesEncryptCtx(aes.Aes128),

    pub fn init(key: [32]u8) AesXtsContext {
        var key1: [16]u8 = undefined;
        var key2: [16]u8 = undefined;
        @memcpy(&key1, key[0..16]);
        @memcpy(&key2, key[16..32]);

        return .{
            .cipher1_dec = aes.Aes128.initDec(key1),
            .cipher2_enc = aes.Aes128.initEnc(key2),
        };
    }

    pub fn decryptSector(self: *const AesXtsContext, data: []u8, sector_index: u64) void {
        if (data.len % 16 != 0) return;

        var tweak: [16]u8 = undefined;
        std.mem.writeInt(u64, tweak[0..8], sector_index, .little);
        @memset(tweak[8..], 0);

        var T: [16]u8 = undefined;
        self.cipher2_enc.encrypt(&T, &tweak);

        var i: usize = 0;
        while (i < data.len) : (i += 16) {
            var block: [16]u8 = undefined;
            @memcpy(&block, data[i .. i + 16]);

            for (0..16) |j| {
                block[j] ^= T[j];
            }

            var processed: [16]u8 = undefined;
            self.cipher1_dec.decrypt(&processed, &block);

            for (0..16) |j| {
                processed[j] ^= T[j];
            }

            @memcpy(data[i .. i + 16], &processed);

            galoisMultiply(&T);
        }
    }
};

fn galoisMultiply(block: *[16]u8) void {
    var carry: u8 = 0;
    for (0..16) |i| {
        const next_carry = (block[i] >> 7) & 1;
        block[i] = (block[i] << 1) | carry;
        carry = next_carry;
    }

    if (carry != 0) {
        block[0] ^= 0x87;
    }
}

pub fn main() !void {
    var key: [32]u8 = undefined;
    for (&key, 0..) |*b, i| {
        b.* = @as(u8, @intCast(i));
    }

    const allocator = std.heap.page_allocator;

    const cipher_data = try std.fs.cwd().readFileAlloc(allocator, "cipher_sector1.bin", std.math.maxInt(usize));
    defer allocator.free(cipher_data);

    var ctx = AesXtsContext.init(key);
    ctx.decryptSector(cipher_data, 1);

    const expected = try std.fs.cwd().readFileAlloc(allocator, "plain_sector.bin", std.math.maxInt(usize));
    defer allocator.free(expected);

    if (!std.mem.eql(u8, cipher_data, expected)) {
        std.log.err("Decryption mismatch", .{});
        std.debug.print("first mismatch at index {d}\n", .{std.mem.indexOfDiff(u8, cipher_data, expected).?});
        return error.Mismatch;
    }

    std.log.info("Decryption matches expected", .{});
}
