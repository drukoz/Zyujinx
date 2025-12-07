// Thread management and scheduling for kernel emulation
// Based on Ryujinx's KThread and KScheduler

const std = @import("std");
const Allocator = std.mem.Allocator;
const cpu = @import("cpu");

/// Thread state
pub const ThreadState = enum {
    initialized,
    waiting,
    waiting_for_arbiter,
    running,
    exited,
    terminated,
    terminating,
};

/// Thread scheduling state
pub const ThreadSchedState = enum {
    none,
    paused,
    running,
    termination_pending,
};

/// Thread type
pub const ThreadType = enum {
    main,
    kernel,
    user,
    dummy,
};

/// Thread priority (0 = highest, 63 = lowest)
pub const PRIORITIES_COUNT: u32 = 64;
pub const CPU_CORES_COUNT: u32 = 4;

/// Thread context
pub const ThreadContext = struct {
    x0: u64 = 0,
    x1: u64 = 0,
    x2: u64 = 0,
    x3: u64 = 0,
    x4: u64 = 0,
    x5: u64 = 0,
    x6: u64 = 0,
    x7: u64 = 0,
    x8: u64 = 0,
    x9: u64 = 0,
    x10: u64 = 0,
    x11: u64 = 0,
    x12: u64 = 0,
    x13: u64 = 0,
    x14: u64 = 0,
    x15: u64 = 0,
    x16: u64 = 0,
    x17: u64 = 0,
    x18: u64 = 0,
    x19: u64 = 0,
    x20: u64 = 0,
    x21: u64 = 0,
    x22: u64 = 0,
    x23: u64 = 0,
    x24: u64 = 0,
    x25: u64 = 0,
    x26: u64 = 0,
    x27: u64 = 0,
    x28: u64 = 0,
    x29: u64 = 0,
    x30: u64 = 0,
    x31: u64 = 0, // SP
    pc: u64 = 0,
    pstate: u64 = 0,
    tpidr: u64 = 0,
    tpidrro: u64 = 0,
};

