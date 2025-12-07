// Audio output module
const std = @import("std");
const common = @import("renderer/common.zig");

/// Maximum number of buffers that can be queued
const MAX_QUEUED_BUFFERS = 32;

/// Audio buffer for queuing
pub const AudioBuffer = struct {
    data: []f32,
    sample_count: usize,
    released: bool,

    pub fn init(allocator: std.mem.Allocator, sample_count: usize) !AudioBuffer {
        const data = try allocator.alloc(f32, sample_count);
        return .{
            .data = data,
            .sample_count = sample_count,
            .released = false,
        };
    }

    pub fn deinit(self: *AudioBuffer, allocator: std.mem.Allocator) void {
        if (!self.released) {
            allocator.free(self.data);
            self.released = true;
        }
    }
};

/// Audio output manager
pub const AudioOutputManager = struct {
    allocator: std.mem.Allocator,
    sessions: std.ArrayList(AudioOutputSession),
    mutex: std.Thread.Mutex,

    pub fn init(allocator: std.mem.Allocator) AudioOutputManager {
        return .{
            .allocator = allocator,
            .sessions = std.ArrayList(AudioOutputSession).init(allocator),
            .mutex = std.Thread.Mutex{},
        };
    }

    pub fn deinit(self: *AudioOutputManager) void {
        self.mutex.lock();
        defer self.mutex.unlock();

        for (self.sessions.items) |*session| {
            session.deinit();
        }
        self.sessions.deinit();
    }

    /// Open a new audio output session
    pub fn openSession(
        self: *AudioOutputManager,
        sample_rate: u32,
        channel_count: u16,
        sample_format: common.SampleFormat,
    ) !*AudioOutputSession {
        self.mutex.lock();
        defer self.mutex.unlock();

        const session = try AudioOutputSession.init(
            self.allocator,
            sample_rate,
            channel_count,
            sample_format,
        );

        try self.sessions.append(session);
        return &self.sessions.items[self.sessions.items.len - 1];
    }

    /// Close a specific session
    pub fn closeSession(self: *AudioOutputManager, session: *AudioOutputSession) void {
        self.mutex.lock();
        defer self.mutex.unlock();

        for (self.sessions.items, 0..) |*s, i| {
            if (s == session) {
                s.deinit();
                _ = self.sessions.orderedRemove(i);
                break;
            }
        }
    }

    /// Get the number of active sessions
    pub fn getSessionCount(self: *const AudioOutputManager) usize {
        return self.sessions.items.len;
    }
};

