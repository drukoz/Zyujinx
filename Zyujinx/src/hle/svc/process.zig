//! Process Management SVCs
//! Based on Ryujinx's Syscall.cs process management functions

const std = @import("std");
const KernelContext = @import("../kernel/kernel_context.zig").KernelContext;
const Process = @import("../kernel/process.zig").Process;

/// Result codes for process operations
pub const Result = enum(i64) {
    success = 0,
    invalid_handle = 0xE401,
    invalid_address = 0xCC01,
    invalid_size = 0xCA01,
    invalid_state = 0xD401,
    invalid_memory_region = 0xDC01,
    invalid_memory_range = 0xCD01,
    invalid_priority = 0xE001,
    invalid_processor_id = 0xF001,
    invalid_thread = 0xF201,
    invalid_combination = 0xE201,
    timeout = 0xEA01,
    cancelled = 0xEC01,
    max_reached = 0xD001,
    invalid_enum_value = 0xF801,

    _,
};

// ===== Process Management SVCs =====

/// SVC 0x24 - Get Process ID from handle
/// handle: Process or thread handle
/// Returns: Process ID (PID)
pub fn svcGetProcessId(kernel_ctx: *KernelContext, handle: u32) Result {
    const process = kernel_ctx.getProcess(handle);
    if (process) |proc| {
        return @enumFromInt(proc.pid);
    }
    return .invalid_handle;
}

/// SVC 0x6F - Terminate Process
/// handle: Process handle
pub fn svcTerminateProcess(kernel_ctx: *KernelContext, handle: u32) Result {
    const process = kernel_ctx.getProcess(handle);
    if (process == null) {
        return .invalid_handle;
    }

    // In real implementation:
    // 1. Signal all threads to terminate
    // 2. Free all resources (memory, handles, etc.)
    // 3. Remove from process list
    // 4. Notify parent process

    kernel_ctx.removeProcess(handle);
    std.debug.print("SVC: TerminateProcess(handle=0x{X})\n", .{handle});
    return .success;
}

/// SVC 0x65 - Get Process List
/// out_pids: Pointer to output array of PIDs
/// max_count: Maximum number of PIDs to return
/// Returns: Number of PIDs written
pub fn svcGetProcessList(kernel_ctx: *KernelContext, out_pids_ptr: u64, max_count: i32) Result {
    std.debug.print("SVC: GetProcessList(max_count={})\n", .{max_count});

    var count: i32 = 0;
    var iter = kernel_ctx.processes.iterator();

    // Iterate through all processes and collect PIDs
    while (iter.next()) |entry| {
        if (count >= max_count) break;

        const pid = entry.key_ptr.*;
        // TODO: Write PID to guest memory at out_pids_ptr + (count * 8)
        // For now, just count the processes
        _ = out_pids_ptr;
        _ = pid;

        count += 1;
    }

    std.debug.print("  Found {} processes\n", .{count});
    return @enumFromInt(count);
}

/// SVC 0x5F - Flush Process Data Cache
/// process_handle: Handle to process
/// address: Virtual address to flush
/// size: Size in bytes
pub fn svcFlushProcessDataCache(process_handle: u32, address: u64, size: u64) Result {
    // Cache maintenance operations
    // On ARMv8 EL0, this is typically not needed for emulation
    // Stubbed in Ryujinx as well

    std.debug.print("SVC: FlushProcessDataCache(handle=0x{X}, addr=0x{X}, size=0x{X})\n", .{ process_handle, address, size });
    return .success;
}

/// SVC 0x70 - Map Process Memory (cross-process memory mapping)
/// dst_process_handle: Destination process handle
/// dst_address: Destination virtual address
/// src_process_handle: Source process handle
/// src_address: Source virtual address
/// size: Size in bytes
pub fn svcMapProcessMemory(
    kernel_ctx: *KernelContext,
    dst_process_handle: u32,
    dst_address: u64,
    src_process_handle: u32,
    src_address: u64,
    size: u64,
) Result {
    // Validate alignment
    if (dst_address & 0xFFF != 0 or src_address & 0xFFF != 0) {
        return .invalid_address;
    }

    // Validate size
    if (size == 0 or size & 0xFFF != 0) {
        return .invalid_size;
    }

    // Validate processes exist
    const dst_process = kernel_ctx.getProcess(dst_process_handle) orelse {
        return .invalid_handle;
    };
    const src_process = kernel_ctx.getProcess(src_process_handle) orelse {
        return .invalid_handle;
    };

    // Implement cross-process memory mapping
    // 1. Verify source address is valid in source process
    // 2. Map physical pages from source to destination
    // 3. Update destination process page tables
    _ = dst_process;
    _ = src_process;

    std.debug.print("SVC: MapProcessMemory(dst_proc={}, dst=0x{X}, src_proc={}, src=0x{X}, size=0x{X})\n", .{ dst_process_handle, dst_address, src_process_handle, src_address, size });
    return .success;
}

