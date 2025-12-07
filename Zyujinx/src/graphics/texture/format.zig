const std = @import("std");

pub const PixelFormat = enum {
    // 8-bit formats
    r8_unorm,
    r8_snorm,
    r8_uint,
    r8_sint,

    // 16-bit formats
    r16_float,
    r16_unorm,
    r16_snorm,
    r16_uint,
    r16_sint,
    r4g4_unorm,
    r5g6b5_unorm,
    r5g5b5a1_unorm,
    r4g4b4a4_unorm,

    // 32-bit formats
    r32_float,
    r32_uint,
    r32_sint,
    r8g8_unorm,
    r8g8_snorm,
    r8g8_uint,
    r8g8_sint,

    // 64-bit formats
    r16g16_float,
    r16g16_unorm,
    r16g16_snorm,
    r16g16_uint,
    r16g16_sint,
    r32g32_float,
    r32g32_uint,
    r32g32_sint,

    // 96-bit formats
    r32g32b32_float,
    r32g32b32_uint,
    r32g32b32_sint,

    // 128-bit formats
    r8g8b8a8_unorm,
    r8g8b8a8_snorm,
    r8g8b8a8_uint,
    r8g8b8a8_sint,
    r8g8b8a8_srgb,
    b8g8r8a8_unorm,
    b8g8r8a8_srgb,
    r16g16b16a16_float,
    r16g16b16a16_unorm,
    r16g16b16a16_snorm,
    r16g16b16a16_uint,
    r16g16b16a16_sint,
    r32g32b32a32_float,
    r32g32b32a32_uint,
    r32g32b32a32_sint,

    // Special formats
    rgb10_a2_unorm,
    rgb10_a2_uint,
    rg11_b10_float,
    d16_unorm,
    d32_float,
    d24_unorm_s8_uint,
    d32_float_s8_uint,

    // Compressed formats
    bc1_rgba_unorm,
    bc1_rgba_srgb,
    bc2_rgba_unorm,
    bc2_rgba_srgb,
    bc3_rgba_unorm,
    bc3_rgba_srgb,
    bc4_r_unorm,
    bc4_r_snorm,
    bc5_rg_unorm,
    bc5_rg_snorm,
    bc6h_rgb_ufloat,
    bc6h_rgb_sfloat,
    bc7_rgba_unorm,
    bc7_rgba_srgb,
    astc_4x4_unorm,
    astc_4x4_srgb,
    astc_5x4_unorm,
    astc_5x4_srgb,
    astc_5x5_unorm,
    astc_5x5_srgb,
    astc_6x5_unorm,
    astc_6x5_srgb,
    astc_6x6_unorm,
    astc_6x6_srgb,
    astc_8x5_unorm,
    astc_8x5_srgb,
    astc_8x6_unorm,
    astc_8x6_srgb,
    astc_8x8_unorm,
    astc_8x8_srgb,
    astc_10x5_unorm,
    astc_10x5_srgb,
    astc_10x6_unorm,
    astc_10x6_srgb,
    astc_10x8_unorm,
    astc_10x8_srgb,
    astc_10x10_unorm,
    astc_10x10_srgb,
    astc_12x10_unorm,
    astc_12x10_srgb,
    astc_12x12_unorm,
    astc_12x12_srgb,

    pub fn getBytesPerPixel(self: PixelFormat) u32 {
        return switch (self) {
            .r8_unorm, .r8_snorm, .r8_uint, .r8_sint => 1,
            .r16_float, .r16_unorm, .r16_snorm, .r16_uint, .r16_sint, .r4g4_unorm, .r5g6b5_unorm, .r5g5b5a1_unorm, .r4g4b4a4_unorm => 2,
            .r32_float, .r32_uint, .r32_sint, .r8g8_unorm, .r8g8_snorm, .r8g8_uint, .r8g8_sint => 4,
            .r16g16_float, .r16g16_unorm, .r16g16_snorm, .r16g16_uint, .r16g16_sint, .r32g32_float, .r32g32_uint, .r32g32_sint => 8,
            .r32g32b32_float, .r32g32b32_uint, .r32g32b32_sint => 12,
            .r8g8b8a8_unorm, .r8g8b8a8_snorm, .r8g8b8a8_uint, .r8g8b8a8_sint, .r8g8b8a8_srgb, .b8g8r8a8_unorm, .b8g8r8a8_srgb, .rgb10_a2_unorm, .rgb10_a2_uint, .rg11_b10_float, .d16_unorm, .d32_float, .d24_unorm_s8_uint, .d32_float_s8_uint => 4,
            .r16g16b16a16_float, .r16g16b16a16_unorm, .r16g16b16a16_snorm, .r16g16b16a16_uint, .r16g16b16a16_sint => 8,
            .r32g32b32a32_float, .r32g32b32a32_uint, .r32g32b32a32_sint => 16,
            else => 0, // Compressed formats don't have bytes per pixel
        };
    }

    pub fn isCompressed(self: PixelFormat) bool {
        return switch (self) {
            .bc1_rgba_unorm, .bc1_rgba_srgb, .bc2_rgba_unorm, .bc2_rgba_srgb, .bc3_rgba_unorm, .bc3_rgba_srgb, .bc4_r_unorm, .bc4_r_snorm, .bc5_rg_unorm, .bc5_rg_snorm, .bc6h_rgb_ufloat, .bc6h_rgb_sfloat, .bc7_rgba_unorm, .bc7_rgba_srgb, .astc_4x4_unorm, .astc_4x4_srgb, .astc_5x4_unorm, .astc_5x4_srgb, .astc_5x5_unorm, .astc_5x5_srgb, .astc_6x5_unorm, .astc_6x5_srgb, .astc_6x6_unorm, .astc_6x6_srgb, .astc_8x5_unorm, .astc_8x5_srgb, .astc_8x6_unorm, .astc_8x6_srgb, .astc_8x8_unorm, .astc_8x8_srgb, .astc_10x5_unorm, .astc_10x5_srgb, .astc_10x6_unorm, .astc_10x6_srgb, .astc_10x8_unorm, .astc_10x8_srgb, .astc_10x10_unorm, .astc_10x10_srgb, .astc_12x10_unorm, .astc_12x10_srgb, .astc_12x12_unorm, .astc_12x12_srgb => true,
            else => false,
        };
    }

    pub fn getBlockSize(self: PixelFormat) struct { width: u32, height: u32 } {
        return switch (self) {
            .bc1_rgba_unorm, .bc1_rgba_srgb, .bc2_rgba_unorm, .bc2_rgba_srgb, .bc3_rgba_unorm, .bc3_rgba_srgb, .bc4_r_unorm, .bc4_r_snorm, .bc5_rg_unorm, .bc5_rg_snorm, .bc6h_rgb_ufloat, .bc6h_rgb_sfloat, .bc7_rgba_unorm, .bc7_rgba_srgb => .{ .width = 4, .height = 4 },
            .astc_4x4_unorm, .astc_4x4_srgb => .{ .width = 4, .height = 4 },
            .astc_5x4_unorm, .astc_5x4_srgb => .{ .width = 5, .height = 4 },
            .astc_5x5_unorm, .astc_5x5_srgb => .{ .width = 5, .height = 5 },
            .astc_6x5_unorm, .astc_6x5_srgb => .{ .width = 6, .height = 5 },
            .astc_6x6_unorm, .astc_6x6_srgb => .{ .width = 6, .height = 6 },
            .astc_8x5_unorm, .astc_8x5_srgb => .{ .width = 8, .height = 5 },
            .astc_8x6_unorm, .astc_8x6_srgb => .{ .width = 8, .height = 6 },
            .astc_8x8_unorm, .astc_8x8_srgb => .{ .width = 8, .height = 8 },
            .astc_10x5_unorm, .astc_10x5_srgb => .{ .width = 10, .height = 5 },
            .astc_10x6_unorm, .astc_10x6_srgb => .{ .width = 10, .height = 6 },
            .astc_10x8_unorm, .astc_10x8_srgb => .{ .width = 10, .height = 8 },
            .astc_10x10_unorm, .astc_10x10_srgb => .{ .width = 10, .height = 10 },
            .astc_12x10_unorm, .astc_12x10_srgb => .{ .width = 12, .height = 10 },
            .astc_12x12_unorm, .astc_12x12_srgb => .{ .width = 12, .height = 12 },
            else => .{ .width = 1, .height = 1 },
        };
    }

    pub fn getBlockWidth(self: PixelFormat) u32 {
        return self.getBlockSize().width;
    }

    pub fn getBlockHeight(self: PixelFormat) u32 {
        return self.getBlockSize().height;
    }

    pub fn getBlockDataSize(self: PixelFormat) u32 {
        return switch (self) {
            .bc1_rgba_unorm, .bc1_rgba_srgb, .bc4_r_unorm, .bc4_r_snorm => 8,
            .bc2_rgba_unorm, .bc2_rgba_srgb, .bc3_rgba_unorm, .bc3_rgba_srgb, .bc5_rg_unorm, .bc5_rg_snorm, .bc6h_rgb_ufloat, .bc6h_rgb_sfloat, .bc7_rgba_unorm, .bc7_rgba_srgb => 16,
            .astc_4x4_unorm, .astc_4x4_srgb, .astc_5x4_unorm, .astc_5x4_srgb, .astc_5x5_unorm, .astc_5x5_srgb, .astc_6x5_unorm, .astc_6x5_srgb, .astc_6x6_unorm, .astc_6x6_srgb, .astc_8x5_unorm, .astc_8x5_srgb, .astc_8x6_unorm, .astc_8x6_srgb, .astc_8x8_unorm, .astc_8x8_srgb, .astc_10x5_unorm, .astc_10x5_srgb, .astc_10x6_unorm, .astc_10x6_srgb, .astc_10x8_unorm, .astc_10x8_srgb, .astc_10x10_unorm, .astc_10x10_srgb, .astc_12x10_unorm, .astc_12x10_srgb, .astc_12x12_unorm, .astc_12x12_srgb => 16,
            else => 0,
        };
    }
};

