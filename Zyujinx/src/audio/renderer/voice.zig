// Voice information and state management
const std = @import("std");
const common = @import("common.zig");
const SampleFormat = common.SampleFormat;

/// Play state of a voice
pub const PlayState = enum(u8) {
    started = 0,
    stopped = 1,
    paused = 2,
};

/// Decoding behaviour flags (added in REV5)
pub const DecodingBehaviour = packed struct(u8) {
    /// Skip pitch and sample rate conversion
    skip_pitch_and_src: bool = false,
    /// Play all samples without dropping any
    play_samples_without_drop: bool = false,
    _padding: u6 = 0,
};

/// Biquad filter parameters (2nd order IIR filter)
pub const BiquadFilterParameter = struct {
    enable: bool,
    numerator: [3]f32, // b0, b1, b2
    denominator: [2]f32, // a1, a2

    pub fn init() BiquadFilterParameter {
        return .{
            .enable = false,
            .numerator = [_]f32{0.0} ** 3,
            .denominator = [_]f32{0.0} ** 2,
        };
    }
};

/// Wave buffer for audio data
pub const WaveBuffer = struct {
    /// Buffer address (guest memory)
    buffer: u64,
    /// Buffer size in bytes
    buffer_size: u64,
    /// Start sample position
    start_sample_offset: u32,
    /// End sample position
    end_sample_offset: u32,
    /// Loop start sample (if looping)
    loop_start_sample_offset: u32,
    /// Loop end sample (if looping)
    loop_end_sample_offset: u32,
    /// Loop count (0 = no loop, -1 = infinite loop)
    loop_count: i32,
    /// Is looping enabled
    is_looping: bool,
    /// Has been fully played
    is_end_of_stream: bool,

    pub fn init() WaveBuffer {
        return .{
            .buffer = 0,
            .buffer_size = 0,
            .start_sample_offset = 0,
            .end_sample_offset = 0,
            .loop_start_sample_offset = 0,
            .loop_end_sample_offset = 0,
            .loop_count = 0,
            .is_looping = false,
            .is_end_of_stream = false,
        };
    }
};

/// Voice channel information
pub const VoiceInfo = struct {
    // Voice state
    in_use: bool,
    is_new: bool,
    was_playing: bool,

    // Audio format
    sample_format: SampleFormat,
    sample_rate: u32,
    channels_count: u32,

    // Voice identification
    id: i32,
    node_id: i32,
    mix_id: i32,

    // Play state
    play_state: PlayState,
    previous_play_state: PlayState,

    // Priority and ordering
    priority: u32,
    sorting_order: u32,

    // Volume and pitch
    pitch: f32,
    volume: f32,
    previous_volume: f32,

    // Filters
    biquad_filters: [2]BiquadFilterParameter,

    // Wave buffers
    wave_buffers_count: u32,
    wave_buffers_index: u32,
    wave_buffers: [4]WaveBuffer,

    // Behaviour
    decoding_behaviour: DecodingBehaviour,

    // Channel resources
    channel_resource_ids: [6]i32,

    // Splitter
    splitter_id: u32,

    // Additional data (for ADPCM coefficients, etc.)
    data_source_state_address: u64,
    data_source_state_size: u64,

    pub fn init() VoiceInfo {
        return .{
            .in_use = false,
            .is_new = false,
            .was_playing = false,
            .sample_format = .invalid,
            .sample_rate = 0,
            .channels_count = 0,
            .id = -1,
            .node_id = common.Constants.invalid_node_id,
            .mix_id = common.Constants.unused_mix_id,
            .play_state = .stopped,
            .previous_play_state = .stopped,
            .priority = 0,
            .sorting_order = 0,
            .pitch = 1.0,
            .volume = 1.0,
            .previous_volume = 1.0,
            .biquad_filters = [_]BiquadFilterParameter{BiquadFilterParameter.init()} ** 2,
            .wave_buffers_count = 0,
            .wave_buffers_index = 0,
            .wave_buffers = [_]WaveBuffer{WaveBuffer.init()} ** 4,
            .decoding_behaviour = .{},
            .channel_resource_ids = [_]i32{-1} ** 6,
            .splitter_id = common.Constants.unused_splitter_id,
            .data_source_state_address = 0,
            .data_source_state_size = 0,
        };
    }

    /// Check if the voice is currently playing
    pub fn isPlaying(self: *const VoiceInfo) bool {
        return self.play_state == .started;
    }

    /// Check if the voice should be active
    pub fn shouldBeActive(self: *const VoiceInfo) bool {
        return self.in_use and self.isPlaying();
    }
};

