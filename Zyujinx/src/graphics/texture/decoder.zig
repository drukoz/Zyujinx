// Texture Decoder - Decompresses Switch texture formats
// Supports DXT1/3/5, BC1-7, ASTC, and other formats
// Tier 2 Component - Critical for rendering textures

const std = @import("std");
const Allocator = std.mem.Allocator;
const format = @import("format.zig");

/// Decode compressed texture data to RGBA8
pub fn decodeTexture(
    allocator: Allocator,
    compressed_data: []const u8,
    pixel_format: format.PixelFormat,
    width: u32,
    height: u32,
) ![]u8 {
    const total_pixels = width * height;
    const output_size = total_pixels * 4; // RGBA8
    const output = try allocator.alloc(u8, output_size);
    errdefer allocator.free(output);

    switch (pixel_format) {
        // DXT/BC formats (4x4 block compression)
        .bc1_rgb, .bc1_rgba, .dxt1 => try decodeDXT1(compressed_data, output, width, height),
        .bc2, .dxt3 => try decodeDXT3(compressed_data, output, width, height),
        .bc3, .dxt5 => try decodeDXT5(compressed_data, output, width, height),
        .bc4_unorm => try decodeBC4(compressed_data, output, width, height, false),
        .bc4_snorm => try decodeBC4(compressed_data, output, width, height, true),
        .bc5_unorm => try decodeBC5(compressed_data, output, width, height, false),
        .bc5_snorm => try decodeBC5(compressed_data, output, width, height, true),
        .bc6h_ufloat, .bc6h_sfloat => try decodeBC6H(compressed_data, output, width, height),
        .bc7_unorm => try decodeBC7(compressed_data, output, width, height),

        // ASTC formats (variable block size)
        .astc_4x4_unorm => try decodeASTC(compressed_data, output, width, height, 4, 4),
        .astc_5x4_unorm => try decodeASTC(compressed_data, output, width, height, 5, 4),
        .astc_5x5_unorm => try decodeASTC(compressed_data, output, width, height, 5, 5),
        .astc_6x5_unorm => try decodeASTC(compressed_data, output, width, height, 6, 5),
        .astc_6x6_unorm => try decodeASTC(compressed_data, output, width, height, 6, 6),
        .astc_8x5_unorm => try decodeASTC(compressed_data, output, width, height, 8, 5),
        .astc_8x6_unorm => try decodeASTC(compressed_data, output, width, height, 8, 6),
        .astc_8x8_unorm => try decodeASTC(compressed_data, output, width, height, 8, 8),
        .astc_10x5_unorm => try decodeASTC(compressed_data, output, width, height, 10, 5),
        .astc_10x6_unorm => try decodeASTC(compressed_data, output, width, height, 10, 6),
        .astc_10x8_unorm => try decodeASTC(compressed_data, output, width, height, 10, 8),
        .astc_10x10_unorm => try decodeASTC(compressed_data, output, width, height, 10, 10),
        .astc_12x10_unorm => try decodeASTC(compressed_data, output, width, height, 12, 10),
        .astc_12x12_unorm => try decodeASTC(compressed_data, output, width, height, 12, 12),

        // Uncompressed formats - just copy/convert
        .rgba8_unorm => try copyRGBA8(compressed_data, output),
        .rgba8_srgb => try copyRGBA8(compressed_data, output),
        .bgra8_unorm => try copyBGRA8(compressed_data, output),
        .rgb10a2_unorm => try decodeRGB10A2(compressed_data, output, width, height),
        .r8_unorm => try decodeR8(compressed_data, output, width, height),
        .rg8_unorm => try decodeRG8(compressed_data, output, width, height),

        else => {
            std.log.warn("Unsupported texture format: {s}", .{@tagName(pixel_format)});
            // Fill with magenta to indicate missing format
            @memset(output, 0xFF);
            for (0..total_pixels) |i| {
                output[i * 4 + 0] = 0xFF; // R
                output[i * 4 + 1] = 0x00; // G
                output[i * 4 + 2] = 0xFF; // B
                output[i * 4 + 3] = 0xFF; // A
            }
        },
    }

    return output;
}

