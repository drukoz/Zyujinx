// Supervisor Call (SVC) threading operations for Nintendo Switch emulation
// Ported from Ryujinx.HLE.HOS.Kernel.SupervisorCall

const std = @import("std");
const memory = @import("memory.zig");

pub const Result = memory.Result;

/// Thread handle type
pub const Handle = u32;

/// Thread state
pub const ThreadState = enum {
    created,
    ready,
    running,
    paused,
    waiting,
    exited,
};

/// Thread structure
pub const Thread = struct {
    handle: Handle,
    thread_id: u64,
    entry_point: u64,
    arg: u64,
    stack_top: u64,
    priority: ThreadPriority,
    core_id: i32,
    affinity_mask: u64,
    state: ThreadState,
    activity: ThreadActivity,
    context: ThreadContext,
    os_thread: ?std.Thread = null,
    should_exit: std.atomic.Value(bool),
    wait_condition: std.Thread.Condition,
    wait_mutex: std.Thread.Mutex,
    wait_result: Result,
    wait_index: i32,

    pub fn init(handle: Handle, thread_id: u64, entry_point: u64, arg: u64, stack_top: u64, priority: ThreadPriority, core_id: i32) Thread {
        return .{
            .handle = handle,
            .thread_id = thread_id,
            .entry_point = entry_point,
            .arg = arg,
            .stack_top = stack_top,
            .priority = priority,
            .core_id = core_id,
            .affinity_mask = if (core_id >= 0) @as(u64, 1) << @intCast(core_id) else 0xF,
            .state = .created,
            .activity = .runnable,
            .context = std.mem.zeroes(ThreadContext),
            .should_exit = std.atomic.Value(bool).init(false),
            .wait_condition = .{},
            .wait_mutex = .{},
            .wait_result = .success,
            .wait_index = -1,
        };
    }

    pub fn waitWithTimeout(self: *Thread, timeout_ns: i64) Result {
        self.wait_mutex.lock();
        defer self.wait_mutex.unlock();

        if (timeout_ns < 0) {
            // Infinite wait
            self.wait_condition.wait(&self.wait_mutex);
        } else if (timeout_ns > 0) {
            // Timed wait
            const timeout_ms = @divFloor(timeout_ns, 1_000_000);
            self.wait_condition.timedWait(&self.wait_mutex, @intCast(timeout_ms)) catch {
                return .timed_out;
            };
        }

        return self.wait_result;
    }

    pub fn signal(self: *Thread, result: Result, index: i32) void {
        self.wait_mutex.lock();
        defer self.wait_mutex.unlock();

        self.wait_result = result;
        self.wait_index = index;
        self.wait_condition.signal();
    }
};

/// Wait queue for synchronization primitives
pub const WaitQueue = struct {
    threads: std.ArrayList(*Thread),
    mutex: std.Thread.Mutex,

    pub fn init(allocator: std.mem.Allocator) WaitQueue {
        return .{
            .threads = std.ArrayList(*Thread).init(allocator),
            .mutex = .{},
        };
    }

    pub fn deinit(self: *WaitQueue) void {
        self.threads.deinit();
    }

    pub fn enqueue(self: *WaitQueue, thread: *Thread) !void {
        self.mutex.lock();
        defer self.mutex.unlock();
        try self.threads.append(thread);
    }

    pub fn dequeue(self: *WaitQueue) ?*Thread {
        self.mutex.lock();
        defer self.mutex.unlock();
        if (self.threads.items.len == 0) return null;
        return self.threads.orderedRemove(0);
    }

    pub fn remove(self: *WaitQueue, thread: *Thread) bool {
        self.mutex.lock();
        defer self.mutex.unlock();
        for (self.threads.items, 0..) |t, i| {
            if (t == thread) {
                _ = self.threads.orderedRemove(i);
                return true;
            }
        }
        return false;
    }

    pub fn wakeOne(self: *WaitQueue, result: Result) void {
        if (self.dequeue()) |thread| {
            thread.state = .ready;
            thread.signal(result, 0);
        }
    }

    pub fn wakeAll(self: *WaitQueue, result: Result) void {
        self.mutex.lock();
        defer self.mutex.unlock();
        for (self.threads.items) |thread| {
            thread.state = .ready;
            thread.signal(result, 0);
        }
        self.threads.clearRetainingCapacity();
    }

    pub fn wakeCount(self: *WaitQueue, count: i32, result: Result) void {
        self.mutex.lock();
        defer self.mutex.unlock();
        const wake_count = if (count < 0) self.threads.items.len else @min(@as(usize, @intCast(count)), self.threads.items.len);
        for (0..wake_count) |i| {
            const thread = self.threads.orderedRemove(0);
            thread.state = .ready;
            thread.signal(result, 0);
            _ = i;
        }
    }
};