/// Voice DSP state (used during processing)
pub const VoiceState = struct {
    /// Current playback position
    playback_position: f64,
    /// Fraction part for sample-rate conversion
    fraction: f64,
    /// ADPCM context (for GC-ADPCM)
    adpcm_context: AdpcmContext,
    /// Biquad filter states
    biquad_state: [2][2]f32, // 2 filters, 2 states each
    /// Previous samples for interpolation
    previous_samples: [4]f32,
    /// Loop count tracking
    loop_count: i32,

    pub const AdpcmContext = struct {
        coefficients: [16]i16,
        predictor: i32,
        scale: i32,
        yn1: i16,
        yn2: i16,

        pub fn init() AdpcmContext {
            return .{
                .coefficients = [_]i16{0} ** 16,
                .predictor = 0,
                .scale = 0,
                .yn1 = 0,
                .yn2 = 0,
            };
        }
    };

    pub fn init() VoiceState {
        return .{
            .playback_position = 0.0,
            .fraction = 0.0,
            .adpcm_context = AdpcmContext.init(),
            .biquad_state = [_][2]f32{[_]f32{0.0} ** 2} ** 2,
            .previous_samples = [_]f32{0.0} ** 4,
            .loop_count = 0,
        };
    }

    /// Reset the voice state
    pub fn reset(self: *VoiceState) void {
        self.* = init();
    }
};

/// Voice context - manages all voices
pub const VoiceContext = struct {
    allocator: std.mem.Allocator,
    voices: []VoiceInfo,
    voice_states_cpu: []VoiceState,
    voice_states_dsp: []VoiceState,
    sorted_voices: []i32,
    voice_count: usize,

    pub fn init(allocator: std.mem.Allocator, voice_count: usize) !VoiceContext {
        const voices = try allocator.alloc(VoiceInfo, voice_count);
        errdefer allocator.free(voices);

        const voice_states_cpu = try allocator.alloc(VoiceState, voice_count * common.Constants.voice_channel_count_max);
        errdefer allocator.free(voice_states_cpu);

        const voice_states_dsp = try allocator.alloc(VoiceState, voice_count * common.Constants.voice_channel_count_max);
        errdefer allocator.free(voice_states_dsp);

        const sorted_voices = try allocator.alloc(i32, voice_count);
        errdefer allocator.free(sorted_voices);

        // Initialize all voices
        for (voices, 0..) |*voice, i| {
            voice.* = VoiceInfo.init();
            voice.id = @intCast(i);
        }

        for (voice_states_cpu) |*state| {
            state.* = VoiceState.init();
        }

        for (voice_states_dsp) |*state| {
            state.* = VoiceState.init();
        }

        for (sorted_voices, 0..) |*index, i| {
            index.* = @intCast(i);
        }

        return .{
            .allocator = allocator,
            .voices = voices,
            .voice_states_cpu = voice_states_cpu,
            .voice_states_dsp = voice_states_dsp,
            .sorted_voices = sorted_voices,
            .voice_count = voice_count,
        };
    }

    pub fn deinit(self: *VoiceContext) void {
        self.allocator.free(self.sorted_voices);
        self.allocator.free(self.voice_states_dsp);
        self.allocator.free(self.voice_states_cpu);
        self.allocator.free(self.voices);
    }

    /// Sort voices by priority and sorting order
    pub fn sortVoices(self: *VoiceContext) void {
        const voices = self.voices;
        const sorted = self.sorted_voices;

        // Simple insertion sort by priority (higher priority first), then by sorting order
        var i: usize = 1;
        while (i < sorted.len) : (i += 1) {
            const key = sorted[i];
            const key_voice = &voices[@intCast(key)];
            var j: isize = @as(isize, @intCast(i)) - 1;

            while (j >= 0) {
                const current_voice = &voices[@intCast(sorted[@intCast(j)])];

                // Higher priority comes first
                if (current_voice.priority > key_voice.priority) break;
                if (current_voice.priority == key_voice.priority and
                    current_voice.sorting_order <= key_voice.sorting_order) break;

                sorted[@intCast(j + 1)] = sorted[@intCast(j)];
                j -= 1;
            }
            sorted[@intCast(j + 1)] = key;
        }
    }

    /// Get voice state for a specific channel
    pub fn getVoiceState(self: *VoiceContext, voice_index: usize, channel: usize, use_dsp: bool) *VoiceState {
        const offset = voice_index * common.Constants.voice_channel_count_max + channel;
        if (use_dsp) {
            return &self.voice_states_dsp[offset];
        } else {
            return &self.voice_states_cpu[offset];
        }
    }
};
