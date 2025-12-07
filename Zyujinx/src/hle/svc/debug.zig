//! Debug SVCs
//! Based on Ryujinx's debugging system calls

const std = @import("std");
const KernelContext = @import("../kernel/kernel_context.zig").KernelContext;
const Process = @import("../kernel/process.zig").Process;
const Thread = @import("../kernel/threading.zig").Thread;

/// Result codes for debug operations
pub const Result = enum(i64) {
    success = 0,
    invalid_handle = 0xE401,
    invalid_address = 0xCC01,
    invalid_size = 0xCA01,
    invalid_state = 0xD401,
    invalid_memory_region = 0xDC01,
    invalid_pointer = 0xCE01,
    invalid_thread = 0xF201,
    invalid_combination = 0xE201,
    not_implemented = 0x33801,

    _,
};

/// Debug event types
pub const DebugEvent = enum(u32) {
    attach_process = 0,
    attach_thread = 1,
    exit_process = 2,
    exit_thread = 3,
    exception = 4,
};

/// Exception types
pub const ExceptionType = enum(u32) {
    undefined_instruction = 0,
    instruction_abort = 1,
    data_abort_misc = 2,
    pc_sp_alignment_fault = 3,
    debugger_attached = 4,
    breakpoint = 5,
    user_break = 6,
    debugger_break = 7,
    bad_svc_id = 8,
    system_memory_error = 9,
};

// ===== Debug SVCs =====

/// SVC 0x60 - Debug Active Process
/// Creates a debug session for a process
pub fn svcDebugActiveProcess(kernel_ctx: *KernelContext, debug_handle_out: *u32, process_id: u64) Result {
    std.debug.print("SVC: DebugActiveProcess(pid={})\n", .{process_id});

    // Verify process exists
    const process = kernel_ctx.getProcess(process_id) orelse {
        std.debug.print("  Process not found\n", .{});
        return .invalid_handle;
    };

    // Create debug handle (simplified - use process handle)
    const debug_handle = @as(u32, @intCast(process_id & 0xFFFFFFFF));
    debug_handle_out.* = debug_handle;

    // Mark process as being debugged
    process.is_being_debugged = true;

    // Pause all threads (simplified - just mark them)
    for (process.threads.items) |thread| {
        thread.is_paused_for_debug = true;
    }

    std.debug.print("  Debug session created: handle=0x{X}\n", .{debug_handle});
    return .success;
}

/// SVC 0x61 - Break Debug Process
/// Triggers a debug break in the target process
pub fn svcBreakDebugProcess(kernel_ctx: *KernelContext, debug_handle: u32) Result {
    std.debug.print("SVC: BreakDebugProcess(handle=0x{X})\n", .{debug_handle});

    const process_id = @as(u64, debug_handle);
    const process = kernel_ctx.getProcess(process_id) orelse {
        return .invalid_handle;
    };

    // Break all threads in the process
    for (process.threads.items) |thread| {
        thread.is_paused_for_debug = true;
        thread.debug_break_triggered = true;
    }

    std.debug.print("  Debug break triggered on all threads\n", .{});
    return .success;
}

/// SVC 0x62 - Terminate Debug Process
/// Terminates a process being debugged
pub fn svcTerminateDebugProcess(kernel_ctx: *KernelContext, debug_handle: u32) Result {
    std.debug.print("SVC: TerminateDebugProcess(handle=0x{X})\n", .{debug_handle});

    const process_id = @as(u64, debug_handle);
    const process = kernel_ctx.getProcess(process_id) orelse {
        return .invalid_handle;
    };

    // Terminate the process
    process.is_terminated = true;

    // Exit all threads
    for (process.threads.items) |thread| {
        thread.has_exited = true;
    }

    std.debug.print("  Process terminated\n", .{});
    return .success;
}

/// SVC 0x63 - Get Debug Event
/// Retrieves debug events from the target process
pub fn svcGetDebugEvent(kernel_ctx: *KernelContext, event_info_ptr: u64, debug_handle: u32) Result {
    _ = kernel_ctx;
    _ = event_info_ptr;

    std.debug.print("SVC: GetDebugEvent(handle=0x{X})\n", .{debug_handle});

    // Stub: Would retrieve next debug event
    // Events include: thread attach/exit, exceptions, breakpoints
    return .not_implemented;
}

