// Effect processor - implements actual DSP for audio effects
const std = @import("std");
const audio = @import("../audio.zig");
const effect = audio.renderer.effect;
const helpers = @import("helpers.zig");

/// Process delay effect on an audio buffer
pub fn processDelay(
    output: []f32,
    input: []const f32,
    delay_effect: *effect.DelayEffect,
    sample_rate: u32,
) void {
    std.debug.assert(output.len == input.len);

    const delay_samples = @min(
        @as(u32, @intFromFloat((delay_effect.delay_time_ms / 1000.0) * @as(f32, @floatFromInt(sample_rate)))),
        delay_effect.max_delay_samples,
    );

    const samples_per_channel = input.len / delay_effect.channel_count;
    const delay_line_size = delay_effect.max_delay_samples;

    for (0..delay_effect.channel_count) |ch| {
        const channel_offset = ch * samples_per_channel;
        const delay_line_offset = ch * delay_line_size;
        var write_pos: usize = 0;

        for (0..samples_per_channel) |i| {
            const input_sample = input[channel_offset + i] * delay_effect.input_gain;

            // Read from delay line
            const read_pos = if (write_pos >= delay_samples)
                write_pos - delay_samples
            else
                delay_line_size - (delay_samples - write_pos);

            const delayed_sample = delay_effect.delay_lines[delay_line_offset + read_pos];

            // Write to delay line (input + feedback)
            delay_effect.delay_lines[delay_line_offset + write_pos] =
                input_sample + (delayed_sample * delay_effect.feedback_gain);

            // Output is mix of dry and wet
            output[channel_offset + i] = input_sample + (delayed_sample * delay_effect.output_gain);

            write_pos = (write_pos + 1) % delay_line_size;
        }
    }
}

/// Process reverb effect using Schroeder reverb algorithm
pub fn processReverb(
    output: []f32,
    input: []const f32,
    reverb_effect: *effect.ReverbEffect,
    _: u32, // sample_rate - unused in simplified implementation
) void {
    std.debug.assert(output.len == input.len);

    if (reverb_effect.mode == .disabled) {
        // Bypass - just copy input to output
        @memcpy(output, input);
        return;
    }

    const samples_per_channel = input.len / reverb_effect.channel_count;

    // Simplified reverb using state buffer for delay/feedback
    // In a full implementation, this would use comb + allpass filter banks
    // const comb_delays = getCombDelays(reverb_effect.mode, sample_rate);
    // const allpass_delays = getAllpassDelays(sample_rate);

    for (0..reverb_effect.channel_count) |ch| {
        const channel_offset = ch * samples_per_channel;

        for (0..samples_per_channel) |i| {
            const dry = input[channel_offset + i] * reverb_effect.input_gain;
            var wet: f32 = 0.0;

            // Simplified processing - in reality would use proper comb/allpass filter banks
            const decay_factor = reverb_effect.decay_time * 0.5;
            const diffusion_factor = reverb_effect.diffusion;

            // Simple approximation of reverb
            const state_index = (ch * samples_per_channel + i) % reverb_effect.state_buffer.len;
            const prev_state = reverb_effect.state_buffer[state_index];

            wet = dry * diffusion_factor + prev_state * decay_factor;
            reverb_effect.state_buffer[state_index] = wet;

            // Mix dry and wet
            output[channel_offset + i] = (dry * reverb_effect.dry_gain) + (wet * reverb_effect.wet_gain);
        }
    }
}

/// Process 3D reverb effect (more advanced than standard reverb)
pub fn processReverb3d(
    output: []f32,
    input: []const f32,
    reverb_effect: *effect.Reverb3dEffect,
    sample_rate: u32,
) void {
    std.debug.assert(output.len == input.len);

    if (reverb_effect.mode == .disabled) {
        @memcpy(output, input);
        return;
    }

    const samples_per_channel = input.len / reverb_effect.channel_count;

    // 3D reverb adds early reflections and late reverberation
    const pre_delay_samples = @as(usize, @intFromFloat(
        (reverb_effect.pre_delay / 1000.0) * @as(f32, @floatFromInt(sample_rate)),
    ));

    for (0..reverb_effect.channel_count) |ch| {
        const channel_offset = ch * samples_per_channel;

        for (0..samples_per_channel) |i| {
            const dry = input[channel_offset + i] * reverb_effect.input_gain;

            // Simple 3D reverb approximation
            const state_index = (ch * samples_per_channel + i) % reverb_effect.state_buffer.len;

            // Early reflections
            var early: f32 = 0.0;
            if (i >= pre_delay_samples) {
                const early_index = (state_index + reverb_effect.state_buffer.len - pre_delay_samples) %
                    reverb_effect.state_buffer.len;
                early = reverb_effect.state_buffer[early_index] * reverb_effect.reflection_gain;
            }

            // Late reverberation
            const late = reverb_effect.state_buffer[state_index] * reverb_effect.decay_time * 0.5;

            // Update state with feedback
            const feedback = dry * reverb_effect.diffusion + late * 0.7;
            reverb_effect.state_buffer[state_index] = feedback;

            // Mix all components
            const wet = early + (late * reverb_effect.reverb_gain);
            output[channel_offset + i] = (dry * reverb_effect.dry_gain) + (wet * reverb_effect.wet_gain);
        }
    }
}

