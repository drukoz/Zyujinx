// DSP helper functions for audio processing
const std = @import("std");

/// PCM helper functions for audio data conversion and manipulation
pub const PcmHelper = struct {
    /// Convert PCM16 to float (-1.0 to 1.0 range)
    pub fn pcm16ToFloat(sample: i16) f32 {
        return @as(f32, @floatFromInt(sample)) / 32768.0;
    }

    /// Convert float to PCM16
    pub fn floatToPcm16(sample: f32) i16 {
        const clamped = @max(-1.0, @min(1.0, sample));
        return @intFromFloat(clamped * 32767.0);
    }

    /// Convert PCM32 to float
    pub fn pcm32ToFloat(sample: i32) f32 {
        return @as(f32, @floatFromInt(sample)) / 2147483648.0;
    }

    /// Convert float to PCM32
    pub fn floatToPcm32(sample: f32) i32 {
        const clamped = @max(-1.0, @min(1.0, sample));
        return @intFromFloat(clamped * 2147483647.0);
    }

    /// Interleave stereo samples
    pub fn interleaveStereo(dest: []f32, left: []const f32, right: []const f32) void {
        std.debug.assert(dest.len >= left.len * 2);
        std.debug.assert(left.len == right.len);

        for (left, right, 0..) |l, r, i| {
            dest[i * 2] = l;
            dest[i * 2 + 1] = r;
        }
    }

    /// De-interleave stereo samples
    pub fn deinterleaveStereo(left: []f32, right: []f32, source: []const f32) void {
        std.debug.assert(source.len >= left.len * 2);
        std.debug.assert(left.len == right.len);

        for (0..left.len) |i| {
            left[i] = source[i * 2];
            right[i] = source[i * 2 + 1];
        }
    }
};

/// ADPCM (GC-ADPCM) decoder helper
pub const AdpcmHelper = struct {
    /// Decode ADPCM samples to PCM16
    pub fn decode(
        dest: []i16,
        source: []const u8,
        coefficients: []const i16,
        context: *AdpcmContext,
    ) usize {
        var decoded: usize = 0;
        var yn1 = context.yn1;
        var yn2 = context.yn2;

        for (source) |byte| {
            // Process high nibble
            if (decoded < dest.len) {
                const nibble: i8 = @intCast((byte >> 4) & 0xF);
                const sample = decodeNibble(nibble, coefficients, &yn1, &yn2);
                dest[decoded] = sample;
                decoded += 1;
            }

            // Process low nibble
            if (decoded < dest.len) {
                const nibble: i8 = @intCast(byte & 0xF);
                const sample = decodeNibble(nibble, coefficients, &yn1, &yn2);
                dest[decoded] = sample;
                decoded += 1;
            }
        }

        context.yn1 = yn1;
        context.yn2 = yn2;

        return decoded;
    }

    fn decodeNibble(nibble: i8, coefficients: []const i16, yn1: *i16, yn2: *i16) i16 {
        const scale: i32 = 1 << (nibble & 0x7);
        const coef_index: usize = @intCast((nibble >> 4) & 0x7);

        const sample: i32 = @as(i32, nibble) * scale;
        const prediction: i32 =
            (@as(i32, coefficients[coef_index * 2]) * @as(i32, yn1.*)) +
            (@as(i32, coefficients[coef_index * 2 + 1]) * @as(i32, yn2.*));

        const result: i32 = sample + (prediction >> 11);
        const clamped: i16 = @intCast(@max(-32768, @min(32767, result)));

        yn2.* = yn1.*;
        yn1.* = clamped;

        return clamped;
    }

    pub const AdpcmContext = struct {
        yn1: i16,
        yn2: i16,

        pub fn init() AdpcmContext {
            return .{
                .yn1 = 0,
                .yn2 = 0,
            };
        }
    };
};