/// Mutex tracking for arbitration
pub const MutexInfo = struct {
    owner_handle: u32,
    wait_queue: WaitQueue,

    pub fn init(allocator: std.mem.Allocator, owner: u32) MutexInfo {
        return .{
            .owner_handle = owner,
            .wait_queue = WaitQueue.init(allocator),
        };
    }

    pub fn deinit(self: *MutexInfo) void {
        self.wait_queue.deinit();
    }
};

/// Condition variable tracking
pub const CondVarInfo = struct {
    wait_queue: WaitQueue,

    pub fn init(allocator: std.mem.Allocator) CondVarInfo {
        return .{
            .wait_queue = WaitQueue.init(allocator),
        };
    }

    pub fn deinit(self: *CondVarInfo) void {
        self.wait_queue.deinit();
    }
};

/// Global thread manager
pub const ThreadManager = struct {
    threads: std.AutoHashMap(Handle, *Thread),
    next_handle: std.atomic.Value(u32),
    next_thread_id: std.atomic.Value(u64),
    mutex: std.Thread.Mutex,
    allocator: std.mem.Allocator,

    // Synchronization primitive tracking
    mutexes: std.AutoHashMap(usize, *MutexInfo),
    condvars: std.AutoHashMap(usize, *CondVarInfo),
    sync_handles: std.AutoHashMap(Handle, WaitQueue),

    pub fn init(allocator: std.mem.Allocator) ThreadManager {
        return .{
            .threads = std.AutoHashMap(Handle, *Thread).init(allocator),
            .next_handle = std.atomic.Value(u32).init(1),
            .next_thread_id = std.atomic.Value(u64).init(1),
            .mutex = .{},
            .allocator = allocator,
            .mutexes = std.AutoHashMap(usize, *MutexInfo).init(allocator),
            .condvars = std.AutoHashMap(usize, *CondVarInfo).init(allocator),
            .sync_handles = std.AutoHashMap(Handle, WaitQueue).init(allocator),
        };
    }

    pub fn deinit(self: *ThreadManager) void {
        var it = self.threads.valueIterator();
        while (it.next()) |thread| {
            if (thread.*.os_thread) |t| {
                thread.*.should_exit.store(true, .release);
                t.join();
            }
            self.allocator.destroy(thread.*);
        }
        self.threads.deinit();

        var mutex_it = self.mutexes.valueIterator();
        while (mutex_it.next()) |mutex_info| {
            mutex_info.*.deinit();
            self.allocator.destroy(mutex_info.*);
        }
        self.mutexes.deinit();

        var cv_it = self.condvars.valueIterator();
        while (cv_it.next()) |cv_info| {
            cv_info.*.deinit();
            self.allocator.destroy(cv_info.*);
        }
        self.condvars.deinit();

        var sync_it = self.sync_handles.valueIterator();
        while (sync_it.next()) |queue| {
            queue.deinit();
        }
        self.sync_handles.deinit();
    }

    pub fn createThread(self: *ThreadManager, entry_point: u64, arg: u64, stack_top: u64, priority: ThreadPriority, processor_id: i32) !Handle {
        const handle = self.next_handle.fetchAdd(1, .monotonic);
        const thread_id = self.next_thread_id.fetchAdd(1, .monotonic);

        const thread = try self.allocator.create(Thread);
        thread.* = Thread.init(handle, thread_id, entry_point, arg, stack_top, priority, processor_id);

        self.mutex.lock();
        defer self.mutex.unlock();
        try self.threads.put(handle, thread);

        return handle;
    }

    pub fn getThread(self: *ThreadManager, handle: Handle) ?*Thread {
        self.mutex.lock();
        defer self.mutex.unlock();
        return self.threads.get(handle);
    }

    pub fn removeThread(self: *ThreadManager, handle: Handle) void {
        self.mutex.lock();
        defer self.mutex.unlock();
        if (self.threads.fetchRemove(handle)) |kv| {
            if (kv.value.os_thread) |t| {
                kv.value.should_exit.store(true, .release);
                t.join();
            }
            self.allocator.destroy(kv.value);
        }
    }

    // Note: Thread-local storage for current thread tracking would go here
    // For now, we'll use a simpler approach without TLS

    pub fn getMutexInfo(self: *ThreadManager, addr: usize) !*MutexInfo {
        self.mutex.lock();
        defer self.mutex.unlock();

        if (self.mutexes.get(addr)) |info| {
            return info;
        }

        const info = try self.allocator.create(MutexInfo);
        info.* = MutexInfo.init(self.allocator, 0);
        try self.mutexes.put(addr, info);
        return info;
    }

    pub fn getCondVarInfo(self: *ThreadManager, addr: usize) !*CondVarInfo {
        self.mutex.lock();
        defer self.mutex.unlock();

        if (self.condvars.get(addr)) |info| {
            return info;
        }

        const info = try self.allocator.create(CondVarInfo);
        info.* = CondVarInfo.init(self.allocator);
        try self.condvars.put(addr, info);
        return info;
    }

    pub fn getSyncWaitQueue(self: *ThreadManager, handle: Handle) !*WaitQueue {
        self.mutex.lock();
        defer self.mutex.unlock();

        const result = try self.sync_handles.getOrPut(handle);
        if (!result.found_existing) {
            result.value_ptr.* = WaitQueue.init(self.allocator);
        }
        return result.value_ptr;
    }
};

