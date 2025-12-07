// Audio buffering and low-latency management
const std = @import("std");
const common = @import("common.zig");

/// Ring buffer for audio data
pub const AudioRingBuffer = struct {
    buffer: []f32,
    read_pos: usize,
    write_pos: usize,
    size: usize,
    mutex: std.Thread.Mutex,

    pub fn init(allocator: std.mem.Allocator, size: usize) !AudioRingBuffer {
        const buffer = try allocator.alloc(f32, size);
        @memset(buffer, 0.0);

        return .{
            .buffer = buffer,
            .read_pos = 0,
            .write_pos = 0,
            .size = size,
            .mutex = std.Thread.Mutex{},
        };
    }

    pub fn deinit(self: *AudioRingBuffer, allocator: std.mem.Allocator) void {
        allocator.free(self.buffer);
    }

    /// Get available samples to read
    pub fn getAvailableRead(self: *AudioRingBuffer) usize {
        self.mutex.lock();
        defer self.mutex.unlock();

        if (self.write_pos >= self.read_pos) {
            return self.write_pos - self.read_pos;
        } else {
            return self.size - self.read_pos + self.write_pos;
        }
    }

    /// Get available space to write
    pub fn getAvailableWrite(self: *AudioRingBuffer) usize {
        self.mutex.lock();
        defer self.mutex.unlock();

        const available_read = self.getAvailableReadLocked();
        return self.size - available_read - 1; // -1 to avoid wrap-around ambiguity
    }

    fn getAvailableReadLocked(self: *AudioRingBuffer) usize {
        if (self.write_pos >= self.read_pos) {
            return self.write_pos - self.read_pos;
        } else {
            return self.size - self.read_pos + self.write_pos;
        }
    }

    /// Write samples to the ring buffer
    pub fn write(self: *AudioRingBuffer, samples: []const f32) usize {
        self.mutex.lock();
        defer self.mutex.unlock();

        const available = self.size - self.getAvailableReadLocked() - 1;
        const to_write = @min(samples.len, available);

        var written: usize = 0;
        while (written < to_write) {
            const chunk_size = @min(to_write - written, self.size - self.write_pos);
            @memcpy(
                self.buffer[self.write_pos..][0..chunk_size],
                samples[written..][0..chunk_size],
            );

            self.write_pos = (self.write_pos + chunk_size) % self.size;
            written += chunk_size;
        }

        return written;
    }

    /// Read samples from the ring buffer
    pub fn read(self: *AudioRingBuffer, samples: []f32) usize {
        self.mutex.lock();
        defer self.mutex.unlock();

        const available = self.getAvailableReadLocked();
        const to_read = @min(samples.len, available);

        var read_count: usize = 0;
        while (read_count < to_read) {
            const chunk_size = @min(to_read - read_count, self.size - self.read_pos);
            @memcpy(
                samples[read_count..][0..chunk_size],
                self.buffer[self.read_pos..][0..chunk_size],
            );

            self.read_pos = (self.read_pos + chunk_size) % self.size;
            read_count += chunk_size;
        }

        return read_count;
    }

    /// Clear the buffer
    pub fn clear(self: *AudioRingBuffer) void {
        self.mutex.lock();
        defer self.mutex.unlock();

        self.read_pos = 0;
        self.write_pos = 0;
        @memset(self.buffer, 0.0);
    }
};