/// SVC 0x71 - Unmap Process Memory
pub fn svcUnmapProcessMemory(
    kernel_ctx: *KernelContext,
    dst_process_handle: u32,
    dst_address: u64,
    src_process_handle: u32,
    src_address: u64,
    size: u64,
) Result {
    // Validate alignment
    if (dst_address & 0xFFF != 0 or src_address & 0xFFF != 0) {
        return .invalid_address;
    }

    // Validate size
    if (size == 0 or size & 0xFFF != 0) {
        return .invalid_size;
    }

    // Validate processes exist
    const dst_process = kernel_ctx.getProcess(dst_process_handle) orelse {
        return .invalid_handle;
    };
    const src_process = kernel_ctx.getProcess(src_process_handle) orelse {
        return .invalid_handle;
    };

    // Unmap the cross-process memory mapping
    _ = dst_process;
    _ = src_process;

    std.debug.print("SVC: UnmapProcessMemory(dst=0x{X}, src=0x{X}, size=0x{X})\n", .{ dst_address, src_address, size });
    return .success;
}

/// SVC 0x73 - Map Process Code Memory
/// process_handle: Handle to process
/// dst_address: Destination virtual address
/// src_address: Source virtual address (code region)
/// size: Size in bytes
pub fn svcMapProcessCodeMemory(kernel_ctx: *KernelContext, process_handle: u32, dst_address: u64, src_address: u64, size: u64) Result {
    // Validate alignment (must be page-aligned)
    if (dst_address & 0xFFF != 0 or src_address & 0xFFF != 0) {
        return .invalid_address;
    }

    // Validate size
    if (size == 0 or size & 0xFFF != 0) {
        return .invalid_size;
    }

    // Validate process exists
    const process = kernel_ctx.getProcess(process_handle) orelse {
        return .invalid_handle;
    };

    // Map code memory with RX (read+execute) permissions
    // Used for JIT compilation and dynamic code loading
    _ = process;

    std.debug.print("SVC: MapProcessCodeMemory(handle=0x{X}, dst=0x{X}, src=0x{X}, size=0x{X})\n", .{ process_handle, dst_address, src_address, size });
    return .success;
}

/// SVC 0x74 - Unmap Process Code Memory
pub fn svcUnmapProcessCodeMemory(kernel_ctx: *KernelContext, process_handle: u32, dst_address: u64, src_address: u64, size: u64) Result {
    // Validate alignment
    if (dst_address & 0xFFF != 0 or src_address & 0xFFF != 0) {
        return .invalid_address;
    }

    // Validate size
    if (size == 0 or size & 0xFFF != 0) {
        return .invalid_size;
    }

    // Validate process exists
    const process = kernel_ctx.getProcess(process_handle) orelse {
        return .invalid_handle;
    };

    // Unmap code memory
    _ = process;

    std.debug.print("SVC: UnmapProcessCodeMemory(handle=0x{X}, dst=0x{X}, src=0x{X}, size=0x{X})\n", .{ process_handle, dst_address, src_address, size });
    return .success;
}

/// SVC 0x72 - Set Process Memory Permission (for debuggers)
/// process_handle: Handle to process
/// address: Virtual address
/// size: Size in bytes
/// permission: New memory permission
pub fn svcSetProcessMemoryPermission(kernel_ctx: *KernelContext, process_handle: u32, address: u64, size: u64, permission: u32) Result {
    // Validate alignment
    if (address & 0xFFF != 0) {
        return .invalid_address;
    }

    // Validate size
    if (size == 0 or size & 0xFFF != 0) {
        return .invalid_size;
    }

    // Validate process exists
    const process = kernel_ctx.getProcess(process_handle) orelse {
        return .invalid_handle;
    };

    // Change memory permissions (used by debuggers)
    // Permission bits: R=1, W=2, X=4
    _ = process;

    std.debug.print("SVC: SetProcessMemoryPermission(handle=0x{X}, addr=0x{X}, size=0x{X}, perm={})\n", .{ process_handle, address, size, permission });
    return .success;
}

test "Process SVC validation" {
    // Test address alignment validation
    const result = svcMapProcessMemory(0, 0x1001, 0, 0x2000, 0x1000);
    try std.testing.expectEqual(Result.invalid_address, result);

    // Test size alignment validation
    const result2 = svcMapProcessMemory(0, 0x1000, 0, 0x2000, 0x1001);
    try std.testing.expectEqual(Result.invalid_size, result2);
}