/// Audio output session
pub const AudioOutputSession = struct {
    allocator: std.mem.Allocator,
    sample_rate: u32,
    channel_count: u16,
    sample_format: common.SampleFormat,
    state: AudioDeviceState,
    volume: f32,
    buffer_queue: std.fifo.LinearFifo(AudioBuffer, .Dynamic),
    mutex: std.Thread.Mutex,
    total_samples_played: u64,
    buffer_underruns: u64,

    pub const AudioDeviceState = enum {
        stopped,
        started,
        paused,
    };

    pub fn init(
        allocator: std.mem.Allocator,
        sample_rate: u32,
        channel_count: u16,
        sample_format: common.SampleFormat,
    ) !AudioOutputSession {
        return .{
            .allocator = allocator,
            .sample_rate = sample_rate,
            .channel_count = channel_count,
            .sample_format = sample_format,
            .state = .stopped,
            .volume = 1.0,
            .buffer_queue = std.fifo.LinearFifo(AudioBuffer, .Dynamic).init(allocator),
            .mutex = std.Thread.Mutex{},
            .total_samples_played = 0,
            .buffer_underruns = 0,
        };
    }

    pub fn deinit(self: *AudioOutputSession) void {
        self.mutex.lock();
        defer self.mutex.unlock();

        // Stop playback if active
        if (self.state == .started) {
            self.state = .stopped;
        }

        // Free all queued buffers
        while (self.buffer_queue.readItem()) |*buffer| {
            buffer.deinit(self.allocator);
        }
        self.buffer_queue.deinit();
    }

    /// Start playback
    pub fn start(self: *AudioOutputSession) !void {
        self.mutex.lock();
        defer self.mutex.unlock();

        if (self.state == .started) {
            return; // Already started
        }

        self.state = .started;
    }

    /// Stop playback
    pub fn stop(self: *AudioOutputSession) void {
        self.mutex.lock();
        defer self.mutex.unlock();

        if (self.state == .stopped) {
            return; // Already stopped
        }

        self.state = .stopped;

        // Clear buffer queue
        while (self.buffer_queue.readItem()) |*buffer| {
            buffer.deinit(self.allocator);
        }
    }

    /// Pause playback
    pub fn pause(self: *AudioOutputSession) void {
        self.mutex.lock();
        defer self.mutex.unlock();

        if (self.state == .started) {
            self.state = .paused;
        }
    }

    /// Resume playback from paused state
    pub fn unpause(self: *AudioOutputSession) void {
        self.mutex.lock();
        defer self.mutex.unlock();

        if (self.state == .paused) {
            self.state = .started;
        }
    }

    /// Queue audio buffer for playback
    pub fn queueBuffer(self: *AudioOutputSession, buffer: []const f32) !void {
        self.mutex.lock();
        defer self.mutex.unlock();

        // Check if we have room in the queue
        if (self.buffer_queue.count >= MAX_QUEUED_BUFFERS) {
            return error.BufferQueueFull;
        }

        // Create a new buffer and copy the data
        var audio_buffer = try AudioBuffer.init(self.allocator, buffer.len);
        errdefer audio_buffer.deinit(self.allocator);

        // Copy the buffer data
        @memcpy(audio_buffer.data, buffer);

        // Apply volume scaling
        if (self.volume != 1.0) {
            for (audio_buffer.data) |*sample| {
                sample.* *= self.volume;
            }
        }

        // Add to queue
        try self.buffer_queue.writeItem(audio_buffer);
    }

    /// Dequeue a buffer for playback (called by audio backend)
    pub fn dequeueBuffer(self: *AudioOutputSession) ?AudioBuffer {
        self.mutex.lock();
        defer self.mutex.unlock();

        return self.buffer_queue.readItem();
    }

    /// Get the number of queued buffers
    pub fn getQueuedBufferCount(self: *const AudioOutputSession) usize {
        return self.buffer_queue.count;
    }

    /// Check if buffers are available to play
    pub fn hasQueuedBuffers(self: *const AudioOutputSession) bool {
        return self.buffer_queue.count > 0;
    }

    /// Set playback volume (0.0 to 1.0)
    pub fn setVolume(self: *AudioOutputSession, volume: f32) !void {
        self.mutex.lock();
        defer self.mutex.unlock();

        if (volume < 0.0 or volume > 1.0) {
            return error.InvalidVolume;
        }

        self.volume = volume;
    }

    /// Get current playback volume
    pub fn getVolume(self: *const AudioOutputSession) f32 {
        return self.volume;
    }

    /// Get current state
    pub fn getState(self: *const AudioOutputSession) AudioDeviceState {
        return self.state;
    }

    /// Check if session is playing
    pub fn isPlaying(self: *const AudioOutputSession) bool {
        return self.state == .started;
    }

    /// Get playback statistics
    pub fn getStats(self: *const AudioOutputSession) PlaybackStats {
        return .{
            .total_samples_played = self.total_samples_played,
            .buffer_underruns = self.buffer_underruns,
            .queued_buffers = self.buffer_queue.count,
        };
    }

    /// Update playback statistics (called by audio backend)
    pub fn updateStats(self: *AudioOutputSession, samples_played: u64, underruns: u64) void {
        self.mutex.lock();
        defer self.mutex.unlock();

        self.total_samples_played += samples_played;
        self.buffer_underruns += underruns;
    }

    /// Get expected sample count per buffer based on sample rate
    pub fn getSamplesPerBuffer(self: *const AudioOutputSession, buffer_duration_ms: u32) u32 {
        const samples_per_second = self.sample_rate;
        const samples_per_ms = samples_per_second / 1000;
        return samples_per_ms * buffer_duration_ms * self.channel_count;
    }

    /// Convert samples to bytes based on format
    pub fn samplesToBytes(self: *const AudioOutputSession, sample_count: usize) usize {
        const bytes_per_sample = self.sample_format.getBytesPerSample();
        return sample_count * bytes_per_sample;
    }

    /// Convert bytes to samples based on format
    pub fn bytesToSamples(self: *const AudioOutputSession, byte_count: usize) usize {
        const bytes_per_sample = self.sample_format.getBytesPerSample();
        if (bytes_per_sample == 0) return 0;
        return byte_count / bytes_per_sample;
    }
};

/// Playback statistics
pub const PlaybackStats = struct {
    total_samples_played: u64,
    buffer_underruns: u64,
    queued_buffers: usize,
};
