const std = @import("std");
const format = @import("format.zig");

// BC1 (DXT1) decompression
pub fn decompressBC1Block(block: []const u8, output: []u8, x: u32, y: u32, width: u32) void {
    std.debug.assert(block.len >= 8);

    const color0 = (@as(u16, block[1]) << 8) | block[0];
    const color1 = (@as(u16, block[3]) << 8) | block[2];

    var colors: [4][4]u8 = undefined;

    // Decode color 0
    colors[0][0] = @intCast(((color0 >> 11) & 0x1F) * 255 / 31);
    colors[0][1] = @intCast(((color0 >> 5) & 0x3F) * 255 / 63);
    colors[0][2] = @intCast((color0 & 0x1F) * 255 / 31);
    colors[0][3] = 255;

    // Decode color 1
    colors[1][0] = @intCast(((color1 >> 11) & 0x1F) * 255 / 31);
    colors[1][1] = @intCast(((color1 >> 5) & 0x3F) * 255 / 63);
    colors[1][2] = @intCast((color1 & 0x1F) * 255 / 31);
    colors[1][3] = 255;

    // Interpolate colors
    if (color0 > color1) {
        // Four-color mode
        for (0..3) |i| {
            colors[2][i] = @intCast((2 * @as(u32, colors[0][i]) + colors[1][i]) / 3);
            colors[3][i] = @intCast((colors[0][i] + 2 * @as(u32, colors[1][i])) / 3);
        }
        colors[2][3] = 255;
        colors[3][3] = 255;
    } else {
        // Three-color mode with transparent
        for (0..3) |i| {
            colors[2][i] = @intCast((colors[0][i] + colors[1][i]) / 2);
        }
        colors[2][3] = 255;
        colors[3][0] = 0;
        colors[3][1] = 0;
        colors[3][2] = 0;
        colors[3][3] = 0;
    }

    // Decode indices
    const indices = (@as(u32, block[7]) << 24) | (@as(u32, block[6]) << 16) |
        (@as(u32, block[5]) << 8) | block[4];

    for (0..4) |by| {
        for (0..4) |bx| {
            const px = x + @as(u32, @intCast(bx));
            const py = y + @as(u32, @intCast(by));
            if (px >= width) continue;

            const shift = @as(u5, @intCast(2 * (by * 4 + bx)));
            const index: usize = @intCast((indices >> shift) & 0x3);

            const offset = (py * width + px) * 4;
            if (offset + 3 < output.len) {
                output[offset + 0] = colors[index][0];
                output[offset + 1] = colors[index][1];
                output[offset + 2] = colors[index][2];
                output[offset + 3] = colors[index][3];
            }
        }
    }
}

