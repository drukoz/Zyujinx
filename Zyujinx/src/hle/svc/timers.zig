// Supervisor Call (SVC) timer operations for Nintendo Switch emulation
// Ported from Ryujinx.HLE.HOS.Kernel.SupervisorCall

const std = @import("std");
const memory = @import("memory.zig");
const kernel = @import("../kernel/kernel.zig");
const current = kernel.current;

pub const Result = memory.Result;

/// Timer type
pub const TimerType = enum(u32) {
    one_shot = 0,
    repeating = 1,
};

/// SVC: GetSystemTick
/// Gets the current system tick count (CPU cycles)
pub fn svcGetSystemTick() u64 {
    // Get tick count from kernel context's tick source
    if (current.getCurrentKernelContext()) |ctx| {
        return ctx.getSystemTick();
    }
    // Fallback: use time-based approximation at 1.020 GHz
    const nanos = @as(u64, @intCast(std.time.nanoTimestamp()));
    return TimeUtils.nanosecondsToTicks(@intCast(nanos));
}

/// SVC: CreateEvent
/// Creates an event object
pub fn svcCreateEvent(out_server_handle: *u32, out_client_handle: *u32) Result {
    const process = current.getCurrentProcess() orelse return .invalid_state;

    // Create a new event (readable + writable pair)
    var event = kernel.Event.init(process.allocator) catch {
        return .out_of_memory;
    };
    errdefer event.deinit();

    // Generate handle for writable event (server side)
    const w_handle = process.handle_table.generateHandle(&event.writable) catch |err| {
        event.deinit();
        return switch (err) {
            error.HandleTableFull, error.OutOfMemory => .out_of_handles,
        };
    };

    // Generate handle for readable event (client side)
    const r_handle = process.handle_table.generateHandle(event.readable) catch |err| {
        _ = process.handle_table.closeHandle(w_handle);
        event.deinit();
        return switch (err) {
            error.HandleTableFull, error.OutOfMemory => .out_of_handles,
        };
    };

    out_server_handle.* = @bitCast(w_handle);
    out_client_handle.* = @bitCast(r_handle);
    return .success;
}

/// SVC: SignalEvent
/// Signals an event
pub fn svcSignalEvent(event_handle: u32) Result {
    const process = current.getCurrentProcess() orelse return .invalid_state;
    const handle: i32 = @bitCast(event_handle);

    // Get writable event from handle table
    const writable_event = process.handle_table.getObject(kernel.WritableEvent, handle) orelse {
        return .invalid_handle;
    };

    writable_event.signal();
    return .success;
}

/// SVC: ClearEvent
/// Clears an event
pub fn svcClearEvent(event_handle: u32) Result {
    const process = current.getCurrentProcess() orelse return .invalid_state;
    const handle: i32 = @bitCast(event_handle);

    // Try writable event first
    if (process.handle_table.getObject(kernel.WritableEvent, handle)) |writable_event| {
        writable_event.clear();
        return .success;
    }

    // Try readable event
    if (process.handle_table.getObject(kernel.ReadableEvent, handle)) |readable_event| {
        readable_event.signaled = false;
        return .success;
    }

    return .invalid_handle;
}

/// SVC: ResetSignal
/// Resets a signalable object (event or process)
pub fn svcResetSignal(handle: u32) Result {
    const process = current.getCurrentProcess() orelse return .invalid_state;
    const h: i32 = @bitCast(handle);

    // Try readable event
    if (process.handle_table.getObject(kernel.ReadableEvent, h)) |readable_event| {
        readable_event.clearIfSignaled() catch {
            return .invalid_state;
        };
        return .success;
    }

    // Could also try process handle here, but not implemented yet
    // For now, just return invalid handle if not a readable event
    return .invalid_handle;
}

