// Audio processor - manages audio rendering in background thread
const std = @import("std");
const audio = @import("../audio.zig");
const common = @import("../renderer/common.zig");
const effect_mod = audio.renderer.effect;
const effect_processor = @import("effect_processor.zig");

/// Command list for the audio processor
const CommandList = struct {
    commands: std.ArrayList(AudioCommand),
    sample_count: u32,
    sample_rate: u32,

    pub fn init(allocator: std.mem.Allocator, sample_rate: u32, sample_count: u32) CommandList {
        return .{
            .commands = std.ArrayList(AudioCommand).init(allocator),
            .sample_count = sample_count,
            .sample_rate = sample_rate,
        };
    }

    pub fn deinit(self: *CommandList) void {
        self.commands.deinit();
    }

    pub fn clear(self: *CommandList) void {
        self.commands.clearRetainingCapacity();
    }

    pub fn addCommand(self: *CommandList, command: AudioCommand) !void {
        try self.commands.append(command);
    }
};

/// Audio command types for processing
const AudioCommand = union(enum) {
    mix: MixCommand,
    process_voice: VoiceCommand,
    apply_effect: EffectCommand,
    copy_buffer: CopyBufferCommand,
    clear_buffer: ClearBufferCommand,

    const MixCommand = struct {
        source_buffer_index: u32,
        dest_buffer_index: u32,
        volume: f32,
        node_id: i32,
    };

    const VoiceCommand = struct {
        voice_id: u32,
        buffer_index: u32,
        sample_data: []const f32,
    };

    const EffectType = enum {
        delay,
        reverb,
        reverb_3d,
        biquad_filter,
        limiter,
        none,
    };

    const EffectCommand = struct {
        effect_id: u32,
        input_buffer_index: u32,
        output_buffer_index: u32,
        effect_type: EffectType,
        effect_ptr: *anyopaque, // Pointer to the actual effect struct
    };

    const CopyBufferCommand = struct {
        source_index: u32,
        dest_index: u32,
    };

    const ClearBufferCommand = struct {
        buffer_index: u32,
    };
};

/// Audio mix buffer for intermediate processing
const MixBuffer = struct {
    data: []f32,
    sample_count: usize,

    pub fn init(allocator: std.mem.Allocator, sample_count: usize) !MixBuffer {
        return .{
            .data = try allocator.alloc(f32, sample_count),
            .sample_count = sample_count,
        };
    }

    pub fn deinit(self: *MixBuffer, allocator: std.mem.Allocator) void {
        allocator.free(self.data);
    }

    pub fn clear(self: *MixBuffer) void {
        @memset(self.data, 0.0);
    }

    pub fn mix(self: *MixBuffer, source: []const f32, volume: f32) void {
        const len = @min(self.data.len, source.len);
        for (0..len) |i| {
            self.data[i] += source[i] * volume;
        }
    }

    pub fn copy(self: *MixBuffer, source: []const f32) void {
        const len = @min(self.data.len, source.len);
        @memcpy(self.data[0..len], source[0..len]);
    }
};