/// Thread object
pub const Thread = struct {
    allocator: Allocator,
    uid: u64,
    owner_process_pid: u64,
    entry_point: u64,
    stack_top: u64,
    stack_size: u64,
    priority: i32,
    ideal_core: u32,
    current_core: u32,
    affinity_mask: u64,
    state: ThreadState,
    sched_state: ThreadSchedState,
    thread_type: ThreadType,
    context: ThreadContext,
    execution_context: ?*cpu.ExecutionContext,
    tls_address: u64,
    wake_time_ns: i64,
    sync_handle: ?u64,
    is_paused_for_debug: bool,
    debug_break_triggered: bool,
    has_exited: bool,

    /// Initialize a new thread
    pub fn init(
        allocator: Allocator,
        uid: u64,
        owner_pid: u64,
        entry_point: u64,
        arg: u64,
        stack_top: u64,
        priority: i32,
        ideal_core: u32,
    ) !Thread {
        var thread = Thread{
            .allocator = allocator,
            .uid = uid,
            .owner_process_pid = owner_pid,
            .entry_point = entry_point,
            .stack_top = stack_top,
            .stack_size = 0x100000,
            .priority = priority,
            .ideal_core = ideal_core,
            .current_core = ideal_core,
            .affinity_mask = @as(u64, 1) << @intCast(ideal_core),
            .state = .initialized,
            .sched_state = .none,
            .thread_type = .user,
            .context = .{},
            .execution_context = null,
            .tls_address = 0,
            .wake_time_ns = 0,
            .sync_handle = null,
            .is_paused_for_debug = false,
            .debug_break_triggered = false,
            .has_exited = false,
        };

        thread.context.x0 = arg;
        thread.context.x31 = stack_top;
        thread.context.pc = entry_point;

        return thread;
    }

    /// Start the thread
    pub fn start(self: *Thread) void {
        self.state = .running;
        self.sched_state = .running;
    }

    /// Exit the thread
    pub fn exit(self: *Thread) void {
        self.state = .exited;
        self.sched_state = .none;
    }

    /// Terminate the thread
    pub fn terminate(self: *Thread) void {
        self.state = .terminated;
        self.sched_state = .termination_pending;
    }

    /// Set thread priority
    pub fn setPriority(self: *Thread, priority: i32) !void {
        if (priority < 0 or priority >= PRIORITIES_COUNT) {
            return error.InvalidPriority;
        }
        self.priority = priority;
    }

    /// Set thread core mask (affinity)
    pub fn setCoreMask(self: *Thread, ideal_core: u32, affinity_mask: u64) !void {
        if (ideal_core >= CPU_CORES_COUNT) {
            return error.InvalidCpuCore;
        }
        self.ideal_core = ideal_core;
        self.affinity_mask = affinity_mask;
    }

    /// Cancel synchronization (wake thread from wait)
    pub fn cancelSynchronization(self: *Thread) void {
        if (self.state == .waiting or self.state == .waiting_for_arbiter) {
            self.state = .running;
            self.wake_time_ns = 0;
            self.sync_handle = null;
        }
    }

    /// Sleep thread for specified nanoseconds
    pub fn sleep(self: *Thread, nanoseconds: i64) void {
        self.state = .waiting;
        if (nanoseconds > 0) {
            // Get current time and calculate wake time
            const current_time: i64 = @intCast(std.time.nanoTimestamp());
            self.wake_time_ns = current_time + nanoseconds;
        } else {
            self.wake_time_ns = 0; // Infinite sleep
        }
    }

    /// Check if thread should wake from sleep
    pub fn shouldWake(self: *Thread, current_time: i64) bool {
        if (self.state != .waiting) return false;
        if (self.wake_time_ns == 0) return false; // Infinite sleep
        return current_time >= self.wake_time_ns;
    }

    /// Wake thread from sleep
    pub fn wake(self: *Thread) void {
        if (self.state == .waiting) {
            self.state = .running;
            self.wake_time_ns = 0;
            self.sync_handle = null;
        }
    }
};