/// SVC: WaitSynchronization
/// Waits for synchronization objects
pub fn svcWaitSynchronization(
    out_index: *i32,
    handles: []const u32,
    timeout: i64,
) Result {
    // Validate handle count
    if (handles.len == 0 or handles.len > 64) {
        return .invalid_size;
    }

    const process = current.getCurrentProcess() orelse return .invalid_state;
    const thread = current.getCurrentThread() orelse return .invalid_state;
    const cur_thread: *kernel.Thread = @ptrCast(@alignCast(thread));

    // First pass: check if any handles are already signaled
    for (handles, 0..) |h, i| {
        const handle: i32 = @bitCast(h);

        // Try to get readable event
        if (process.handle_table.getObject(kernel.ReadableEvent, handle)) |event| {
            if (event.isSignaled()) {
                out_index.* = @intCast(i);
                if (event.auto_reset) {
                    event.signaled = false;
                }
                return .success;
            }
        }
    }

    // No handles are signaled, check timeout
    if (timeout == 0) {
        return .timed_out;
    }

    // Register thread as waiting on all the events
    for (handles) |h| {
        const handle: i32 = @bitCast(h);
        if (process.handle_table.getObject(kernel.ReadableEvent, handle)) |event| {
            event.wait(cur_thread) catch {
                // Cleanup: remove thread from all previously added wait lists
                for (handles) |h2| {
                    const handle2: i32 = @bitCast(h2);
                    if (process.handle_table.getObject(kernel.ReadableEvent, handle2)) |event2| {
                        // Remove thread from waiting list
                        for (event2.waiting_threads.items, 0..) |waiting, idx| {
                            if (waiting == cur_thread) {
                                _ = event2.waiting_threads.orderedRemove(idx);
                                break;
                            }
                        }
                    }
                    if (h2 == h) break; // Stop at current handle
                }
                return .out_of_resource;
            };
        }
    }

    // Set thread state to waiting
    cur_thread.state = .waiting;

    // If timeout is positive, schedule a wake-up
    if (timeout > 0) {
        // Get current tick
        //const current_tick = svcGetSystemTick();
        //const timeout_ticks = TimeUtils.nanosecondsToTicks(timeout);
        //const wake_tick = current_tick + timeout_ticks;

        // Store wake time in thread
        cur_thread.wake_time_ns = timeout;

        // Register with kernel scheduler to wake the thread on timeout
        if (current.getCurrentKernelContext()) |ctx| {
            const core = cur_thread.current_core;
            const scheduler = ctx.getScheduler(core);
            scheduler.sleepCurrentThread(timeout) catch {
                // Cleanup on failure
                cur_thread.state = .running;
                for (handles) |h| {
                    const handle: i32 = @bitCast(h);
                    if (process.handle_table.getObject(kernel.ReadableEvent, handle)) |event| {
                        for (event.waiting_threads.items, 0..) |waiting, idx| {
                            if (waiting == cur_thread) {
                                _ = event.waiting_threads.orderedRemove(idx);
                                break;
                            }
                        }
                    }
                }
                return .out_of_resource;
            };
        } else {
            cur_thread.sleep(timeout);
        }
    } else if (timeout < 0) {
        // Negative timeout means wait indefinitely
        cur_thread.wake_time_ns = 0;
    }

    // At this point, the thread is blocked. In a real implementation,
    // this function would return only after the thread is woken up by:
    // 1. One of the events being signaled
    // 2. The timeout expiring
    // 3. Thread cancellation

    // For emulation purposes, we'll do a simplified poll-based wait
    if (timeout > 0) {
        const start_time = std.time.nanoTimestamp();
        while (true) {
            // Check if any handle is now signaled
            for (handles, 0..) |h, i| {
                const handle: i32 = @bitCast(h);
                if (process.handle_table.getObject(kernel.ReadableEvent, handle)) |event| {
                    if (event.isSignaled()) {
                        // Clean up waiting lists
                        for (handles) |h2| {
                            const handle2: i32 = @bitCast(h2);
                            if (process.handle_table.getObject(kernel.ReadableEvent, handle2)) |event2| {
                                for (event2.waiting_threads.items, 0..) |waiting, idx| {
                                    if (waiting == cur_thread) {
                                        _ = event2.waiting_threads.orderedRemove(idx);
                                        break;
                                    }
                                }
                            }
                        }

                        out_index.* = @intCast(i);
                        if (event.auto_reset) {
                            event.signaled = false;
                        }
                        cur_thread.state = .running;
                        cur_thread.wake_time_ns = 0;
                        return .success;
                    }
                }
            }

            // Check timeout
            const elapsed = std.time.nanoTimestamp() - start_time;
            if (elapsed >= timeout) {
                // Timeout expired, clean up waiting lists
                for (handles) |h| {
                    const handle: i32 = @bitCast(h);
                    if (process.handle_table.getObject(kernel.ReadableEvent, handle)) |event| {
                        for (event.waiting_threads.items, 0..) |waiting, idx| {
                            if (waiting == cur_thread) {
                                _ = event.waiting_threads.orderedRemove(idx);
                                break;
                            }
                        }
                    }
                }
                cur_thread.state = .running;
                cur_thread.wake_time_ns = 0;
                return .timed_out;
            }

            // Small sleep to avoid busy waiting
            std.time.sleep(1000); // 1 microsecond
        }
    } else {
        // Infinite wait - wait until signaled
        while (true) {
            // Check if any handle is now signaled
            for (handles, 0..) |h, i| {
                const handle: i32 = @bitCast(h);
                if (process.handle_table.getObject(kernel.ReadableEvent, handle)) |event| {
                    if (event.isSignaled()) {
                        // Clean up waiting lists
                        for (handles) |h2| {
                            const handle2: i32 = @bitCast(h2);
                            if (process.handle_table.getObject(kernel.ReadableEvent, handle2)) |event2| {
                                for (event2.waiting_threads.items, 0..) |waiting, idx| {
                                    if (waiting == cur_thread) {
                                        _ = event2.waiting_threads.orderedRemove(idx);
                                        break;
                                    }
                                }
                            }
                        }

                        out_index.* = @intCast(i);
                        if (event.auto_reset) {
                            event.signaled = false;
                        }
                        cur_thread.state = .running;
                        cur_thread.wake_time_ns = 0;
                        return .success;
                    }
                }
            }

            // Small sleep to avoid busy waiting
            std.time.sleep(1000); // 1 microsecond
        }
    }
}

