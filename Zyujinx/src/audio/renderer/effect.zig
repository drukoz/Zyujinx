// Audio effect types and processing
const std = @import("std");
const common = @import("common.zig");

/// Effect type enumeration
pub const EffectType = enum(u8) {
    invalid = 0,
    buffer_mix = 1,
    auxiliary_buffer = 2,
    delay = 3,
    reverb = 4,
    reverb_3d = 5,
    biquad_filter = 6,
    limiter = 7,
    compressor = 8,
    capture_buffer = 9,
};

/// Effect usage state
pub const UsageState = enum(u8) {
    invalid = 0,
    initialized = 1,
    enabled = 2,
    disabled = 3,
};

/// Base effect state
pub const BaseEffect = struct {
    effect_type: EffectType,
    is_enabled: bool,
    buffer_unmapped: bool,
    usage_state: UsageState,
    mix_id: i32,
    processing_order: u32,
    work_buffer_addresses: [2]u64,
    work_buffer_sizes: [2]u64,

    pub fn init(effect_type: EffectType) BaseEffect {
        return .{
            .effect_type = effect_type,
            .is_enabled = false,
            .buffer_unmapped = false,
            .usage_state = .invalid,
            .mix_id = common.Constants.unused_mix_id,
            .processing_order = std.math.maxInt(u32),
            .work_buffer_addresses = [_]u64{0} ** 2,
            .work_buffer_sizes = [_]u64{0} ** 2,
        };
    }

    pub fn isValid(self: *const BaseEffect) bool {
        return self.usage_state != .invalid;
    }
};

/// Delay effect parameters
pub const DelayEffect = struct {
    base: BaseEffect,

    // Parameters
    delay_time_ms: f32,
    feedback_gain: f32,
    input_gain: f32,
    output_gain: f32,
    channel_count: u32,
    max_delay_samples: u32,

    // State
    delay_lines: []f32, // Circular buffer per channel

    pub fn init(allocator: std.mem.Allocator, channel_count: u32, max_delay_samples: u32) !DelayEffect {
        const delay_lines = try allocator.alloc(f32, channel_count * max_delay_samples);
        @memset(delay_lines, 0.0);

        return .{
            .base = BaseEffect.init(.delay),
            .delay_time_ms = 0.0,
            .feedback_gain = 0.0,
            .input_gain = 1.0,
            .output_gain = 1.0,
            .channel_count = channel_count,
            .max_delay_samples = max_delay_samples,
            .delay_lines = delay_lines,
        };
    }

    pub fn deinit(self: *DelayEffect, allocator: std.mem.Allocator) void {
        allocator.free(self.delay_lines);
    }
};

/// Reverb effect parameters
pub const ReverbEffect = struct {
    base: BaseEffect,

    // Parameters
    mode: ReverbMode,
    decay_time: f32,
    hf_decay_ratio: f32,
    diffusion: f32,
    density: f32,
    input_gain: f32,
    output_gain: f32,
    dry_gain: f32,
    wet_gain: f32,
    channel_count: u32,

    // State (delay lines, all-pass filters, etc.)
    state_buffer: []f32,

    pub const ReverbMode = enum(u8) {
        room = 0,
        hall = 1,
        plate = 2,
        disabled = 3,
    };

    pub fn init(allocator: std.mem.Allocator, channel_count: u32, state_size: usize) !ReverbEffect {
        const state_buffer = try allocator.alloc(f32, state_size);
        @memset(state_buffer, 0.0);

        return .{
            .base = BaseEffect.init(.reverb),
            .mode = .disabled,
            .decay_time = 1.0,
            .hf_decay_ratio = 0.5,
            .diffusion = 0.5,
            .density = 0.5,
            .input_gain = 1.0,
            .output_gain = 1.0,
            .dry_gain = 1.0,
            .wet_gain = 0.0,
            .channel_count = channel_count,
            .state_buffer = state_buffer,
        };
    }

    pub fn deinit(self: *ReverbEffect, allocator: std.mem.Allocator) void {
        allocator.free(self.state_buffer);
    }
};

