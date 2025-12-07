// Resource limit management for kernel emulation
// Based on Ryujinx's KResourceLimit

const std = @import("std");
const Allocator = std.mem.Allocator;

/// Types of limitable resources
pub const LimitableResource = enum(u8) {
    memory = 0,
    thread = 1,
    event = 2,
    transfer_memory = 3,
    session = 4,

    pub const count: usize = 5;
};

/// Resource limit object
pub const ResourceLimit = struct {
    allocator: Allocator,
    current: [LimitableResource.count]i64,
    limit: [LimitableResource.count]i64,
    current2: [LimitableResource.count]i64,
    peak: [LimitableResource.count]i64,
    mutex: std.Thread.Mutex,
    condition: std.Thread.Condition,
    waiting_threads_count: usize,

    const DEFAULT_TIMEOUT_NS: i64 = 10_000_000_000; // 10 seconds

    /// Initialize a new resource limit
    pub fn init(allocator: Allocator) !*ResourceLimit {
        const resource_limit = try allocator.create(ResourceLimit);
        resource_limit.* = .{
            .allocator = allocator,
            .current = [_]i64{0} ** LimitableResource.count,
            .limit = [_]i64{0} ** LimitableResource.count,
            .current2 = [_]i64{0} ** LimitableResource.count,
            .peak = [_]i64{0} ** LimitableResource.count,
            .mutex = std.Thread.Mutex{},
            .condition = std.Thread.Condition{},
            .waiting_threads_count = 0,
        };
        return resource_limit;
    }

    /// Deinitialize the resource limit
    pub fn deinit(self: *ResourceLimit) void {
        self.allocator.destroy(self);
    }

    /// Reserve a resource
    pub fn reserve(self: *ResourceLimit, resource: LimitableResource, amount: i64) bool {
        return self.reserveWithTimeout(resource, amount, DEFAULT_TIMEOUT_NS);
    }

    /// Reserve a resource with timeout
    pub fn reserveWithTimeout(self: *ResourceLimit, resource: LimitableResource, amount: i64, timeout_ns: i64) bool {
        const index = @intFromEnum(resource);

        // Calculate end time if timeout is specified
        const end_time_ms = if (timeout_ns >= 0)
            std.time.milliTimestamp() + @divFloor(timeout_ns, 1_000_000)
        else
            std.math.maxInt(i64);

        var success = false;

        self.mutex.lock();
        defer self.mutex.unlock();

        // Check if current2 would exceed limit
        if (self.current2[index] >= self.limit[index]) {
            return false;
        }

        var new_current = self.current[index] + amount;

        // Wait while we could potentially get the resource but it's currently unavailable
        while (new_current > self.limit[index] and self.current2[index] + amount <= self.limit[index]) {
            self.waiting_threads_count += 1;

            // Wait on condition variable with timeout
            if (timeout_ns >= 0) {
                const current_time_ms = std.time.milliTimestamp();
                if (current_time_ms >= end_time_ms) {
                    self.waiting_threads_count -= 1;
                    break;
                }

                const remaining_ns = @max(0, (end_time_ms - current_time_ms) * 1_000_000);
                self.condition.timedWait(&self.mutex, remaining_ns) catch {
                    self.waiting_threads_count -= 1;
                    break;
                };
            } else {
                // Infinite wait
                self.condition.wait(&self.mutex);
            }

            self.waiting_threads_count -= 1;

            // Recalculate after waking up
            new_current = self.current[index] + amount;

            // Check timeout
            if (timeout_ns >= 0 and std.time.milliTimestamp() > end_time_ms) {
                break;
            }
        }

        // Try to reserve the resource
        if (new_current <= self.limit[index]) {
            self.current[index] = new_current;
            self.current2[index] += amount;

            // Update peak
            if (self.current[index] > self.peak[index]) {
                self.peak[index] = self.current[index];
            }

            success = true;
        }

        return success;
    }

    /// Release a resource
    pub fn release(self: *ResourceLimit, resource: LimitableResource, amount: i64) void {
        self.releaseWithAmount2(resource, amount, amount);
    }

    /// Release a resource with separate amount2
    pub fn releaseWithAmount2(self: *ResourceLimit, resource: LimitableResource, amount: i64, amount2: i64) void {
        const index = @intFromEnum(resource);

        self.mutex.lock();
        defer self.mutex.unlock();

        self.current[index] -= amount;
        self.current2[index] -= amount2;

        // Notify waiting threads that resources are now available
        if (self.waiting_threads_count > 0) {
            self.condition.broadcast();
        }
    }

    /// Get remaining value for a resource
    pub fn getRemainingValue(self: *ResourceLimit, resource: LimitableResource) i64 {
        const index = @intFromEnum(resource);

        self.mutex.lock();
        defer self.mutex.unlock();

        return self.limit[index] - self.current[index];
    }

    /// Get current value for a resource
    pub fn getCurrentValue(self: *ResourceLimit, resource: LimitableResource) i64 {
        const index = @intFromEnum(resource);

        self.mutex.lock();
        defer self.mutex.unlock();

        return self.current[index];
    }

    /// Get limit value for a resource
    pub fn getLimitValue(self: *ResourceLimit, resource: LimitableResource) i64 {
        const index = @intFromEnum(resource);

        self.mutex.lock();
        defer self.mutex.unlock();

        return self.limit[index];
    }

    /// Get peak value for a resource
    pub fn getPeakValue(self: *ResourceLimit, resource: LimitableResource) i64 {
        const index = @intFromEnum(resource);

        self.mutex.lock();
        defer self.mutex.unlock();

        return self.peak[index];
    }

    /// Set limit value for a resource
    pub fn setLimitValue(self: *ResourceLimit, resource: LimitableResource, limit_value: i64) !void {
        const index = @intFromEnum(resource);

        self.mutex.lock();
        defer self.mutex.unlock();

        if (self.current[index] <= limit_value) {
            self.limit[index] = limit_value;
            self.peak[index] = self.current[index];
        } else {
            return error.InvalidState;
        }
    }
};