/// Audio processor manages the DSP thread and hardware device communication
pub const AudioProcessor = struct {
    allocator: std.mem.Allocator,
    worker_thread: ?std.Thread,
    is_running: std.atomic.Value(bool),
    sample_rate: u32,
    channel_count: u32,

    // Mix buffers for audio processing
    mix_buffers: []MixBuffer,
    mix_buffer_count: usize,
    samples_per_frame: usize,

    // Command processing
    command_list: CommandList,
    command_mutex: std.Thread.Mutex,
    command_ready: std.Thread.Condition,

    // Device driver interface (opaque pointers to avoid circular dependencies)
    device_driver: ?*anyopaque,
    device_session: ?*anyopaque,

    // Buffering
    max_buffered_frames: usize,
    target_buffered_frames: usize,
    queued_frames: std.atomic.Value(usize),

    // Performance
    last_render_time_ns: std.atomic.Value(u64),
    frame_count: std.atomic.Value(u64),
    dropped_frames: std.atomic.Value(u64),

    const max_buffered_frames_default: usize = 5;
    const target_buffered_frames_default: usize = 3;
    const samples_per_frame_default: usize = 240; // 5ms at 48kHz
    const mix_buffer_count_default: usize = 24; // Max mix buffers

    pub fn init(allocator: std.mem.Allocator, sample_rate: u32, channel_count: u32) !AudioProcessor {
        const mix_buffers = try allocator.alloc(MixBuffer, mix_buffer_count_default);
        errdefer allocator.free(mix_buffers);

        for (mix_buffers) |*buffer| {
            buffer.* = try MixBuffer.init(allocator, samples_per_frame_default * channel_count);
        }

        return .{
            .allocator = allocator,
            .worker_thread = null,
            .is_running = std.atomic.Value(bool).init(false),
            .sample_rate = sample_rate,
            .channel_count = channel_count,
            .mix_buffers = mix_buffers,
            .mix_buffer_count = mix_buffer_count_default,
            .samples_per_frame = samples_per_frame_default,
            .command_list = CommandList.init(allocator, sample_rate, samples_per_frame_default),
            .command_mutex = .{},
            .command_ready = .{},
            .device_driver = null,
            .device_session = null,
            .max_buffered_frames = max_buffered_frames_default,
            .target_buffered_frames = target_buffered_frames_default,
            .queued_frames = std.atomic.Value(usize).init(0),
            .last_render_time_ns = std.atomic.Value(u64).init(0),
            .frame_count = std.atomic.Value(u64).init(0),
            .dropped_frames = std.atomic.Value(u64).init(0),
        };
    }

    pub fn deinit(self: *AudioProcessor) void {
        self.stop();

        // Device session is owned externally, just clear the pointer
        self.device_session = null;

        // Clean up mix buffers
        for (self.mix_buffers) |*buffer| {
            buffer.deinit(self.allocator);
        }
        self.allocator.free(self.mix_buffers);

        // Clean up command list
        self.command_list.deinit();
    }

    /// Set the device driver for audio output
    pub fn setDeviceDriver(self: *AudioProcessor, driver: *anyopaque) void {
        self.device_driver = driver;
        // Device session will be set separately via setDeviceSession
    }

    /// Set the device session for audio output
    pub fn setDeviceSession(self: *AudioProcessor, session: *anyopaque) void {
        self.device_session = session;
    }

    /// Start the audio processor
    pub fn start(self: *AudioProcessor) !void {
        if (self.worker_thread != null) {
            return error.AlreadyRunning;
        }

        // Device session start is managed externally

        self.is_running.store(true, .seq_cst);
        self.worker_thread = try std.Thread.spawn(.{}, workerThreadFn, .{self});
    }

    /// Stop the audio processor
    pub fn stop(self: *AudioProcessor) void {
        if (self.worker_thread) |thread| {
            self.is_running.store(false, .seq_cst);

            // Signal the worker to wake up
            self.command_mutex.lock();
            self.command_ready.signal();
            self.command_mutex.unlock();

            thread.join();
            self.worker_thread = null;
        }

        // Device session stop is managed externally
    }

    /// Submit a command list for processing
    pub fn submitCommands(self: *AudioProcessor, commands: []const AudioCommand) !void {
        self.command_mutex.lock();
        defer self.command_mutex.unlock();

        self.command_list.clear();
        for (commands) |cmd| {
            try self.command_list.addCommand(cmd);
        }

        self.command_ready.signal();
    }

    /// Wait for the audio processor to be ready
    pub fn wait(self: *AudioProcessor) void {
        self.command_mutex.lock();
        defer self.command_mutex.unlock();

        while (self.command_list.commands.items.len > 0 and self.is_running.load(.seq_cst)) {
            self.command_ready.wait(&self.command_mutex);
        }
    }

    /// Signal that new commands are ready
    pub fn signal(self: *AudioProcessor) void {
        self.command_mutex.lock();
        defer self.command_mutex.unlock();
        self.command_ready.signal();
    }

    /// Worker thread function
    fn workerThreadFn(self: *AudioProcessor) void {
        while (self.is_running.load(.seq_cst)) {
            const start_time = std.time.nanoTimestamp();

            // Wait for commands to be ready
            self.command_mutex.lock();
            while (self.command_list.commands.items.len == 0 and self.is_running.load(.seq_cst)) {
                self.command_ready.wait(&self.command_mutex);
            }

            if (!self.is_running.load(.seq_cst)) {
                self.command_mutex.unlock();
                break;
            }

            // Process audio frame
            self.processFrame() catch |err| {
                std.log.err("Error processing audio frame: {}", .{err});
                _ = self.dropped_frames.fetchAdd(1, .monotonic);
            };

            // Clear commands after processing
            self.command_list.clear();
            self.command_ready.signal();
            self.command_mutex.unlock();

            const end_time = std.time.nanoTimestamp();
            const elapsed = end_time - start_time;
            _ = self.last_render_time_ns.store(@intCast(elapsed), .monotonic);
            _ = self.frame_count.fetchAdd(1, .monotonic);

            // Sleep to maintain sample rate if we processed too fast
            const frame_time_ns: u64 = (self.samples_per_frame * std.time.ns_per_s) / self.sample_rate;
            if (elapsed < frame_time_ns) {
                std.time.sleep(frame_time_ns - @as(u64, @intCast(elapsed)));
            }
        }
    }

    /// Process a single audio frame
    fn processFrame(self: *AudioProcessor) !void {
        // Clear all mix buffers at the start of the frame
        for (self.mix_buffers) |*buffer| {
            buffer.clear();
        }

        // Process each command in the list
        for (self.command_list.commands.items) |cmd| {
            try self.processCommand(cmd);
        }

        // Send the final mixed output to the device
        try self.sendToDevice();
    }

    /// Process a single audio command
    fn processCommand(self: *AudioProcessor, command: AudioCommand) !void {
        switch (command) {
            .mix => |mix| {
                // Mix source buffer into destination buffer with volume
                if (mix.source_buffer_index >= self.mix_buffer_count or
                    mix.dest_buffer_index >= self.mix_buffer_count)
                {
                    return error.InvalidBufferIndex;
                }

                const src = &self.mix_buffers[mix.source_buffer_index];
                var dst = &self.mix_buffers[mix.dest_buffer_index];

                dst.mix(src.data, mix.volume);
            },
            .process_voice => |voice| {
                // Process voice data into buffer
                if (voice.buffer_index >= self.mix_buffer_count) {
                    return error.InvalidBufferIndex;
                }

                var buffer = &self.mix_buffers[voice.buffer_index];
                buffer.mix(voice.sample_data, 1.0);
            },
            .apply_effect => |effect| {
                // Apply effect to buffer
                if (effect.input_buffer_index >= self.mix_buffer_count or
                    effect.output_buffer_index >= self.mix_buffer_count)
                {
                    return error.InvalidBufferIndex;
                }

                const input = &self.mix_buffers[effect.input_buffer_index];
                var output = &self.mix_buffers[effect.output_buffer_index];

                // Process the effect based on its type
                switch (effect.effect_type) {
                    .delay => {
                        const delay_effect: *effect_mod.DelayEffect = @ptrCast(@alignCast(effect.effect_ptr));
                        effect_processor.processDelay(
                            output.data,
                            input.data,
                            delay_effect,
                            self.sample_rate,
                        );
                    },
                    .reverb => {
                        const reverb_effect: *effect_mod.ReverbEffect = @ptrCast(@alignCast(effect.effect_ptr));
                        effect_processor.processReverb(
                            output.data,
                            input.data,
                            reverb_effect,
                            self.sample_rate,
                        );
                    },
                    .reverb_3d => {
                        const reverb3d_effect: *effect_mod.Reverb3dEffect = @ptrCast(@alignCast(effect.effect_ptr));
                        effect_processor.processReverb3d(
                            output.data,
                            input.data,
                            reverb3d_effect,
                            self.sample_rate,
                        );
                    },
                    .biquad_filter => {
                        const biquad_effect: *effect_mod.BiquadFilterEffect = @ptrCast(@alignCast(effect.effect_ptr));
                        effect_processor.processBiquadFilter(
                            output.data,
                            input.data,
                            biquad_effect,
                        );
                    },
                    .limiter => {
                        const limiter_effect: *effect_mod.LimiterEffect = @ptrCast(@alignCast(effect.effect_ptr));
                        effect_processor.processLimiter(
                            output.data,
                            input.data,
                            limiter_effect,
                            self.sample_rate,
                        );
                    },
                    .none => {
                        // No effect, just copy input to output
                        output.copy(input.data);
                    },
                }
            },
            .copy_buffer => |copy| {
                if (copy.source_index >= self.mix_buffer_count or
                    copy.dest_index >= self.mix_buffer_count)
                {
                    return error.InvalidBufferIndex;
                }

                const src = &self.mix_buffers[copy.source_index];
                var dst = &self.mix_buffers[copy.dest_index];

                dst.copy(src.data);
            },
            .clear_buffer => |clear| {
                if (clear.buffer_index >= self.mix_buffer_count) {
                    return error.InvalidBufferIndex;
                }

                self.mix_buffers[clear.buffer_index].clear();
            },
        }
    }

    /// Send processed audio to the output device
    fn sendToDevice(self: *AudioProcessor) !void {
        if (self.device_session != null) {
            // Use the final mix buffer (typically buffer 0)
            _ = &self.mix_buffers[0];

            // Check if we're buffering too many frames
            const queued = self.queued_frames.load(.monotonic);
            if (queued >= self.max_buffered_frames) {
                // Drop this frame to prevent buffer overflow
                _ = self.dropped_frames.fetchAdd(1, .monotonic);
                return;
            }

            // The actual queueing would be done via callback or external interface
            // For now, just increment the counter
            _ = self.queued_frames.fetchAdd(1, .monotonic);
        }
    }

    /// Update buffer state (called when buffers are consumed by device)
    pub fn onBufferConsumed(self: *AudioProcessor) void {
        const current = self.queued_frames.load(.monotonic);
        if (current > 0) {
            _ = self.queued_frames.fetchSub(1, .monotonic);
        }
    }

    /// Get current performance metrics
    pub fn getMetrics(self: *const AudioProcessor) Metrics {
        return .{
            .last_render_time_ns = self.last_render_time_ns.load(.monotonic),
            .total_frames = self.frame_count.load(.monotonic),
            .dropped_frames = self.dropped_frames.load(.monotonic),
            .queued_frames = self.queued_frames.load(.monotonic),
        };
    }

    /// Helper to create effect commands for different effect types
    pub fn createEffectCommand(
        effect_type: AudioCommand.EffectType,
        effect_ptr: *anyopaque,
        input_buffer: u32,
        output_buffer: u32,
        effect_id: u32,
    ) AudioCommand {
        return .{
            .apply_effect = .{
                .effect_id = effect_id,
                .input_buffer_index = input_buffer,
                .output_buffer_index = output_buffer,
                .effect_type = effect_type,
                .effect_ptr = effect_ptr,
            },
        };
    }

    /// Helper to create a delay effect command
    pub fn createDelayCommand(
        delay_effect: *effect_mod.DelayEffect,
        input_buffer: u32,
        output_buffer: u32,
        effect_id: u32,
    ) AudioCommand {
        return createEffectCommand(.delay, delay_effect, input_buffer, output_buffer, effect_id);
    }

    /// Helper to create a reverb effect command
    pub fn createReverbCommand(
        reverb_effect: *effect_mod.ReverbEffect,
        input_buffer: u32,
        output_buffer: u32,
        effect_id: u32,
    ) AudioCommand {
        return createEffectCommand(.reverb, reverb_effect, input_buffer, output_buffer, effect_id);
    }

    /// Helper to create a 3D reverb effect command
    pub fn createReverb3dCommand(
        reverb3d_effect: *effect_mod.Reverb3dEffect,
        input_buffer: u32,
        output_buffer: u32,
        effect_id: u32,
    ) AudioCommand {
        return createEffectCommand(.reverb_3d, reverb3d_effect, input_buffer, output_buffer, effect_id);
    }

    /// Helper to create a biquad filter effect command
    pub fn createBiquadFilterCommand(
        biquad_effect: *effect_mod.BiquadFilterEffect,
        input_buffer: u32,
        output_buffer: u32,
        effect_id: u32,
    ) AudioCommand {
        return createEffectCommand(.biquad_filter, biquad_effect, input_buffer, output_buffer, effect_id);
    }

    /// Helper to create a limiter effect command
    pub fn createLimiterCommand(
        limiter_effect: *effect_mod.LimiterEffect,
        input_buffer: u32,
        output_buffer: u32,
        effect_id: u32,
    ) AudioCommand {
        return createEffectCommand(.limiter, limiter_effect, input_buffer, output_buffer, effect_id);
    }

    /// Set buffer configuration
    pub fn setBufferConfig(self: *AudioProcessor, max_frames: usize, target_frames: usize) void {
        self.max_buffered_frames = max_frames;
        self.target_buffered_frames = target_frames;
    }

    /// Get buffer level percentage (0.0 to 1.0)
    pub fn getBufferLevel(self: *const AudioProcessor) f32 {
        const queued = self.queued_frames.load(.monotonic);
        return @as(f32, @floatFromInt(queued)) / @as(f32, @floatFromInt(self.max_buffered_frames));
    }

    /// Check if the processor is running
    pub fn isRunning(self: *const AudioProcessor) bool {
        return self.is_running.load(.seq_cst);
    }

    pub const Metrics = struct {
        last_render_time_ns: u64,
        total_frames: u64,
        dropped_frames: u64,
        queued_frames: usize,

        /// Get frames per second
        pub fn getFPS(self: Metrics, elapsed_seconds: f64) f64 {
            return @as(f64, @floatFromInt(self.total_frames)) / elapsed_seconds;
        }

        /// Get drop rate percentage
        pub fn getDropRate(self: Metrics) f64 {
            if (self.total_frames == 0) return 0.0;
            return (@as(f64, @floatFromInt(self.dropped_frames)) / @as(f64, @floatFromInt(self.total_frames))) * 100.0;
        }
    };
};