/// 3D Reverb effect (more advanced than standard reverb)
pub const Reverb3dEffect = struct {
    base: BaseEffect,

    // Parameters
    mode: ReverbMode,
    room_size: f32,
    decay_time: f32,
    hf_decay_ratio: f32,
    diffusion: f32,
    density: f32,
    pre_delay: f32, // Can be up to 350ms in newer revisions
    input_gain: f32,
    output_gain: f32,
    dry_gain: f32,
    wet_gain: f32,
    channel_count: u32,

    // Advanced parameters
    reflection_gain: f32,
    reflection_delay: f32,
    reverb_gain: f32,
    reverb_delay: f32,

    // State
    state_buffer: []f32,

    pub const ReverbMode = enum(u8) {
        small_room = 0,
        medium_room = 1,
        large_room = 2,
        hall = 3,
        cathedral = 4,
        disabled = 5,
    };

    pub fn init(allocator: std.mem.Allocator, channel_count: u32, state_size: usize) !Reverb3dEffect {
        const state_buffer = try allocator.alloc(f32, state_size);
        @memset(state_buffer, 0.0);

        return .{
            .base = BaseEffect.init(.reverb_3d),
            .mode = .disabled,
            .room_size = 50.0,
            .decay_time = 1.0,
            .hf_decay_ratio = 0.5,
            .diffusion = 0.5,
            .density = 0.5,
            .pre_delay = 0.0,
            .input_gain = 1.0,
            .output_gain = 1.0,
            .dry_gain = 1.0,
            .wet_gain = 0.0,
            .channel_count = channel_count,
            .reflection_gain = 0.5,
            .reflection_delay = 0.05,
            .reverb_gain = 0.5,
            .reverb_delay = 0.1,
            .state_buffer = state_buffer,
        };
    }

    pub fn deinit(self: *Reverb3dEffect, allocator: std.mem.Allocator) void {
        allocator.free(self.state_buffer);
    }
};

/// Biquad filter effect (2nd order IIR filter)
pub const BiquadFilterEffect = struct {
    base: BaseEffect,

    // Parameters
    numerator: [3]f32, // b0, b1, b2
    denominator: [2]f32, // a1, a2
    channel_count: u32,

    // State (2 previous samples per channel)
    state: [][2]f32,

    pub fn init(allocator: std.mem.Allocator, channel_count: u32) !BiquadFilterEffect {
        const state = try allocator.alloc([2]f32, channel_count);
        for (state) |*s| {
            s.* = [_]f32{0.0} ** 2;
        }

        return .{
            .base = BaseEffect.init(.biquad_filter),
            .numerator = [_]f32{ 1.0, 0.0, 0.0 },
            .denominator = [_]f32{ 0.0, 0.0 },
            .channel_count = channel_count,
            .state = state,
        };
    }

    pub fn deinit(self: *BiquadFilterEffect, allocator: std.mem.Allocator) void {
        allocator.free(self.state);
    }
};

/// Limiter effect (prevents clipping)
pub const LimiterEffect = struct {
    base: BaseEffect,

    // Parameters
    threshold: f32,
    attack_time: f32,
    release_time: f32,
    input_gain: f32,
    output_gain: f32,
    channel_count: u32,

    // State
    envelope: []f32, // Envelope per channel

    pub fn init(allocator: std.mem.Allocator, channel_count: u32) !LimiterEffect {
        const envelope = try allocator.alloc(f32, channel_count);
        @memset(envelope, 0.0);

        return .{
            .base = BaseEffect.init(.limiter),
            .threshold = 0.9,
            .attack_time = 0.001,
            .release_time = 0.1,
            .input_gain = 1.0,
            .output_gain = 1.0,
            .channel_count = channel_count,
            .envelope = envelope,
        };
    }

    pub fn deinit(self: *LimiterEffect, allocator: std.mem.Allocator) void {
        allocator.free(self.envelope);
    }
};

/// Effect context - manages all effects
pub const EffectContext = struct {
    allocator: std.mem.Allocator,
    effects: []Effect,
    effect_count: usize,

    pub const Effect = union(EffectType) {
        invalid: void,
        buffer_mix: BaseEffect,
        auxiliary_buffer: BaseEffect,
        delay: DelayEffect,
        reverb: ReverbEffect,
        reverb_3d: Reverb3dEffect,
        biquad_filter: BiquadFilterEffect,
        limiter: LimiterEffect,
        compressor: BaseEffect,
        capture_buffer: BaseEffect,
    };

    pub fn init(allocator: std.mem.Allocator, effect_count: usize) !EffectContext {
        const effects = try allocator.alloc(Effect, effect_count);

        // Initialize all effects as invalid
        for (effects) |*effect| {
            effect.* = .{ .invalid = {} };
        }

        return .{
            .allocator = allocator,
            .effects = effects,
            .effect_count = effect_count,
        };
    }

    pub fn deinit(self: *EffectContext) void {
        // Clean up individual effects
        for (self.effects) |*effect| {
            switch (effect.*) {
                .delay => |*delay| delay.deinit(self.allocator),
                .reverb => |*reverb| reverb.deinit(self.allocator),
                .reverb_3d => |*reverb3d| reverb3d.deinit(self.allocator),
                .biquad_filter => |*biquad| biquad.deinit(self.allocator),
                .limiter => |*limiter| limiter.deinit(self.allocator),
                else => {},
            }
        }
        self.allocator.free(self.effects);
    }
};
