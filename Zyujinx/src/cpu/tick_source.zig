//! CPU tick source and timer management
//! Equivalent to ITickSource and TickSource in Ryujinx.Cpu

const std = @import("std");

/// Counter interface for tracking ticks
pub const Counter = struct {
    frequency: u64,

    pub fn getFrequency(self: Counter) u64 {
        return self.frequency;
    }
};

/// Tick source for CPU timing
pub const TickSource = struct {
    /// Base counter
    counter: Counter,

    /// Tick scalar in percent (100 = 1.0x speed, 50 = 0.5x speed, 200 = 2.0x speed)
    tick_scalar: std.atomic.Value(i64),

    /// High-resolution timer for precise timing
    timer: std.time.Timer,

    /// Accumulated elapsed ticks (adjusted by tick_scalar)
    accumulated_ticks: std.atomic.Value(i64),

    /// Last recorded elapsed ticks
    last_elapsed_ticks: std.atomic.Value(i64),

    /// Suspended flag
    suspended: std.atomic.Value(bool),

    /// Host tick frequency (ticks per second)
    host_tick_freq: f64,

    const Self = @This();

    /// Reality tick scalar constant (100 = 1.0x)
    pub const REALITY_TICK_SCALAR: i64 = 100;

    /// Initialize tick source with specified frequency
    pub fn init(frequency: u64) !TickSource {
        return .{
            .counter = Counter{ .frequency = frequency },
            .tick_scalar = std.atomic.Value(i64).init(REALITY_TICK_SCALAR),
            .timer = try std.time.Timer.start(),
            .accumulated_ticks = std.atomic.Value(i64).init(0),
            .last_elapsed_ticks = std.atomic.Value(i64).init(0),
            .suspended = std.atomic.Value(bool).init(false),
            .host_tick_freq = @as(f64, @floatFromInt(std.time.ns_per_s)),
        };
    }

    /// Get current tick count
    pub fn getCounter(self: *Self) u64 {
        const elapsed_seconds = self.getElapsedSeconds();
        const frequency_f: f64 = @floatFromInt(self.counter.frequency);
        return @intFromFloat(elapsed_seconds * frequency_f);
    }

    /// Get frequency
    pub fn getFrequency(self: *const Self) u64 {
        return self.counter.frequency;
    }

    /// Get tick scalar
    pub fn getTickScalar(self: *const Self) i64 {
        return self.tick_scalar.load(.acquire);
    }

    /// Set tick scalar (adjusts emulation speed)
    pub fn setTickScalar(self: *Self, scalar: i64) void {
        self.tick_scalar.store(scalar, .release);
    }

    /// Get elapsed ticks (adjusted by tick scalar)
    fn getElapsedTicks(self: *Self) i64 {
        if (self.suspended.load(.acquire)) {
            return self.accumulated_ticks.load(.acquire);
        }

        const current_ticks: i64 = @intCast(self.timer.read());
        const last_ticks = self.last_elapsed_ticks.load(.acquire);
        const scalar = self.tick_scalar.load(.acquire);

        // Calculate delta and apply scalar
        const delta = current_ticks -% last_ticks;
        const scaled_delta = @divTrunc(delta * scalar, 100);

        // Update accumulated and last ticks
        const new_accumulated = self.accumulated_ticks.load(.acquire) +% scaled_delta;
        self.accumulated_ticks.store(new_accumulated, .release);
        self.last_elapsed_ticks.store(current_ticks, .release);

        return new_accumulated;
    }

    /// Get elapsed time as TimeSpan
    pub fn getElapsedTime(self: *Self) i64 {
        const ticks = self.getElapsedTicks();
        return ticks; // nanoseconds
    }

    /// Get elapsed time in seconds
    pub fn getElapsedSeconds(self: *Self) f64 {
        const ticks = self.getElapsedTicks();
        const ticks_f: f64 = @floatFromInt(ticks);
        return ticks_f / self.host_tick_freq;
    }

    /// Suspend the tick source (pause timing)
    pub fn suspendTiming(self: *Self) void {
        if (!self.suspended.load(.acquire)) {
            // Update accumulated ticks before suspending
            _ = self.getElapsedTicks();
            self.suspended.store(true, .release);
        }
    }

    /// Resume the tick source (resume timing)
    pub fn resumeTiming(self: *Self) void {
        if (self.suspended.load(.acquire)) {
            // Reset last ticks to current time
            const current_ticks: i64 = @intCast(self.timer.read());
            self.last_elapsed_ticks.store(current_ticks, .release);
            self.suspended.store(false, .release);
        }
    }

    /// Check if suspended
    pub fn isSuspended(self: *const Self) bool {
        return self.suspended.load(.acquire);
    }

    /// Reset the tick source
    pub fn reset(self: *Self) void {
        self.accumulated_ticks.store(0, .release);
        self.last_elapsed_ticks.store(@intCast(self.timer.read()), .release);
    }
};