test "AudioProcessor init" {
    const testing = std.testing;
    const allocator = testing.allocator;

    var processor = try AudioProcessor.init(allocator, 48000, 2);
    defer processor.deinit();

    try testing.expectEqual(@as(u32, 48000), processor.sample_rate);
    try testing.expectEqual(@as(u32, 2), processor.channel_count);
    try testing.expect(!processor.isRunning());
}

test "AudioProcessor metrics" {
    const testing = std.testing;
    const allocator = testing.allocator;

    var processor = try AudioProcessor.init(allocator, 48000, 2);
    defer processor.deinit();

    const metrics = processor.getMetrics();
    try testing.expectEqual(@as(u64, 0), metrics.total_frames);
    try testing.expectEqual(@as(u64, 0), metrics.dropped_frames);
}

test "AudioProcessor buffer level" {
    const testing = std.testing;
    const allocator = testing.allocator;

    var processor = try AudioProcessor.init(allocator, 48000, 2);
    defer processor.deinit();

    try testing.expectEqual(@as(f32, 0.0), processor.getBufferLevel());

    _ = processor.queued_frames.fetchAdd(2, .monotonic);
    const level = processor.getBufferLevel();
    try testing.expect(level > 0.0 and level < 1.0);
}

test "AudioProcessor effect command creation" {
    const testing = std.testing;
    const allocator = testing.allocator;

    var processor = try AudioProcessor.init(allocator, 48000, 2);
    defer processor.deinit();

    // Create a delay effect
    var delay_effect = try effect_mod.DelayEffect.init(allocator, 2, 4800);
    defer delay_effect.deinit(allocator);

    const delay_cmd = AudioProcessor.createDelayCommand(&delay_effect, 0, 1, 0);
    try testing.expect(delay_cmd == .apply_effect);
    try testing.expectEqual(@as(u32, 0), delay_cmd.apply_effect.input_buffer_index);
    try testing.expectEqual(@as(u32, 1), delay_cmd.apply_effect.output_buffer_index);
}

