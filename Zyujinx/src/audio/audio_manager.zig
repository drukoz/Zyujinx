// Audio Manager - manages audio input and output system
const std = @import("std");
const Allocator = std.mem.Allocator;

pub const AudioManager = struct {
    allocator: Allocator,
    update_required_event: ?std.Thread.ResetEvent,
    output_callback: ?*const fn () void,
    input_callback: ?*const fn () void,
    worker_thread: ?std.Thread,
    is_running: std.atomic.Value(bool),
    mutex: std.Thread.Mutex,

    pub fn init(allocator: Allocator) AudioManager {
        return .{
            .allocator = allocator,
            .update_required_event = null,
            .output_callback = null,
            .input_callback = null,
            .worker_thread = null,
            .is_running = std.atomic.Value(bool).init(false),
            .mutex = std.Thread.Mutex{},
        };
    }

    pub fn deinit(self: *AudioManager) void {
        self.stopUpdates();
        if (self.worker_thread) |thread| {
            thread.join();
        }
    }

    /// Start the AudioManager worker thread
    pub fn start(self: *AudioManager) !void {
        if (self.worker_thread != null) {
            return error.AlreadyRunning;
        }

        self.is_running.store(true, .seq_cst);
        self.worker_thread = try std.Thread.spawn(.{}, updateWorker, .{self});
    }

    /// Initialize update handlers
    pub fn initialize(
        self: *AudioManager,
        update_event: std.Thread.ResetEvent,
        output_cb: *const fn () void,
        input_cb: *const fn () void,
    ) void {
        self.mutex.lock();
        defer self.mutex.unlock();

        self.update_required_event = update_event;
        self.output_callback = output_cb;
        self.input_callback = input_cb;
    }

    /// Worker thread function
    fn updateWorker(self: *AudioManager) void {
        while (self.is_running.load(.seq_cst)) {
            // Wait for update event
            if (self.update_required_event) |event| {
                event.wait();
            } else {
                // Small sleep if no event configured
                std.time.sleep(5 * std.time.ns_per_ms);
                continue;
            }

            self.mutex.lock();
            defer self.mutex.unlock();

            // Execute callbacks
            if (self.output_callback) |cb| {
                cb();
            }
            if (self.input_callback) |cb| {
                cb();
            }

            // Reset event
            if (self.update_required_event) |event| {
                event.reset();
            }
        }
    }

    /// Stop updates without stopping the worker thread
    pub fn stopUpdates(self: *AudioManager) void {
        self.is_running.store(false, .seq_cst);
    }

    /// Stop all audio streams
    pub fn stopAllStreams(self: *AudioManager) void {
        self.stopUpdates();
    }

    /// Get number of samples needed in audio buffer
    pub fn getSamplesNeeded(self: *AudioManager) usize {
        _ = self;
        // Default to 0 when no active streams
        return 0;
    }

    /// Get total size of all audio buffers
    pub fn getTotalBufferSize(self: *AudioManager) usize {
        _ = self;
        // Typical audio buffer: 48kHz * 2 channels * 2 bytes/sample * 0.1s = ~19KB
        return 19200;
    }
};