/// Timer object for tracking timer state
pub const Timer = struct {
    timer_type: TimerType,
    event: *kernel.ReadableEvent,
    initial_time: i64,
    interval: i64,
    active: bool,
    allocator: std.mem.Allocator,

    pub fn init(allocator: std.mem.Allocator, timer_type: TimerType) !Timer {
        const event = try allocator.create(kernel.ReadableEvent);
        event.* = kernel.ReadableEvent.init(allocator, false);

        return Timer{
            .timer_type = timer_type,
            .event = event,
            .initial_time = 0,
            .interval = 0,
            .active = false,
            .allocator = allocator,
        };
    }

    pub fn deinit(self: *Timer) void {
        self.event.deinit();
        self.allocator.destroy(self.event);
    }

    /// Set the timer to trigger at a specific time
    pub fn set(self: *Timer, initial_time: i64, interval: i64) void {
        self.initial_time = initial_time;
        self.interval = interval;
        self.active = true;
        self.event.signaled = false;
    }

    /// Cancel the timer
    pub fn cancel(self: *Timer) void {
        self.active = false;
        self.event.signaled = false;
    }
};

/// SVC: CreateTimer
/// Creates a timer object
pub fn svcCreateTimer(out_handle: *u32, timer_type: TimerType) Result {
    const process = current.getCurrentProcess() orelse return .invalid_state;

    // Create timer object on the heap so it persists
    const timer_ptr = process.allocator.create(Timer) catch {
        return .out_of_memory;
    };
    errdefer process.allocator.destroy(timer_ptr);

    timer_ptr.* = Timer.init(process.allocator, timer_type) catch {
        process.allocator.destroy(timer_ptr);
        return .out_of_memory;
    };
    errdefer timer_ptr.deinit();

    // Generate handle for the timer object itself
    // We store the timer object, which contains the event
    const handle = process.handle_table.generateHandle(timer_ptr) catch |err| {
        timer_ptr.deinit();
        process.allocator.destroy(timer_ptr);
        return switch (err) {
            error.HandleTableFull, error.OutOfMemory => .out_of_handles,
        };
    };

    out_handle.* = @bitCast(handle);
    return .success;
}

