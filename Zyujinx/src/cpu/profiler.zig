//! CPU profiling and performance monitoring
//! Tracks execution statistics, timing, and performance metrics

const std = @import("std");

/// Performance counter types
pub const CounterType = enum {
    /// Total instructions executed
    instructions_executed,
    /// Total cycles consumed
    cycles_consumed,
    /// Branch instructions
    branches,
    /// Branch mispredictions
    branch_misses,
    /// Cache hits
    cache_hits,
    /// Cache misses
    cache_misses,
    /// TLB hits
    tlb_hits,
    /// TLB misses
    tlb_misses,
    /// Total blocks translated
    blocks_translated,
    /// Total blocks executed
    blocks_executed,
};

/// Performance counter
pub const PerformanceCounter = struct {
    counter_type: CounterType,
    value: std.atomic.Value(u64),

    const Self = @This();

    pub fn init(counter_type: CounterType) PerformanceCounter {
        return .{
            .counter_type = counter_type,
            .value = std.atomic.Value(u64).init(0),
        };
    }

    pub fn increment(self: *Self) void {
        _ = self.value.fetchAdd(1, .monotonic);
    }

    pub fn add(self: *Self, amount: u64) void {
        _ = self.value.fetchAdd(amount, .monotonic);
    }

    pub fn get(self: *const Self) u64 {
        return self.value.load(.acquire);
    }

    pub fn reset(self: *Self) void {
        self.value.store(0, .release);
    }
};

/// Profiling statistics for a code block
pub const BlockProfile = struct {
    /// Address of the block
    address: u64,
    /// Number of times executed
    execution_count: u64,
    /// Total time spent in nanoseconds
    total_time_ns: u64,
    /// Average time per execution
    avg_time_ns: u64,

    pub fn updateAverage(self: *BlockProfile) void {
        if (self.execution_count > 0) {
            self.avg_time_ns = self.total_time_ns / self.execution_count;
        }
    }
};