/// CPU timer for managing periodic events
pub const CpuTimer = struct {
    tick_source: *TickSource,
    interval_ns: u64,
    last_trigger_time: u64,
    enabled: bool,

    const Self = @This();

    /// Create a new CPU timer
    pub fn init(tick_source: *TickSource, interval_ns: u64) CpuTimer {
        return .{
            .tick_source = tick_source,
            .interval_ns = interval_ns,
            .last_trigger_time = tick_source.getCounter(),
            .enabled = false,
        };
    }

    /// Enable the timer
    pub fn enable(self: *Self) void {
        self.enabled = true;
        self.last_trigger_time = self.tick_source.getCounter();
    }

    /// Disable the timer
    pub fn disable(self: *Self) void {
        self.enabled = false;
    }

    /// Check if timer has elapsed
    pub fn hasElapsed(self: *Self) bool {
        if (!self.enabled) return false;

        const current_time = self.tick_source.getCounter();
        const elapsed = current_time - self.last_trigger_time;

        if (elapsed >= self.interval_ns) {
            self.last_trigger_time = current_time;
            return true;
        }

        return false;
    }

    /// Get time until next trigger
    pub fn getTimeUntilNext(self: *const Self) u64 {
        if (!self.enabled) return 0;

        const current_time = self.tick_source.getCounter();
        const elapsed = current_time - self.last_trigger_time;

        if (elapsed >= self.interval_ns) return 0;
        return self.interval_ns - elapsed;
    }
};

test "TickSource creation" {
    var tick_source = try TickSource.init(19_200_000); // 19.2 MHz

    try std.testing.expectEqual(@as(u64, 19_200_000), tick_source.getFrequency());
    try std.testing.expectEqual(TickSource.REALITY_TICK_SCALAR, tick_source.getTickScalar());
    try std.testing.expect(!tick_source.isSuspended());
}

test "TickSource suspend and resume" {
    var tick_source = try TickSource.init(19_200_000);

    tick_source.suspendTiming();
    try std.testing.expect(tick_source.isSuspended());

    tick_source.resumeTiming();
    try std.testing.expect(!tick_source.isSuspended());
}

test "TickSource tick scalar" {
    var tick_source = try TickSource.init(19_200_000);

    tick_source.setTickScalar(200); // 2x speed
    try std.testing.expectEqual(@as(i64, 200), tick_source.getTickScalar());

    tick_source.setTickScalar(50); // 0.5x speed
    try std.testing.expectEqual(@as(i64, 50), tick_source.getTickScalar());
}

test "CpuTimer basic operation" {
    var tick_source = try TickSource.init(19_200_000);
    var timer = CpuTimer.init(&tick_source, 1_000_000); // 1ms

    try std.testing.expect(!timer.hasElapsed()); // Not enabled

    timer.enable();
    try std.testing.expect(timer.enabled);

    timer.disable();
    try std.testing.expect(!timer.enabled);
}