/// DXT1/BC1: RGB with optional 1-bit alpha, 8 bytes per 4x4 block
fn decodeDXT1(input: []const u8, output: []u8, width: u32, height: u32) !void {
    const blocks_x = (width + 3) / 4;
    const blocks_y = (height + 3) / 4;

    for (0..blocks_y) |by| {
        for (0..blocks_x) |bx| {
            const block_index = (by * blocks_x + bx) * 8;
            if (block_index + 8 > input.len) break;

            // Read color endpoints
            const c0 = std.mem.readInt(u16, input[block_index..][0..2], .little);
            const c1 = std.mem.readInt(u16, input[block_index + 2 ..][0..2], .little);

            // Decode RGB565 colors
            var colors: [4][4]u8 = undefined;
            colors[0] = rgb565to888(c0);
            colors[1] = rgb565to888(c1);

            // Compute interpolated colors
            if (c0 > c1) {
                // 4-color mode
                for (0..3) |i| {
                    colors[2][i] = @intCast((2 * @as(u32, colors[0][i]) + @as(u32, colors[1][i])) / 3);
                    colors[3][i] = @intCast((@as(u32, colors[0][i]) + 2 * @as(u32, colors[1][i])) / 3);
                }
                colors[2][3] = 255;
                colors[3][3] = 255;
            } else {
                // 3-color mode with alpha
                for (0..3) |i| {
                    colors[2][i] = @intCast((@as(u32, colors[0][i]) + @as(u32, colors[1][i])) / 2);
                    colors[3][i] = 0;
                }
                colors[2][3] = 255;
                colors[3][3] = 0; // Transparent
            }

            // Read texel indices (2 bits per texel, 32 bits total)
            const indices = std.mem.readInt(u32, input[block_index + 4 ..][0..4], .little);

            // Decode texels
            for (0..4) |py| {
                for (0..4) |px| {
                    const x = @as(u32, @intCast(bx * 4 + px));
                    const y = @as(u32, @intCast(by * 4 + py));
                    if (x >= width or y >= height) continue;

                    const bit_index = @as(u5, @intCast((py * 4 + px) * 2));
                    const color_index = @as(u2, @intCast((indices >> bit_index) & 3));

                    const out_index = (y * width + x) * 4;
                    output[out_index + 0] = colors[color_index][0];
                    output[out_index + 1] = colors[color_index][1];
                    output[out_index + 2] = colors[color_index][2];
                    output[out_index + 3] = colors[color_index][3];
                }
            }
        }
    }
}

/// DXT3/BC2: RGB + explicit 4-bit alpha, 16 bytes per 4x4 block
fn decodeDXT3(input: []const u8, output: []u8, width: u32, height: u32) !void {
    const blocks_x = (width + 3) / 4;
    const blocks_y = (height + 3) / 4;

    for (0..blocks_y) |by| {
        for (0..blocks_x) |bx| {
            const block_index = (by * blocks_x + bx) * 16;
            if (block_index + 16 > input.len) break;

            // First 8 bytes: alpha data (4 bits per texel)
            const alpha_data = input[block_index..][0..8];

            // Next 8 bytes: color data (same as DXT1)
            const c0 = std.mem.readInt(u16, input[block_index + 8 ..][0..2], .little);
            const c1 = std.mem.readInt(u16, input[block_index + 10 ..][0..2], .little);

            var colors: [4][3]u8 = undefined;
            colors[0] = rgb565to888(c0)[0..3].*;
            colors[1] = rgb565to888(c1)[0..3].*;
            for (0..3) |i| {
                colors[2][i] = @intCast((2 * @as(u32, colors[0][i]) + @as(u32, colors[1][i])) / 3);
                colors[3][i] = @intCast((@as(u32, colors[0][i]) + 2 * @as(u32, colors[1][i])) / 3);
            }

            const color_indices = std.mem.readInt(u32, input[block_index + 12 ..][0..4], .little);

            // Decode texels
            for (0..4) |py| {
                for (0..4) |px| {
                    const x = @as(u32, @intCast(bx * 4 + px));
                    const y = @as(u32, @intCast(by * 4 + py));
                    if (x >= width or y >= height) continue;

                    // Get 4-bit alpha
                    const alpha_byte_index = (py * 4 + px) / 2;
                    const alpha_shift: u3 = @intCast(((py * 4 + px) % 2) * 4);
                    const alpha4 = @as(u8, @intCast((alpha_data[alpha_byte_index] >> alpha_shift) & 0xF));
                    const alpha = (alpha4 * 255) / 15; // Expand 4-bit to 8-bit

                    // Get color index
                    const bit_index = @as(u5, @intCast((py * 4 + px) * 2));
                    const color_index = @as(u2, @intCast((color_indices >> bit_index) & 3));

                    const out_index = (y * width + x) * 4;
                    output[out_index + 0] = colors[color_index][0];
                    output[out_index + 1] = colors[color_index][1];
                    output[out_index + 2] = colors[color_index][2];
                    output[out_index + 3] = alpha;
                }
            }
        }
    }
}

