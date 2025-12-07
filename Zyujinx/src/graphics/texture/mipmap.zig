const std = @import("std");

/// Mipmap generation for textures
/// Supports box filter, linear filter, and auto-generation

/// Mipmap filter type
pub const FilterType = enum {
    box, // Simple 2x2 average (fastest)
    linear, // Bilinear interpolation
    lanczos, // High-quality Lanczos resampling (slower)
};

/// Generate a single mipmap level from the previous level
pub fn generateMipmap(
    allocator: std.mem.Allocator,
    src_data: []const u8,
    src_width: u32,
    src_height: u32,
    channels: u32,
    filter: FilterType,
) ![]u8 {
    const dst_width = @max(1, src_width / 2);
    const dst_height = @max(1, src_height / 2);
    const dst_size = dst_width * dst_height * channels;

    const dst_data = try allocator.alloc(u8, dst_size);
    errdefer allocator.free(dst_data);

    switch (filter) {
        .box => generateMipmapBox(src_data, dst_data, src_width, src_height, dst_width, dst_height, channels),
        .linear => generateMipmapLinear(src_data, dst_data, src_width, src_height, dst_width, dst_height, channels),
        .lanczos => generateMipmapLanczos(src_data, dst_data, src_width, src_height, dst_width, dst_height, channels),
    }

    return dst_data;
}

/// Generate all mipmap levels for a texture
pub fn generateMipmapChain(
    allocator: std.mem.Allocator,
    base_data: []const u8,
    width: u32,
    height: u32,
    channels: u32,
    filter: FilterType,
) ![][]u8 {
    const max_levels = calculateMaxMipmapLevels(width, height);
    var mipmaps = try allocator.alloc([]u8, max_levels);
    errdefer {
        for (mipmaps) |mip| allocator.free(mip);
        allocator.free(mipmaps);
    }

    // Level 0 is the base image
    mipmaps[0] = try allocator.dupe(u8, base_data);

    // Generate subsequent levels
    var i: usize = 1;
    while (i < max_levels) : (i += 1) {
        const prev_width = @max(1, width >> @intCast(i - 1));
        const prev_height = @max(1, height >> @intCast(i - 1));

        mipmaps[i] = try generateMipmap(
            allocator,
            mipmaps[i - 1],
            prev_width,
            prev_height,
            channels,
            filter,
        );
    }

    return mipmaps;
}

/// Free a mipmap chain
pub fn freeMipmapChain(allocator: std.mem.Allocator, mipmaps: [][]u8) void {
    for (mipmaps) |mip| {
        allocator.free(mip);
    }
    allocator.free(mipmaps);
}

/// Calculate maximum number of mipmap levels
pub fn calculateMaxMipmapLevels(width: u32, height: u32) usize {
    const max_dim = @max(width, height);
    return std.math.log2_int(u32, max_dim) + 1;
}

/// Box filter (2x2 average) - fastest method
fn generateMipmapBox(
    src: []const u8,
    dst: []u8,
    src_width: u32,
    src_height: u32,
    dst_width: u32,
    dst_height: u32,
    channels: u32,
) void {
    for (0..dst_height) |y| {
        for (0..dst_width) |x| {
            const src_x = @min(x * 2, src_width - 1);
            const src_y = @min(y * 2, src_height - 1);

            // Sample 2x2 neighborhood
            for (0..channels) |c| {
                var sum: u32 = 0;
                var count: u32 = 0;

                // Top-left
                if (src_x < src_width and src_y < src_height) {
                    const idx = (src_y * src_width + src_x) * channels + c;
                    if (idx < src.len) {
                        sum += src[idx];
                        count += 1;
                    }
                }

                // Top-right
                if (src_x + 1 < src_width and src_y < src_height) {
                    const idx = (src_y * src_width + src_x + 1) * channels + c;
                    if (idx < src.len) {
                        sum += src[idx];
                        count += 1;
                    }
                }

                // Bottom-left
                if (src_x < src_width and src_y + 1 < src_height) {
                    const idx = ((src_y + 1) * src_width + src_x) * channels + c;
                    if (idx < src.len) {
                        sum += src[idx];
                        count += 1;
                    }
                }

                // Bottom-right
                if (src_x + 1 < src_width and src_y + 1 < src_height) {
                    const idx = ((src_y + 1) * src_width + src_x + 1) * channels + c;
                    if (idx < src.len) {
                        sum += src[idx];
                        count += 1;
                    }
                }

                const dst_idx = (y * dst_width + x) * channels + c;
                if (dst_idx < dst.len and count > 0) {
                    dst[dst_idx] = @intCast(sum / count);
                }
            }
        }
    }
}