/// Process biquad filter effect
pub fn processBiquadFilter(
    output: []f32,
    input: []const f32,
    filter_effect: *effect.BiquadFilterEffect,
) void {
    std.debug.assert(output.len == input.len);

    const samples_per_channel = input.len / filter_effect.channel_count;

    for (0..filter_effect.channel_count) |ch| {
        const channel_offset = ch * samples_per_channel;
        const state = &filter_effect.state[ch];

        for (0..samples_per_channel) |i| {
            const sample = input[channel_offset + i];
            output[channel_offset + i] = helpers.BiquadFilterHelper.processSample(
                sample,
                filter_effect.numerator,
                filter_effect.denominator,
                state,
            );
        }
    }
}

/// Process limiter effect
pub fn processLimiter(
    output: []f32,
    input: []const f32,
    limiter_effect: *effect.LimiterEffect,
    sample_rate: u32,
) void {
    std.debug.assert(output.len == input.len);

    const samples_per_channel = input.len / limiter_effect.channel_count;

    // Calculate attack and release coefficients
    const attack_coef = calculateEnvelopeCoef(limiter_effect.attack_time, sample_rate);
    const release_coef = calculateEnvelopeCoef(limiter_effect.release_time, sample_rate);

    for (0..limiter_effect.channel_count) |ch| {
        const channel_offset = ch * samples_per_channel;
        const envelope = &limiter_effect.envelope[ch];

        for (0..samples_per_channel) |i| {
            const input_sample = input[channel_offset + i] * limiter_effect.input_gain;
            const abs_sample = @abs(input_sample);

            // Update envelope follower
            if (abs_sample > envelope.*) {
                envelope.* += attack_coef * (abs_sample - envelope.*);
            } else {
                envelope.* += release_coef * (abs_sample - envelope.*);
            }

            // Calculate gain reduction
            var gain: f32 = 1.0;
            if (envelope.* > limiter_effect.threshold) {
                gain = limiter_effect.threshold / envelope.*;
            }

            // Apply gain reduction and output gain
            output[channel_offset + i] = input_sample * gain * limiter_effect.output_gain;
        }
    }
}

/// Get comb filter delays based on reverb mode and sample rate
fn getCombDelays(mode: effect.ReverbEffect.ReverbMode, sample_rate: u32) [4]usize {
    const base_delays = switch (mode) {
        .room => [4]f32{ 29.7, 37.1, 41.1, 43.7 }, // milliseconds
        .hall => [4]f32{ 50.0, 56.0, 61.0, 68.0 },
        .plate => [4]f32{ 22.6, 26.9, 35.8, 39.7 },
        .disabled => [4]f32{ 0.0, 0.0, 0.0, 0.0 },
    };

    var delays: [4]usize = undefined;
    for (base_delays, 0..) |ms, i| {
        delays[i] = @intFromFloat((ms / 1000.0) * @as(f32, @floatFromInt(sample_rate)));
    }
    return delays;
}

/// Get allpass filter delays
fn getAllpassDelays(sample_rate: u32) [2]usize {
    const base_delays = [2]f32{ 5.0, 1.7 }; // milliseconds
    var delays: [2]usize = undefined;
    for (base_delays, 0..) |ms, i| {
        delays[i] = @intFromFloat((ms / 1000.0) * @as(f32, @floatFromInt(sample_rate)));
    }
    return delays;
}

/// Calculate envelope follower coefficient
fn calculateEnvelopeCoef(time_ms: f32, sample_rate: u32) f32 {
    // Convert time constant to coefficient for 1st order filter
    // coef = 1 - exp(-1 / (time * sample_rate))
    const time_samples = (time_ms / 1000.0) * @as(f32, @floatFromInt(sample_rate));
    return 1.0 - @exp(-1.0 / time_samples);
}

test "processDelay" {
    const testing = std.testing;
    const allocator = testing.allocator;

    var delay_effect = try effect.DelayEffect.init(allocator, 2, 4800); // 100ms at 48kHz
    defer delay_effect.deinit(allocator);

    delay_effect.delay_time_ms = 50.0;
    delay_effect.feedback_gain = 0.5;
    delay_effect.input_gain = 1.0;
    delay_effect.output_gain = 0.5;

    const input = [_]f32{ 1.0, 0.0, 0.5, 0.0, 0.25, 0.0, 0.0, 0.0 };
    var output: [8]f32 = undefined;

    processDelay(&output, &input, &delay_effect, 48000);

    // Output should have delayed signal mixed in
    try testing.expect(output[0] == input[0]); // First sample has no delay yet
}

test "processBiquadFilter" {
    const testing = std.testing;
    const allocator = testing.allocator;

    var filter = try effect.BiquadFilterEffect.init(allocator, 1);
    defer filter.deinit(allocator);

    // Set up a simple low-pass filter
    const lp = helpers.BiquadFilterHelper.designLowPass(1000.0, 48000.0, 0.707);
    filter.numerator = lp.numerator;
    filter.denominator = lp.denominator;

    const input = [_]f32{ 1.0, -1.0, 1.0, -1.0 }; // High frequency content
    var output: [4]f32 = undefined;

    processBiquadFilter(&output, &input, &filter);

    // Output should be filtered (reduced amplitude at high frequencies)
    try testing.expect(@abs(output[1]) < @abs(input[1]));
}

test "processLimiter" {
    const testing = std.testing;
    const allocator = testing.allocator;

    var limiter = try effect.LimiterEffect.init(allocator, 1);
    defer limiter.deinit(allocator);

    limiter.threshold = 0.5;
    limiter.input_gain = 1.0;
    limiter.output_gain = 1.0;

    const input = [_]f32{ 0.3, 0.7, 0.9, 0.4 }; // Some samples exceed threshold
    var output: [4]f32 = undefined;

    processLimiter(&output, &input, &limiter, 48000);

    // Samples above threshold should be reduced
    try testing.expect(@abs(output[1]) <= limiter.threshold + 0.1); // Allow small overshoot
}
