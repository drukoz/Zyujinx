// Kernel context management
// Based on Ryujinx's KernelContext

const std = @import("std");
const Allocator = std.mem.Allocator;
const Process = @import("process.zig").Process;
const Thread = @import("threading.zig").Thread;
const Scheduler = @import("threading.zig").Scheduler;
const PriorityQueue = @import("threading.zig").PriorityQueue;
const CPU_CORES_COUNT = @import("threading.zig").CPU_CORES_COUNT;
const ReadableEvent = @import("synchronization.zig").ReadableEvent;

/// Timer information for scheduled timers
pub const TimerInfo = struct {
    event: *ReadableEvent,
    expiration_tick: u64,
    interval_nanos: i64,
    is_repeating: bool,
};

/// Thread wake-up information for timeout handling
pub const ThreadWakeInfo = struct {
    thread: *Thread,
    expiration_tick: u64,
};

/// Time manager for handling timer scheduling
pub const TimeManager = struct {
    timers: std.ArrayList(TimerInfo),
    thread_wakeups: std.ArrayList(ThreadWakeInfo),
    allocator: Allocator,
    mutex: std.Thread.Mutex,

    pub fn init(allocator: Allocator) TimeManager {
        return TimeManager{
            .timers = std.ArrayList(TimerInfo).init(allocator),
            .thread_wakeups = std.ArrayList(ThreadWakeInfo).init(allocator),
            .allocator = allocator,
            .mutex = std.Thread.Mutex{},
        };
    }

    pub fn deinit(self: *TimeManager) void {
        self.timers.deinit();
        self.thread_wakeups.deinit();
    }

    /// Schedule a timer to trigger at a specific tick
    pub fn scheduleTimer(self: *TimeManager, timer_info: TimerInfo) !void {
        self.mutex.lock();
        defer self.mutex.unlock();

        // Check if timer already exists for this event and remove it
        var i: usize = 0;
        while (i < self.timers.items.len) {
            if (self.timers.items[i].event == timer_info.event) {
                _ = self.timers.orderedRemove(i);
                break;
            }
            i += 1;
        }

        // Add new timer to the list
        try self.timers.append(timer_info);
    }

    /// Cancel a timer for a specific event
    pub fn cancelTimer(self: *TimeManager, event: *ReadableEvent) void {
        self.mutex.lock();
        defer self.mutex.unlock();

        var i: usize = 0;
        while (i < self.timers.items.len) {
            if (self.timers.items[i].event == event) {
                _ = self.timers.orderedRemove(i);
                return;
            }
            i += 1;
        }
    }

    /// Schedule a thread to wake up at a specific tick (for timeout handling)
    pub fn scheduleThreadWakeup(self: *TimeManager, thread: *Thread, expiration_tick: u64) !void {
        self.mutex.lock();
        defer self.mutex.unlock();

        // Check if thread already has a wakeup scheduled and remove it
        var i: usize = 0;
        while (i < self.thread_wakeups.items.len) {
            if (self.thread_wakeups.items[i].thread == thread) {
                _ = self.thread_wakeups.orderedRemove(i);
                break;
            }
            i += 1;
        }

        // Add new wakeup
        try self.thread_wakeups.append(.{
            .thread = thread,
            .expiration_tick = expiration_tick,
        });
    }

    /// Cancel a scheduled thread wakeup
    pub fn cancelThreadWakeup(self: *TimeManager, thread: *Thread) void {
        self.mutex.lock();
        defer self.mutex.unlock();

        var i: usize = 0;
        while (i < self.thread_wakeups.items.len) {
            if (self.thread_wakeups.items[i].thread == thread) {
                _ = self.thread_wakeups.orderedRemove(i);
                return;
            }
            i += 1;
        }
    }

    /// Process timers - signal events that have expired and wake threads
    pub fn processTicks(self: *TimeManager, current_tick: u64) void {
        self.mutex.lock();
        defer self.mutex.unlock();

        // Process timer events
        var i: usize = 0;
        while (i < self.timers.items.len) {
            const timer = &self.timers.items[i];

            if (current_tick >= timer.expiration_tick) {
                // Signal the event
                timer.event.signaled = true;

                // If repeating, reschedule
                if (timer.is_repeating and timer.interval_nanos > 0) {
                    // Convert interval to ticks and add to expiration
                    const interval_ticks = nanosecondsToTicks(timer.interval_nanos);
                    timer.expiration_tick = current_tick + interval_ticks;
                    i += 1;
                } else {
                    // One-shot timer, remove it
                    _ = self.timers.orderedRemove(i);
                }
            } else {
                i += 1;
            }
        }

        // Process thread wakeups
        var j: usize = 0;
        while (j < self.thread_wakeups.items.len) {
            const wakeup = &self.thread_wakeups.items[j];

            if (current_tick >= wakeup.expiration_tick) {
                // Wake the thread
                wakeup.thread.wake();
                _ = self.thread_wakeups.orderedRemove(j);
            } else {
                j += 1;
            }
        }
    }

    /// Convert nanoseconds to ticks (1.020 GHz)
    fn nanosecondsToTicks(nanoseconds: i64) u64 {
        const ticks_f: f64 = @as(f64, @floatFromInt(nanoseconds)) * 1.02;
        return @intFromFloat(ticks_f);
    }
};