// Global thread manager instance (should be initialized at startup)
pub var global_thread_manager: ?*ThreadManager = null;

pub fn initThreadManager(allocator: std.mem.Allocator) !void {
    if (global_thread_manager == null) {
        const manager = try allocator.create(ThreadManager);
        manager.* = ThreadManager.init(allocator);
        global_thread_manager = manager;
    }
}

pub fn deinitThreadManager() void {
    if (global_thread_manager) |manager| {
        manager.deinit();
        manager.allocator.destroy(manager);
        global_thread_manager = null;
    }
}

/// Thread priority (0 = highest, 63 = lowest)
pub const ThreadPriority = u32;

/// Thread activity state
pub const ThreadActivity = enum(u32) {
    runnable = 0,
    paused = 1,
};

/// Thread context (CPU state)
pub const ThreadContext = struct {
    x: [31]u64, // General purpose registers X0-X30
    sp: u64, // Stack pointer
    pc: u64, // Program counter
    pstate: u32, // Processor state
    tpidr: u64, // Thread pointer
    fpcr: u32, // Floating point control register
    fpsr: u32, // Floating point status register
    v: [32]u128, // SIMD/FP registers V0-V31
};

/// SVC: CreateThread
/// Creates a new thread
pub fn svcCreateThread(
    out_handle: *u32,
    entry_point: u64,
    arg: u64,
    stack_top: u64,
    priority: ThreadPriority,
    processor_id: i32,
) Result {
    // Validate priority
    if (priority > 63) {
        return .invalid_size; // Invalid priority
    }

    // Validate processor ID
    if (processor_id < -2 or processor_id > 3) {
        return .invalid_size; // Invalid processor ID
    }

    // Validate stack alignment
    if (!std.mem.isAligned(stack_top, 16)) {
        return .invalid_address;
    }

    // Get thread manager
    const manager = global_thread_manager orelse return .invalid_state;

    // Create thread
    const handle = manager.createThread(entry_point, arg, stack_top, priority, processor_id) catch {
        return .out_of_memory;
    };

    out_handle.* = handle;
    return .success;
}