/// SVC: SetTimer
/// Sets a timer to trigger after a specified time
pub fn svcSetTimer(timer_handle: u32, initial_time: i64, interval: i64) Result {
    const process = current.getCurrentProcess() orelse return .invalid_state;
    const handle: i32 = @bitCast(timer_handle);

    // Get timer object from handle table
    const timer = process.handle_table.getObject(Timer, handle) orelse {
        return .invalid_handle;
    };

    // Validate interval for repeating timers
    if (interval < 0) {
        return .invalid_size;
    }

    // Set the timer configuration
    timer.set(initial_time, interval);

    // Get current system tick
    const current_tick = svcGetSystemTick();

    // Calculate absolute expiration time
    // initial_time is in nanoseconds, convert to ticks
    const expiration_tick = if (initial_time >= 0)
        current_tick + TimeUtils.nanosecondsToTicks(initial_time)
    else
        // Negative time means absolute time
        TimeUtils.nanosecondsToTicks(@as(u64, @intCast(-initial_time)));

    // Check if timer has already expired
    if (expiration_tick <= current_tick) {
        // Timer has already expired, signal immediately
        timer.event.signaled = true;
    } else {
        // Schedule the timer with the kernel's time manager
        if (current.getCurrentKernelContext()) |ctx| {
            // Determine if this is a repeating timer based on type and interval
            const is_repeating = (timer.timer_type == .repeating) and (interval > 0);

            // Register timer with kernel's time manager
            const timer_info = kernel.TimerInfo{
                .event = timer.event,
                .expiration_tick = expiration_tick,
                .interval_nanos = if (is_repeating) interval else 0,
                .is_repeating = is_repeating,
            };

            ctx.time_manager.scheduleTimer(timer_info) catch {
                return .out_of_resource;
            };
        } else {
            // No kernel context available, signal immediately as fallback
            timer.event.signaled = true;
        }
    }

    return .success;
}

/// SVC: CancelTimer
/// Cancels a timer
pub fn svcCancelTimer(timer_handle: u32) Result {
    const process = current.getCurrentProcess() orelse return .invalid_state;
    const handle: i32 = @bitCast(timer_handle);

    // Get timer object from handle table
    const timer = process.handle_table.getObject(Timer, handle) orelse {
        return .invalid_handle;
    };

    // Cancel the timer state
    timer.cancel();

    // Unregister from the kernel's time manager
    if (current.getCurrentKernelContext()) |ctx| {
        ctx.time_manager.cancelTimer(timer.event);
    }

    return .success;
}

/// SVC: GetSystemInfo
/// Gets system information (time-related)
pub fn svcGetSystemInfo(out_value: *u64, info_type: u32, handle: u32, info_sub_type: u64) Result {
    // Note: GetSystemInfo is deprecated on newer firmware versions
    // Most functionality moved to GetInfo
    _ = info_type;
    _ = handle;
    _ = info_sub_type;

    // Return 0 for unsupported queries
    out_value.* = 0;
    return .success;
}