/// Linear filter (bilinear interpolation)
fn generateMipmapLinear(
    src: []const u8,
    dst: []u8,
    src_width: u32,
    src_height: u32,
    dst_width: u32,
    dst_height: u32,
    channels: u32,
) void {
    const x_ratio = @as(f32, @floatFromInt(src_width - 1)) / @as(f32, @floatFromInt(dst_width));
    const y_ratio = @as(f32, @floatFromInt(src_height - 1)) / @as(f32, @floatFromInt(dst_height));

    for (0..dst_height) |y| {
        for (0..dst_width) |x| {
            const src_x_f = @as(f32, @floatFromInt(x)) * x_ratio;
            const src_y_f = @as(f32, @floatFromInt(y)) * y_ratio;

            const x1 = @as(u32, @intFromFloat(src_x_f));
            const y1 = @as(u32, @intFromFloat(src_y_f));
            const x2 = @min(x1 + 1, src_width - 1);
            const y2 = @min(y1 + 1, src_height - 1);

            const x_frac = src_x_f - @as(f32, @floatFromInt(x1));
            const y_frac = src_y_f - @as(f32, @floatFromInt(y1));

            for (0..channels) |c| {
                // Bilinear interpolation
                const tl_idx = (y1 * src_width + x1) * channels + c;
                const tr_idx = (y1 * src_width + x2) * channels + c;
                const bl_idx = (y2 * src_width + x1) * channels + c;
                const br_idx = (y2 * src_width + x2) * channels + c;

                if (tl_idx >= src.len or tr_idx >= src.len or bl_idx >= src.len or br_idx >= src.len) continue;

                const tl = @as(f32, @floatFromInt(src[tl_idx]));
                const tr = @as(f32, @floatFromInt(src[tr_idx]));
                const bl = @as(f32, @floatFromInt(src[bl_idx]));
                const br = @as(f32, @floatFromInt(src[br_idx]));

                const top = tl * (1.0 - x_frac) + tr * x_frac;
                const bottom = bl * (1.0 - x_frac) + br * x_frac;
                const result = top * (1.0 - y_frac) + bottom * y_frac;

                const dst_idx = (y * dst_width + x) * channels + c;
                if (dst_idx < dst.len) {
                    dst[dst_idx] = @intFromFloat(@min(255.0, @max(0.0, result)));
                }
            }
        }
    }
}

/// Lanczos filter (high quality)
fn generateMipmapLanczos(
    src: []const u8,
    dst: []u8,
    src_width: u32,
    src_height: u32,
    dst_width: u32,
    dst_height: u32,
    channels: u32,
) void {
    const a: f32 = 3.0; // Lanczos parameter
    const x_ratio = @as(f32, @floatFromInt(src_width)) / @as(f32, @floatFromInt(dst_width));
    const y_ratio = @as(f32, @floatFromInt(src_height)) / @as(f32, @floatFromInt(dst_height));

    for (0..dst_height) |y| {
        for (0..dst_width) |x| {
            const src_x_f = (@as(f32, @floatFromInt(x)) + 0.5) * x_ratio;
            const src_y_f = (@as(f32, @floatFromInt(y)) + 0.5) * y_ratio;

            for (0..channels) |c| {
                var sum: f32 = 0.0;
                var weight_sum: f32 = 0.0;

                // Sample neighborhood
                const min_x = @as(i32, @intFromFloat(@max(0, src_x_f - a)));
                const max_x = @as(i32, @intFromFloat(@min(@as(f32, @floatFromInt(src_width - 1)), src_x_f + a)));
                const min_y = @as(i32, @intFromFloat(@max(0, src_y_f - a)));
                const max_y = @as(i32, @intFromFloat(@min(@as(f32, @floatFromInt(src_height - 1)), src_y_f + a)));

                var sy = min_y;
                while (sy <= max_y) : (sy += 1) {
                    var sx = min_x;
                    while (sx <= max_x) : (sx += 1) {
                        const dx = @as(f32, @floatFromInt(sx)) - src_x_f + 0.5;
                        const dy = @as(f32, @floatFromInt(sy)) - src_y_f + 0.5;

                        const weight = lanczosKernel(dx, a) * lanczosKernel(dy, a);

                        const idx = (@as(usize, @intCast(sy)) * src_width + @as(usize, @intCast(sx))) * channels + c;
                        if (idx < src.len) {
                            sum += @as(f32, @floatFromInt(src[idx])) * weight;
                            weight_sum += weight;
                        }
                    }
                }

                const dst_idx = (y * dst_width + x) * channels + c;
                if (dst_idx < dst.len and weight_sum > 0.0) {
                    dst[dst_idx] = @intFromFloat(@min(255.0, @max(0.0, sum / weight_sum)));
                }
            }
        }
    }
}

/// Lanczos kernel function
fn lanczosKernel(x: f32, a: f32) f32 {
    if (x == 0.0) return 1.0;

    const abs_x = @abs(x);
    if (abs_x >= a) return 0.0;

    const pi_x = std.math.pi * x;
    const pi_x_a = pi_x / a;

    return (std.math.sin(pi_x) / pi_x) * (std.math.sin(pi_x_a) / pi_x_a);
}

/// Calculate size of a specific mipmap level
pub fn getMipmapLevelSize(width: u32, height: u32, level: usize, channels: u32) usize {
    const level_width = @max(1, width >> @intCast(level));
    const level_height = @max(1, height >> @intCast(level));
    return level_width * level_height * channels;
}

/// Check if dimensions are power of two (optimal for mipmaps)
pub fn isPowerOfTwo(value: u32) bool {
    return value > 0 and (value & (value - 1)) == 0;
}

/// Get the next power of two (for rounding texture dimensions)
pub fn nextPowerOfTwo(value: u32) u32 {
    if (value == 0) return 1;
    var v = value - 1;
    v |= v >> 1;
    v |= v >> 2;
    v |= v >> 4;
    v |= v >> 8;
    v |= v >> 16;
    return v + 1;
}