/// DXT5/BC3: RGB + interpolated alpha, 16 bytes per 4x4 block
fn decodeDXT5(input: []const u8, output: []u8, width: u32, height: u32) !void {
    const blocks_x = (width + 3) / 4;
    const blocks_y = (height + 3) / 4;

    for (0..blocks_y) |by| {
        for (0..blocks_x) |bx| {
            const block_index = (by * blocks_x + bx) * 16;
            if (block_index + 16 > input.len) break;

            // First 8 bytes: alpha data
            const a0 = input[block_index];
            const a1 = input[block_index + 1];

            // Compute alpha palette
            var alphas: [8]u8 = undefined;
            alphas[0] = a0;
            alphas[1] = a1;
            if (a0 > a1) {
                // 8-alpha mode
                for (2..8) |i| {
                    alphas[i] = @intCast((((8 - i) * @as(u32, a0)) + ((i - 1) * @as(u32, a1))) / 7);
                }
            } else {
                // 6-alpha mode
                for (2..6) |i| {
                    alphas[i] = @intCast((((6 - i) * @as(u32, a0)) + ((i - 1) * @as(u32, a1))) / 5);
                }
                alphas[6] = 0;
                alphas[7] = 255;
            }

            // Read alpha indices (3 bits per texel, 48 bits total)
            var alpha_indices: u48 = 0;
            for (0..6) |i| {
                alpha_indices |= @as(u48, input[block_index + 2 + i]) << @intCast(i * 8);
            }

            // Color data (same as DXT1)
            const c0 = std.mem.readInt(u16, input[block_index + 8 ..][0..2], .little);
            const c1 = std.mem.readInt(u16, input[block_index + 10 ..][0..2], .little);

            var colors: [4][3]u8 = undefined;
            colors[0] = rgb565to888(c0)[0..3].*;
            colors[1] = rgb565to888(c1)[0..3].*;
            for (0..3) |i| {
                colors[2][i] = @intCast((2 * @as(u32, colors[0][i]) + @as(u32, colors[1][i])) / 3);
                colors[3][i] = @intCast((@as(u32, colors[0][i]) + 2 * @as(u32, colors[1][i])) / 3);
            }

            const color_indices = std.mem.readInt(u32, input[block_index + 12 ..][0..4], .little);

            // Decode texels
            for (0..4) |py| {
                for (0..4) |px| {
                    const x = @as(u32, @intCast(bx * 4 + px));
                    const y = @as(u32, @intCast(by * 4 + py));
                    if (x >= width or y >= height) continue;

                    // Get alpha index (3 bits)
                    const alpha_bit_index = @as(u6, @intCast((py * 4 + px) * 3));
                    const alpha_index = @as(u3, @intCast((alpha_indices >> alpha_bit_index) & 7));

                    // Get color index (2 bits)
                    const color_bit_index = @as(u5, @intCast((py * 4 + px) * 2));
                    const color_index = @as(u2, @intCast((color_indices >> color_bit_index) & 3));

                    const out_index = (y * width + x) * 4;
                    output[out_index + 0] = colors[color_index][0];
                    output[out_index + 1] = colors[color_index][1];
                    output[out_index + 2] = colors[color_index][2];
                    output[out_index + 3] = alphas[alpha_index];
                }
            }
        }
    }
}

