const std = @import("std");

/// Nintendo ADPCM (Adaptive Differential Pulse Code Modulation) decoder
/// Used for game audio compression on Nintendo Switch
/// ADPCM decoder state
pub const ADPCMState = struct {
    predictor: i16,
    step_index: i16,

    pub fn init() ADPCMState {
        return .{
            .predictor = 0,
            .step_index = 0,
        };
    }

    pub fn reset(self: *ADPCMState) void {
        self.predictor = 0;
        self.step_index = 0;
    }
};

/// Nintendo ADPCM coefficients (IMA ADPCM variant)
const step_table = [89]i16{
    7,     8,     9,     10,    11,    12,    13,    14,    16,    17,
    19,    21,    23,    25,    28,    31,    34,    37,    41,    45,
    50,    55,    60,    66,    73,    80,    88,    97,    107,   118,
    130,   143,   157,   173,   190,   209,   230,   253,   279,   307,
    337,   371,   408,   449,   494,   544,   598,   658,   724,   796,
    876,   963,   1060,  1166,  1282,  1411,  1552,  1707,  1878,  2066,
    2272,  2499,  2749,  3024,  3327,  3660,  4026,  4428,  4871,  5358,
    5894,  6484,  7132,  7845,  8630,  9493,  10442, 11487, 12635, 13899,
    15289, 16818, 18500, 20350, 22385, 24623, 27086, 29794, 32767,
};

const index_table = [16]i8{
    -1, -1, -1, -1, 2, 4, 6, 8,
    -1, -1, -1, -1, 2, 4, 6, 8,
};

/// Decode a single ADPCM nibble (4 bits) to 16-bit PCM
pub fn decodeNibble(nibble: u4, state: *ADPCMState) i16 {
    const step = step_table[@intCast(state.step_index)];

    // Calculate difference
    var diff: i32 = 0;
    if ((nibble & 4) != 0) diff += step;
    if ((nibble & 2) != 0) diff += step >> 1;
    if ((nibble & 1) != 0) diff += step >> 2;
    diff += step >> 3;

    // Apply sign
    if ((nibble & 8) != 0) {
        diff = -diff;
    }

    // Update predictor
    var predictor = @as(i32, state.predictor) + diff;
    predictor = std.math.clamp(predictor, -32768, 32767);
    state.predictor = @intCast(predictor);

    // Update step index
    var step_index = state.step_index + index_table[nibble];
    step_index = std.math.clamp(step_index, 0, 88);
    state.step_index = step_index;

    return state.predictor;
}

/// Decode ADPCM data to 16-bit PCM
/// Each byte contains two 4-bit ADPCM samples
pub fn decode(
    allocator: std.mem.Allocator,
    adpcm_data: []const u8,
    channel_count: u32,
    initial_state: ?ADPCMState,
) ![]i16 {
    const sample_count = adpcm_data.len * 2; // 2 samples per byte
    const pcm_data = try allocator.alloc(i16, sample_count);
    errdefer allocator.free(pcm_data);

    var state = initial_state orelse ADPCMState.init();

    for (adpcm_data, 0..) |byte, i| {
        // Low nibble (first sample)
        const low_nibble: u4 = @intCast(byte & 0x0F);
        pcm_data[i * 2] = decodeNibble(low_nibble, &state);

        // High nibble (second sample)
        const high_nibble: u4 = @intCast((byte >> 4) & 0x0F);
        pcm_data[i * 2 + 1] = decodeNibble(high_nibble, &state);
    }

    // Handle multi-channel interleaving if needed
    // For multi-channel, samples are typically arranged as:
    // [L0, R0, L1, R1, ...] for stereo
    // [C0, L0, R0, C1, L1, R1, ...] for 5.1, etc.
    // This single-channel decoder handles one channel at a time
    // Caller should invoke decode() separately for each channel and interleave
    _ = channel_count;

    return pcm_data;
}