pub const Region = struct {
    offset: usize,
    size: usize,

    pub fn init(off: usize, sz: usize) Region {
        return .{ .offset = off, .size = sz };
    }
};

pub const SizeInfo = struct {
    mip_offsets: []const usize,
    all_offsets: []const usize,
    slice_sizes: []const usize,
    level_sizes: []const usize,
    depth: u32,
    levels: u32,
    layer_size: usize,
    total_size: usize,
    is_3d: bool,

    pub fn init(allocator: std.mem.Allocator, size: usize) !SizeInfo {
        const mip_offsets = try allocator.alloc(usize, 1);
        mip_offsets[0] = 0;
        const all_offsets = try allocator.alloc(usize, 1);
        all_offsets[0] = 0;
        const slice_sizes = try allocator.alloc(usize, 1);
        slice_sizes[0] = size;
        const level_sizes = try allocator.alloc(usize, 1);
        level_sizes[0] = size;

        return .{
            .mip_offsets = mip_offsets,
            .all_offsets = all_offsets,
            .slice_sizes = slice_sizes,
            .level_sizes = level_sizes,
            .depth = 1,
            .levels = 1,
            .layer_size = size,
            .total_size = size,
            .is_3d = false,
        };
    }

    pub fn deinit(self: *SizeInfo, allocator: std.mem.Allocator) void {
        allocator.free(self.mip_offsets);
        allocator.free(self.all_offsets);
        allocator.free(self.slice_sizes);
        allocator.free(self.level_sizes);
    }

    pub fn getMipOffset(self: *const SizeInfo, level: u32) !usize {
        if (level >= self.mip_offsets.len) return error.InvalidMipLevel;
        return self.mip_offsets[level];
    }

    pub fn findView(self: *const SizeInfo, offset: usize) ?struct { first_layer: u32, first_level: u32 } {
        const index = std.sort.binarySearch(usize, offset, self.all_offsets, {}, orderUsize) orelse return null;

        if (self.is_3d) {
            var first_layer: u32 = @intCast(index);
            var first_level: u32 = 0;
            var level_depth = self.depth;

            while (first_layer >= level_depth) {
                first_layer -= level_depth;
                first_level += 1;
                level_depth = @max(level_depth >> 1, 1);
            }

            return .{ .first_layer = first_layer, .first_level = first_level };
        } else {
            const first_layer: u32 = @intCast(index / self.levels);
            const first_level: u32 = @intCast(index - (first_layer * self.levels));
            return .{ .first_layer = first_layer, .first_level = first_level };
        }
    }

    fn orderUsize(_: void, key: usize, mid_item: usize) std.math.Order {
        return std.math.order(key, mid_item);
    }
};

pub fn calculateTextureSize(
    width: u32,
    height: u32,
    depth: u32,
    levels: u32,
    format: PixelFormat,
) usize {
    var total_size: usize = 0;
    var mip_width = width;
    var mip_height = height;
    var mip_depth = depth;

    for (0..levels) |_| {
        const level_size = calculateLevelSize(mip_width, mip_height, mip_depth, format);
        total_size += level_size;

        mip_width = @max(mip_width / 2, 1);
        mip_height = @max(mip_height / 2, 1);
        mip_depth = @max(mip_depth / 2, 1);
    }

    return total_size;
}

pub fn calculateLevelSize(
    width: u32,
    height: u32,
    depth: u32,
    format: PixelFormat,
) usize {
    if (format.isCompressed()) {
        const block = format.getBlockSize();
        const blocks_x = (width + block.width - 1) / block.width;
        const blocks_y = (height + block.height - 1) / block.height;

        const block_bytes = switch (format) {
            .bc1_rgba_unorm, .bc1_rgba_srgb, .bc4_r_unorm, .bc4_r_snorm => 8,
            else => 16,
        };

        return blocks_x * blocks_y * depth * block_bytes;
    } else {
        return width * height * depth * format.getBytesPerPixel();
    }
}
