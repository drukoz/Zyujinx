// Global accessors for current kernel context, process, and thread
// Based on Ryujinx's KernelStatic

const std = @import("std");
const KernelContext = @import("kernel_context.zig").KernelContext;
const Process = @import("process.zig").Process;

/// Thread-local storage for kernel state
threadlocal var current_kernel_context: ?*KernelContext = null;
threadlocal var current_process: ?*Process = null;
threadlocal var current_thread: ?*anyopaque = null; // *Thread

/// Set the current kernel context for this thread
pub fn setCurrentKernelContext(context: *KernelContext) void {
    current_kernel_context = context;
}

/// Clear the current kernel context for this thread
pub fn clearCurrentKernelContext() void {
    current_kernel_context = null;
}

/// Get the current kernel context
pub fn getCurrentKernelContext() ?*KernelContext {
    return current_kernel_context;
}

/// Set the current process for this thread
pub fn setCurrentProcess(process: *Process) void {
    current_process = process;
}

/// Clear the current process for this thread
pub fn clearCurrentProcess() void {
    current_process = null;
}

/// Get the current process
pub fn getCurrentProcess() ?*Process {
    return current_process;
}

/// Set the current thread
pub fn setCurrentThread(thread: *anyopaque) void {
    current_thread = thread;
}

/// Clear the current thread pointer for this thread-local state
pub fn clearCurrentThread() void {
    current_thread = null;
}

/// Get the current thread
pub fn getCurrentThread() ?*anyopaque {
    return current_thread;
}
