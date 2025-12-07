// Audio render system - main audio renderer
const std = @import("std");
const common = @import("common.zig");
const voice = @import("voice.zig");
const effect = @import("effect.zig");
const mix = @import("mix.zig");
const buffering = @import("buffering.zig");

const VoiceContext = voice.VoiceContext;
const EffectContext = effect.EffectContext;
const MixContext = mix.MixContext;
const AudioMixer = mix.AudioMixer;
const FrameBuffer = buffering.FrameBuffer;

/// Audio renderer execution mode
pub const ExecutionMode = enum {
    auto,
    manual,
};

/// Behaviour information - handles features based on audio renderer revision
pub const BehaviourInfo = struct {
    user_revision: u32,

    pub fn init(revision: u32) BehaviourInfo {
        return .{
            .user_revision = revision,
        };
    }

    /// Check if splitters are supported
    pub fn isSplitterSupported(self: *const BehaviourInfo) bool {
        return self.user_revision >= 2;
    }

    /// Check if long pre-delay is supported (350ms instead of 150ms)
    pub fn isLongSizePreDelaySupported(self: *const BehaviourInfo) bool {
        return self.user_revision >= 3;
    }

    /// Check if biquad filter with float parameters is supported
    pub fn isBiquadFilterFloatSupported(self: *const BehaviourInfo) bool {
        return self.user_revision >= 5;
    }

    /// Get audio renderer processing time limit
    pub fn getProcessingTimeLimit(self: *const BehaviourInfo) f32 {
        if (self.user_revision >= 5) {
            return 0.80;
        } else if (self.user_revision >= 4) {
            return 0.75;
        } else {
            return 0.70;
        }
    }

    /// Check if voice flushing is supported
    pub fn isVoiceFlushSupported(self: *const BehaviourInfo) bool {
        return self.user_revision >= 5;
    }
};