/// Thread scheduler
pub const Scheduler = struct {
    allocator: Allocator,
    core_id: u32,
    current_thread: ?*Thread,
    idle_thread: ?*Thread,
    priority_queue: PriorityQueue,
    sleeping_threads: std.ArrayList(*Thread),
    mutex: std.Thread.Mutex,
    total_idle_time_ticks: u64, // Total time spent in idle state

    /// Initialize scheduler for a CPU core
    pub fn init(allocator: Allocator, core_id: u32) !Scheduler {
        return Scheduler{
            .allocator = allocator,
            .core_id = core_id,
            .current_thread = null,
            .idle_thread = null,
            .priority_queue = try PriorityQueue.init(allocator),
            .sleeping_threads = std.ArrayList(*Thread).init(allocator),
            .mutex = .{},
            .total_idle_time_ticks = 0,
        };
    }

    pub fn deinit(self: *Scheduler) void {
        self.priority_queue.deinit();
        self.sleeping_threads.deinit();
    }

    /// Add thread to scheduler
    pub fn addThread(self: *Scheduler, thread: *Thread) !void {
        self.mutex.lock();
        defer self.mutex.unlock();

        if (thread.state == .running) {
            try self.priority_queue.enqueue(thread);
        }
    }

    /// Remove thread from scheduler
    pub fn removeThread(self: *Scheduler, thread: *Thread) void {
        self.mutex.lock();
        defer self.mutex.unlock();

        // Remove from priority queue
        self.priority_queue.remove(thread);

        // Remove from sleeping threads
        for (self.sleeping_threads.items, 0..) |sleeping, i| {
            if (sleeping == thread) {
                _ = self.sleeping_threads.orderedRemove(i);
                break;
            }
        }
    }

    /// Update sleeping threads and wake those whose time has come
    pub fn updateSleepingThreads(self: *Scheduler) !void {
        const current_time: i64 = @intCast(std.time.nanoTimestamp());

        self.mutex.lock();
        defer self.mutex.unlock();

        var i: usize = 0;
        while (i < self.sleeping_threads.items.len) {
            const thread = self.sleeping_threads.items[i];
            if (thread.shouldWake(current_time)) {
                thread.wake();
                _ = self.sleeping_threads.orderedRemove(i);
                try self.priority_queue.enqueue(thread);
            } else {
                i += 1;
            }
        }
    }

    /// Schedule next thread to run
    pub fn schedule(self: *Scheduler) !void {
        self.mutex.lock();
        defer self.mutex.unlock();

        // Update sleeping threads first
        const current_time: i64 = @intCast(std.time.nanoTimestamp());
        var i: usize = 0;
        while (i < self.sleeping_threads.items.len) {
            const thread = self.sleeping_threads.items[i];
            if (thread.shouldWake(current_time)) {
                thread.wake();
                _ = self.sleeping_threads.orderedRemove(i);
                try self.priority_queue.enqueue(thread);
            } else {
                i += 1;
            }
        }

        // Try to find highest priority runnable thread for this core
        var priority: u32 = 0;
        while (priority < PRIORITIES_COUNT) : (priority += 1) {
            if (self.priority_queue.dequeue(priority)) |thread| {
                // Check if thread can run on this core
                const core_bit = @as(u64, 1) << @intCast(self.core_id);
                if ((thread.affinity_mask & core_bit) != 0) {
                    // Found a runnable thread
                    if (self.current_thread) |current| {
                        if (current != thread) {
                            // Re-queue old thread if still running
                            if (current.state == .running) {
                                try self.priority_queue.enqueue(current);
                            }
                        }
                    }
                    self.current_thread = thread;
                    thread.state = .running;
                    return;
                } else {
                    // Thread can't run on this core, re-queue it
                    try self.priority_queue.enqueue(thread);
                }
            }
        }

        // No runnable threads, switch to idle if available
        if (self.idle_thread) |idle| {
            if (self.current_thread) |current| {
                if (current.state == .running and current != idle) {
                    try self.priority_queue.enqueue(current);
                }
            }
            self.current_thread = idle;
        }
    }

    /// Switch to thread
    pub fn switchTo(self: *Scheduler, thread: *Thread) !void {
        self.mutex.lock();
        defer self.mutex.unlock();

        if (self.current_thread) |current| {
            if (current.state == .running and current != thread) {
                try self.priority_queue.enqueue(current);
            }
        }

        self.current_thread = thread;
        thread.state = .running;
    }

    /// Put current thread to sleep
    pub fn sleepCurrentThread(self: *Scheduler, nanoseconds: i64) !void {
        self.mutex.lock();
        defer self.mutex.unlock();

        if (self.current_thread) |thread| {
            thread.sleep(nanoseconds);
            try self.sleeping_threads.append(thread);
            self.current_thread = null;
        }
    }

    /// Get current thread
    pub fn getCurrentThread(self: *Scheduler) ?*Thread {
        return self.current_thread;
    }
};