test "AudioProcessor delay effect processing" {
    const testing = std.testing;
    const allocator = testing.allocator;

    var processor = try AudioProcessor.init(allocator, 48000, 2);
    defer processor.deinit();

    // Create a delay effect
    var delay_effect = try effect_mod.DelayEffect.init(allocator, 2, 4800);
    defer delay_effect.deinit(allocator);

    delay_effect.delay_time_ms = 10.0; // 10ms delay
    delay_effect.feedback_gain = 0.3;
    delay_effect.input_gain = 1.0;
    delay_effect.output_gain = 0.5;

    // Create test input in buffer 0
    for (processor.mix_buffers[0].data, 0..) |*sample, i| {
        sample.* = if (i < 10) 1.0 else 0.0; // Impulse
    }

    // Process delay effect
    const cmd = AudioProcessor.createDelayCommand(&delay_effect, 0, 1, 0);
    try processor.processCommand(cmd);

    // Buffer 1 should have the delayed signal
    try testing.expect(processor.mix_buffers[1].data[0] != 0.0);
}

test "AudioProcessor biquad filter processing" {
    const testing = std.testing;
    const allocator = testing.allocator;

    var processor = try AudioProcessor.init(allocator, 48000, 2);
    defer processor.deinit();

    // Create a biquad filter effect
    var biquad_effect = try effect_mod.BiquadFilterEffect.init(allocator, 2);
    defer biquad_effect.deinit(allocator);

    // Set up a low-pass filter
    const helpers = @import("helpers.zig");
    const lp = helpers.BiquadFilterHelper.designLowPass(1000.0, 48000.0, 0.707);
    biquad_effect.numerator = lp.numerator;
    biquad_effect.denominator = lp.denominator;

    // Create test input - high frequency oscillation
    for (processor.mix_buffers[0].data, 0..) |*sample, i| {
        sample.* = if (i % 2 == 0) 1.0 else -1.0;
    }

    // Process filter
    const cmd = AudioProcessor.createBiquadFilterCommand(&biquad_effect, 0, 1, 0);
    try processor.processCommand(cmd);

    // Output should be filtered (lower amplitude)
    const input_peak = @abs(processor.mix_buffers[0].data[10]);
    const output_peak = @abs(processor.mix_buffers[1].data[10]);
    try testing.expect(output_peak < input_peak);
}