// BC3 (DXT5) decompression
pub fn decompressBC3Block(block: []const u8, output: []u8, x: u32, y: u32, width: u32) void {
    std.debug.assert(block.len >= 16);

    // Decode alpha block (first 8 bytes)
    const alpha0 = block[0];
    const alpha1 = block[1];

    var alphas: [8]u8 = undefined;
    alphas[0] = alpha0;
    alphas[1] = alpha1;

    if (alpha0 > alpha1) {
        for (2..8) |i| {
            const t = i - 1;
            alphas[i] = @intCast(((8 - t) * @as(u32, alpha0) + (t - 1) * @as(u32, alpha1)) / 7);
        }
    } else {
        for (2..6) |i| {
            const t = i - 1;
            alphas[i] = @intCast(((6 - t) * @as(u32, alpha0) + (t - 1) * @as(u32, alpha1)) / 5);
        }
        alphas[6] = 0;
        alphas[7] = 255;
    }

    // Decode alpha indices (6 bytes, 48 bits)
    const alpha_indices = (@as(u64, block[7]) << 40) | (@as(u64, block[6]) << 32) |
        (@as(u64, block[5]) << 24) | (@as(u64, block[4]) << 16) |
        (@as(u64, block[3]) << 8) | @as(u64, block[2]);

    // Decode color block (remaining 8 bytes)
    const color0 = (@as(u16, block[9]) << 8) | block[8];
    const color1 = (@as(u16, block[11]) << 8) | block[10];

    var colors: [4][3]u8 = undefined;

    colors[0][0] = @intCast(((color0 >> 11) & 0x1F) * 255 / 31);
    colors[0][1] = @intCast(((color0 >> 5) & 0x3F) * 255 / 63);
    colors[0][2] = @intCast((color0 & 0x1F) * 255 / 31);

    colors[1][0] = @intCast(((color1 >> 11) & 0x1F) * 255 / 31);
    colors[1][1] = @intCast(((color1 >> 5) & 0x3F) * 255 / 63);
    colors[1][2] = @intCast((color1 & 0x1F) * 255 / 31);

    for (0..3) |i| {
        colors[2][i] = @intCast((2 * @as(u32, colors[0][i]) + colors[1][i]) / 3);
        colors[3][i] = @intCast((colors[0][i] + 2 * @as(u32, colors[1][i])) / 3);
    }

    const color_indices = (@as(u32, block[15]) << 24) | (@as(u32, block[14]) << 16) |
        (@as(u32, block[13]) << 8) | block[12];

    for (0..4) |by| {
        for (0..4) |bx| {
            const px = x + @as(u32, @intCast(bx));
            const py = y + @as(u32, @intCast(by));
            if (px >= width) continue;

            const pixel_idx = by * 4 + bx;
            const alpha_shift: u6 = @intCast(3 * pixel_idx);
            const alpha_index: usize = @intCast((alpha_indices >> alpha_shift) & 0x7);

            const color_shift: u5 = @intCast(2 * pixel_idx);
            const color_index: usize = @intCast((color_indices >> color_shift) & 0x3);

            const offset = (py * width + px) * 4;
            if (offset + 3 < output.len) {
                output[offset + 0] = colors[color_index][0];
                output[offset + 1] = colors[color_index][1];
                output[offset + 2] = colors[color_index][2];
                output[offset + 3] = alphas[alpha_index];
            }
        }
    }
}

// BC4 (RGTC1) decompression
pub fn decompressBC4Block(block: []const u8, output: []u8, x: u32, y: u32, width: u32) void {
    std.debug.assert(block.len >= 8);

    const red0 = block[0];
    const red1 = block[1];

    var reds: [8]u8 = undefined;
    reds[0] = red0;
    reds[1] = red1;

    if (red0 > red1) {
        for (2..8) |i| {
            const t = i - 1;
            reds[i] = @intCast(((8 - t) * @as(u32, red0) + (t - 1) * @as(u32, red1)) / 7);
        }
    } else {
        for (2..6) |i| {
            const t = i - 1;
            reds[i] = @intCast(((6 - t) * @as(u32, red0) + (t - 1) * @as(u32, red1)) / 5);
        }
        reds[6] = 0;
        reds[7] = 255;
    }

    const indices = (@as(u64, block[7]) << 40) | (@as(u64, block[6]) << 32) |
        (@as(u64, block[5]) << 24) | (@as(u64, block[4]) << 16) |
        (@as(u64, block[3]) << 8) | @as(u64, block[2]);

    for (0..4) |by| {
        for (0..4) |bx| {
            const px = x + @as(u32, @intCast(bx));
            const py = y + @as(u32, @intCast(by));
            if (px >= width) continue;

            const shift: u6 = @intCast(3 * (by * 4 + bx));
            const index: usize = @intCast((indices >> shift) & 0x7);

            const offset = (py * width + px) * 4;
            if (offset + 3 < output.len) {
                output[offset + 0] = reds[index];
                output[offset + 1] = 0;
                output[offset + 2] = 0;
                output[offset + 3] = 255;
            }
        }
    }
}

