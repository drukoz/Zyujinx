// Ryujinx.Common.Utilities.BitUtils equivalent
// Bit manipulation, alignment, and packing utilities

const std = @import("std");

/// Align a value up to the specified size (must be power of 2)
pub fn alignUp(comptime T: type, value: T, size: T) T {
    return (value + (size - 1)) & ~(size - 1);
}

/// Align a value down to the specified size (must be power of 2)
pub fn alignDown(comptime T: type, value: T, size: T) T {
    return value & ~(size - 1);
}

/// Divide and round up
pub fn divRoundUp(comptime T: type, value: T, dividend: T) T {
    return (value + (dividend - 1)) / dividend;
}

/// Round down to nearest power of 2
pub fn pow2RoundDown(value: i32) i32 {
    if (std.math.isPowerOfTwo(value)) {
        return value;
    }
    return pow2RoundUp(value) >> 1;
}

/// Round up to nearest power of 2
pub fn pow2RoundUp(value: i32) i32 {
    var v = value;
    v -= 1;
    v |= v >> 1;
    v |= v >> 2;
    v |= v >> 4;
    v |= v >> 8;
    v |= v >> 16;
    v += 1;
    return v;
}

/// Reverse the bits in a 64-bit value
pub fn reverseBits64(value: u64) u64 {
    var v = value;
    v = ((v & 0xaaaaaaaaaaaaaaaa) >> 1) | ((v & 0x5555555555555555) << 1);
    v = ((v & 0xcccccccccccccccc) >> 2) | ((v & 0x3333333333333333) << 2);
    v = ((v & 0xf0f0f0f0f0f0f0f0) >> 4) | ((v & 0x0f0f0f0f0f0f0f0f) << 4);
    v = ((v & 0xff00ff00ff00ff00) >> 8) | ((v & 0x00ff00ff00ff00ff) << 8);
    v = ((v & 0xffff0000ffff0000) >> 16) | ((v & 0x0000ffff0000ffff) << 16);
    return (v >> 32) | (v << 32);
}

/// Pack multiple bit fields into a u64
pub fn packBitFields(values: []const u32, bit_fields: []const u8) u64 {
    std.debug.assert(values.len == bit_fields.len);

    var result: u64 = values[0];
    var i: usize = 1;
    while (i < values.len) : (i += 1) {
        result <<= @intCast(bit_fields[i]);
        result += values[i];
    }
    return result;
}

/// Unpack bit fields from a u64
pub fn unpackBitFields(allocator: std.mem.Allocator, packed_value: u64, bit_fields: []const u8) ![]u32 {
    const fields = bit_fields.len;
    var result = try allocator.alloc(u32, fields);

    var cur_pos: u32 = 0;
    var f: usize = fields;
    while (f > 0) {
        f -= 1;
        const last_end = cur_pos;
        cur_pos += bit_fields[f];
        const left_shift: u6 = @intCast(64 - cur_pos);
        const right_shift: u6 = @intCast(left_shift + last_end);
        result[f] = @intCast((packed_value << left_shift) >> right_shift);
    }

    return result;
}

/// Extract bits from a value
pub fn extractBits(comptime T: type, value: T, start: u32, count: u32) T {
    const mask = (@as(T, 1) << @intCast(count)) - 1;
    return (value >> @intCast(start)) & mask;
}

/// Insert bits into a value
pub fn insertBits(comptime T: type, target: T, value: T, start: u32, count: u32) T {
    const mask = (@as(T, 1) << @intCast(count)) - 1;
    const clear_mask = ~(mask << @intCast(start));
    return (target & clear_mask) | ((value & mask) << @intCast(start));
}

test "alignUp" {
    try std.testing.expectEqual(@as(u64, 16), alignUp(u64, 9, 16));
    try std.testing.expectEqual(@as(u64, 16), alignUp(u64, 16, 16));
    try std.testing.expectEqual(@as(u64, 32), alignUp(u64, 17, 16));
}

test "alignDown" {
    try std.testing.expectEqual(@as(u64, 0), alignDown(u64, 9, 16));
    try std.testing.expectEqual(@as(u64, 16), alignDown(u64, 16, 16));
    try std.testing.expectEqual(@as(u64, 16), alignDown(u64, 31, 16));
}

test "pow2RoundUp" {
    try std.testing.expectEqual(@as(i32, 16), pow2RoundUp(9));
    try std.testing.expectEqual(@as(i32, 16), pow2RoundUp(16));
    try std.testing.expectEqual(@as(i32, 32), pow2RoundUp(17));
}

test "reverseBits64" {
    try std.testing.expectEqual(@as(u64, 0x8000000000000000), reverseBits64(1));
    try std.testing.expectEqual(@as(u64, 0x0000000000000001), reverseBits64(0x8000000000000000));
}
