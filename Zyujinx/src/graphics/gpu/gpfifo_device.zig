// GPU GPFIFO Device
// Manages command buffer queue and dispatching
// Based on Ryujinx's GPFifoDevice.cs

const std = @import("std");
const Allocator = std.mem.Allocator;
const CommandProcessor = @import("command_processor.zig").CommandProcessor;
const PushBufferEntry = @import("command_processor.zig").PushBufferEntry;

/// Command buffer type
pub const CommandBufferType = enum {
    prefetch, // Pre-fetched into memory
    no_prefetch, // Fetch on demand
};

/// Command buffer entry in the queue
pub const CommandBuffer = struct {
    /// Processor that owns this channel
    processor: *anyopaque,

    /// Buffer type
    buffer_type: CommandBufferType,

    /// Pre-fetched command data (if prefetch type)
    words: ?[]u32,

    /// GPU virtual address (if no_prefetch type)
    entry_address: u64,

    /// Entry count in words
    entry_count: u32,

    /// Whether to sync after this buffer
    sync: bool,
};

/// GPFIFO Entry structure (matches hardware)
pub const GPEntry = packed struct(u64) {
    /// Low 32 bits of address (divided by 4)
    entry0_get: u30,
    _reserved0: u2,

    /// High bits of address
    entry1_get_hi: u8,

    /// Length in words
    entry1_length: u21,

    /// Sync mode
    entry1_sync: u2,

    _reserved1: u1,

    pub fn getAddress(self: GPEntry) u64 {
        const low: u64 = @as(u64, self.entry0_get) << 2;
        const high: u64 = @as(u64, self.entry1_get_hi) << 32;
        return low | high;
    }

    pub fn getLength(self: GPEntry) u32 {
        return self.entry1_length;
    }

    pub fn shouldWait(self: GPEntry) bool {
        return self.entry1_sync == 1; // Wait mode
    }
};