/// Audio buffer manager with low-latency optimizations
pub const AudioBufferManager = struct {
    allocator: std.mem.Allocator,
    ring_buffer: AudioRingBuffer,
    target_latency_ms: u32,
    sample_rate: u32,
    channel_count: u32,

    // Performance tracking
    underrun_count: std.atomic.Value(u64),
    overrun_count: std.atomic.Value(u64),
    buffer_level_sum: std.atomic.Value(u64),
    buffer_level_samples: std.atomic.Value(u64),

    pub fn init(
        allocator: std.mem.Allocator,
        sample_rate: u32,
        channel_count: u32,
        target_latency_ms: u32,
    ) !AudioBufferManager {
        // Calculate buffer size: 5x target latency for safety
        const target_samples = (sample_rate * target_latency_ms) / 1000;
        const buffer_size = target_samples * 5 * channel_count;

        const ring_buffer = try AudioRingBuffer.init(allocator, buffer_size);

        return .{
            .allocator = allocator,
            .ring_buffer = ring_buffer,
            .target_latency_ms = target_latency_ms,
            .sample_rate = sample_rate,
            .channel_count = channel_count,
            .underrun_count = std.atomic.Value(u64).init(0),
            .overrun_count = std.atomic.Value(u64).init(0),
            .buffer_level_sum = std.atomic.Value(u64).init(0),
            .buffer_level_samples = std.atomic.Value(u64).init(0),
        };
    }

    pub fn deinit(self: *AudioBufferManager) void {
        self.ring_buffer.deinit(self.allocator);
    }

    /// Queue audio samples
    pub fn queueSamples(self: *AudioBufferManager, samples: []const f32) !void {
        const written = self.ring_buffer.write(samples);

        if (written < samples.len) {
            // Buffer overrun
            _ = self.overrun_count.fetchAdd(1, .monotonic);
            return error.BufferOverrun;
        }

        // Track buffer level
        const level = self.ring_buffer.getAvailableRead();
        _ = self.buffer_level_sum.fetchAdd(level, .monotonic);
        _ = self.buffer_level_samples.fetchAdd(1, .monotonic);
    }

    /// Dequeue audio samples
    pub fn dequeueSamples(self: *AudioBufferManager, samples: []f32) !usize {
        const read_count = self.ring_buffer.read(samples);

        if (read_count < samples.len) {
            // Buffer underrun - fill remaining with silence
            @memset(samples[read_count..], 0.0);
            _ = self.underrun_count.fetchAdd(1, .monotonic);
        }

        return read_count;
    }

    /// Get current buffer fill percentage (0-100)
    pub fn getBufferFillPercentage(self: *AudioBufferManager) f32 {
        const available = self.ring_buffer.getAvailableRead();
        const total = self.ring_buffer.size;
        return (@as(f32, @floatFromInt(available)) / @as(f32, @floatFromInt(total))) * 100.0;
    }

    /// Check if buffer is running low (below 25% of target)
    pub fn isBufferLow(self: *AudioBufferManager) bool {
        const target_samples = (self.sample_rate * self.target_latency_ms) / 1000;
        const threshold = (target_samples * self.channel_count) / 4;
        return self.ring_buffer.getAvailableRead() < threshold;
    }

    /// Check if buffer is too full (above 75% capacity)
    pub fn isBufferHigh(self: *AudioBufferManager) bool {
        const threshold = (self.ring_buffer.size * 3) / 4;
        return self.ring_buffer.getAvailableRead() > threshold;
    }

    /// Get performance statistics
    pub fn getStatistics(self: *const AudioBufferManager) Statistics {
        const samples = self.buffer_level_samples.load(.monotonic);
        const avg_level = if (samples > 0)
            self.buffer_level_sum.load(.monotonic) / samples
        else
            0;

        return .{
            .underrun_count = self.underrun_count.load(.monotonic),
            .overrun_count = self.overrun_count.load(.monotonic),
            .average_buffer_level = avg_level,
            .current_buffer_level = self.ring_buffer.getAvailableRead(),
            .buffer_size = self.ring_buffer.size,
        };
    }

    pub const Statistics = struct {
        underrun_count: u64,
        overrun_count: u64,
        average_buffer_level: u64,
        current_buffer_level: usize,
        buffer_size: usize,
    };
};

/// Frame-based audio buffer for renderer
pub const FrameBuffer = struct {
    samples: []f32,
    sample_count: usize,
    channel_count: u32,

    pub fn init(allocator: std.mem.Allocator, sample_count: usize, channel_count: u32) !FrameBuffer {
        const total_samples = sample_count * channel_count;
        const samples = try allocator.alloc(f32, total_samples);
        @memset(samples, 0.0);

        return .{
            .samples = samples,
            .sample_count = sample_count,
            .channel_count = channel_count,
        };
    }

    pub fn deinit(self: *FrameBuffer, allocator: std.mem.Allocator) void {
        allocator.free(self.samples);
    }

    /// Get channel slice
    pub fn getChannel(self: *FrameBuffer, channel: u32) []f32 {
        std.debug.assert(channel < self.channel_count);
        const start = channel * self.sample_count;
        return self.samples[start..][0..self.sample_count];
    }

    /// Clear all samples
    pub fn clear(self: *FrameBuffer) void {
        @memset(self.samples, 0.0);
    }

    /// Copy from interleaved buffer
    pub fn copyFromInterleaved(self: *FrameBuffer, interleaved: []const f32) void {
        std.debug.assert(interleaved.len == self.samples.len);

        for (0..self.sample_count) |i| {
            for (0..self.channel_count) |ch| {
                const dest_idx = ch * self.sample_count + i;
                const src_idx = i * self.channel_count + ch;
                self.samples[dest_idx] = interleaved[src_idx];
            }
        }
    }

    /// Copy to interleaved buffer
    pub fn copyToInterleaved(self: *const FrameBuffer, interleaved: []f32) void {
        std.debug.assert(interleaved.len == self.samples.len);

        for (0..self.sample_count) |i| {
            for (0..self.channel_count) |ch| {
                const src_idx = ch * self.sample_count + i;
                const dest_idx = i * self.channel_count + ch;
                interleaved[dest_idx] = self.samples[src_idx];
            }
        }
    }
};

test "AudioRingBuffer basic operations" {
    const testing = std.testing;
    const allocator = testing.allocator;

    var ring = try AudioRingBuffer.init(allocator, 1024);
    defer ring.deinit(allocator);

    const write_data = [_]f32{ 1.0, 2.0, 3.0, 4.0 };
    const written = ring.write(&write_data);
    try testing.expectEqual(@as(usize, 4), written);

    var read_data = [_]f32{0.0} ** 4;
    const read_count = ring.read(&read_data);
    try testing.expectEqual(@as(usize, 4), read_count);
    try testing.expectEqual(@as(f32, 1.0), read_data[0]);
    try testing.expectEqual(@as(f32, 4.0), read_data[3]);
}
