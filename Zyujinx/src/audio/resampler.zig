const std = @import("std");

/// Audio sample rate converter
/// Supports arbitrary rate conversion with multiple quality levels
pub const ResamplerQuality = enum {
    low, // Linear interpolation (fastest)
    medium, // Cubic interpolation
    high, // Sinc interpolation with windowing (best quality)
};

/// Resampler state for stream processing
pub const Resampler = struct {
    allocator: std.mem.Allocator,
    src_rate: u32,
    dst_rate: u32,
    channels: u32,
    quality: ResamplerQuality,

    // State for continuous resampling
    history: []f32, // Ring buffer for previous samples
    history_pos: usize,
    fraction: f64, // Current fractional position

    const HISTORY_SIZE = 64; // Must be power of 2

    pub fn init(
        allocator: std.mem.Allocator,
        src_rate: u32,
        dst_rate: u32,
        channels: u32,
        quality: ResamplerQuality,
    ) !Resampler {
        const history = try allocator.alloc(f32, HISTORY_SIZE * channels);
        @memset(history, 0);

        return .{
            .allocator = allocator,
            .src_rate = src_rate,
            .dst_rate = dst_rate,
            .channels = channels,
            .quality = quality,
            .history = history,
            .history_pos = 0,
            .fraction = 0.0,
        };
    }

    pub fn deinit(self: *Resampler) void {
        self.allocator.free(self.history);
    }

    pub fn reset(self: *Resampler) void {
        @memset(self.history, 0);
        self.history_pos = 0;
        self.fraction = 0.0;
    }

    /// Process a chunk of audio samples
    pub fn process(self: *Resampler, input: []const f32, output: []f32) !usize {
        if (self.src_rate == self.dst_rate) {
            // No resampling needed
            const count = @min(input.len, output.len);
            @memcpy(output[0..count], input[0..count]);
            return count;
        }

        return switch (self.quality) {
            .low => self.processLinear(input, output),
            .medium => self.processCubic(input, output),
            .high => self.processSinc(input, output),
        };
    }

    fn processLinear(self: *Resampler, input: []const f32, output: []f32) !usize {
        const ratio = @as(f64, @floatFromInt(self.src_rate)) / @as(f64, @floatFromInt(self.dst_rate));
        var out_idx: usize = 0;
        var position = self.fraction;

        while (out_idx < output.len) {
            const src_idx = @as(usize, @intFromFloat(position));
            if (src_idx >= input.len / self.channels - 1) break;

            const frac = position - @as(f64, @floatFromInt(src_idx));

            for (0..self.channels) |ch| {
                const idx0 = src_idx * self.channels + ch;
                const idx1 = (src_idx + 1) * self.channels + ch;

                if (idx1 >= input.len) break;

                const s0 = input[idx0];
                const s1 = input[idx1];

                output[out_idx * self.channels + ch] = @floatCast(s0 * (1.0 - frac) + s1 * frac);
            }

            out_idx += 1;
            position += ratio;
        }

        self.fraction = position - @as(f64, @floatFromInt(@as(usize, @intFromFloat(position))));
        return out_idx * self.channels;
    }

    fn processCubic(self: *Resampler, input: []const f32, output: []f32) !usize {
        const ratio = @as(f64, @floatFromInt(self.src_rate)) / @as(f64, @floatFromInt(self.dst_rate));
        var out_idx: usize = 0;
        var position = self.fraction;

        while (out_idx < output.len / self.channels) {
            const src_idx = @as(usize, @intFromFloat(position));
            if (src_idx >= input.len / self.channels - 2) break;

            const frac: f32 = @floatCast(position - @as(f64, @floatFromInt(src_idx)));

            for (0..self.channels) |ch| {
                // Cubic interpolation using 4 points
                const idx_m1 = if (src_idx > 0) (src_idx - 1) * self.channels + ch else src_idx * self.channels + ch;
                const idx_0 = src_idx * self.channels + ch;
                const idx_1 = (src_idx + 1) * self.channels + ch;
                const idx_2 = if (src_idx + 2 < input.len / self.channels)
                    (src_idx + 2) * self.channels + ch
                else
                    idx_1;

                if (idx_2 >= input.len) break;

                const s_m1 = input[idx_m1];
                const s0 = input[idx_0];
                const s1 = input[idx_1];
                const s2 = input[idx_2];

                const result = cubicInterpolate(s_m1, s0, s1, s2, frac);
                output[out_idx * self.channels + ch] = result;
            }

            out_idx += 1;
            position += ratio;
        }

        self.fraction = position - @as(f64, @floatFromInt(@as(usize, @intFromFloat(position))));
        return out_idx * self.channels;
    }

    fn processSinc(self: *Resampler, input: []const f32, output: []f32) !usize {
        const ratio = @as(f64, @floatFromInt(self.src_rate)) / @as(f64, @floatFromInt(self.dst_rate));
        var out_idx: usize = 0;
        var position = self.fraction;

        const sinc_width: usize = 8; // Half-width of sinc kernel

        while (out_idx < output.len / self.channels) {
            const src_idx = @as(i64, @intFromFloat(position));
            if (src_idx >= @as(i64, @intCast(input.len / self.channels)) - @as(i64, @intCast(sinc_width))) break;

            const frac: f32 = @floatCast(position - @as(f64, @floatFromInt(src_idx)));

            for (0..self.channels) |ch| {
                var sum: f32 = 0.0;
                var weight_sum: f32 = 0.0;

                // Apply windowed sinc filter
                var i: i64 = -@as(i64, @intCast(sinc_width));
                while (i <= @as(i64, @intCast(sinc_width))) : (i += 1) {
                    const sample_idx = src_idx + i;
                    if (sample_idx < 0 or sample_idx >= @as(i64, @intCast(input.len / self.channels))) continue;

                    const idx = @as(usize, @intCast(sample_idx)) * self.channels + ch;
                    if (idx >= input.len) continue;

                    const x = @as(f32, @floatFromInt(i)) - frac;
                    const weight = sincWindow(x, @floatFromInt(sinc_width));

                    sum += input[idx] * weight;
                    weight_sum += weight;
                }

                if (weight_sum > 0.0) {
                    output[out_idx * self.channels + ch] = sum / weight_sum;
                } else {
                    output[out_idx * self.channels + ch] = 0.0;
                }
            }

            out_idx += 1;
            position += ratio;
        }

        self.fraction = position - @as(f64, @floatFromInt(@as(i64, @intFromFloat(position))));
        return out_idx * self.channels;
    }
};