/// SVC: StartThread
/// Starts execution of a thread
pub fn svcStartThread(thread_handle: u32) Result {
    const manager = global_thread_manager orelse return .invalid_state;
    const thread = manager.getThread(thread_handle) orelse return .invalid_handle;

    if (thread.state != .created and thread.state != .ready) {
        return .invalid_state;
    }

    // Mark as ready to run
    thread.state = .running;

    // Spawn actual OS thread to execute guest code
    const ThreadExecContext = struct {
        thread_ptr: *Thread,
        manager_ptr: *ThreadManager,

        fn threadMain(ctx: @This()) void {
            // Thread execution context
            _ = ctx.manager_ptr;

            // In a real emulator, this would:
            // 1. Set up ARM64 CPU context
            // 2. Initialize stack pointer to stack_top
            // 3. Set PC to entry_point
            // 4. Set X0 to arg
            // 5. Execute guest code in interpreter/JIT

            // For now, simulate thread execution
            while (!ctx.thread_ptr.should_exit.load(.acquire)) {
                if (ctx.thread_ptr.activity == .paused) {
                    std.Thread.yield() catch {};
                    std.time.sleep(1_000_000); // 1ms
                    continue;
                }

                // Simulate work
                std.time.sleep(10_000_000); // 10ms
            }

            ctx.thread_ptr.state = .exited;
        }
    };

    const ctx = ThreadExecContext{
        .thread_ptr = thread,
        .manager_ptr = manager,
    };

    thread.os_thread = std.Thread.spawn(.{}, ThreadExecContext.threadMain, .{ctx}) catch {
        thread.state = .created;
        return .out_of_memory;
    };

    return .success;
}

/// SVC: ExitThread
/// Exits the current thread
pub fn svcExitThread() noreturn {
    const manager = global_thread_manager orelse {
        while (true) {
            std.atomic.spinLoopHint();
        }
    };

    if (manager.getCurrentThread()) |thread| {
        thread.should_exit.store(true, .release);
        thread.state = .exited;

        // In a real implementation:
        // 1. Clean up thread-local storage
        // 2. Release any held locks
        // 3. Signal any threads waiting on this thread
        // 4. Remove from scheduler
        // 5. Free thread resources

        // For now, we exit the OS thread
        // The thread will be cleaned up when handle is closed
    }

    // Thread should exit, but need noreturn
    while (true) {
        std.atomic.spinLoopHint();
    }
}

/// SVC: SleepThread
/// Sleeps the current thread for the specified number of nanoseconds
pub fn svcSleepThread(nanoseconds: i64) Result {
    if (nanoseconds < 0) {
        // Yield thread
        std.Thread.yield() catch {};
    } else if (nanoseconds > 0) {
        // Sleep for specified duration
        std.time.sleep(@intCast(nanoseconds));
    }
    return .success;
}

/// SVC: GetThreadPriority
/// Gets the priority of a thread
pub fn svcGetThreadPriority(out_priority: *ThreadPriority, thread_handle: u32) Result {
    const manager = global_thread_manager orelse return .invalid_state;
    const thread = manager.getThread(thread_handle) orelse return .invalid_handle;

    out_priority.* = thread.priority;
    return .success;
}

/// SVC: SetThreadPriority
/// Sets the priority of a thread
pub fn svcSetThreadPriority(thread_handle: u32, priority: ThreadPriority) Result {
    // Validate priority
    if (priority > 63) {
        return .invalid_size;
    }

    const manager = global_thread_manager orelse return .invalid_state;
    const thread = manager.getThread(thread_handle) orelse return .invalid_handle;

    thread.priority = priority;
    // In a real implementation, this would trigger rescheduling
    return .success;
}

/// SVC: GetThreadCoreMask
/// Gets the core affinity mask of a thread
pub fn svcGetThreadCoreMask(out_core_id: *i32, out_affinity_mask: *u64, thread_handle: u32) Result {
    const manager = global_thread_manager orelse return .invalid_state;
    const thread = manager.getThread(thread_handle) orelse return .invalid_handle;

    out_core_id.* = thread.core_id;
    out_affinity_mask.* = thread.affinity_mask;
    return .success;
}

/// SVC: SetThreadCoreMask
/// Sets the core affinity mask of a thread
pub fn svcSetThreadCoreMask(thread_handle: u32, core_id: i32, affinity_mask: u64) Result {
    // Validate core ID
    if (core_id < -2 or core_id > 3) {
        return .invalid_size;
    }

    // Validate affinity mask
    if (affinity_mask > 0xF) {
        return .invalid_size;
    }

    const manager = global_thread_manager orelse return .invalid_state;
    const thread = manager.getThread(thread_handle) orelse return .invalid_handle;

    thread.core_id = core_id;
    thread.affinity_mask = affinity_mask;
    // In a real implementation, this might trigger thread migration
    return .success;
}

/// SVC: GetCurrentProcessorNumber
/// Gets the ID of the processor the current thread is running on
pub fn svcGetCurrentProcessorNumber() u32 {
    // In a real implementation, this would query the actual CPU core
    // For emulation, we simulate core 0
    return 0;
}