/// SVC: GetInfo
/// Gets various types of information
pub const InfoType = enum(u32) {
    core_mask = 0,
    priority_mask = 1,
    alias_region_address = 2,
    alias_region_size = 3,
    heap_region_address = 4,
    heap_region_size = 5,
    total_memory_size = 6,
    used_memory_size = 7,
    debug_mode = 8,
    resource_limit = 9,
    idle_tick_count = 10,
    random_entropy = 11,
    aslr_region_address = 12,
    aslr_region_size = 13,
    stack_region_address = 14,
    stack_region_size = 15,
    system_resource_size = 16,
    system_resource_usage = 17,
    title_id = 18,
    privileged_process_id = 19,
    user_exception_context_address = 20,
    thread_ticks_remaining = 0xF0000002,
    _,
};

/// SVC: GetInfo
/// Gets information about the process or system
pub fn svcGetInfo(out_value: *u64, info_type: InfoType, handle: u32, info_sub_id: u64) Result {
    const current_process = current.getCurrentProcess() orelse return .invalid_state;
    const h: i32 = @bitCast(handle);

    out_value.* = 0;

    switch (info_type) {
        .core_mask,
        .priority_mask,
        .alias_region_address,
        .alias_region_size,
        .heap_region_address,
        .heap_region_size,
        .total_memory_size,
        .used_memory_size,
        .aslr_region_address,
        .aslr_region_size,
        .stack_region_address,
        .stack_region_size,
        .system_resource_size,
        .system_resource_usage,
        .title_id,
        .user_exception_context_address,
        => {
            // These require valid process handle
            if (info_sub_id != 0) {
                return .invalid_combination;
            }

            // Get target process (handle 0 = current process)
            const process = if (h == 0) current_process else blk: {
                break :blk current_process.handle_table.getObject(kernel.Process, h) orelse {
                    return .invalid_handle;
                };
            };

            switch (info_type) {
                .core_mask => {
                    // All 4 cores allowed (bits 0-3)
                    out_value.* = 0xF;
                },
                .priority_mask => {
                    // All priorities allowed
                    out_value.* = 0xFFFFFFFFFFFFFFFF;
                },
                .alias_region_address => {
                    out_value.* = process.memory_manager.alias_region_start;
                },
                .alias_region_size => {
                    out_value.* = process.memory_manager.alias_region_end -
                        process.memory_manager.alias_region_start;
                },
                .heap_region_address => {
                    out_value.* = process.memory_manager.heap_region_start;
                },
                .heap_region_size => {
                    out_value.* = process.memory_manager.heap_region_end -
                        process.memory_manager.heap_region_start;
                },
                .total_memory_size => {
                    out_value.* = process.memory_manager.getTotalMemory();
                },
                .used_memory_size => {
                    out_value.* = process.memory_manager.getUsedMemory();
                },
                .aslr_region_address => {
                    out_value.* = process.memory_manager.code_region_start;
                },
                .aslr_region_size => {
                    out_value.* = process.memory_manager.code_region_end -
                        process.memory_manager.code_region_start;
                },
                .stack_region_address => {
                    out_value.* = process.memory_manager.stack_region_start;
                },
                .stack_region_size => {
                    out_value.* = process.memory_manager.stack_region_end -
                        process.memory_manager.stack_region_start;
                },
                .system_resource_size => {
                    out_value.* = 0; // Not tracked yet
                },
                .system_resource_usage => {
                    out_value.* = 0; // Not tracked yet
                },
                .title_id => {
                    out_value.* = process.program_id;
                },
                .user_exception_context_address => {
                    out_value.* = 0; // Not implemented yet
                },
                else => unreachable,
            }
        },
        .debug_mode => {
            if (h != 0) {
                return .invalid_handle;
            }
            if (info_sub_id != 0) {
                return .invalid_combination;
            }
            out_value.* = if (current_process.enable_debug) 1 else 0;
        },
        .resource_limit => {
            if (h != 0) {
                return .invalid_handle;
            }
            if (info_sub_id != 0) {
                return .invalid_combination;
            }
            if (current_process.resource_limit) |limit| {
                const res_handle = current_process.handle_table.generateHandle(limit) catch {
                    return .out_of_handles;
                };
                out_value.* = @bitCast(@as(u32, @bitCast(res_handle)));
            }
        },
        .idle_tick_count => {
            if (h != 0) {
                return .invalid_handle;
            }
            // subId is core index (-1 for current core)
            const ctx = current.getCurrentKernelContext() orelse return .invalid_state;
            const thread = current.getCurrentThread() orelse return .invalid_state;
            const cur_thread: *kernel.Thread = @ptrCast(@alignCast(thread));
            const core = cur_thread.current_core;

            if (info_sub_id != @as(u64, @bitCast(@as(i64, -1))) and info_sub_id != core) {
                return .invalid_combination;
            }

            const scheduler = ctx.getScheduler(core);
            out_value.* = scheduler.total_idle_time_ticks;
        },
        .random_entropy => {
            if (h != 0) {
                return .invalid_handle;
            }
            if (info_sub_id > 3) {
                return .invalid_combination;
            }
            // Use timestamp-based entropy for now
            const nanos = std.time.nanoTimestamp();
            const seed = @as(u64, @bitCast(nanos)) +% info_sub_id;
            out_value.* = seed;
        },
        .thread_ticks_remaining => {
            // Thread tick count - not fully implemented
            if (info_sub_id > 3) {
                return .invalid_combination;
            }
            out_value.* = 0;
        },
        else => {
            // Unknown info type
            out_value.* = 0;
        },
    }

    return .success;
}