test "ResourceLimit creation" {
    const allocator = std.testing.allocator;

    const limit = try ResourceLimit.init(allocator);
    defer limit.deinit();

    try std.testing.expectEqual(@as(i64, 0), limit.getCurrentValue(.session));
}

test "ResourceLimit reserve and release" {
    const allocator = std.testing.allocator;

    const limit = try ResourceLimit.init(allocator);
    defer limit.deinit();

    // Set limit
    try limit.setLimitValue(.session, 10);

    // Reserve some sessions
    try std.testing.expect(limit.reserve(.session, 3));
    try std.testing.expectEqual(@as(i64, 3), limit.getCurrentValue(.session));

    // Reserve more
    try std.testing.expect(limit.reserve(.session, 5));
    try std.testing.expectEqual(@as(i64, 8), limit.getCurrentValue(.session));

    // Try to exceed limit
    try std.testing.expect(!limit.reserve(.session, 5));
    try std.testing.expectEqual(@as(i64, 8), limit.getCurrentValue(.session));

    // Release some
    limit.release(.session, 3);
    try std.testing.expectEqual(@as(i64, 5), limit.getCurrentValue(.session));

    // Now we can reserve more
    try std.testing.expect(limit.reserve(.session, 3));
    try std.testing.expectEqual(@as(i64, 8), limit.getCurrentValue(.session));
}

test "ResourceLimit peak tracking" {
    const allocator = std.testing.allocator;

    const limit = try ResourceLimit.init(allocator);
    defer limit.deinit();

    try limit.setLimitValue(.event, 100);

    _ = limit.reserve(.event, 50);
    try std.testing.expectEqual(@as(i64, 50), limit.getPeakValue(.event));

    _ = limit.reserve(.event, 30);
    try std.testing.expectEqual(@as(i64, 80), limit.getPeakValue(.event));

    limit.release(.event, 40);
    try std.testing.expectEqual(@as(i64, 80), limit.getPeakValue(.event)); // Peak doesn't decrease

    _ = limit.reserve(.event, 15);
    try std.testing.expectEqual(@as(i64, 80), limit.getPeakValue(.event)); // Still 80
}
