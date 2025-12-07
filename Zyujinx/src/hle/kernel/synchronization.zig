// Synchronization primitives for kernel emulation
// Based on Ryujinx's KEvent, KReadableEvent, KWritableEvent

const std = @import("std");
const Allocator = std.mem.Allocator;
const Thread = @import("threading.zig").Thread;

/// Readable event (signaled to waiters)
pub const ReadableEvent = struct {
    signaled: bool,
    auto_reset: bool,
    waiting_threads: std.ArrayList(*Thread),
    allocator: Allocator,

    pub fn init(allocator: Allocator, auto_reset: bool) ReadableEvent {
        return ReadableEvent{
            .signaled = false,
            .auto_reset = auto_reset,
            .waiting_threads = std.ArrayList(*Thread).init(allocator),
            .allocator = allocator,
        };
    }

    pub fn deinit(self: *ReadableEvent) void {
        self.waiting_threads.deinit();
    }

    /// Check if event is signaled
    pub fn isSignaled(self: *ReadableEvent) bool {
        return self.signaled;
    }

    /// Clear the signal if it's set (for ResetSignal syscall)
    pub fn clearIfSignaled(self: *ReadableEvent) !void {
        if (!self.signaled) {
            return error.InvalidState;
        }
        self.signaled = false;
    }

    /// Wait for event to be signaled
    pub fn wait(self: *ReadableEvent, thread: *Thread) !void {
        if (self.signaled) {
            if (self.auto_reset) {
                self.signaled = false;
            }
            return;
        }
        try self.waiting_threads.append(thread);
    }
};

/// Writable event (can be signaled and cleared)
pub const WritableEvent = struct {
    readable: *ReadableEvent,

    pub fn init(readable: *ReadableEvent) WritableEvent {
        return WritableEvent{
            .readable = readable,
        };
    }

    /// Signal the event
    pub fn signal(self: *WritableEvent) void {
        self.readable.signaled = true;
        // Wake all waiting threads
        for (self.readable.waiting_threads.items) |thread| {
            thread.cancelSynchronization();
        }
        self.readable.waiting_threads.clearRetainingCapacity();
    }

    /// Clear the event signal
    pub fn clear(self: *WritableEvent) void {
        self.readable.signaled = false;
    }
};

/// Event pair (readable + writable)
pub const Event = struct {
    readable: *ReadableEvent,
    writable: WritableEvent,
    allocator: Allocator,

    pub fn init(allocator: Allocator) !Event {
        const readable = try allocator.create(ReadableEvent);
        readable.* = ReadableEvent.init(allocator, false);
        const writable = WritableEvent.init(readable);

        return Event{
            .readable = readable,
            .writable = writable,
            .allocator = allocator,
        };
    }

    pub fn deinit(self: *Event) void {
        self.readable.deinit();
        self.allocator.destroy(self.readable);
    }
};

/// Mutex synchronization primitive
pub const Mutex = struct {
    owner: ?*Thread,
    waiting_threads: std.ArrayList(*Thread),
    allocator: Allocator,

    pub fn init(allocator: Allocator) Mutex {
        return Mutex{
            .owner = null,
            .waiting_threads = std.ArrayList(*Thread).init(allocator),
            .allocator = allocator,
        };
    }

    pub fn deinit(self: *Mutex) void {
        self.waiting_threads.deinit();
    }

    /// Try to acquire the mutex
    pub fn tryLock(self: *Mutex, thread: *Thread) bool {
        if (self.owner == null) {
            self.owner = thread;
            return true;
        }
        return false;
    }

    /// Lock the mutex (blocking)
    pub fn lock(self: *Mutex, thread: *Thread) !void {
        if (self.tryLock(thread)) {
            return;
        }
        try self.waiting_threads.append(thread);
    }

    /// Unlock the mutex
    pub fn unlock(self: *Mutex) void {
        self.owner = null;
        if (self.waiting_threads.items.len > 0) {
            const next_thread = self.waiting_threads.orderedRemove(0);
            self.owner = next_thread;
            next_thread.cancelSynchronization();
        }
    }
};

/// Condition variable
pub const ConditionVariable = struct {
    waiting_threads: std.ArrayList(*Thread),
    allocator: Allocator,

    pub fn init(allocator: Allocator) ConditionVariable {
        return ConditionVariable{
            .waiting_threads = std.ArrayList(*Thread).init(allocator),
            .allocator = allocator,
        };
    }

    pub fn deinit(self: *ConditionVariable) void {
        self.waiting_threads.deinit();
    }

    /// Wait on condition variable (releases mutex)
    pub fn wait(self: *ConditionVariable, thread: *Thread) !void {
        try self.waiting_threads.append(thread);
    }

    /// Signal one waiting thread
    pub fn signal(self: *ConditionVariable) void {
        if (self.waiting_threads.items.len > 0) {
            const thread = self.waiting_threads.orderedRemove(0);
            thread.cancelSynchronization();
        }
    }

    /// Signal all waiting threads
    pub fn signalAll(self: *ConditionVariable) void {
        for (self.waiting_threads.items) |thread| {
            thread.cancelSynchronization();
        }
        self.waiting_threads.clearRetainingCapacity();
    }
};

/// Semaphore
pub const Semaphore = struct {
    count: i32,
    max_count: i32,
    waiting_threads: std.ArrayList(*Thread),
    allocator: Allocator,

    pub fn init(allocator: Allocator, initial_count: i32, max_count: i32) Semaphore {
        return Semaphore{
            .count = initial_count,
            .max_count = max_count,
            .waiting_threads = std.ArrayList(*Thread).init(allocator),
            .allocator = allocator,
        };
    }

    pub fn deinit(self: *Semaphore) void {
        self.waiting_threads.deinit();
    }

    /// Wait (P operation)
    pub fn wait(self: *Semaphore, thread: *Thread) !void {
        if (self.count > 0) {
            self.count -= 1;
            return;
        }
        try self.waiting_threads.append(thread);
    }

    /// Signal (V operation)
    pub fn signal(self: *Semaphore) !void {
        if (self.count >= self.max_count) {
            return error.SemaphoreOverflow;
        }

        if (self.waiting_threads.items.len > 0) {
            const thread = self.waiting_threads.orderedRemove(0);
            thread.cancelSynchronization();
        } else {
            self.count += 1;
        }
    }
};

test "Event creation and signaling" {
    const allocator = std.testing.allocator;
    var event = try Event.init(allocator);
    defer event.deinit();

    try std.testing.expect(!event.readable.isSignaled());
    event.writable.signal();
    try std.testing.expect(event.readable.isSignaled());
}

test "Mutex lock and unlock" {
    const allocator = std.testing.allocator;
    var mutex = Mutex.init(allocator);
    defer mutex.deinit();

    const thread = try allocator.create(Thread);
    defer allocator.destroy(thread);
    thread.* = try Thread.init(allocator, 1, 1, 0, 0, 0, 0, 0);

    try std.testing.expect(mutex.tryLock(thread));
    try std.testing.expect(!mutex.tryLock(thread));
    mutex.unlock();
    try std.testing.expect(mutex.owner == null);
}
