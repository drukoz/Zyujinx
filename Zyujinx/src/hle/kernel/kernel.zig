// Kernel emulation module
// Provides process management, threading, synchronization, and handle tables

pub const HandleTable = @import("handle_table.zig").HandleTable;
pub const Process = @import("process.zig").Process;
pub const ProcessState = @import("process.zig").ProcessState;
pub const ProcessCreationInfo = @import("process.zig").ProcessCreationInfo;
pub const ProcessCreationFlags = @import("process.zig").ProcessCreationFlags;
pub const MemoryRegion = @import("process.zig").MemoryRegion;

pub const Thread = @import("threading.zig").Thread;
pub const ThreadState = @import("threading.zig").ThreadState;
pub const ThreadSchedState = @import("threading.zig").ThreadSchedState;
pub const ThreadType = @import("threading.zig").ThreadType;
pub const ThreadContext = @import("threading.zig").ThreadContext;
pub const Scheduler = @import("threading.zig").Scheduler;
pub const PriorityQueue = @import("threading.zig").PriorityQueue;
pub const PRIORITIES_COUNT = @import("threading.zig").PRIORITIES_COUNT;
pub const CPU_CORES_COUNT = @import("threading.zig").CPU_CORES_COUNT;

pub const Event = @import("synchronization.zig").Event;
pub const ReadableEvent = @import("synchronization.zig").ReadableEvent;
pub const WritableEvent = @import("synchronization.zig").WritableEvent;
pub const Mutex = @import("synchronization.zig").Mutex;
pub const ConditionVariable = @import("synchronization.zig").ConditionVariable;
pub const Semaphore = @import("synchronization.zig").Semaphore;

pub const KernelContext = @import("kernel_context.zig").KernelContext;
pub const TickSource = @import("kernel_context.zig").TickSource;
pub const TimerInfo = @import("kernel_context.zig").TimerInfo;
pub const TimeManager = @import("kernel_context.zig").TimeManager;

// IPC objects
pub const Session = @import("ipc.zig").Session;
pub const ClientSession = @import("ipc.zig").ClientSession;
pub const ServerSession = @import("ipc.zig").ServerSession;
pub const Port = @import("ipc.zig").Port;
pub const ClientPort = @import("ipc.zig").ClientPort;
pub const ServerPort = @import("ipc.zig").ServerPort;
pub const ChannelState = @import("ipc.zig").ChannelState;
pub const SessionRequest = @import("ipc.zig").SessionRequest;

// IPC registry functions
pub const initNamedObjectRegistry = @import("ipc.zig").initNamedObjectRegistry;
pub const deinitNamedObjectRegistry = @import("ipc.zig").deinitNamedObjectRegistry;
pub const registerNamedPort = @import("ipc.zig").registerNamedPort;
pub const findNamedPort = @import("ipc.zig").findNamedPort;
pub const removeNamedPort = @import("ipc.zig").removeNamedPort;

// Current process/thread accessors
pub const current = @import("current.zig");

test {
    const std = @import("std");
    std.testing.refAllDecls(@This());
}