/// Cubic Hermite interpolation
fn cubicInterpolate(s_m1: f32, s0: f32, s1: f32, s2: f32, t: f32) f32 {
    const a = -0.5 * s_m1 + 1.5 * s0 - 1.5 * s1 + 0.5 * s2;
    const b = s_m1 - 2.5 * s0 + 2.0 * s1 - 0.5 * s2;
    const c = -0.5 * s_m1 + 0.5 * s1;
    const d = s0;

    return ((a * t + b) * t + c) * t + d;
}

/// Windowed sinc function (Lanczos window)
fn sincWindow(x: f32, width: f32) f32 {
    if (x == 0.0) return 1.0;

    const abs_x = @abs(x);
    if (abs_x >= width) return 0.0;

    const pi_x = std.math.pi * x;
    const sinc_val = @sin(pi_x) / pi_x;

    // Lanczos window
    const pi_x_width = pi_x / width;
    const window = @sin(pi_x_width) / pi_x_width;

    return sinc_val * window;
}

/// Simple one-shot resampling (allocates output buffer)
pub fn resample(
    allocator: std.mem.Allocator,
    input: []const f32,
    src_rate: u32,
    dst_rate: u32,
    channels: u32,
    quality: ResamplerQuality,
) ![]f32 {
    if (src_rate == dst_rate) {
        return try allocator.dupe(f32, input);
    }

    const input_frames = input.len / channels;
    const output_frames = @as(usize, @intFromFloat(@as(f64, @floatFromInt(input_frames)) * @as(f64, @floatFromInt(dst_rate)) / @as(f64, @floatFromInt(src_rate))));
    const output_size = output_frames * channels;

    const output = try allocator.alloc(f32, output_size);
    errdefer allocator.free(output);

    var resampler = try Resampler.init(allocator, src_rate, dst_rate, channels, quality);
    defer resampler.deinit();

    const written = try resampler.process(input, output);

    // Trim to actual written size
    if (written < output.len) {
        return allocator.realloc(output, written) catch output;
    }

    return output;
}

