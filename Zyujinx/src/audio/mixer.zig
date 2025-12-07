const std = @import("std");

/// Audio voice mixer supporting up to 256 simultaneous voices
/// Handles volume, pan, and mixing to output buffers
pub const Voice = struct {
    /// Voice state
    active: bool,
    paused: bool,

    /// Playback state
    sample_buffer: []const f32,
    position: f64, // Fractional position for smooth playback
    playback_rate: f32, // 1.0 = normal speed
    loop_start: usize,
    loop_end: usize,
    loop_enabled: bool,

    /// Volume and panning
    volume: f32, // 0.0 to 1.0
    pan: f32, // -1.0 (left) to 1.0 (right)

    /// Priority for voice stealing
    priority: u8, // 0-255, higher = more important

    /// Sample format
    channels: u8, // 1 = mono, 2 = stereo

    /// Voice ID for tracking
    id: u32,

    pub fn init(id: u32) Voice {
        return .{
            .active = false,
            .paused = false,
            .sample_buffer = &[_]f32{},
            .position = 0.0,
            .playback_rate = 1.0,
            .loop_start = 0,
            .loop_end = 0,
            .loop_enabled = false,
            .volume = 1.0,
            .pan = 0.0,
            .priority = 128,
            .channels = 2,
            .id = id,
        };
    }

    pub fn start(self: *Voice, samples: []const f32, channels: u8) void {
        self.sample_buffer = samples;
        self.position = 0.0;
        self.channels = channels;
        self.active = true;
        self.paused = false;
    }

    pub fn stop(self: *Voice) void {
        self.active = false;
        self.position = 0.0;
    }

    pub fn pause(self: *Voice) void {
        self.paused = true;
    }

    pub fn unpause(self: *Voice) void {
        self.paused = false;
    }

    pub fn isPlaying(self: *const Voice) bool {
        return self.active and !self.paused;
    }

    pub fn setLoop(self: *Voice, loop_start: usize, loop_end: usize) void {
        self.loop_start = loop_start;
        self.loop_end = loop_end;
        self.loop_enabled = true;
    }
};

