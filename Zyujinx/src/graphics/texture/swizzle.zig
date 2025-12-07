const std = @import("std");
const format = @import("format.zig");

// Block linear constants (from Tegra X1 TRM)
pub const GOB_WIDTH: u32 = 64;
pub const GOB_HEIGHT: u32 = 8;
pub const GOB_SIZE: u32 = GOB_WIDTH * GOB_HEIGHT;
pub const GOB_STRIDE: u32 = 64;

pub const BlockLinearLayout = struct {
    tex_bpp: u32,
    bh_mask: u32,
    bd_mask: u32,
    bh_shift: u5,
    bd_shift: u5,
    bpp_shift: u5,
    x_shift: u5,
    rob_size: u32,
    slice_size: u32,

    pub fn init(
        width: u32,
        height: u32,
        gob_blocks_y: u32,
        gob_blocks_z: u32,
        bpp: u32,
    ) BlockLinearLayout {
        const bpp_shift: u5 = @intCast(std.math.log2_int(u32, bpp));
        const bh_shift: u5 = @intCast(std.math.log2_int(u32, gob_blocks_y));
        const bd_shift: u5 = @intCast(std.math.log2_int(u32, gob_blocks_z));
        const x_shift: u5 = @intCast(std.math.log2_int(u32, GOB_SIZE * gob_blocks_y * gob_blocks_z));

        const width_in_gobs = divRoundUp(width * bpp, GOB_STRIDE);
        const rob_size = GOB_SIZE * gob_blocks_y * gob_blocks_z * width_in_gobs;
        const slice_size = divRoundUp(height, gob_blocks_y * GOB_HEIGHT) * rob_size;

        return .{
            .tex_bpp = bpp,
            .bh_mask = gob_blocks_y - 1,
            .bd_mask = gob_blocks_z - 1,
            .bh_shift = bh_shift,
            .bd_shift = bd_shift,
            .bpp_shift = bpp_shift,
            .x_shift = x_shift,
            .rob_size = rob_size,
            .slice_size = slice_size,
        };
    }

    pub fn getOffset(self: *const BlockLinearLayout, x: u32, y: u32, z: u32) u32 {
        return self.getOffsetWithLineOffset(x << self.bpp_shift, y, z);
    }

    pub fn getOffsetWithLineOffset(self: *const BlockLinearLayout, x: u32, y: u32, z: u32) u32 {
        const yh = y / GOB_HEIGHT;

        var offset = (z >> self.bd_shift) * self.slice_size + (yh >> self.bh_shift) * self.rob_size;

        offset += (x / GOB_STRIDE) << self.x_shift;
        offset += (yh & self.bh_mask) * GOB_SIZE;
        offset += ((z & self.bd_mask) * GOB_SIZE) << self.bh_shift;
        offset += ((x & 0x3f) >> 5) << 8;
        offset += ((y & 0x07) >> 1) << 6;
        offset += ((x & 0x1f) >> 4) << 5;
        offset += ((y & 0x01) >> 0) << 4;
        offset += ((x & 0x0f) >> 0) << 0;

        return offset;
    }
};

fn divRoundUp(a: u32, b: u32) u32 {
    return (a + b - 1) / b;
}

pub fn swizzleLinearToBlockLinear(
    linear_data: []const u8,
    output: []u8,
    width: u32,
    height: u32,
    depth: u32,
    gob_blocks_y: u32,
    gob_blocks_z: u32,
    bytes_per_pixel: u32,
) void {
    const layout = BlockLinearLayout.init(width, height, gob_blocks_y, gob_blocks_z, bytes_per_pixel);

    for (0..depth) |z| {
        for (0..height) |y| {
            for (0..width) |x| {
                const linear_offset = ((z * height + y) * width + x) * bytes_per_pixel;
                const swizzled_offset = layout.getOffset(
                    @intCast(x),
                    @intCast(y),
                    @intCast(z),
                );

                for (0..bytes_per_pixel) |b| {
                    if (linear_offset + b < linear_data.len and swizzled_offset + b < output.len) {
                        output[swizzled_offset + b] = linear_data[linear_offset + b];
                    }
                }
            }
        }
    }
}

pub fn swizzleBlockLinearToLinear(
    swizzled_data: []const u8,
    output: []u8,
    width: u32,
    height: u32,
    depth: u32,
    gob_blocks_y: u32,
    gob_blocks_z: u32,
    bytes_per_pixel: u32,
) void {
    const layout = BlockLinearLayout.init(width, height, gob_blocks_y, gob_blocks_z, bytes_per_pixel);

    for (0..depth) |z| {
        for (0..height) |y| {
            for (0..width) |x| {
                const linear_offset = ((z * height + y) * width + x) * bytes_per_pixel;
                const swizzled_offset = layout.getOffset(
                    @intCast(x),
                    @intCast(y),
                    @intCast(z),
                );

                for (0..bytes_per_pixel) |b| {
                    if (swizzled_offset + b < swizzled_data.len and linear_offset + b < output.len) {
                        output[linear_offset + b] = swizzled_data[swizzled_offset + b];
                    }
                }
            }
        }
    }
}

// Optimized version for common cases (2D textures)
pub fn swizzleBlockLinearToLinear2D(
    swizzled_data: []const u8,
    output: []u8,
    width: u32,
    height: u32,
    gob_blocks_y: u32,
    bytes_per_pixel: u32,
) void {
    swizzleBlockLinearToLinear(
        swizzled_data,
        output,
        width,
        height,
        1,
        gob_blocks_y,
        1,
        bytes_per_pixel,
    );
}

pub fn swizzleLinearToBlockLinear2D(
    linear_data: []const u8,
    output: []u8,
    width: u32,
    height: u32,
    gob_blocks_y: u32,
    bytes_per_pixel: u32,
) void {
    swizzleLinearToBlockLinear(
        linear_data,
        output,
        width,
        height,
        1,
        gob_blocks_y,
        1,
        bytes_per_pixel,
    );
}

// Calculate the size needed for block linear storage
pub fn calculateBlockLinearSize(
    width: u32,
    height: u32,
    depth: u32,
    gob_blocks_y: u32,
    gob_blocks_z: u32,
    bytes_per_pixel: u32,
) u32 {
    const layout = BlockLinearLayout.init(width, height, gob_blocks_y, gob_blocks_z, bytes_per_pixel);
    return layout.slice_size * depth;
}

// Calculate required GOB blocks in Y for a given height
pub fn calculateGobBlocksInY(height: u32) u32 {
    const height_in_gobs = divRoundUp(height, GOB_HEIGHT);
    
    // Round up to next power of 2
    var blocks: u32 = 1;
    while (blocks < height_in_gobs) {
        blocks *= 2;
    }
    
    // Clamp to maximum
    return @min(blocks, 32);
}

// Morton order (Z-order curve) swizzling for smaller textures
pub fn mortonEncode(x: u32, y: u32) u32 {
    var result: u32 = 0;
    var bit: u5 = 0;
    
    while (bit < 16) : (bit += 1) {
        result |= ((x >> bit) & 1) << (2 * bit);
        result |= ((y >> bit) & 1) << (2 * bit + 1);
    }
    
    return result;
}

pub fn mortonDecode(morton: u32) struct { x: u32, y: u32 } {
    var x: u32 = 0;
    var y: u32 = 0;
    var bit: u5 = 0;
    
    while (bit < 16) : (bit += 1) {
        x |= ((morton >> (2 * bit)) & 1) << bit;
        y |= ((morton >> (2 * bit + 1)) & 1) << bit;
    }
    
    return .{ .x = x, .y = y };
}