/// Priority queue for thread scheduling
pub const PriorityQueue = struct {
    queues: [PRIORITIES_COUNT]std.ArrayList(*Thread),
    allocator: Allocator,

    pub fn init(allocator: Allocator) !PriorityQueue {
        var queues: [PRIORITIES_COUNT]std.ArrayList(*Thread) = undefined;
        for (&queues) |*queue| {
            queue.* = std.ArrayList(*Thread).init(allocator);
        }
        return PriorityQueue{
            .queues = queues,
            .allocator = allocator,
        };
    }

    pub fn deinit(self: *PriorityQueue) void {
        for (&self.queues) |*queue| {
            queue.deinit();
        }
    }

    pub fn enqueue(self: *PriorityQueue, thread: *Thread) !void {
        const priority: usize = @intCast(thread.priority);
        try self.queues[priority].append(thread);
    }

    pub fn dequeue(self: *PriorityQueue, priority: u32) ?*Thread {
        const idx: usize = @intCast(priority);
        if (self.queues[idx].items.len > 0) {
            return self.queues[idx].orderedRemove(0);
        }
        return null;
    }

    pub fn remove(self: *PriorityQueue, thread: *Thread) void {
        const priority: usize = @intCast(thread.priority);
        for (self.queues[priority].items, 0..) |queued_thread, i| {
            if (queued_thread == thread) {
                _ = self.queues[priority].orderedRemove(i);
                return;
            }
        }
    }

    pub fn isEmpty(self: *PriorityQueue) bool {
        for (&self.queues) |*queue| {
            if (queue.items.len > 0) return false;
        }
        return true;
    }

    pub fn getHighestPriorityThread(self: *PriorityQueue, affinity_mask: u64) ?*Thread {
        var priority: u32 = 0;
        while (priority < PRIORITIES_COUNT) : (priority += 1) {
            const idx: usize = @intCast(priority);
            for (self.queues[idx].items) |thread| {
                if ((thread.affinity_mask & affinity_mask) != 0) {
                    return thread;
                }
            }
        }
        return null;
    }
};

test "Thread creation" {
    const allocator = std.testing.allocator;

    const thread = try Thread.init(
        allocator,
        1,
        1,
        0x8000000,
        0x12345678,
        0x9000000,
        32,
        0,
    );

    try std.testing.expectEqual(@as(u64, 1), thread.uid);
    try std.testing.expectEqual(@as(i32, 32), thread.priority);
    try std.testing.expectEqual(@as(u64, 0x12345678), thread.context.x0);
}

test "Scheduler init" {
    const allocator = std.testing.allocator;
    var scheduler = try Scheduler.init(allocator, 0);
    defer scheduler.deinit();

    try std.testing.expectEqual(@as(u32, 0), scheduler.core_id);
    try std.testing.expect(scheduler.current_thread == null);
}

test "Thread sleep and wake" {
    const allocator = std.testing.allocator;

    var thread = try Thread.init(
        allocator,
        1,
        1,
        0x8000000,
        0,
        0x9000000,
        32,
        0,
    );

    // Test sleep
    thread.sleep(1000000); // 1ms
    try std.testing.expectEqual(ThreadState.waiting, thread.state);
    try std.testing.expect(thread.wake_time_ns > 0);

    // Test wake
    thread.wake();
    try std.testing.expectEqual(ThreadState.running, thread.state);
    try std.testing.expectEqual(@as(i64, 0), thread.wake_time_ns);
}

test "Priority queue operations" {
    const allocator = std.testing.allocator;
    var pq = try PriorityQueue.init(allocator);
    defer pq.deinit();

    var thread1 = try Thread.init(allocator, 1, 1, 0x8000000, 0, 0x9000000, 10, 0);
    var thread2 = try Thread.init(allocator, 2, 1, 0x8000000, 0, 0x9000000, 20, 0);

    try pq.enqueue(&thread1);
    try pq.enqueue(&thread2);

    // Dequeue highest priority (10, lower number = higher priority)
    const dequeued = pq.dequeue(10);
    try std.testing.expect(dequeued != null);
    try std.testing.expectEqual(@as(u64, 1), dequeued.?.uid);

    // Test remove
    pq.remove(&thread2);
    try std.testing.expect(pq.dequeue(20) == null);
}

test "Scheduler thread management" {
    const allocator = std.testing.allocator;
    var scheduler = try Scheduler.init(allocator, 0);
    defer scheduler.deinit();

    var thread = try Thread.init(allocator, 1, 1, 0x8000000, 0, 0x9000000, 32, 0);
    thread.state = .running;

    try scheduler.addThread(&thread);
    try scheduler.schedule();

    try std.testing.expect(scheduler.current_thread != null);
}