/// Decode interleaved multi-channel ADPCM
pub fn decodeMultiChannel(
    allocator: std.mem.Allocator,
    adpcm_data: []const u8,
    channel_count: u32,
    samples_per_channel: u32,
    initial_states: ?[]ADPCMState,
) ![]i16 {
    const total_samples = samples_per_channel * channel_count;
    const pcm_data = try allocator.alloc(i16, total_samples);
    errdefer allocator.free(pcm_data);

    // Initialize states for each channel
    var states = try allocator.alloc(ADPCMState, channel_count);
    defer allocator.free(states);

    if (initial_states) |init| {
        @memcpy(states, init);
    } else {
        for (states) |*state| {
            state.* = ADPCMState.init();
        }
    }

    // Decode each channel
    const bytes_per_channel = (samples_per_channel + 1) / 2;

    for (0..channel_count) |ch| {
        const channel_offset = ch * bytes_per_channel;
        var sample_idx: usize = 0;

        for (0..bytes_per_channel) |byte_idx| {
            if (channel_offset + byte_idx >= adpcm_data.len) break;

            const byte = adpcm_data[channel_offset + byte_idx];

            // Low nibble
            if (sample_idx < samples_per_channel) {
                const low_nibble: u4 = @intCast(byte & 0x0F);
                const sample = decodeNibble(low_nibble, &states[ch]);
                pcm_data[sample_idx * channel_count + ch] = sample;
                sample_idx += 1;
            }

            // High nibble
            if (sample_idx < samples_per_channel) {
                const high_nibble: u4 = @intCast((byte >> 4) & 0x0F);
                const sample = decodeNibble(high_nibble, &states[ch]);
                pcm_data[sample_idx * channel_count + ch] = sample;
                sample_idx += 1;
            }
        }
    }

    return pcm_data;
}

/// Convert 16-bit PCM to 32-bit float [-1.0, 1.0]
pub fn pcmToFloat(pcm: []const i16, output: []f32) void {
    std.debug.assert(pcm.len == output.len);

    for (pcm, 0..) |sample, i| {
        output[i] = @as(f32, @floatFromInt(sample)) / 32768.0;
    }
}

/// Convert 32-bit float [-1.0, 1.0] to 16-bit PCM
pub fn floatToPcm(float_data: []const f32, output: []i16) void {
    std.debug.assert(float_data.len == output.len);

    for (float_data, 0..) |sample, i| {
        const clamped = std.math.clamp(sample, -1.0, 1.0);
        output[i] = @intFromFloat(clamped * 32767.0);
    }
}

/// Stream decoder for large audio files
pub const ADPCMStreamDecoder = struct {
    allocator: std.mem.Allocator,
    states: []ADPCMState,
    channel_count: u32,
    buffer_size: usize,

    pub fn init(allocator: std.mem.Allocator, channel_count: u32, buffer_size: usize) !ADPCMStreamDecoder {
        const states = try allocator.alloc(ADPCMState, channel_count);
        for (states) |*state| {
            state.* = ADPCMState.init();
        }

        return .{
            .allocator = allocator,
            .states = states,
            .channel_count = channel_count,
            .buffer_size = buffer_size,
        };
    }

    pub fn deinit(self: *ADPCMStreamDecoder) void {
        self.allocator.free(self.states);
    }

    pub fn reset(self: *ADPCMStreamDecoder) void {
        for (self.states) |*state| {
            state.reset();
        }
    }

    /// Decode a chunk of ADPCM data
    pub fn decodeChunk(self: *ADPCMStreamDecoder, adpcm_chunk: []const u8, output: []i16) !usize {
        const samples_per_channel = adpcm_chunk.len * 2 / self.channel_count;
        const total_samples = @min(samples_per_channel * self.channel_count, output.len);

        const bytes_per_channel = (samples_per_channel + 1) / 2;

        for (0..self.channel_count) |ch| {
            const channel_offset = ch * bytes_per_channel;
            var sample_idx: usize = 0;

            for (0..bytes_per_channel) |byte_idx| {
                if (channel_offset + byte_idx >= adpcm_chunk.len) break;

                const byte = adpcm_chunk[channel_offset + byte_idx];

                // Low nibble
                if (sample_idx < samples_per_channel) {
                    const out_idx = sample_idx * self.channel_count + ch;
                    if (out_idx >= output.len) break;

                    const low_nibble: u4 = @intCast(byte & 0x0F);
                    output[out_idx] = decodeNibble(low_nibble, &self.states[ch]);
                    sample_idx += 1;
                }

                // High nibble
                if (sample_idx < samples_per_channel) {
                    const out_idx = sample_idx * self.channel_count + ch;
                    if (out_idx >= output.len) break;

                    const high_nibble: u4 = @intCast((byte >> 4) & 0x0F);
                    output[out_idx] = decodeNibble(high_nibble, &self.states[ch]);
                    sample_idx += 1;
                }
            }
        }

        return total_samples;
    }
};

/// Calculate decoded size from ADPCM size
pub fn calculateDecodedSize(adpcm_size: usize) usize {
    return adpcm_size * 2; // 2 samples per byte
}

/// Calculate ADPCM size from PCM sample count
pub fn calculateEncodedSize(sample_count: usize) usize {
    return (sample_count + 1) / 2; // 2 samples per byte, round up
}