/// Monotonic timer for accurate timing
pub const MonotonicTimer = struct {
    start_time: i128,

    pub fn init() MonotonicTimer {
        return .{
            .start_time = std.time.nanoTimestamp(),
        };
    }

    pub fn read(self: *const MonotonicTimer) i64 {
        const current_time = std.time.nanoTimestamp();
        return @intCast(current_time - self.start_time);
    }

    pub fn reset(self: *MonotonicTimer) void {
        self.start_time = std.time.nanoTimestamp();
    }
};

/// Performance counter for tracking CPU cycles
pub const PerformanceCounter = struct {
    ticks: u64,

    pub fn init() PerformanceCounter {
        return .{ .ticks = 0 };
    }

    pub fn increment(self: *PerformanceCounter, amount: u64) void {
        self.ticks +%= amount;
    }

    pub fn read(self: *const PerformanceCounter) u64 {
        return self.ticks;
    }

    pub fn reset(self: *PerformanceCounter) void {
        self.ticks = 0;
    }
};

/// Time utilities
pub const TimeUtils = struct {
    /// Convert nanoseconds to system ticks (assumes 1.020 GHz CPU)
    pub fn nanosecondsToTicks(nanoseconds: i64) u64 {
        // 1.020 GHz = 1.02 ticks per nanosecond
        const ticks_f: f64 = @as(f64, @floatFromInt(nanoseconds)) * 1.02;
        return @intFromFloat(ticks_f);
    }

    /// Convert system ticks to nanoseconds
    pub fn ticksToNanoseconds(ticks: u64) i64 {
        // 1.020 GHz = 1.02 ticks per nanosecond
        const nanos_f: f64 = @as(f64, @floatFromInt(ticks)) / 1.02;
        return @intFromFloat(nanos_f);
    }

    /// Convert system ticks to microseconds
    pub fn ticksToMicroseconds(ticks: u64) i64 {
        return @divFloor(ticksToNanoseconds(ticks), 1000);
    }

    /// Convert system ticks to milliseconds
    pub fn ticksToMilliseconds(ticks: u64) i64 {
        return @divFloor(ticksToNanoseconds(ticks), 1_000_000);
    }
};