pub const Mixer = struct {
    allocator: std.mem.Allocator,
    voices: []Voice,
    max_voices: usize,
    output_channels: u32,
    sample_rate: u32,

    // Temporary mixing buffers (avoid allocation in hot path)
    mix_buffer_l: []f32,
    mix_buffer_r: []f32,
    master_volume: f32,

    const MAX_VOICES = 256;

    pub fn init(
        allocator: std.mem.Allocator,
        max_voices: usize,
        output_channels: u32,
        sample_rate: u32,
        buffer_size: usize,
    ) !Mixer {
        const voice_count = @min(max_voices, MAX_VOICES);
        const voices = try allocator.alloc(Voice, voice_count);

        for (voices, 0..) |*voice, i| {
            voice.* = Voice.init(@intCast(i));
        }

        const mix_buffer_l = try allocator.alloc(f32, buffer_size);
        const mix_buffer_r = try allocator.alloc(f32, buffer_size);

        return .{
            .allocator = allocator,
            .voices = voices,
            .max_voices = voice_count,
            .output_channels = output_channels,
            .sample_rate = sample_rate,
            .mix_buffer_l = mix_buffer_l,
            .mix_buffer_r = mix_buffer_r,
            .master_volume = 1.0,
        };
    }

    pub fn deinit(self: *Mixer) void {
        self.allocator.free(self.voices);
        self.allocator.free(self.mix_buffer_l);
        self.allocator.free(self.mix_buffer_r);
    }

    /// Allocate a voice for playback
    pub fn allocateVoice(self: *Mixer, priority: u8) ?*Voice {
        // First, try to find an inactive voice
        for (self.voices) |*voice| {
            if (!voice.active) {
                voice.priority = priority;
                return voice;
            }
        }

        // No inactive voices, steal lowest priority voice
        var lowest_priority: u8 = 255;
        var lowest_voice: ?*Voice = null;

        for (self.voices) |*voice| {
            if (voice.priority < lowest_priority or
                (voice.priority == lowest_priority and priority > voice.priority))
            {
                lowest_priority = voice.priority;
                lowest_voice = voice;
            }
        }

        if (lowest_voice) |voice| {
            if (priority > voice.priority) {
                voice.stop();
                voice.priority = priority;
                return voice;
            }
        }

        return null;
    }

    /// Free a voice
    pub fn freeVoice(self: *Mixer, voice_id: u32) void {
        if (voice_id < self.voices.len) {
            self.voices[voice_id].stop();
        }
    }

    /// Mix all active voices into output buffer
    pub fn mix(self: *Mixer, output: []f32, frame_count: usize) void {
        const total_samples = frame_count * self.output_channels;
        std.debug.assert(output.len >= total_samples);

        // Clear output
        @memset(output[0..total_samples], 0.0);

        // Clear temp buffers
        @memset(self.mix_buffer_l[0..frame_count], 0.0);
        @memset(self.mix_buffer_r[0..frame_count], 0.0);

        // Mix each active voice
        for (self.voices) |*voice| {
            if (!voice.isPlaying()) continue;

            self.mixVoice(voice, frame_count);
        }

        // Copy to output with interleaving
        if (self.output_channels == 1) {
            // Mono output
            for (0..frame_count) |i| {
                output[i] = (self.mix_buffer_l[i] + self.mix_buffer_r[i]) * 0.5;
            }
        } else {
            // Stereo output
            for (0..frame_count) |i| {
                output[i * 2] = self.mix_buffer_l[i];
                output[i * 2 + 1] = self.mix_buffer_r[i];
            }
        }
    }

    fn mixVoice(self: *Mixer, voice: *Voice, frame_count: usize) void {
        const sample_count = voice.sample_buffer.len / voice.channels;

        // Calculate pan coefficients
        const pan_radians = (voice.pan + 1.0) * std.math.pi / 4.0; // -1..1 -> 0..π/2
        const left_gain = @cos(pan_radians) * voice.volume;
        const right_gain = @sin(pan_radians) * voice.volume;

        var i: usize = 0;
        while (i < frame_count) : (i += 1) {
            const pos = @as(usize, @intFromFloat(voice.position));

            // Check if we've reached the end
            if (pos >= sample_count) {
                if (voice.loop_enabled and voice.loop_end > voice.loop_start) {
                    voice.position = @floatFromInt(voice.loop_start);
                    continue;
                } else {
                    voice.stop();
                    break;
                }
            }

            // Sample with linear interpolation
            const frac = voice.position - @floor(voice.position);
            const next_pos = @min(pos + 1, sample_count - 1);

            var left_sample: f32 = 0.0;
            var right_sample: f32 = 0.0;

            if (voice.channels == 1) {
                // Mono source
                const s0 = voice.sample_buffer[pos];
                const s1 = voice.sample_buffer[next_pos];
                const sample = s0 * @as(f32, @floatCast(1.0 - frac)) + s1 * @as(f32, @floatCast(frac));
                left_sample = sample;
                right_sample = sample;
            } else {
                // Stereo source
                const left_idx = pos * 2;
                const right_idx = pos * 2 + 1;
                const next_left_idx = next_pos * 2;
                const next_right_idx = next_pos * 2 + 1;

                if (next_right_idx < voice.sample_buffer.len) {
                    const l0 = voice.sample_buffer[left_idx];
                    const l1 = voice.sample_buffer[next_left_idx];
                    const r0 = voice.sample_buffer[right_idx];
                    const r1 = voice.sample_buffer[next_right_idx];

                    left_sample = l0 * @as(f32, @floatCast(1.0 - frac)) + l1 * @as(f32, @floatCast(frac));
                    right_sample = r0 * @as(f32, @floatCast(1.0 - frac)) + r1 * @as(f32, @floatCast(frac));
                }
            }

            // Apply panning and add to mix buffers with master volume
            self.mix_buffer_l[i] += left_sample * left_gain * self.master_volume;
            self.mix_buffer_r[i] += right_sample * right_gain * self.master_volume;

            // Advance position
            voice.position += voice.playback_rate;
        }
    }

    /// Get number of active voices
    pub fn getActiveVoiceCount(self: *const Mixer) usize {
        var count: usize = 0;
        for (self.voices) |*voice| {
            if (voice.isPlaying()) count += 1;
        }
        return count;
    }

    /// Stop all voices
    pub fn stopAll(self: *Mixer) void {
        for (self.voices) |*voice| {
            voice.stop();
        }
    }

    /// Pause all voices
    pub fn pauseAll(self: *Mixer) void {
        for (self.voices) |*voice| {
            if (voice.active) voice.pause();
        }
    }

    /// Resume all voices
    pub fn resumeAll(self: *Mixer) void {
        for (self.voices) |*voice| {
            if (voice.active) voice.unpause();
        }
    }

    /// Set master volume (applies to all voices)
    pub fn setMasterVolume(self: *Mixer, volume: f32) void {
        // Clamp volume to valid range [0.0, 2.0]
        // Allow > 1.0 for audio boost, but cap at 2.0 to prevent extreme clipping
        self.master_volume = @max(0.0, @min(2.0, volume));
    }
};