/// GPFIFO Device - manages command buffer queue
pub const GPFifoDevice = struct {
    const Self = @This();

    allocator: Allocator,

    /// Command buffer queue
    queue: std.ArrayList(CommandBuffer),

    /// Queue mutex
    mutex: std.Thread.Mutex,

    /// Event for signaling new entries
    has_entries: std.Thread.Condition,

    /// Interrupt flag
    interrupt: bool,

    /// Flush skip counter
    flush_skips: u32,

    /// Statistics
    buffers_processed: u64,

    pub fn init(allocator: Allocator) !*Self {
        const self = try allocator.create(Self);
        self.* = .{
            .allocator = allocator,
            .queue = std.ArrayList(CommandBuffer).init(allocator),
            .mutex = .{},
            .has_entries = .{},
            .interrupt = false,
            .flush_skips = 0,
            .buffers_processed = 0,
        };
        return self;
    }

    pub fn deinit(self: *Self) void {
        self.mutex.lock();
        defer self.mutex.unlock();

        // Free any prefetched command buffers
        for (self.queue.items) |entry| {
            if (entry.words) |words| {
                self.allocator.free(words);
            }
        }

        self.queue.deinit();
        self.allocator.destroy(self);
    }

    /// Signal that new entries are available
    pub fn signalNewEntries(self: *Self) void {
        self.has_entries.signal();
    }

    /// Push a pre-fetched command buffer
    pub fn pushHostCommandBuffer(
        self: *Self,
        processor: *anyopaque,
        command_buffer: []const u32,
    ) !void {
        self.mutex.lock();
        defer self.mutex.unlock();

        // Copy the command buffer
        const words = try self.allocator.alloc(u32, command_buffer.len);
        @memcpy(words, command_buffer);

        try self.queue.append(.{
            .processor = processor,
            .buffer_type = .prefetch,
            .words = words,
            .entry_address = 0,
            .entry_count = @intCast(command_buffer.len),
            .sync = false,
        });

        self.signalNewEntries();
    }

    /// Push GPFIFO entries
    pub fn pushEntries(
        self: *Self,
        processor: *anyopaque,
        entries: []const u64,
        read_memory_fn: *const fn (address: u64, size: usize) anyerror![]const u8,
    ) !void {
        self.mutex.lock();
        defer self.mutex.unlock();

        var before_barrier = true;

        for (entries) |entry_data| {
            const entry: GPEntry = @bitCast(entry_data);
            const address = entry.getAddress();
            const length = entry.getLength();
            const should_wait = entry.shouldWait();

            const buffer_type: CommandBufferType = if (should_wait) .no_prefetch else .prefetch;

            var words: ?[]u32 = null;

            // Pre-fetch if before barrier and prefetch type
            if (before_barrier and buffer_type == .prefetch) {
                const size = length * 4;
                const data = try read_memory_fn(address, size);
                defer self.allocator.free(@constCast(data));

                words = try self.allocator.alloc(u32, length);
                for (0..length) |i| {
                    words.?[i] = std.mem.readInt(u32, data[i * 4 ..][0..4], .little);
                }
            }

            if (buffer_type == .no_prefetch) {
                before_barrier = false;
            }

            try self.queue.append(.{
                .processor = processor,
                .buffer_type = buffer_type,
                .words = words,
                .entry_address = address,
                .entry_count = length,
                .sync = should_wait,
            });
        }

        self.signalNewEntries();
    }

    /// Wait for commands with timeout
    pub fn waitForCommands(self: *Self, timeout_ms: u64) bool {
        self.mutex.lock();
        defer self.mutex.unlock();

        if (self.queue.items.len > 0) {
            return true;
        }

        // Wait with timeout
        const timeout_ns = timeout_ms * 1_000_000;
        self.has_entries.timedWait(&self.mutex, timeout_ns) catch {};

        return self.queue.items.len > 0;
    }

    /// Dispatch queued command buffers
    pub fn dispatchCalls(
        self: *Self,
        process_fn: *const fn (processor: *anyopaque, address: u64, words: []const u32) anyerror!void,
        read_memory_fn: *const fn (address: u64, size: usize) anyerror![]const u8,
    ) !void {
        while (true) {
            self.mutex.lock();

            if (self.interrupt or self.queue.items.len == 0) {
                self.mutex.unlock();
                break;
            }

            const entry = self.queue.orderedRemove(0);
            self.mutex.unlock();

            self.buffers_processed += 1;

            // Get command words
            var words_to_process: []const u32 = undefined;
            var should_free = false;

            if (entry.words) |words| {
                // Pre-fetched
                words_to_process = words;
                should_free = true;
            } else {
                // Fetch on demand
                const flush = if (self.flush_skips > 0) blk: {
                    self.flush_skips -= 1;
                    break :blk false;
                } else true;

                const size = entry.entry_count * 4;
                const data = try read_memory_fn(entry.entry_address, size);
                defer self.allocator.free(@constCast(data));

                const words = try self.allocator.alloc(u32, entry.entry_count);
                for (0..entry.entry_count) |i| {
                    words[i] = std.mem.readInt(u32, data[i * 4 ..][0..4], .little);
                }

                words_to_process = words;
                should_free = true;
                _ = flush; // TODO: Use flush flag
            }

            // Process the command buffer
            try process_fn(entry.processor, entry.entry_address, words_to_process);

            if (should_free) {
                self.allocator.free(@constCast(words_to_process));
            }
        }

        self.interrupt = false;
    }

    /// Set flush skip count
    pub fn setFlushSkips(self: *Self, count: u32) void {
        self.mutex.lock();
        defer self.mutex.unlock();
        self.flush_skips = count;
    }

    /// Interrupt command processing
    pub fn interrupt_processing(self: *Self) void {
        self.mutex.lock();
        defer self.mutex.unlock();
        self.interrupt = true;
        self.signalNewEntries();
    }

    /// Get statistics
    pub fn getStats(self: *const Self) struct {
        buffers_processed: u64,
        queue_depth: usize,
    } {
        return .{
            .buffers_processed = self.buffers_processed,
            .queue_depth = self.queue.items.len,
        };
    }
};

// Tests
const testing = std.testing;

test "GPFifoDevice: entry parsing" {
    var entry_data: u64 = 0;

    // Set address (0x80000000 >> 2)
    entry_data |= @as(u64, 0x80000000 >> 2);

    // Set high address bits
    entry_data |= @as(u64, 0) << 32;

    // Set length (16 words)
    entry_data |= @as(u64, 16) << 40;

    // Set sync mode (wait)
    entry_data |= @as(u64, 1) << 61;

    const entry: GPEntry = @bitCast(entry_data);

    try testing.expectEqual(@as(u64, 0x80000000), entry.getAddress());
    try testing.expectEqual(@as(u32, 16), entry.getLength());
    try testing.expect(entry.shouldWait());
}

test "GPFifoDevice: queue operations" {
    const allocator = testing.allocator;

    var device = try GPFifoDevice.init(allocator);
    defer device.deinit();

    // Push a command buffer
    const commands = [_]u32{ 0x12345678, 0x9ABCDEF0 };
    try device.pushHostCommandBuffer(@ptrCast(&device), &commands);

    try testing.expectEqual(@as(usize, 1), device.queue.items.len);

    const stats = device.getStats();
    try testing.expectEqual(@as(usize, 1), stats.queue_depth);
}