/// Audio render system
pub const AudioRenderSystem = struct {
    allocator: std.mem.Allocator,

    // Contexts
    voice_context: VoiceContext,
    effect_context: EffectContext,
    mix_context: MixContext,

    // Configuration
    sample_rate: u32,
    sample_count: u32,
    mix_buffer_count: u32,
    voice_count: u32,
    effect_count: u32,
    mix_count: u32,

    // Buffers
    mix_buffer: FrameBuffer,
    depop_buffer: ?[]f32,

    // Behaviour
    behaviour_info: BehaviourInfo,
    execution_mode: ExecutionMode,
    is_active: bool,

    // Performance tracking
    rendering_time_limit_percent: u32,
    voice_drop_enabled: bool,
    voice_drop_count: u32,
    elapsed_frame_count: u64,

    // Threading
    mutex: std.Thread.Mutex,

    pub fn init(
        allocator: std.mem.Allocator,
        params: InitParams,
    ) !AudioRenderSystem {
        var voice_context = try VoiceContext.init(allocator, params.voice_count);
        errdefer voice_context.deinit();

        var effect_context = try EffectContext.init(allocator, params.effect_count);
        errdefer effect_context.deinit();

        var mix_context = try MixContext.init(allocator, params.mix_count, params.mix_buffer_count);
        errdefer mix_context.deinit();

        var mix_buffer = try FrameBuffer.init(
            allocator,
            params.sample_count,
            params.mix_buffer_count,
        );
        errdefer mix_buffer.deinit(allocator);

        // Depop buffer (for avoiding pops when voices start/stop)
        const depop_buffer = try allocator.alloc(f32, params.sample_count);
        errdefer allocator.free(depop_buffer);
        @memset(depop_buffer, 0.0);

        return .{
            .allocator = allocator,
            .voice_context = voice_context,
            .effect_context = effect_context,
            .mix_context = mix_context,
            .sample_rate = params.sample_rate,
            .sample_count = params.sample_count,
            .mix_buffer_count = params.mix_buffer_count,
            .voice_count = params.voice_count,
            .effect_count = params.effect_count,
            .mix_count = params.mix_count,
            .mix_buffer = mix_buffer,
            .depop_buffer = depop_buffer,
            .behaviour_info = BehaviourInfo.init(params.revision),
            .execution_mode = .auto,
            .is_active = false,
            .rendering_time_limit_percent = 100,
            .voice_drop_enabled = false,
            .voice_drop_count = 0,
            .elapsed_frame_count = 0,
            .mutex = std.Thread.Mutex{},
        };
    }

    pub fn deinit(self: *AudioRenderSystem) void {
        if (self.depop_buffer) |buf| {
            self.allocator.free(buf);
        }
        self.mix_buffer.deinit(self.allocator);
        self.mix_context.deinit();
        self.effect_context.deinit();
        self.voice_context.deinit();
    }

    pub const InitParams = struct {
        sample_rate: u32,
        sample_count: u32,
        mix_buffer_count: u32,
        voice_count: u32,
        effect_count: u32,
        mix_count: u32,
        revision: u32,
    };

    /// Start the audio renderer
    pub fn start(self: *AudioRenderSystem) void {
        self.mutex.lock();
        defer self.mutex.unlock();

        self.is_active = true;
    }

    /// Stop the audio renderer
    pub fn stop(self: *AudioRenderSystem) void {
        self.mutex.lock();
        defer self.mutex.unlock();

        self.is_active = false;
    }

    /// Process a single audio frame
    pub fn processFrame(self: *AudioRenderSystem) !void {
        self.mutex.lock();
        defer self.mutex.unlock();

        if (!self.is_active) return;

        // Clear mix buffer
        self.mix_buffer.clear();

        // Sort voices by priority
        self.voice_context.sortVoices();

        // Sort mixes by dependency
        self.mix_context.sortMixes();

        // Process voices
        try self.processVoices();

        // Process effects
        try self.processEffects();

        // Process mixes
        try self.processMixes();

        self.elapsed_frame_count += 1;
    }

    /// Process all active voices
    fn processVoices(self: *AudioRenderSystem) !void {
        for (self.voice_context.sorted_voices) |voice_index| {
            const voice_info = &self.voice_context.voices[@intCast(voice_index)];

            if (!voice_info.shouldBeActive()) continue;

            // Generate voice samples and mix into buffers
            // This is a simplified version - real implementation would:
            // 1. Decode samples from wave buffers
            // 2. Apply pitch/SRC
            // 3. Apply biquad filters
            // 4. Apply volume
            // 5. Mix into destination buffer

            // For now, just mark the voice as processed
            voice_info.was_playing = voice_info.isPlaying();
        }
    }

    /// Process all active effects
    fn processEffects(self: *AudioRenderSystem) !void {
        for (self.effect_context.effects) |*effect_union| {
            switch (effect_union.*) {
                .invalid => continue,
                .delay => |*delay| {
                    if (delay.base.is_enabled) {
                        // Process delay effect
                        // Real implementation would apply delay to mix buffers
                    }
                },
                .reverb => |*reverb| {
                    if (reverb.base.is_enabled) {
                        // Process reverb effect
                    }
                },
                .reverb_3d => |*reverb3d| {
                    if (reverb3d.base.is_enabled) {
                        // Process 3D reverb effect
                    }
                },
                .biquad_filter => |*biquad| {
                    if (biquad.base.is_enabled) {
                        // Process biquad filter effect
                    }
                },
                .limiter => |*limiter| {
                    if (limiter.base.is_enabled) {
                        // Process limiter effect
                    }
                },
                else => {},
            }
        }
    }

    /// Process all mixes in dependency order
    fn processMixes(self: *AudioRenderSystem) !void {
        for (self.mix_context.sorted_mixes) |mix_index| {
            const mix_info = &self.mix_context.mixes[@intCast(mix_index)];

            if (!mix_info.in_use) continue;

            // Mix buffers together
            // Real implementation would:
            // 1. Collect all inputs to this mix
            // 2. Apply mix volume
            // 3. Route to destination mix or output
        }
    }

    /// Get current frame count
    pub fn getFrameCount(self: *const AudioRenderSystem) u64 {
        return self.elapsed_frame_count;
    }

    /// Check if renderer is active
    pub fn isActive(self: *const AudioRenderSystem) bool {
        return self.is_active;
    }
};

test "AudioRenderSystem initialization" {
    const testing = std.testing;
    const allocator = testing.allocator;

    const params = AudioRenderSystem.InitParams{
        .sample_rate = 48000,
        .sample_count = 240,
        .mix_buffer_count = 24,
        .voice_count = 256,
        .effect_count = 256,
        .mix_count = 24,
        .revision = 5,
    };

    var system = try AudioRenderSystem.init(allocator, params);
    defer system.deinit();

    try testing.expect(!system.isActive());
    try testing.expectEqual(@as(u64, 0), system.getFrameCount());
}