/// SVC 0x64 - Continue Debug Event
/// Continues execution after handling a debug event
pub fn svcContinueDebugEvent(kernel_ctx: *KernelContext, debug_handle: u32, flags: u32, thread_ids_ptr: u64, num_thread_ids: i32) Result {
    _ = thread_ids_ptr;

    std.debug.print("SVC: ContinueDebugEvent(handle=0x{X}, flags={}, num_threads={})\n", .{ debug_handle, flags, num_thread_ids });

    const process_id = @as(u64, debug_handle);
    const process = kernel_ctx.getProcess(process_id) orelse {
        return .invalid_handle;
    };

    // Resume execution of debugged threads
    if (num_thread_ids <= 0) {
        // Resume all threads
        for (process.threads.items) |thread| {
            thread.is_paused_for_debug = false;
            thread.debug_break_triggered = false;
        }
    } else {
        // Resume specific threads (would need to read thread IDs from memory)
        std.debug.print("  Resuming {} specific threads (not fully implemented)\n", .{num_thread_ids});
    }

    return .success;
}

/// SVC 0x65 - Get Process List
/// Returns list of all process IDs
pub fn svcGetProcessList(kernel_ctx: *KernelContext, count_out: *i32, pids_ptr: u64, max_count: i32) Result {
    std.debug.print("SVC: GetProcessList(max_count={})\n", .{max_count});

    var count: i32 = 0;
    var iter = kernel_ctx.processes.iterator();

    // Count processes and collect PIDs (simplified - would write to guest memory)
    while (iter.next()) |entry| {
        if (count >= max_count) break;
        _ = entry; // Would write PID to pids_ptr[count]
        count += 1;
    }

    count_out.* = count;
    _ = pids_ptr; // TODO: Write PIDs to guest memory

    std.debug.print("  Found {} processes\n", .{count});
    return .success;
}

/// SVC 0x66 - Get Thread List
/// Returns list of all thread IDs for a process
pub fn svcGetThreadList(kernel_ctx: *KernelContext, count_out: *i32, thread_ids_ptr: u64, max_count: i32, debug_handle: u32) Result {
    std.debug.print("SVC: GetThreadList(handle=0x{X}, max_count={})\n", .{ debug_handle, max_count });

    const process_id = @as(u64, debug_handle);
    const process = kernel_ctx.getProcess(process_id) orelse {
        count_out.* = 0;
        return .invalid_handle;
    };

    const thread_count = @min(@as(i32, @intCast(process.threads.items.len)), max_count);
    count_out.* = thread_count;

    _ = thread_ids_ptr; // TODO: Write thread IDs to guest memory

    std.debug.print("  Found {} threads\n", .{thread_count});
    return .success;
}

/// SVC 0x67 - Get Debug Thread Context
/// SVC 0x67 - Get Debug Thread Context
/// Reads the register context of a debugged thread
pub fn svcGetDebugThreadContext(
    kernel_ctx: *KernelContext,
    context_ptr: u64,
    debug_handle: u32,
    thread_id: u64,
    context_flags: u32,
) Result {
    _ = kernel_ctx;
    _ = context_ptr;
    _ = context_flags;

    std.debug.print("SVC: GetDebugThreadContext(handle=0x{X}, thread_id={})\n", .{ debug_handle, thread_id });
    // Stub: Would read thread's CPU context (X0-X30, SP, PC, etc.)
    return .not_implemented;
}

/// SVC 0x68 - Set Debug Thread Context
/// Writes the register context of a debugged thread
pub fn svcSetDebugThreadContext(
    kernel_ctx: *KernelContext,
    debug_handle: u32,
    thread_id: u64,
    context_ptr: u64,
    context_flags: u32,
) Result {
    _ = kernel_ctx;
    _ = context_ptr;
    _ = context_flags;

    std.debug.print("SVC: SetDebugThreadContext(handle=0x{X}, thread_id={})\n", .{ debug_handle, thread_id });

    // Stub: Would write thread's CPU context
    return .not_implemented;
}