/// Kernel context - manages all kernel state
pub const KernelContext = struct {
    allocator: Allocator,
    processes: std.AutoHashMap(u64, *Process),
    schedulers: [CPU_CORES_COUNT]Scheduler,
    priority_queue: PriorityQueue,
    running: bool,
    next_pid: u64,
    next_thread_uid: u64,
    tick_source: *TickSource,
    time_manager: TimeManager,

    /// Initialize kernel context
    pub fn init(allocator: Allocator, tick_source: *TickSource) !KernelContext {
        var priority_queue = try PriorityQueue.init(allocator);
        errdefer priority_queue.deinit();

        var schedulers: [CPU_CORES_COUNT]Scheduler = undefined;
        for (&schedulers, 0..) |*scheduler, i| {
            scheduler.* = try Scheduler.init(allocator, @intCast(i));
        }

        return KernelContext{
            .allocator = allocator,
            .processes = std.AutoHashMap(u64, *Process).init(allocator),
            .schedulers = schedulers,
            .priority_queue = priority_queue,
            .running = true,
            .next_pid = 1,
            .next_thread_uid = 1,
            .tick_source = tick_source,
            .time_manager = TimeManager.init(allocator),
        };
    }

    /// Deinitialize kernel context
    pub fn deinit(self: *KernelContext) void {
        var it = self.processes.valueIterator();
        while (it.next()) |process| {
            process.*.deinit();
            self.allocator.destroy(process.*);
        }
        self.processes.deinit();
        self.priority_queue.deinit();
        for (&self.schedulers) |*scheduler| {
            scheduler.deinit();
        }
        self.time_manager.deinit();
        self.running = false;
    }

    /// Generate new process ID
    pub fn newProcessId(self: *KernelContext) u64 {
        const pid = self.next_pid;
        self.next_pid += 1;
        return pid;
    }

    /// Generate new thread UID
    pub fn newThreadUid(self: *KernelContext) u64 {
        const uid = self.next_thread_uid;
        self.next_thread_uid += 1;
        return uid;
    }

    /// Add a process to the kernel
    pub fn addProcess(self: *KernelContext, process: *Process) !void {
        try self.processes.put(process.pid, process);
    }

    /// Get process by PID
    pub fn getProcess(self: *KernelContext, pid: u64) ?*Process {
        return self.processes.get(pid);
    }

    /// Remove process from kernel
    pub fn removeProcess(self: *KernelContext, pid: u64) void {
        if (self.processes.fetchRemove(pid)) |entry| {
            entry.value.deinit();
            self.allocator.destroy(entry.value);
        }
    }

    /// Get scheduler for CPU core
    pub fn getScheduler(self: *KernelContext, core: u32) *Scheduler {
        return &self.schedulers[core];
    }

    /// Get system tick count
    pub fn getSystemTick(self: *KernelContext) u64 {
        return self.tick_source.getTicks();
    }

    /// Create a new process with given name and title ID
    pub fn createProcess(self: *KernelContext, name: []const u8, title_id: u64) !*Process {
        const pid = self.newProcessId();
        const process = try self.allocator.create(Process);
        errdefer self.allocator.destroy(process);

        process.* = try Process.init(self.allocator, pid, name, title_id);
        try self.addProcess(process);

        return process;
    }

    /// Stop all running threads across all processes
    pub fn stopAllThreads(self: *KernelContext) void {
        var it = self.processes.valueIterator();
        while (it.next()) |process| {
            for (process.*.threads.items) |thread| {
                thread.terminate();
            }
        }
    }

    /// Get the primary (main) thread of the first process
    pub fn getPrimaryThread(self: *KernelContext) ?*Thread {
        var it = self.processes.valueIterator();
        if (it.next()) |process| {
            if (process.*.threads.items.len > 0) {
                return process.*.threads.items[0];
            }
        }
        return null;
    }

    /// Handle timer interrupts (VBlank, etc.)
    pub fn handleTimerInterrupts(self: *KernelContext) void {
        const current_tick = self.getSystemTick();
        self.time_manager.processTicks(current_tick);
    }

    /// Get GPU command queue (stub for now)
    pub fn getGpuCommandQueue(self: *KernelContext) []GpuCommandBuffer {
        _ = self;
        return &[_]GpuCommandBuffer{};
    }

    /// Get total memory usage across all processes
    pub fn getMemoryUsage(self: *KernelContext) usize {
        var total: usize = 0;
        var it = self.processes.valueIterator();
        while (it.next()) |process| {
            total += process.*.getMemoryUsage();
        }
        return total;
    }

    pub const GpuCommandBuffer = struct {
        gpu_va: u64,
        commands: []const u32,
    };
};

/// Tick source for timing
pub const TickSource = struct {
    frequency: u64,
    start_time: i64,

    pub fn init(frequency: u64) TickSource {
        return TickSource{
            .frequency = frequency,
            .start_time = @intCast(std.time.nanoTimestamp()),
        };
    }

    pub fn getTicks(self: *TickSource) u64 {
        const now = std.time.nanoTimestamp();
        const elapsed_ns: u64 = @intCast(now - self.start_time);
        return (elapsed_ns * self.frequency) / std.time.ns_per_s;
    }
};

test "KernelContext init and deinit" {
    const allocator = std.testing.allocator;
    var tick_source = TickSource.init(19200000); // 19.2 MHz
    var kernel = try KernelContext.init(allocator, &tick_source);
    defer kernel.deinit();

    try std.testing.expect(kernel.running);
    try std.testing.expectEqual(@as(u64, 1), kernel.next_pid);
}

test "KernelContext process management" {
    const allocator = std.testing.allocator;
    var tick_source = TickSource.init(19200000);
    var kernel = try KernelContext.init(allocator, &tick_source);
    defer kernel.deinit();

    const pid = kernel.newProcessId();
    try std.testing.expectEqual(@as(u64, 1), pid);

    const pid2 = kernel.newProcessId();
    try std.testing.expectEqual(@as(u64, 2), pid2);
}