/// BC4: Single channel (red), 8 bytes per 4x4 block
fn decodeBC4(input: []const u8, output: []u8, width: u32, height: u32, signed: bool) !void {
    _ = signed; // TODO: Handle signed format
    const blocks_x = (width + 3) / 4;
    const blocks_y = (height + 3) / 4;

    for (0..blocks_y) |by| {
        for (0..blocks_x) |bx| {
            const block_index = (by * blocks_x + bx) * 8;
            if (block_index + 8 > input.len) break;

            const r0 = input[block_index];
            const r1 = input[block_index + 1];

            // Compute red palette (same as DXT5 alpha)
            var reds: [8]u8 = undefined;
            reds[0] = r0;
            reds[1] = r1;
            if (r0 > r1) {
                for (2..8) |i| {
                    reds[i] = @intCast((((8 - i) * @as(u32, r0)) + ((i - 1) * @as(u32, r1))) / 7);
                }
            } else {
                for (2..6) |i| {
                    reds[i] = @intCast((((6 - i) * @as(u32, r0)) + ((i - 1) * @as(u32, r1))) / 5);
                }
                reds[6] = 0;
                reds[7] = 255;
            }

            var indices: u48 = 0;
            for (0..6) |i| {
                indices |= @as(u48, input[block_index + 2 + i]) << @intCast(i * 8);
            }

            for (0..4) |py| {
                for (0..4) |px| {
                    const x = @as(u32, @intCast(bx * 4 + px));
                    const y = @as(u32, @intCast(by * 4 + py));
                    if (x >= width or y >= height) continue;

                    const bit_index = @as(u6, @intCast((py * 4 + px) * 3));
                    const red_index = @as(u3, @intCast((indices >> bit_index) & 7));

                    const out_index = (y * width + x) * 4;
                    output[out_index + 0] = reds[red_index];
                    output[out_index + 1] = 0;
                    output[out_index + 2] = 0;
                    output[out_index + 3] = 255;
                }
            }
        }
    }
}

/// BC5: Two channels (red and green), 16 bytes per 4x4 block
fn decodeBC5(input: []const u8, output: []u8, width: u32, height: u32, signed: bool) !void {
    _ = signed;
    const blocks_x = (width + 3) / 4;
    const blocks_y = (height + 3) / 4;

    for (0..blocks_y) |by| {
        for (0..blocks_x) |bx| {
            const block_index = (by * blocks_x + bx) * 16;
            if (block_index + 16 > input.len) break;

            // Red channel (first 8 bytes)
            const r0 = input[block_index];
            const r1 = input[block_index + 1];
            var reds: [8]u8 = undefined;
            reds[0] = r0;
            reds[1] = r1;
            if (r0 > r1) {
                for (2..8) |i| reds[i] = @intCast((((8 - i) * @as(u32, r0)) + ((i - 1) * @as(u32, r1))) / 7);
            } else {
                for (2..6) |i| reds[i] = @intCast((((6 - i) * @as(u32, r0)) + ((i - 1) * @as(u32, r1))) / 5);
                reds[6] = 0;
                reds[7] = 255;
            }
            var r_indices: u48 = 0;
            for (0..6) |i| r_indices |= @as(u48, input[block_index + 2 + i]) << @intCast(i * 8);

            // Green channel (next 8 bytes)
            const g0 = input[block_index + 8];
            const g1 = input[block_index + 9];
            var greens: [8]u8 = undefined;
            greens[0] = g0;
            greens[1] = g1;
            if (g0 > g1) {
                for (2..8) |i| greens[i] = @intCast((((8 - i) * @as(u32, g0)) + ((i - 1) * @as(u32, g1))) / 7);
            } else {
                for (2..6) |i| greens[i] = @intCast((((6 - i) * @as(u32, g0)) + ((i - 1) * @as(u32, g1))) / 5);
                greens[6] = 0;
                greens[7] = 255;
            }
            var g_indices: u48 = 0;
            for (0..6) |i| g_indices |= @as(u48, input[block_index + 10 + i]) << @intCast(i * 8);

            for (0..4) |py| {
                for (0..4) |px| {
                    const x = @as(u32, @intCast(bx * 4 + px));
                    const y = @as(u32, @intCast(by * 4 + py));
                    if (x >= width or y >= height) continue;

                    const bit_index = @as(u6, @intCast((py * 4 + px) * 3));
                    const r_index = @as(u3, @intCast((r_indices >> bit_index) & 7));
                    const g_index = @as(u3, @intCast((g_indices >> bit_index) & 7));

                    const out_index = (y * width + x) * 4;
                    output[out_index + 0] = reds[r_index];
                    output[out_index + 1] = greens[g_index];
                    output[out_index + 2] = 0;
                    output[out_index + 3] = 255;
                }
            }
        }
    }
}