/// SVC 0x69 - Query Debug Process Memory
/// Queries memory information for a debugged process
pub fn svcQueryDebugProcessMemory(
    kernel_ctx: *KernelContext,
    memory_info_ptr: u64,
    page_info_ptr: u64,
    debug_handle: u32,
    address: u64,
) Result {
    _ = kernel_ctx;
    _ = memory_info_ptr;
    _ = page_info_ptr;

    std.debug.print("SVC: QueryDebugProcessMemory(handle=0x{X}, addr=0x{X})\n", .{ debug_handle, address });

    // Stub: Would query memory region information
    return .not_implemented;
}

/// SVC 0x6A - Read Debug Process Memory
/// Reads memory from a debugged process
pub fn svcReadDebugProcessMemory(
    kernel_ctx: *KernelContext,
    buffer_ptr: u64,
    debug_handle: u32,
    src_address: u64,
    size: u64,
) Result {
    _ = kernel_ctx;
    _ = buffer_ptr;

    std.debug.print("SVC: ReadDebugProcessMemory(handle=0x{X}, src=0x{X}, size=0x{X})\n", .{ debug_handle, src_address, size });

    // Stub: Would copy memory from debugged process to buffer
    return .not_implemented;
}

/// SVC 0x6B - Write Debug Process Memory
/// Writes memory to a debugged process
pub fn svcWriteDebugProcessMemory(
    kernel_ctx: *KernelContext,
    debug_handle: u32,
    buffer_ptr: u64,
    dst_address: u64,
    size: u64,
) Result {
    _ = kernel_ctx;
    _ = buffer_ptr;

    std.debug.print("SVC: WriteDebugProcessMemory(handle=0x{X}, dst=0x{X}, size=0x{X})\n", .{ debug_handle, dst_address, size });

    // Stub: Would copy buffer to debugged process memory
    return .not_implemented;
}

/// SVC 0x6C - Set Hardware Break Point
/// Sets a hardware breakpoint in the debugged process
pub fn svcSetHardwareBreakPoint(hardware_breakpoint_id: u32, flags: u64, value: u64) Result {
    std.debug.print("SVC: SetHardwareBreakPoint(id={}, flags=0x{X}, value=0x{X})\n", .{ hardware_breakpoint_id, flags, value });

    // Stub: Would configure ARM64 hardware breakpoint registers (DBGBVR/DBGBCR)
    return .not_implemented;
}

/// SVC 0x6D - Get Debug Thread Param
/// Gets debug-specific thread parameters
pub fn svcGetDebugThreadParam(
    kernel_ctx: *KernelContext,
    out_64_ptr: u64,
    out_32_ptr: u64,
    debug_handle: u32,
    thread_id: u64,
    param_type: u32,
) Result {
    _ = kernel_ctx;
    _ = out_64_ptr;
    _ = out_32_ptr;

    std.debug.print("SVC: GetDebugThreadParam(handle=0x{X}, thread_id={}, param={})\n", .{ debug_handle, thread_id, param_type });

    // Stub: Would return thread-specific debug parameters
    return .not_implemented;
}

/// SVC 0x7C - Output Debug String
/// Outputs a debug string to the debug console
pub fn svcOutputDebugString(str_ptr: u64, size: u64) Result {
    std.debug.print("SVC: OutputDebugString(ptr=0x{X}, size={})\n", .{ str_ptr, size });

    // Stub: Would read string from guest memory and print to debug output
    // This is often used by games for debug logging
    return .success;
}

/// SVC 0x7D - Get Info (0x19 = IsDebuggerAttached)
/// Some GetInfo IDs are debug-related
pub fn isDebuggerAttached(kernel_ctx: *KernelContext, process_handle: u32) bool {
    const process_id = @as(u64, process_handle);
    const process = kernel_ctx.getProcess(process_id) orelse return false;
    return process.is_being_debugged;
}

test "Debug SVC basic functionality" {
    const allocator = std.testing.allocator;
    var tick_source = @import("../kernel/kernel_context.zig").TickSource.init(19200000);
    var kernel = try KernelContext.init(allocator, &tick_source);
    defer kernel.deinit();

    // Create a test process
    var process = try Process.init(allocator, 1, "test", 0x0100000000010000);
    defer process.deinit();

    try kernel.addProcess(&process);

    // Test debug active
    var debug_handle: u32 = 0;
    const result = svcDebugActiveProcess(&kernel, &debug_handle, 1);
    try std.testing.expectEqual(Result.success, result);
    try std.testing.expect(process.is_being_debugged);
    try std.testing.expectEqual(@as(u32, 1), debug_handle);
}