// BC5 (RGTC2) decompression
pub fn decompressBC5Block(block: []const u8, output: []u8, x: u32, y: u32, width: u32) void {
    std.debug.assert(block.len >= 16);

    // Red channel (first 8 bytes)
    var reds: [8]u8 = undefined;
    decodeBC4Channel(block[0..8], &reds);

    // Green channel (second 8 bytes)
    var greens: [8]u8 = undefined;
    decodeBC4Channel(block[8..16], &greens);

    const red_indices = (@as(u64, block[7]) << 40) | (@as(u64, block[6]) << 32) |
        (@as(u64, block[5]) << 24) | (@as(u64, block[4]) << 16) |
        (@as(u64, block[3]) << 8) | @as(u64, block[2]);

    const green_indices = (@as(u64, block[15]) << 40) | (@as(u64, block[14]) << 32) |
        (@as(u64, block[13]) << 24) | (@as(u64, block[12]) << 16) |
        (@as(u64, block[11]) << 8) | @as(u64, block[10]);

    for (0..4) |by| {
        for (0..4) |bx| {
            const px = x + @as(u32, @intCast(bx));
            const py = y + @as(u32, @intCast(by));
            if (px >= width) continue;

            const shift: u6 = @intCast(3 * (by * 4 + bx));
            const red_index: usize = @intCast((red_indices >> shift) & 0x7);
            const green_index: usize = @intCast((green_indices >> shift) & 0x7);

            const offset = (py * width + px) * 4;
            if (offset + 3 < output.len) {
                output[offset + 0] = reds[red_index];
                output[offset + 1] = greens[green_index];
                output[offset + 2] = 0;
                output[offset + 3] = 255;
            }
        }
    }
}

fn decodeBC4Channel(block: []const u8, values: *[8]u8) void {
    const val0 = block[0];
    const val1 = block[1];

    values[0] = val0;
    values[1] = val1;

    if (val0 > val1) {
        for (2..8) |i| {
            const t = i - 1;
            values[i] = @intCast(((8 - t) * @as(u32, val0) + (t - 1) * @as(u32, val1)) / 7);
        }
    } else {
        for (2..6) |i| {
            const t = i - 1;
            values[i] = @intCast(((6 - t) * @as(u32, val0) + (t - 1) * @as(u32, val1)) / 5);
        }
        values[6] = 0;
        values[7] = 255;
    }
}

pub fn decompressBC(
    allocator: std.mem.Allocator,
    compressed: []const u8,
    width: u32,
    height: u32,
    bc_format: format.PixelFormat,
) ![]u8 {
    const output_size = width * height * 4;
    const output = try allocator.alloc(u8, output_size);
    errdefer allocator.free(output);

    @memset(output, 0);

    const block_size: usize = switch (bc_format) {
        .bc1_rgba_unorm, .bc1_rgba_srgb, .bc4_r_unorm, .bc4_r_snorm => 8,
        else => 16,
    };

    const blocks_x = (width + 3) / 4;
    const blocks_y = (height + 3) / 4;

    for (0..blocks_y) |by| {
        for (0..blocks_x) |bx| {
            const block_idx = by * blocks_x + bx;
            const block_offset = block_idx * block_size;

            if (block_offset + block_size > compressed.len) break;

            const block = compressed[block_offset..][0..block_size];
            const x: u32 = @intCast(bx * 4);
            const y: u32 = @intCast(by * 4);

            switch (bc_format) {
                .bc1_rgba_unorm, .bc1_rgba_srgb => decompressBC1Block(block, output, x, y, width),
                .bc3_rgba_unorm, .bc3_rgba_srgb => decompressBC3Block(block, output, x, y, width),
                .bc4_r_unorm, .bc4_r_snorm => decompressBC4Block(block, output, x, y, width),
                .bc5_rg_unorm, .bc5_rg_snorm => decompressBC5Block(block, output, x, y, width),
                else => {},
            }
        }
    }

    return output;
}
