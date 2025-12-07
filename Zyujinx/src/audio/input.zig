//! Audio input module
//! Port of Ryujinx.Audio.Input functionality
//! Handles audio recording and input device management

const std = @import("std");
const common = @import("renderer/common.zig");
const buffering = @import("renderer/buffering.zig");

/// Audio input manager
/// Manages multiple audio input sessions and device configuration
pub const AudioInputManager = struct {
    allocator: std.mem.Allocator,
    sessions: std.ArrayList(*AudioInputSession),
    device_name: common.DeviceName,
    volume: f32,
    mutex: std.Thread.Mutex,

    pub fn init(allocator: std.mem.Allocator) AudioInputManager {
        return .{
            .allocator = allocator,
            .sessions = std.ArrayList(*AudioInputSession).init(allocator),
            .device_name = common.DeviceName.init("Default Input Device"),
            .volume = 1.0,
            .mutex = std.Thread.Mutex{},
        };
    }

    pub fn deinit(self: *AudioInputManager) void {
        self.mutex.lock();
        defer self.mutex.unlock();

        for (self.sessions.items) |session| {
            session.deinit();
            self.allocator.destroy(session);
        }
        self.sessions.deinit();
    }

    /// Open a new audio input session
    pub fn openSession(
        self: *AudioInputManager,
        sample_rate: u32,
        channel_count: u16,
        sample_format: common.SampleFormat,
    ) !*AudioInputSession {
        const session = try self.allocator.create(AudioInputSession);
        errdefer self.allocator.destroy(session);

        session.* = try AudioInputSession.init(
            self.allocator,
            sample_rate,
            channel_count,
            sample_format,
        );

        self.mutex.lock();
        defer self.mutex.unlock();

        try self.sessions.append(session);
        return session;
    }

    /// Close an audio input session
    pub fn closeSession(self: *AudioInputManager, session: *AudioInputSession) void {
        self.mutex.lock();
        defer self.mutex.unlock();

        for (self.sessions.items, 0..) |s, i| {
            if (s == session) {
                _ = self.sessions.swapRemove(i);
                session.deinit();
                self.allocator.destroy(session);
                break;
            }
        }
    }

    /// Get the device name
    pub fn getDeviceName(self: *const AudioInputManager) []const u8 {
        return self.device_name.asSlice();
    }

    /// Set the device name
    pub fn setDeviceName(self: *AudioInputManager, name: []const u8) void {
        self.mutex.lock();
        defer self.mutex.unlock();
        self.device_name = common.DeviceName.init(name);
    }

    /// Get the input volume (0.0 - 1.0)
    pub fn getVolume(self: *const AudioInputManager) f32 {
        return self.volume;
    }

    /// Set the input volume (0.0 - 1.0)
    pub fn setVolume(self: *AudioInputManager, volume: f32) void {
        self.mutex.lock();
        defer self.mutex.unlock();
        self.volume = std.math.clamp(volume, 0.0, 1.0);
    }

    /// Get the number of active sessions
    pub fn getSessionCount(self: *const AudioInputManager) usize {
        return self.sessions.items.len;
    }
};