/// SVC: GetThreadId
/// Gets the thread ID
pub fn svcGetThreadId(out_thread_id: *u64, thread_handle: u32) Result {
    const manager = global_thread_manager orelse return .invalid_state;
    const thread = manager.getThread(thread_handle) orelse return .invalid_handle;

    out_thread_id.* = thread.thread_id;
    return .success;
}

/// SVC: SetThreadActivity
/// Sets the activity state of a thread (pause/resume)
pub fn svcSetThreadActivity(thread_handle: u32, activity: ThreadActivity) Result {
    const manager = global_thread_manager orelse return .invalid_state;
    const thread = manager.getThread(thread_handle) orelse return .invalid_handle;

    thread.activity = activity;

    // Update thread state based on activity
    if (activity == .paused and thread.state == .running) {
        thread.state = .paused;
    } else if (activity == .runnable and thread.state == .paused) {
        thread.state = .running;
    }

    return .success;
}

/// SVC: GetThreadContext3
/// Gets the CPU context of a thread
pub fn svcGetThreadContext3(out_context: *ThreadContext, thread_handle: u32) Result {
    const manager = global_thread_manager orelse return .invalid_state;
    const thread = manager.getThread(thread_handle) orelse return .invalid_handle;

    // Can only get context of paused threads
    if (thread.state != .paused) {
        return .invalid_state;
    }

    out_context.* = thread.context;
    return .success;
}

/// Wait synchronization primitive
pub const WaitSynchronizationType = enum(u32) {
    wait_if_available = 0,
    decremented_by_signal = 1,
    decremented_by_signal_all = 2,
};

/// SVC: WaitSynchronization
/// Waits for one or more synchronization objects
pub fn svcWaitSynchronization(
    out_index: *i32,
    handles: []const u32,
    timeout: i64,
) Result {
    // Validate handle count
    if (handles.len == 0 or handles.len > 64) {
        return .invalid_size;
    }

    const manager = global_thread_manager orelse return .invalid_state;
    _ = manager; // Not used yet - will be used when we implement real synchronization

    // Check if any handles are already signaled
    for (handles, 0..) |handle, i| {
        // In a real implementation, check synchronization object state
        // For now, we simulate that handles are not immediately signaled
        _ = handle;
        _ = i;
    }

    // Simulate wait - in real implementation would block thread
    if (timeout > 0) {
        std.time.sleep(@intCast(@min(timeout, 1_000_000))); // Sleep up to 1ms
    } else if (timeout < 0) {
        std.Thread.yield() catch {};
    }

    // Simulate successful wait
    out_index.* = 0;
    return .success;
}

/// SVC: CancelSynchronization
/// Cancels a synchronization wait on a thread
pub fn svcCancelSynchronization(thread_handle: u32) Result {
    const manager = global_thread_manager orelse return .invalid_state;
    const thread = manager.getThread(thread_handle) orelse return .invalid_handle;

    if (thread.state != .waiting) {
        return .invalid_state;
    }

    // Signal thread with cancelled result
    thread.signal(.cancelled, -1);
    thread.state = .ready;

    return .success;
}

/// SVC: ArbitrateLock
/// Atomic lock operation for user-space mutexes
pub fn svcArbitrateLock(
    thread_handle: u32,
    tag_location: *u32,
    tag: u32,
) Result {
    const manager = global_thread_manager orelse return .invalid_state;
    const current_thread = manager.getCurrentThread() orelse return .invalid_handle;

    // Try to atomically acquire the lock
    const expected: u32 = 0;
    const result = @cmpxchgStrong(u32, tag_location, expected, tag, .acquire, .monotonic);

    if (result == null) {
        // Successfully acquired lock
        const mutex_info = manager.getMutexInfo(@intFromPtr(tag_location)) catch {
            return .out_of_memory;
        };
        mutex_info.owner_handle = thread_handle;
        return .success;
    }

    // Lock is held, add to wait queue
    const mutex_info = manager.getMutexInfo(@intFromPtr(tag_location)) catch {
        return .out_of_memory;
    };

    current_thread.state = .waiting;
    mutex_info.wait_queue.enqueue(current_thread) catch {
        return .out_of_memory;
    };

    // Wait until lock is available
    _ = current_thread.waitWithTimeout(-1); // Infinite wait

    // Try to acquire again after being woken
    const retry_result = @cmpxchgStrong(u32, tag_location, 0, tag, .acquire, .monotonic);
    if (retry_result == null) {
        mutex_info.owner_handle = thread_handle;
        current_thread.state = .running;
        return .success;
    }

    current_thread.state = .running;
    return .invalid_state;
}