/// Convert between different channel counts (mono to stereo, etc.)
pub fn convertChannels(
    allocator: std.mem.Allocator,
    input: []const f32,
    src_channels: u32,
    dst_channels: u32,
) ![]f32 {
    if (src_channels == dst_channels) {
        return try allocator.dupe(f32, input);
    }

    const frame_count = input.len / src_channels;
    const output = try allocator.alloc(f32, frame_count * dst_channels);
    errdefer allocator.free(output);

    if (src_channels == 1 and dst_channels == 2) {
        // Mono to stereo: duplicate
        for (0..frame_count) |i| {
            const sample = input[i];
            output[i * 2] = sample;
            output[i * 2 + 1] = sample;
        }
    } else if (src_channels == 2 and dst_channels == 1) {
        // Stereo to mono: average
        for (0..frame_count) |i| {
            output[i] = (input[i * 2] + input[i * 2 + 1]) * 0.5;
        }
    } else if (src_channels < dst_channels) {
        // Upmix: duplicate first N channels, silence rest
        for (0..frame_count) |i| {
            for (0..dst_channels) |ch| {
                if (ch < src_channels) {
                    output[i * dst_channels + ch] = input[i * src_channels + ch];
                } else {
                    output[i * dst_channels + ch] = 0.0;
                }
            }
        }
    } else {
        // Downmix: average excess channels
        for (0..frame_count) |i| {
            for (0..dst_channels) |ch| {
                var sum: f32 = 0.0;
                const channels_to_mix = (src_channels - dst_channels + 1);
                for (0..channels_to_mix) |offset| {
                    const src_ch = ch + offset;
                    if (src_ch < src_channels) {
                        sum += input[i * src_channels + src_ch];
                    }
                }
                output[i * dst_channels + ch] = sum / @as(f32, @floatFromInt(channels_to_mix));
            }
        }
    }

    return output;
}

/// Apply anti-aliasing low-pass filter (for downsampling)
pub fn antiAliasFilter(
    input: []f32,
    output: []f32,
    sample_rate: u32,
    cutoff_freq: u32,
    channels: u32,
) void {
    std.debug.assert(input.len == output.len);

    const frame_count = input.len / channels;
    const normalized_cutoff = @as(f32, @floatFromInt(cutoff_freq)) / @as(f32, @floatFromInt(sample_rate));

    // Simple first-order IIR low-pass filter
    const alpha = normalized_cutoff / (normalized_cutoff + 1.0);

    for (0..channels) |ch| {
        var prev: f32 = input[ch];
        output[ch] = prev;

        for (1..frame_count) |i| {
            const idx = i * channels + ch;
            const filtered = alpha * input[idx] + (1.0 - alpha) * prev;
            output[idx] = filtered;
            prev = filtered;
        }
    }
}

/// Calculate optimal buffer size for streaming resampling
pub fn calculateBufferSize(
    src_rate: u32,
    dst_rate: u32,
    target_frames: u32,
) usize {
    if (src_rate == dst_rate) return target_frames;

    const ratio = @as(f64, @floatFromInt(src_rate)) / @as(f64, @floatFromInt(dst_rate));
    return @as(usize, @intFromFloat(@ceil(@as(f64, @floatFromInt(target_frames)) * ratio))) + 64; // Add padding
}