test "AudioProcessor limiter processing" {
    const testing = std.testing;
    const allocator = testing.allocator;

    var processor = try AudioProcessor.init(allocator, 48000, 2);
    defer processor.deinit();

    // Create a limiter effect
    var limiter_effect = try effect_mod.LimiterEffect.init(allocator, 2);
    defer limiter_effect.deinit(allocator);

    limiter_effect.threshold = 0.5;
    limiter_effect.attack_time = 0.001;
    limiter_effect.release_time = 0.1;
    limiter_effect.input_gain = 1.0;
    limiter_effect.output_gain = 1.0;

    // Create test input with samples above threshold
    for (processor.mix_buffers[0].data, 0..) |*sample, i| {
        sample.* = if (i < 100) 0.9 else 0.3; // Hot signal then quieter
    }

    // Process limiter
    const cmd = AudioProcessor.createLimiterCommand(&limiter_effect, 0, 1, 0);
    try processor.processCommand(cmd);

    // Output should be limited
    for (processor.mix_buffers[1].data[50..100]) |sample| {
        try testing.expect(@abs(sample) <= limiter_effect.threshold + 0.15); // Allow envelope smoothing
    }
}

test "AudioProcessor mix command" {
    const testing = std.testing;
    const allocator = testing.allocator;

    var processor = try AudioProcessor.init(allocator, 48000, 2);
    defer processor.deinit();

    // Set up source buffer
    for (processor.mix_buffers[0].data) |*sample| {
        sample.* = 0.5;
    }

    // Clear dest buffer
    processor.mix_buffers[1].clear();

    // Mix source into dest with volume
    const cmd: AudioCommand = .{
        .mix = .{
            .source_buffer_index = 0,
            .dest_buffer_index = 1,
            .volume = 0.8,
            .node_id = 0,
        },
    };

    try processor.processCommand(cmd);

    // Dest should have mixed content
    try testing.expectApproxEqAbs(@as(f32, 0.4), processor.mix_buffers[1].data[0], 0.001);
}

