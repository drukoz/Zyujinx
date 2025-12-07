// Audio mixing system
const std = @import("std");
const common = @import("common.zig");

/// Mix information
pub const MixInfo = struct {
    in_use: bool,
    mix_id: i32,
    node_id: i32,
    sample_rate: u32,
    buffer_count: u32,

    // Volume and mixing
    volume: f32,
    mix_buffer_offset: u32,

    // Destination
    destination_mix_id: i32,
    destination_splitter_id: u32,

    // Effects
    effect_count: u32,

    pub fn init() MixInfo {
        return .{
            .in_use = false,
            .mix_id = common.Constants.unused_mix_id,
            .node_id = common.Constants.invalid_node_id,
            .sample_rate = 0,
            .buffer_count = 0,
            .volume = 1.0,
            .mix_buffer_offset = 0,
            .destination_mix_id = common.Constants.unused_mix_id,
            .destination_splitter_id = common.Constants.unused_splitter_id,
            .effect_count = 0,
        };
    }

    pub fn isFinalMix(self: *const MixInfo) bool {
        return self.mix_id == common.Constants.final_mix_id;
    }
};

/// Mix context - manages all mixes
pub const MixContext = struct {
    allocator: std.mem.Allocator,
    mixes: []MixInfo,
    sorted_mixes: []i32,
    mix_count: usize,
    mix_buffer_count: u32,

    pub fn init(allocator: std.mem.Allocator, mix_count: usize, mix_buffer_count: u32) !MixContext {
        const mixes = try allocator.alloc(MixInfo, mix_count);
        errdefer allocator.free(mixes);

        const sorted_mixes = try allocator.alloc(i32, mix_count);
        errdefer allocator.free(sorted_mixes);

        // Initialize all mixes
        for (mixes, 0..) |*mix, i| {
            mix.* = MixInfo.init();
            mix.mix_id = @intCast(i);
        }

        // Final mix is always at index 0
        mixes[0].in_use = true;
        mixes[0].mix_id = common.Constants.final_mix_id;

        for (sorted_mixes, 0..) |*index, i| {
            index.* = @intCast(i);
        }

        return .{
            .allocator = allocator,
            .mixes = mixes,
            .sorted_mixes = sorted_mixes,
            .mix_count = mix_count,
            .mix_buffer_count = mix_buffer_count,
        };
    }

    pub fn deinit(self: *MixContext) void {
        self.allocator.free(self.sorted_mixes);
        self.allocator.free(self.mixes);
    }

    /// Sort mixes by dependency order (topological sort)
    pub fn sortMixes(self: *MixContext) void {
        // Simple bubble sort by destination mix ID
        // In real implementation, this would be a proper topological sort
        var changed = true;
        while (changed) {
            changed = false;
            var i: usize = 1;
            while (i < self.sorted_mixes.len) : (i += 1) {
                const current_idx = self.sorted_mixes[i];
                const prev_idx = self.sorted_mixes[i - 1];

                const current = &self.mixes[@intCast(current_idx)];
                const prev = &self.mixes[@intCast(prev_idx)];

                // If current depends on prev, swap them
                if (current.in_use and prev.in_use and
                    current.destination_mix_id == prev.mix_id)
                {
                    self.sorted_mixes[i] = prev_idx;
                    self.sorted_mixes[i - 1] = current_idx;
                    changed = true;
                }
            }
        }
    }
};

/// Audio mixer - performs actual mixing operations
pub const AudioMixer = struct {
    /// Mix two buffers with volume control
    pub fn mix(dest: []f32, source: []const f32, volume: f32) void {
        std.debug.assert(dest.len == source.len);

        for (dest, source) |*d, s| {
            d.* += s * volume;
        }
    }

    /// Mix multiple channels to mono
    pub fn mixToMono(dest: []f32, sources: []const []const f32) void {
        const channel_count = sources.len;
        if (channel_count == 0) return;

        const sample_count = dest.len;
        @memset(dest, 0.0);

        const volume_per_channel = 1.0 / @as(f32, @floatFromInt(channel_count));

        for (sources) |source| {
            std.debug.assert(source.len == sample_count);
            for (dest, source) |*d, s| {
                d.* += s * volume_per_channel;
            }
        }
    }

    /// Mix stereo to surround (simple upmixing)
    pub fn upmixStereoToSurround(
        front_left: []f32,
        front_right: []f32,
        back_left: []f32,
        back_right: []f32,
        center: []f32,
        lfe: []f32,
        stereo_left: []const f32,
        stereo_right: []const f32,
    ) void {
        const sample_count = stereo_left.len;
        std.debug.assert(stereo_right.len == sample_count);

        for (0..sample_count) |i| {
            const left = stereo_left[i];
            const right = stereo_right[i];

            // Simple upmixing strategy
            front_left[i] = left;
            front_right[i] = right;
            back_left[i] = left * 0.7;
            back_right[i] = right * 0.7;
            center[i] = (left + right) * 0.5;
            lfe[i] = (left + right) * 0.3; // Low frequency
        }
    }

    /// Downmix surround to stereo
    pub fn downmixSurroundToStereo(
        stereo_left: []f32,
        stereo_right: []f32,
        front_left: []const f32,
        front_right: []const f32,
        back_left: []const f32,
        back_right: []const f32,
        center: []const f32,
        lfe: []const f32,
    ) void {
        const sample_count = front_left.len;

        for (0..sample_count) |i| {
            const center_contrib = center[i] * 0.707; // -3dB
            const surround_contrib_l = back_left[i] * 0.707;
            const surround_contrib_r = back_right[i] * 0.707;
            const lfe_contrib = lfe[i] * 0.5;

            stereo_left[i] = front_left[i] + center_contrib + surround_contrib_l + lfe_contrib;
            stereo_right[i] = front_right[i] + center_contrib + surround_contrib_r + lfe_contrib;
        }
    }

    /// Apply volume ramping to avoid clicks
    pub fn applyVolumeRamp(
        buffer: []f32,
        start_volume: f32,
        end_volume: f32,
    ) void {
        const sample_count = buffer.len;
        if (sample_count == 0) return;

        const delta = (end_volume - start_volume) / @as(f32, @floatFromInt(sample_count));

        for (buffer, 0..) |*sample, i| {
            const volume = start_volume + delta * @as(f32, @floatFromInt(i));
            sample.* *= volume;
        }
    }

    /// Clear buffer
    pub fn clear(buffer: []f32) void {
        @memset(buffer, 0.0);
    }

    /// Copy buffer
    pub fn copy(dest: []f32, source: []const f32) void {
        std.debug.assert(dest.len == source.len);
        @memcpy(dest, source);
    }

    /// Apply gain to buffer
    pub fn applyGain(buffer: []f32, gain: f32) void {
        for (buffer) |*sample| {
            sample.* *= gain;
        }
    }
};

test "AudioMixer basic mixing" {
    const testing = std.testing;

    var dest = [_]f32{0.0} ** 4;
    const source = [_]f32{ 1.0, 2.0, 3.0, 4.0 };

    AudioMixer.mix(&dest, &source, 0.5);

    try testing.expectEqual(@as(f32, 0.5), dest[0]);
    try testing.expectEqual(@as(f32, 1.0), dest[1]);
    try testing.expectEqual(@as(f32, 1.5), dest[2]);
    try testing.expectEqual(@as(f32, 2.0), dest[3]);
}