/// Audio input session
/// Represents an active audio recording session
pub const AudioInputSession = struct {
    allocator: std.mem.Allocator,
    sample_rate: u32,
    channel_count: u16,
    sample_format: common.SampleFormat,
    state: AudioDeviceState,

    // Ring buffer for recording
    ring_buffer: buffering.AudioRingBuffer,

    // Buffer management
    recorded_sample_count: std.atomic.Value(u64),
    buffer_timestamp: u64,

    // Performance tracking
    dropped_samples: std.atomic.Value(u64),
    total_samples_recorded: std.atomic.Value(u64),

    // Thread safety
    mutex: std.Thread.Mutex,

    pub const AudioDeviceState = enum {
        stopped,
        started,
    };

    pub fn init(
        allocator: std.mem.Allocator,
        sample_rate: u32,
        channel_count: u16,
        sample_format: common.SampleFormat,
    ) !AudioInputSession {
        // Calculate buffer size: 500ms of audio
        const buffer_duration_ms = 500;
        const buffer_size = (sample_rate * buffer_duration_ms) / 1000 * channel_count;

        const ring_buffer = try buffering.AudioRingBuffer.init(allocator, buffer_size);

        return .{
            .allocator = allocator,
            .sample_rate = sample_rate,
            .channel_count = channel_count,
            .sample_format = sample_format,
            .state = .stopped,
            .ring_buffer = ring_buffer,
            .recorded_sample_count = std.atomic.Value(u64).init(0),
            .buffer_timestamp = 0,
            .dropped_samples = std.atomic.Value(u64).init(0),
            .total_samples_recorded = std.atomic.Value(u64).init(0),
            .mutex = std.Thread.Mutex{},
        };
    }

    pub fn deinit(self: *AudioInputSession) void {
        self.mutex.lock();
        defer self.mutex.unlock();

        // Stop recording if still active
        if (self.state == .started) {
            self.state = .stopped;
        }

        self.ring_buffer.deinit(self.allocator);
    }

    /// Start recording
    pub fn start(self: *AudioInputSession) void {
        self.mutex.lock();
        defer self.mutex.unlock();

        if (self.state == .started) {
            return; // Already started
        }

        self.state = .started;
        self.buffer_timestamp = self.getCurrentTimestamp();

        // Clear the ring buffer for fresh recording
        self.ring_buffer.clear();
    }

    /// Stop recording
    pub fn stop(self: *AudioInputSession) void {
        self.mutex.lock();
        defer self.mutex.unlock();

        if (self.state == .stopped) {
            return; // Already stopped
        }

        self.state = .stopped;
    }

    /// Queue recorded samples (called by backend/hardware)
    pub fn queueRecordedSamples(self: *AudioInputSession, samples: []const f32) !void {
        if (self.state != .started) {
            return error.NotStarted;
        }

        const written = self.ring_buffer.write(samples);

        // Track statistics
        _ = self.total_samples_recorded.fetchAdd(written, .monotonic);
        _ = self.recorded_sample_count.fetchAdd(written, .monotonic);

        // Track dropped samples if buffer was full
        if (written < samples.len) {
            const dropped = samples.len - written;
            _ = self.dropped_samples.fetchAdd(dropped, .monotonic);
        }
    }

    /// Dequeue recorded audio buffer
    /// Returns the number of samples actually read
    pub fn dequeueBuffer(self: *AudioInputSession, buffer: []f32) !usize {
        if (self.state != .started) {
            // If stopped, return silence
            @memset(buffer, 0.0);
            return 0;
        }

        const read_count = self.ring_buffer.read(buffer);

        // Fill remaining with silence if not enough data
        if (read_count < buffer.len) {
            @memset(buffer[read_count..], 0.0);
        }

        return read_count;
    }

    /// Get the number of samples available to read
    pub fn getAvailableSamples(self: *AudioInputSession) usize {
        return self.ring_buffer.getAvailableRead();
    }

    /// Get the total number of samples recorded since start
    pub fn getRecordedSampleCount(self: *const AudioInputSession) u64 {
        return self.recorded_sample_count.load(.monotonic);
    }

    /// Check if the session is currently recording
    pub fn isRecording(self: *const AudioInputSession) bool {
        return self.state == .started;
    }

    /// Clear all buffered samples
    pub fn clearBuffer(self: *AudioInputSession) void {
        self.mutex.lock();
        defer self.mutex.unlock();
        self.ring_buffer.clear();
    }

    /// Get recording statistics
    pub fn getStatistics(self: *AudioInputSession) Statistics {
        return .{
            .total_samples_recorded = self.total_samples_recorded.load(.monotonic),
            .dropped_samples = self.dropped_samples.load(.monotonic),
            .available_samples = self.ring_buffer.getAvailableRead(),
            .buffer_capacity = self.ring_buffer.size,
            .is_recording = self.state == .started,
            .sample_rate = self.sample_rate,
            .channel_count = self.channel_count,
        };
    }

    pub const Statistics = struct {
        total_samples_recorded: u64,
        dropped_samples: u64,
        available_samples: usize,
        buffer_capacity: usize,
        is_recording: bool,
        sample_rate: u32,
        channel_count: u16,
    };

    /// Get current timestamp in microseconds
    fn getCurrentTimestamp(self: *const AudioInputSession) u64 {
        _ = self;
        return @as(u64, @intCast(std.time.microTimestamp()));
    }
};

test "AudioInputManager initialization" {
    const testing = std.testing;
    const allocator = testing.allocator;

    var manager = AudioInputManager.init(allocator);
    defer manager.deinit();

    try testing.expectEqual(@as(usize, 0), manager.getSessionCount());
    try testing.expectEqual(@as(f32, 1.0), manager.getVolume());
}

test "AudioInputManager session management" {
    const testing = std.testing;
    const allocator = testing.allocator;

    var manager = AudioInputManager.init(allocator);
    defer manager.deinit();

    const session = try manager.openSession(48000, 2, .pcm_int16);
    try testing.expectEqual(@as(usize, 1), manager.getSessionCount());
    try testing.expectEqual(@as(u32, 48000), session.sample_rate);
    try testing.expectEqual(@as(u16, 2), session.channel_count);
    try testing.expect(!session.isRecording());
}

test "AudioInputSession recording" {
    const testing = std.testing;
    const allocator = testing.allocator;

    var session = try AudioInputSession.init(allocator, 48000, 2, .pcm_int16);
    defer session.deinit();

    try testing.expect(!session.isRecording());

    session.start();
    try testing.expect(session.isRecording());

    // Simulate recording some samples
    const recorded_data = [_]f32{ 0.1, 0.2, 0.3, 0.4, 0.5, 0.6 };
    try session.queueRecordedSamples(&recorded_data);

    try testing.expectEqual(@as(usize, 6), session.getAvailableSamples());

    // Dequeue samples
    var output_buffer = [_]f32{0.0} ** 6;
    const read_count = try session.dequeueBuffer(&output_buffer);
    try testing.expectEqual(@as(usize, 6), read_count);
    try testing.expectEqual(@as(f32, 0.1), output_buffer[0]);
    try testing.expectEqual(@as(f32, 0.6), output_buffer[5]);

    session.stop();
    try testing.expect(!session.isRecording());
}

test "AudioInputSession buffer overflow handling" {
    const testing = std.testing;
    const allocator = testing.allocator;

    var session = try AudioInputSession.init(allocator, 48000, 2, .pcm_int16);
    defer session.deinit();

    session.start();

    // Try to overflow the buffer
    const large_buffer = try allocator.alloc(f32, 100000);
    defer allocator.free(large_buffer);
    @memset(large_buffer, 0.5);

    try session.queueRecordedSamples(large_buffer);

    const stats = session.getStatistics();
    try testing.expect(stats.dropped_samples > 0);
}

test "AudioInputSession volume and device name" {
    const testing = std.testing;
    const allocator = testing.allocator;

    var manager = AudioInputManager.init(allocator);
    defer manager.deinit();

    manager.setVolume(0.75);
    try testing.expectEqual(@as(f32, 0.75), manager.getVolume());

    manager.setDeviceName("Test Microphone");
    try testing.expectEqualStrings("Test Microphone", manager.getDeviceName());
}