/// CPU profiler for tracking execution performance
pub const CpuProfiler = struct {
    allocator: std.mem.Allocator,

    /// Performance counters
    counters: std.enums.EnumArray(CounterType, PerformanceCounter),

    /// Block profiling data
    block_profiles: std.AutoHashMap(u64, BlockProfile),

    /// Profiling enabled flag
    enabled: std.atomic.Value(bool),

    /// Start time for profiling session
    session_start: i128,

    /// Mutex for thread-safe operations
    mutex: std.Thread.Mutex,

    const Self = @This();

    /// Initialize CPU profiler
    pub fn init(allocator: std.mem.Allocator) !*Self {
        const profiler = try allocator.create(Self);

        // Initialize all counters
        var counters = std.enums.EnumArray(CounterType, PerformanceCounter).initUndefined();
        for (std.enums.values(CounterType)) |counter_type| {
            counters.set(counter_type, PerformanceCounter.init(counter_type));
        }

        profiler.* = .{
            .allocator = allocator,
            .counters = counters,
            .block_profiles = std.AutoHashMap(u64, BlockProfile).init(allocator),
            .enabled = std.atomic.Value(bool).init(false),
            .session_start = 0,
            .mutex = .{},
        };

        return profiler;
    }

    /// Cleanup profiler
    pub fn deinit(self: *Self) void {
        self.block_profiles.deinit();
        self.allocator.destroy(self);
    }

    /// Enable profiling
    pub fn enable(self: *Self) void {
        self.session_start = std.time.nanoTimestamp();
        self.enabled.store(true, .release);
    }

    /// Disable profiling
    pub fn disable(self: *Self) void {
        self.enabled.store(false, .release);
    }

    /// Check if profiling is enabled
    pub fn isEnabled(self: *const Self) bool {
        return self.enabled.load(.acquire);
    }

    /// Increment a performance counter
    pub fn incrementCounter(self: *Self, counter_type: CounterType) void {
        if (!self.isEnabled()) return;

        self.counters.getPtr(counter_type).increment();
    }

    /// Add to a performance counter
    pub fn addToCounter(self: *Self, counter_type: CounterType, amount: u64) void {
        if (!self.isEnabled()) return;

        self.counters.getPtr(counter_type).add(amount);
    }

    /// Get counter value
    pub fn getCounter(self: *const Self, counter_type: CounterType) u64 {
        return self.counters.get(counter_type).get();
    }

    /// Record block execution
    pub fn recordBlockExecution(self: *Self, address: u64, execution_time_ns: u64) !void {
        if (!self.isEnabled()) return;

        self.mutex.lock();
        defer self.mutex.unlock();

        if (self.block_profiles.getPtr(address)) |profile| {
            profile.execution_count += 1;
            profile.total_time_ns += execution_time_ns;
            profile.updateAverage();
        } else {
            var new_profile = BlockProfile{
                .address = address,
                .execution_count = 1,
                .total_time_ns = execution_time_ns,
                .avg_time_ns = execution_time_ns,
            };
            new_profile.updateAverage();
            try self.block_profiles.put(address, new_profile);
        }
    }

    /// Get block profile
    pub fn getBlockProfile(self: *Self, address: u64) ?BlockProfile {
        self.mutex.lock();
        defer self.mutex.unlock();

        return self.block_profiles.get(address);
    }

    /// Reset all counters and profiles
    pub fn reset(self: *Self) void {
        self.mutex.lock();
        defer self.mutex.unlock();

        // Reset all counters
        for (std.enums.values(CounterType)) |counter_type| {
            self.counters.getPtr(counter_type).reset();
        }

        // Clear block profiles
        self.block_profiles.clearRetainingCapacity();

        // Reset session start time
        self.session_start = std.time.nanoTimestamp();
    }

    /// Get profiling duration in nanoseconds
    pub fn getSessionDuration(self: *const Self) i64 {
        const now = std.time.nanoTimestamp();
        return now - self.session_start;
    }

    /// Print profiling report
    pub fn printReport(self: *Self, writer: anytype) !void {
        self.mutex.lock();
        defer self.mutex.unlock();

        try writer.print("=== CPU Profiling Report ===\n", .{});
        try writer.print("Session Duration: {d:.2} seconds\n\n", .{
            @as(f64, @floatFromInt(self.getSessionDuration())) / 1_000_000_000.0,
        });

        try writer.print("Performance Counters:\n", .{});
        for (std.enums.values(CounterType)) |counter_type| {
            const value = self.getCounter(counter_type);
            try writer.print("  {s}: {d}\n", .{ @tagName(counter_type), value });
        }

        try writer.print("\nTop Block Executions:\n", .{});
        var iter = self.block_profiles.iterator();
        var count: usize = 0;
        while (iter.next()) |entry| {
            const profile = entry.value_ptr;
            try writer.print("  0x{X:0>16}: {d} executions, avg {d} ns\n", .{
                profile.address,
                profile.execution_count,
                profile.avg_time_ns,
            });
            count += 1;
            if (count >= 10) break; // Top 10
        }
    }
};

test "CpuProfiler creation" {
    const allocator = std.testing.allocator;

    const profiler = try CpuProfiler.init(allocator);
    defer profiler.deinit();

    try std.testing.expect(!profiler.isEnabled());
}

test "CpuProfiler counters" {
    const allocator = std.testing.allocator;

    const profiler = try CpuProfiler.init(allocator);
    defer profiler.deinit();

    profiler.enable();

    profiler.incrementCounter(.instructions_executed);
    profiler.addToCounter(.cycles_consumed, 100);

    try std.testing.expectEqual(@as(u64, 1), profiler.getCounter(.instructions_executed));
    try std.testing.expectEqual(@as(u64, 100), profiler.getCounter(.cycles_consumed));

    profiler.reset();
    try std.testing.expectEqual(@as(u64, 0), profiler.getCounter(.instructions_executed));
}

test "CpuProfiler block profiling" {
    const allocator = std.testing.allocator;

    const profiler = try CpuProfiler.init(allocator);
    defer profiler.deinit();

    profiler.enable();

    try profiler.recordBlockExecution(0x80000000, 1000);
    try profiler.recordBlockExecution(0x80000000, 2000);

    const profile = profiler.getBlockProfile(0x80000000);
    try std.testing.expect(profile != null);
    try std.testing.expectEqual(@as(u64, 2), profile.?.execution_count);
    try std.testing.expectEqual(@as(u64, 3000), profile.?.total_time_ns);
    try std.testing.expectEqual(@as(u64, 1500), profile.?.avg_time_ns);
}