/// BC6H: HDR format (placeholder - complex HDR decompression)
fn decodeBC6H(input: []const u8, output: []u8, width: u32, height: u32) !void {
    _ = input;
    // BC6H is very complex (HDR with multiple modes)
    // For now, fill with placeholder
    const total_pixels = width * height;
    for (0..total_pixels) |i| {
        output[i * 4 + 0] = 128;
        output[i * 4 + 1] = 128;
        output[i * 4 + 2] = 128;
        output[i * 4 + 3] = 255;
    }
}

/// BC7: High-quality format (placeholder - complex multi-mode compression)
fn decodeBC7(input: []const u8, output: []u8, width: u32, height: u32) !void {
    _ = input;
    // BC7 has 8 different modes - very complex
    // For now, fill with placeholder
    const total_pixels = width * height;
    for (0..total_pixels) |i| {
        output[i * 4 + 0] = 128;
        output[i * 4 + 1] = 128;
        output[i * 4 + 2] = 128;
        output[i * 4 + 3] = 255;
    }
}

/// ASTC: Adaptive Scalable Texture Compression (placeholder - very complex)
fn decodeASTC(input: []const u8, output: []u8, width: u32, height: u32, block_width: u32, block_height: u32) !void {
    _ = input;
    _ = block_width;
    _ = block_height;
    // ASTC is extremely complex with multiple encoding modes
    // For now, fill with placeholder
    const total_pixels = width * height;
    for (0..total_pixels) |i| {
        output[i * 4 + 0] = 200;
        output[i * 4 + 1] = 100;
        output[i * 4 + 2] = 200;
        output[i * 4 + 3] = 255;
    }
}

/// Copy RGBA8 (already in correct format)
fn copyRGBA8(input: []const u8, output: []u8) !void {
    @memcpy(output, input);
}

/// Convert BGRA8 to RGBA8
fn copyBGRA8(input: []const u8, output: []u8) !void {
    for (0..input.len / 4) |i| {
        output[i * 4 + 0] = input[i * 4 + 2]; // B -> R
        output[i * 4 + 1] = input[i * 4 + 1]; // G -> G
        output[i * 4 + 2] = input[i * 4 + 0]; // R -> B
        output[i * 4 + 3] = input[i * 4 + 3]; // A -> A
    }
}

/// Decode RGB10A2 (10 bits per color, 2 bits alpha)
fn decodeRGB10A2(input: []const u8, output: []u8, width: u32, height: u32) !void {
    const total_pixels = width * height;
    for (0..total_pixels) |i| {
        const packed_val = std.mem.readInt(u32, input[i * 4 ..][0..4], .little);
        const r10 = packed_val & 0x3FF;
        const g10 = (packed_val >> 10) & 0x3FF;
        const b10 = (packed_val >> 20) & 0x3FF;
        const a2 = (packed_val >> 30) & 0x3;

        output[i * 4 + 0] = @intCast((r10 * 255) / 1023);
        output[i * 4 + 1] = @intCast((g10 * 255) / 1023);
        output[i * 4 + 2] = @intCast((b10 * 255) / 1023);
        output[i * 4 + 3] = @intCast((a2 * 255) / 3);
    }
}

/// Decode R8 (single channel to RGBA)
fn decodeR8(input: []const u8, output: []u8, width: u32, height: u32) !void {
    const total_pixels = width * height;
    for (0..total_pixels) |i| {
        output[i * 4 + 0] = input[i];
        output[i * 4 + 1] = 0;
        output[i * 4 + 2] = 0;
        output[i * 4 + 3] = 255;
    }
}

/// Decode RG8 (two channels to RGBA)
fn decodeRG8(input: []const u8, output: []u8, width: u32, height: u32) !void {
    const total_pixels = width * height;
    for (0..total_pixels) |i| {
        output[i * 4 + 0] = input[i * 2 + 0];
        output[i * 4 + 1] = input[i * 2 + 1];
        output[i * 4 + 2] = 0;
        output[i * 4 + 3] = 255;
    }
}

/// Convert RGB565 to RGB888
fn rgb565to888(rgb565: u16) [4]u8 {
    const r5 = (rgb565 >> 11) & 0x1F;
    const g6 = (rgb565 >> 5) & 0x3F;
    const b5 = rgb565 & 0x1F;

    return .{
        @intCast((r5 * 255) / 31),
        @intCast((g6 * 255) / 63),
        @intCast((b5 * 255) / 31),
        255,
    };
}