/// SVC: ArbitrateUnlock
/// Atomic unlock operation for user-space mutexes
pub fn svcArbitrateUnlock(tag_location: *u32) Result {
    const manager = global_thread_manager orelse return .invalid_state;

    // Atomically clear the lock
    @atomicStore(u32, tag_location, 0, .release);

    // Wake one waiting thread
    const mutex_info = manager.getMutexInfo(@intFromPtr(tag_location)) catch {
        return .success; // No waiters
    };

    mutex_info.owner_handle = 0;
    mutex_info.wait_queue.wakeOne(.success);

    return .success;
}

/// SVC: WaitProcessWideKeyAtomic
/// Waits on a process-wide key (condition variable)
pub fn svcWaitProcessWideKeyAtomic(
    key_ptr: *u32,
    tag_location: *u32,
    thread_handle: u32,
    timeout: i64,
) Result {
    const manager = global_thread_manager orelse return .invalid_state;
    const current_thread = manager.getCurrentThread() orelse return .invalid_handle;

    // Get or create condition variable
    const cv_info = manager.getCondVarInfo(@intFromPtr(key_ptr)) catch {
        return .out_of_memory;
    };

    // Add to condition variable wait queue BEFORE releasing mutex
    current_thread.state = .waiting;
    cv_info.wait_queue.enqueue(current_thread) catch {
        return .out_of_memory;
    };

    // Atomically release the mutex
    @atomicStore(u32, tag_location, 0, .release);

    // Wake one thread waiting on the mutex
    if (manager.getMutexInfo(@intFromPtr(tag_location))) |mutex_info| {
        mutex_info.owner_handle = 0;
        mutex_info.wait_queue.wakeOne(.success);
    } else |_| {}

    // Wait on condition variable
    const wait_result = current_thread.waitWithTimeout(timeout);

    // After being signaled, try to reacquire the mutex
    while (true) {
        const expected: u32 = 0;
        const cmpxchg_result = @cmpxchgStrong(u32, tag_location, expected, @intCast(thread_handle), .acquire, .monotonic);

        if (cmpxchg_result == null) {
            // Successfully reacquired mutex
            if (manager.getMutexInfo(@intFromPtr(tag_location))) |mutex_info| {
                mutex_info.owner_handle = thread_handle;
            } else |_| {}
            break;
        }

        // Mutex still held, add to wait queue and retry
        if (manager.getMutexInfo(@intFromPtr(tag_location))) |mutex_info| {
            mutex_info.wait_queue.enqueue(current_thread) catch break;
            _ = current_thread.waitWithTimeout(10_000_000); // 10ms timeout for retry
        } else |_| {
            break;
        }
    }

    current_thread.state = .running;
    return wait_result;
}

/// SVC: SignalProcessWideKey
/// Signals a process-wide key (condition variable)
pub fn svcSignalProcessWideKey(key_ptr: *u32, count: i32) Result {
    const manager = global_thread_manager orelse return .invalid_state;

    // Get condition variable info
    const cv_info = manager.getCondVarInfo(@intFromPtr(key_ptr)) catch {
        return .success; // No waiters
    };

    // Wake threads
    if (count == -1) {
        // Wake all waiting threads
        cv_info.wait_queue.wakeAll(.success);
    } else if (count > 0) {
        // Wake specific number of threads
        cv_info.wait_queue.wakeCount(count, .success);
    }

    return .success;
}

/// SVC: GetThreadList
/// Gets a list of threads in a process
pub fn svcGetThreadList(
    out_thread_count: *u32,
    out_thread_ids: []u64,
    process_handle: u32,
) Result {
    const manager = global_thread_manager orelse return .invalid_state;

    // In a real implementation, would filter by process_handle
    _ = process_handle;

    manager.mutex.lock();
    defer manager.mutex.unlock();

    var count: u32 = 0;
    var it = manager.threads.valueIterator();
    while (it.next()) |thread| {
        if (count < out_thread_ids.len) {
            out_thread_ids[count] = thread.*.thread_id;
            count += 1;
        } else {
            break;
        }
    }

    out_thread_count.* = count;
    return .success;
}