/// Biquad filter helper (2nd order IIR filter)
pub const BiquadFilterHelper = struct {
    /// Process a single sample through a biquad filter
    pub fn processSample(
        sample: f32,
        numerator: [3]f32, // b0, b1, b2
        denominator: [2]f32, // a1, a2
        state: *[2]f32, // x[n-1], x[n-2]
    ) f32 {
        // Direct Form II Transposed implementation
        // y[n] = b0*x[n] + b1*x[n-1] + b2*x[n-2] - a1*y[n-1] - a2*y[n-2]

        const output = numerator[0] * sample + state[0];
        state[0] = numerator[1] * sample - denominator[0] * output + state[1];
        state[1] = numerator[2] * sample - denominator[1] * output;

        return output;
    }

    /// Process a buffer through a biquad filter
    pub fn processBuffer(
        dest: []f32,
        source: []const f32,
        numerator: [3]f32,
        denominator: [2]f32,
        state: *[2]f32,
    ) void {
        std.debug.assert(dest.len == source.len);

        for (source, 0..) |sample, i| {
            dest[i] = processSample(sample, numerator, denominator, state);
        }
    }

    /// Design a low-pass filter
    pub fn designLowPass(cutoff_freq: f32, sample_rate: f32, q: f32) struct {
        numerator: [3]f32,
        denominator: [2]f32,
    } {
        const w0 = 2.0 * std.math.pi * cutoff_freq / sample_rate;
        const cos_w0 = @cos(w0);
        const sin_w0 = @sin(w0);
        const alpha = sin_w0 / (2.0 * q);

        const b0 = (1.0 - cos_w0) / 2.0;
        const b1 = 1.0 - cos_w0;
        const b2 = (1.0 - cos_w0) / 2.0;
        const a0 = 1.0 + alpha;
        const a1 = -2.0 * cos_w0;
        const a2 = 1.0 - alpha;

        return .{
            .numerator = [_]f32{ b0 / a0, b1 / a0, b2 / a0 },
            .denominator = [_]f32{ a1 / a0, a2 / a0 },
        };
    }
};

/// Resampler helper for sample rate conversion
pub const ResamplerHelper = struct {
    /// Linear interpolation resampler
    pub fn resampleLinear(
        dest: []f32,
        source: []const f32,
        ratio: f64, // output_rate / input_rate
        position: *f64,
    ) usize {
        var written: usize = 0;
        var pos = position.*;

        while (written < dest.len) {
            const index = @as(usize, @intFromFloat(pos));
            if (index + 1 >= source.len) break;

            const fraction = pos - @floor(pos);
            const sample0 = source[index];
            const sample1 = source[index + 1];

            dest[written] = sample0 + @as(f32, @floatCast(fraction)) * (sample1 - sample0);
            written += 1;
            pos += 1.0 / ratio;
        }

        position.* = pos;
        return written;
    }

    /// Cubic interpolation resampler (higher quality)
    pub fn resampleCubic(
        dest: []f32,
        source: []const f32,
        ratio: f64,
        position: *f64,
    ) usize {
        var written: usize = 0;
        var pos = position.*;

        while (written < dest.len) {
            const index = @as(usize, @intFromFloat(pos));
            if (index + 2 >= source.len) break;

            const fraction: f32 = @floatCast(pos - @floor(pos));

            // Get 4 samples for cubic interpolation
            const s0 = if (index > 0) source[index - 1] else source[index];
            const s1 = source[index];
            const s2 = source[index + 1];
            const s3 = if (index + 2 < source.len) source[index + 2] else source[index + 1];

            // Cubic hermite interpolation
            const a = -0.5 * s0 + 1.5 * s1 - 1.5 * s2 + 0.5 * s3;
            const b = s0 - 2.5 * s1 + 2.0 * s2 - 0.5 * s3;
            const c = -0.5 * s0 + 0.5 * s2;
            const d = s1;

            dest[written] = ((a * fraction + b) * fraction + c) * fraction + d;
            written += 1;
            pos += 1.0 / ratio;
        }

        position.* = pos;
        return written;
    }
};

/// Fixed-point helper for integer DSP operations
pub const FixedPointHelper = struct {
    /// Convert float to Q15 fixed point (16-bit, 15 fractional bits)
    pub fn floatToQ15(value: f32) i16 {
        const scaled = value * 32768.0;
        return @intFromFloat(@max(-32768.0, @min(32767.0, scaled)));
    }

    /// Convert Q15 to float
    pub fn q15ToFloat(value: i16) f32 {
        return @as(f32, @floatFromInt(value)) / 32768.0;
    }

    /// Multiply two Q15 values
    pub fn mulQ15(a: i16, b: i16) i16 {
        const result: i32 = @as(i32, a) * @as(i32, b);
        return @intCast((result + 16384) >> 15);
    }
};

test "PcmHelper conversions" {
    const testing = std.testing;

    const sample16: i16 = 16384;
    const float_sample = PcmHelper.pcm16ToFloat(sample16);
    try testing.expectApproxEqAbs(@as(f32, 0.5), float_sample, 0.001);

    const back_to_pcm = PcmHelper.floatToPcm16(float_sample);
    // Allow for rounding error in round-trip conversion
    try testing.expectApproxEqAbs(@as(f32, @floatFromInt(sample16)), @as(f32, @floatFromInt(back_to_pcm)), 1.0);
}

test "BiquadFilterHelper low-pass" {
    const testing = std.testing;

    const filter = BiquadFilterHelper.designLowPass(1000.0, 48000.0, 0.707);
    try testing.expect(filter.numerator[0] > 0.0);
}
