//! Thread management for CPU execution contexts
//! Handles thread lifecycle, registration, and context switching

const std = @import("std");
const ExecutionContext = @import("execution_context.zig").ExecutionContext;

/// Thread state enumeration
pub const ThreadState = enum(u8) {
    /// Thread is not yet started
    idle,
    /// Thread is actively running
    running,
    /// Thread is paused/suspended
    paused,
    /// Thread has stopped permanently
    stopped,
};

/// Managed CPU thread
pub const CpuThread = struct {
    /// Execution context for this thread
    context: *ExecutionContext,

    /// Thread handle (platform-specific)
    handle: ?std.Thread,

    /// Thread state
    state: std.atomic.Value(ThreadState),

    /// Thread ID
    id: u64,

    /// Entry point address
    entry_point: u64,

    const Self = @This();

    /// Initialize a CPU thread
    pub fn init(context: *ExecutionContext, id: u64, entry_point: u64) CpuThread {
        return .{
            .context = context,
            .handle = null,
            .state = std.atomic.Value(ThreadState).init(.idle),
            .id = id,
            .entry_point = entry_point,
        };
    }

    /// Get current thread state
    pub fn getState(self: *const Self) ThreadState {
        return self.state.load(.acquire);
    }

    /// Set thread state
    pub fn setState(self: *Self, new_state: ThreadState) void {
        self.state.store(new_state, .release);
    }

    /// Check if thread is running
    pub fn isRunning(self: *const Self) bool {
        return self.getState() == .running;
    }

    /// Pause the thread
    pub fn pause(self: *Self) void {
        if (self.isRunning()) {
            self.context.requestInterrupt();
            self.setState(.paused);
        }
    }

    /// Resume the thread
    pub fn resumeExecution(self: *Self) void {
        if (self.getState() == .paused) {
            self.setState(.running);
        }
    }

    /// Stop the thread permanently
    pub fn stop(self: *Self) void {
        self.context.stopRunning();
        self.setState(.stopped);
    }
};

/// Thread manager for managing multiple CPU threads
pub const ThreadManager = struct {
    allocator: std.mem.Allocator,

    /// Map of thread ID to CPU thread
    threads: std.AutoHashMap(u64, *CpuThread),

    /// Thread local storage map (thread ID -> TLS base address)
    tls_map: std.AutoHashMap(u64, u64),

    /// Next thread ID
    next_thread_id: std.atomic.Value(u64),

    /// Mutex for thread operations
    mutex: std.Thread.Mutex,

    const Self = @This();

    /// Initialize thread manager
    pub fn init(allocator: std.mem.Allocator) !*Self {
        const manager = try allocator.create(Self);
        manager.* = .{
            .allocator = allocator,
            .threads = std.AutoHashMap(u64, *CpuThread).init(allocator),
            .tls_map = std.AutoHashMap(u64, u64).init(allocator),
            .next_thread_id = std.atomic.Value(u64).init(1),
            .mutex = .{},
        };
        return manager;
    }

    /// Cleanup thread manager
    pub fn deinit(self: *Self) void {
        // Stop all threads but don't destroy them
        // (contexts are owned by caller)
        var iter = self.threads.valueIterator();
        while (iter.next()) |thread| {
            thread.*.stop();
            self.allocator.destroy(thread.*);
        }

        self.threads.deinit();
        self.tls_map.deinit();
        self.allocator.destroy(self);
    }

    /// Register a new thread
    pub fn registerThread(
        self: *Self,
        context: *ExecutionContext,
        entry_point: u64,
    ) !u64 {
        self.mutex.lock();
        defer self.mutex.unlock();

        const thread_id = self.next_thread_id.fetchAdd(1, .monotonic);

        const thread = try self.allocator.create(CpuThread);
        thread.* = CpuThread.init(context, thread_id, entry_point);

        try self.threads.put(thread_id, thread);
        context.thread_uid = thread_id;

        return thread_id;
    }

    /// Unregister a thread
    pub fn unregisterThread(self: *Self, thread_id: u64) void {
        self.mutex.lock();
        defer self.mutex.unlock();

        if (self.threads.fetchRemove(thread_id)) |entry| {
            entry.value.stop();
            self.allocator.destroy(entry.value);
        }

        _ = self.tls_map.remove(thread_id);
    }

    /// Get a thread by ID
    pub fn getThread(self: *Self, thread_id: u64) ?*CpuThread {
        self.mutex.lock();
        defer self.mutex.unlock();

        return self.threads.get(thread_id);
    }

    /// Set thread local storage base address
    pub fn setThreadTls(self: *Self, thread_id: u64, tls_base: u64) !void {
        self.mutex.lock();
        defer self.mutex.unlock();

        try self.tls_map.put(thread_id, tls_base);

        if (self.threads.get(thread_id)) |thread| {
            thread.context.setTpidrEl0(@bitCast(tls_base));
        }
    }

    /// Get thread local storage base address
    pub fn getThreadTls(self: *Self, thread_id: u64) ?u64 {
        self.mutex.lock();
        defer self.mutex.unlock();

        return self.tls_map.get(thread_id);
    }

    /// Pause all threads
    pub fn pauseAll(self: *Self) void {
        self.mutex.lock();
        defer self.mutex.unlock();

        var iter = self.threads.valueIterator();
        while (iter.next()) |thread| {
            thread.*.pause();
        }
    }

    /// Resume all threads
    pub fn resumeAll(self: *Self) void {
        self.mutex.lock();
        defer self.mutex.unlock();

        var iter = self.threads.valueIterator();
        while (iter.next()) |thread| {
            thread.*.resumeExecution();
        }
    }

    /// Get thread count
    pub fn getThreadCount(self: *Self) usize {
        self.mutex.lock();
        defer self.mutex.unlock();

        return self.threads.count();
    }
};

test "ThreadManager creation" {
    const allocator = std.testing.allocator;

    const manager = try ThreadManager.init(allocator);
    defer manager.deinit();

    try std.testing.expectEqual(@as(usize, 0), manager.getThreadCount());
}

test "ThreadManager thread registration" {
    const allocator = std.testing.allocator;
    const ExceptionCallbacks = @import("execution_context.zig").ExceptionCallbacks;

    const manager = try ThreadManager.init(allocator);
    defer manager.deinit();

    const callbacks = ExceptionCallbacks{};
    const context = try ExecutionContext.init(allocator, callbacks);
    defer context.deinit();

    const thread_id = try manager.registerThread(context, 0x80000000);
    try std.testing.expect(thread_id > 0);
    try std.testing.expectEqual(@as(usize, 1), manager.getThreadCount());

    const thread = manager.getThread(thread_id);
    try std.testing.expect(thread != null);
    try std.testing.expectEqual(@as(u64, 0x80000000), thread.?.entry_point);

    // Unregister before cleanup
    manager.unregisterThread(thread_id);
}

test "ThreadManager TLS management" {
    const allocator = std.testing.allocator;
    const ExceptionCallbacks = @import("execution_context.zig").ExceptionCallbacks;

    const manager = try ThreadManager.init(allocator);
    defer manager.deinit();

    const callbacks = ExceptionCallbacks{};
    const context = try ExecutionContext.init(allocator, callbacks);
    defer context.deinit();

    const thread_id = try manager.registerThread(context, 0x80000000);

    try manager.setThreadTls(thread_id, 0x12345678);
    const tls_base = manager.getThreadTls(thread_id);

    try std.testing.expectEqual(@as(u64, 0x12345678), tls_base.?);

    // Unregister before cleanup
    manager.unregisterThread(thread_id);
}