test "AudioProcessor copy buffer command" {
    const testing = std.testing;
    const allocator = testing.allocator;

    var processor = try AudioProcessor.init(allocator, 48000, 2);
    defer processor.deinit();

    // Set up source buffer
    for (processor.mix_buffers[0].data, 0..) |*sample, i| {
        sample.* = @floatFromInt(i);
    }

    // Copy to dest
    const cmd: AudioCommand = .{
        .copy_buffer = .{
            .source_index = 0,
            .dest_index = 1,
        },
    };

    try processor.processCommand(cmd);

    // Buffers should be identical
    try testing.expectEqual(processor.mix_buffers[0].data[0], processor.mix_buffers[1].data[0]);
    try testing.expectEqual(processor.mix_buffers[0].data[100], processor.mix_buffers[1].data[100]);
}

test "AudioProcessor clear buffer command" {
    const testing = std.testing;
    const allocator = testing.allocator;

    var processor = try AudioProcessor.init(allocator, 48000, 2);
    defer processor.deinit();

    // Set up buffer with non-zero values
    for (processor.mix_buffers[0].data) |*sample| {
        sample.* = 0.5;
    }

    // Clear it
    const cmd: AudioCommand = .{
        .clear_buffer = .{
            .buffer_index = 0,
        },
    };

    try processor.processCommand(cmd);

    // Buffer should be zeroed
    for (processor.mix_buffers[0].data) |sample| {
        try testing.expectEqual(@as(f32, 0.0), sample);
    }
}

test "AudioProcessor command list" {
    const testing = std.testing;
    const allocator = testing.allocator;

    var cmd_list = CommandList.init(allocator, 48000, 240);
    defer cmd_list.deinit();

    // Add multiple commands
    try cmd_list.addCommand(.{ .clear_buffer = .{ .buffer_index = 0 } });
    try cmd_list.addCommand(.{ .clear_buffer = .{ .buffer_index = 1 } });

    try testing.expectEqual(@as(usize, 2), cmd_list.commands.items.len);

    cmd_list.clear();
    try testing.expectEqual(@as(usize, 0), cmd_list.commands.items.len);
}
