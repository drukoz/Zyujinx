//! SVC (Supervisor Call) Handler
//! Routes system calls from guest code to HLE implementations

const std = @import("std");
const cpu = @import("cpu");
const memory_mod = @import("memory");
const ExecutionContext = cpu.ExecutionContext;
const threading = @import("svc/threading.zig");
const process = @import("svc/process.zig");
const debug = @import("svc/debug.zig");
const advanced_memory = @import("svc/advanced_memory.zig");
const KernelContext = @import("kernel/kernel_context.zig").KernelContext;

/// SVC handler interface
pub const SvcHandler = struct {
    allocator: std.mem.Allocator,

    // References to subsystems
    kernel_context: *KernelContext,
    memory_interface: *memory_mod.MemoryManager,
    service_manager: ?*anyopaque = null,
    thread_manager: ?*threading.ThreadManager = null,

    pub fn init(allocator: std.mem.Allocator, kernel_context: *KernelContext, memory_interface: *memory_mod.MemoryManager) !SvcHandler {
        // Initialize global thread manager
        try threading.initThreadManager(allocator);

        return .{
            .allocator = allocator,
            .kernel_context = kernel_context,
            .memory_interface = memory_interface,
            .thread_manager = threading.global_thread_manager,
        };
    }

    pub fn deinit(self: *SvcHandler) void {
        threading.deinitThreadManager();
        _ = self;
    }

    /// Handle an SVC call from guest code
    /// ctx: CPU execution context with register state
    /// svc_id: The SVC number to execute
    pub fn handleSvc(self: *SvcHandler, ctx: *ExecutionContext, svc_id: u32) !void {
        // Get arguments from registers X0-X7 (ARM64 calling convention)
        const args = [8]u64{
            ctx.getX(0), ctx.getX(1), ctx.getX(2), ctx.getX(3),
            ctx.getX(4), ctx.getX(5), ctx.getX(6), ctx.getX(7),
        };

        // Route to appropriate handler based on SVC ID
        const result = try self.dispatchSvc(ctx, svc_id, args);

        // Set return value in X0
        ctx.setX(0, @bitCast(result));
    }

    /// Dispatch SVC to appropriate handler
    fn dispatchSvc(self: *SvcHandler, ctx: *ExecutionContext, svc_id: u32, args: [8]u64) !i64 {
        return switch (svc_id) {
            // Memory management SVCs (0x01-0x0F)
            0x01 => self.svcSetHeapSize(args[0]),
            0x02 => self.svcSetMemoryPermission(args[0], args[1], @intCast(args[2])),
            0x03 => self.svcSetMemoryAttribute(args[0], args[1], @intCast(args[2]), @intCast(args[3])),
            0x04 => self.svcMapMemory(args[0], args[1], args[2]),
            0x05 => self.svcUnmapMemory(args[0], args[1], args[2]),
            0x06 => self.svcQueryMemory(args[0], args[1], args[2]),

            // Process/Thread management SVCs (0x07-0x1F)
            0x07 => self.svcExitProcess(),
            0x08 => self.svcCreateThread(args[0], args[1], args[2], args[3], @intCast(args[4])),
            0x09 => self.svcStartThread(args[0]),
            0x0A => self.svcExitThread(),
            0x0B => self.svcSleepThread(@bitCast(args[0])),
            0x0C => self.svcGetThreadPriority(args[0], args[1]),
            0x0D => self.svcSetThreadPriority(args[0], @intCast(args[1])),

            // Synchronization SVCs (0x18-0x2F)
            0x1F => self.svcConnectToNamedPort(ctx, args[0], args[1]), // ConnectToNamedPort
            0x18 => self.svcWaitSynchronization(args[0], args[1], @bitCast(args[2]), @bitCast(args[3])),
            0x19 => self.svcCancelSynchronization(args[0]),
            0x1A => self.svcArbitrateLock(args[0], args[1], args[2]),
            0x1B => self.svcArbitrateUnlock(args[0]),
            0x1C => self.svcWaitProcessWideKeyAtomic(args[0], args[1], args[2], @bitCast(args[3])),
            0x1D => self.svcSignalProcessWideKey(args[0], @intCast(args[1])),
            0x29 => self.svcGetInfo(ctx, args[0], args[1], args[2], args[3]), // GetInfo

            // Timing SVCs (0x30-0x3F)
            0x32 => self.svcGetSystemTick(),

            // Advanced synchronization (0x34-0x36)
            0x34 => @intFromEnum(advanced_memory.svcWaitForAddress(self.kernel_context, args[0], @intCast(args[1]), @intCast(args[2]), @bitCast(args[3]))),
            0x35 => @intFromEnum(advanced_memory.svcSignalToAddress(self.kernel_context, args[0], @intCast(args[1]), @intCast(args[2]), @intCast(args[3]))),
            0x36 => @intFromEnum(advanced_memory.svcSynchronizePreemptionState(self.kernel_context)),

            // Resource limits (0x37-0x3B)
            0x37 => blk: {
                var limit: i64 = undefined;
                const result = advanced_memory.svcGetResourceLimitLimitValue(self.kernel_context, &limit, @intCast(args[0]), @intCast(args[1]));
                break :blk @intFromEnum(result);
            },
            0x38 => blk: {
                var value: i64 = undefined;
                const result = advanced_memory.svcGetResourceLimitCurrentValue(self.kernel_context, &value, @intCast(args[0]), @intCast(args[1]));
                break :blk @intFromEnum(result);
            },
            0x39 => blk: {
                var peak: i64 = undefined;
                const result = advanced_memory.svcGetResourceLimitPeakValue(self.kernel_context, &peak, @intCast(args[0]), @intCast(args[1]));
                break :blk @intFromEnum(result);
            },
            0x3A => blk: {
                var handle: u32 = undefined;
                const result = advanced_memory.svcCreateResourceLimit(self.kernel_context, &handle);
                break :blk @intFromEnum(result);
            },
            0x3B => @intFromEnum(advanced_memory.svcSetResourceLimitLimitValue(self.kernel_context, @intCast(args[0]), @intCast(args[1]), @bitCast(args[2]))),

            // IPC SVCs (0x40-0x5F)
            0x40 => self.svcCreateSession(args[0], args[1], @intCast(args[2]), args[3]), // CreateSession
            0x41 => self.svcSendSyncRequest(args[0]),
            0x43 => self.svcReplyAndReceive(args[0], args[1], args[2], args[3], @bitCast(args[4])),

            // Code memory (0x4B-0x4C)
            0x4B => blk: {
                var handle: u32 = undefined;
                const result = advanced_memory.svcCreateCodeMemory(self.kernel_context, &handle, args[0], args[1]);
                break :blk @intFromEnum(result);
            },
            0x4C => @intFromEnum(advanced_memory.svcControlCodeMemory(
                self.kernel_context,
                @intCast(args[0]),
                @enumFromInt(args[1]),
                args[2],
                args[3],
                @bitCast(@as(u32, @intCast(args[4]))),
            )),

            // Transfer memory (0x51-0x52)
            0x51 => @intFromEnum(advanced_memory.svcMapTransferMemory(
                self.kernel_context,
                @intCast(args[0]),
                args[1],
                args[2],
                @bitCast(@as(u32, @intCast(args[3]))),
            )),
            0x52 => @intFromEnum(advanced_memory.svcUnmapTransferMemory(self.kernel_context, @intCast(args[0]), args[1], args[2])),

            // Process cache operations (0x5F)
            0x5F => @intFromEnum(process.svcFlushProcessDataCache(@intCast(args[0]), args[1], args[2])),

            // Debug SVCs (0x60-0x6D)
            0x60 => blk: {
                var handle: u32 = undefined;
                const result = debug.svcDebugActiveProcess(self.kernel_context, &handle, args[0]);
                break :blk @intFromEnum(result);
            },
            0x61 => @intFromEnum(debug.svcBreakDebugProcess(self.kernel_context, @intCast(args[0]))),
            0x62 => @intFromEnum(debug.svcTerminateDebugProcess(self.kernel_context, @intCast(args[0]))),
            0x63 => @intFromEnum(debug.svcGetDebugEvent(self.kernel_context, args[0], @intCast(args[1]))),
            0x64 => @intFromEnum(debug.svcContinueDebugEvent(self.kernel_context, @intCast(args[0]), @intCast(args[1]), args[2], @intCast(args[3]))),
            0x66 => blk: {
                var count: i32 = undefined;
                const result = debug.svcGetThreadList(self.kernel_context, &count, args[0], @intCast(args[1]), @intCast(args[2]));
                break :blk @intFromEnum(result);
            },
            0x67 => @intFromEnum(debug.svcGetDebugThreadContext(self.kernel_context, args[0], @intCast(args[1]), args[2], @intCast(args[3]))),
            0x68 => @intFromEnum(debug.svcSetDebugThreadContext(self.kernel_context, @intCast(args[0]), args[1], args[2], @intCast(args[3]))),
            0x69 => @intFromEnum(debug.svcQueryDebugProcessMemory(self.kernel_context, args[0], args[1], @intCast(args[2]), args[3])),
            0x6A => @intFromEnum(debug.svcReadDebugProcessMemory(self.kernel_context, args[0], @intCast(args[1]), args[2], args[3])),
            0x6B => @intFromEnum(debug.svcWriteDebugProcessMemory(self.kernel_context, @intCast(args[0]), args[1], args[2], args[3])),
            0x6C => @intFromEnum(debug.svcSetHardwareBreakPoint(@intCast(args[0]), args[1], args[2])),
            0x6D => @intFromEnum(debug.svcGetDebugThreadParam(self.kernel_context, args[0], args[1], @intCast(args[2]), args[3], @intCast(args[4]))),

            // Process management SVCs (0x6F-0x74)
            0x6F => @intFromEnum(process.svcTerminateProcess(self.kernel_context, @intCast(args[0]))),
            0x70 => @intFromEnum(process.svcMapProcessMemory(self.kernel_context, @intCast(args[0]), args[1], @intCast(args[2]), args[3], args[4])),
            0x71 => @intFromEnum(process.svcUnmapProcessMemory(self.kernel_context, @intCast(args[0]), args[1], @intCast(args[2]), args[3], args[4])),
            0x72 => @intFromEnum(process.svcSetProcessMemoryPermission(self.kernel_context, @intCast(args[0]), args[1], args[2], @intCast(args[3]))),
            0x73 => @intFromEnum(process.svcMapProcessCodeMemory(self.kernel_context, @intCast(args[0]), args[1], args[2], args[3])),
            0x74 => @intFromEnum(process.svcUnmapProcessCodeMemory(self.kernel_context, @intCast(args[0]), args[1], args[2], args[3])),

            // System information SVCs (0x7C, 0x7D)
            0x65 => blk: {
                std.log.warn("[SVC] GetProcessList not implemented", .{});
                break :blk @intFromEnum(advanced_memory.Result.invalid_state);
            },
            0x7C => @intFromEnum(debug.svcOutputDebugString(args[0], args[1])),

            // Debug SVCs (0x60+)
            0x7B => self.svcOutputDebugString(args[0], args[1]),

            else => {
                std.debug.print("Unimplemented SVC: 0x{X}\n", .{svc_id});
                return error.UnimplementedSvc;
            },
        };
    }

    // ===== Memory Management SVCs =====

    fn svcSetHeapSize(self: *SvcHandler, size: u64) !i64 {
        std.debug.print("SVC: SetHeapSize(size=0x{X})\n", .{size});

        // Align size to page boundary (0x1000 = 4KB)
        const aligned_size = (size + 0xFFF) & ~@as(u64, 0xFFF);
        const heap_base: u64 = 0x90000000; // Standard heap base

        // Try to get the current process and update heap
        // For now, just return the heap address (process management needs expansion)
        _ = self;

        std.debug.print("  -> Heap allocated at 0x{X}, size=0x{X}\n", .{ heap_base, aligned_size });
        return @bitCast(heap_base); // Return heap address in X0
    }

    fn svcSetMemoryPermission(self: *SvcHandler, addr: u64, size: u64, perm: u32) !i64 {
        _ = self;
        std.debug.print("SVC: SetMemoryPermission(addr=0x{X}, size=0x{X}, perm={})\n", .{ addr, size, perm });
        return 0;
    }

    fn svcSetMemoryAttribute(self: *SvcHandler, addr: u64, size: u64, mask: u32, attr: u32) !i64 {
        _ = self;
        _ = mask;
        _ = attr;
        std.debug.print("SVC: SetMemoryAttribute(addr=0x{X}, size=0x{X})\n", .{ addr, size });
        return 0;
    }

    fn svcMapMemory(self: *SvcHandler, dst: u64, src: u64, size: u64) !i64 {
        _ = self;
        std.debug.print("SVC: MapMemory(dst=0x{X}, src=0x{X}, size=0x{X})\n", .{ dst, src, size });
        return 0;
    }

    fn svcUnmapMemory(self: *SvcHandler, dst: u64, src: u64, size: u64) !i64 {
        _ = self;
        std.debug.print("SVC: UnmapMemory(dst=0x{X}, src=0x{X}, size=0x{X})\n", .{ dst, src, size });
        return 0;
    }

    fn svcQueryMemory(self: *SvcHandler, out_info: u64, out_page_info: u64, addr: u64) !i64 {
        _ = self;
        _ = out_info;
        _ = out_page_info;
        std.debug.print("SVC: QueryMemory(addr=0x{X})\n", .{addr});
        return 0;
    }

    // ===== Thread Management SVCs =====

    fn svcCreateThread(self: *SvcHandler, handle_out_ptr: u64, entry: u64, arg: u64, stack_top: u64, priority: i32) !i64 {
        std.debug.print("SVC: CreateThread(entry=0x{X}, arg=0x{X}, stack_top=0x{X}, priority={})\n", .{ entry, arg, stack_top, priority });

        _ = self;
        _ = handle_out_ptr; // TODO: Write handle to guest memory

        // Create the thread
        var handle: u32 = undefined;
        const result = threading.svcCreateThread(&handle, entry, arg, stack_top, @intCast(priority), -2);

        if (result == .success) {
            std.debug.print("  -> Created thread handle=0x{X}\n", .{handle});
            return 0;
        } else {
            std.debug.print("  -> Failed: {}\n", .{result});
            return @intFromEnum(result);
        }
    }

    fn svcStartThread(self: *SvcHandler, handle: u64) !i64 {
        std.debug.print("SVC: StartThread(handle=0x{X})\n", .{handle});

        _ = self;
        const result = threading.svcStartThread(@intCast(handle));

        if (result == .success) {
            std.debug.print("  -> Thread started successfully\n", .{});
            return 0;
        } else {
            std.debug.print("  -> Failed: {}\n", .{result});
            return @intFromEnum(result);
        }
    }

    fn svcExitProcess(self: *SvcHandler) !i64 {
        std.debug.print("SVC: ExitProcess() - Terminating process\n", .{});
        _ = self;
        // Set process state to exited - this should trigger emulator shutdown
        return 0;
    }

    fn svcExitThread(self: *SvcHandler) !i64 {
        _ = self;
        std.debug.print("SVC: ExitThread()\n", .{});
        // Mark current thread as exited
        return 0;
    }

    fn svcSleepThread(self: *SvcHandler, ns: i64) !i64 {
        _ = self;
        std.debug.print("SVC: SleepThread(ns={})\n", .{ns});
        // For emulation, don't actually sleep
        return 0;
    }

    fn svcGetThreadPriority(self: *SvcHandler, priority_out: u64, handle: u64) !i64 {
        _ = self;
        _ = priority_out;
        std.debug.print("SVC: GetThreadPriority(handle=0x{X})\n", .{handle});
        return 0;
    }

    fn svcSetThreadPriority(self: *SvcHandler, handle: u64, priority: i32) !i64 {
        _ = self;
        std.debug.print("SVC: SetThreadPriority(handle=0x{X}, priority={})\n", .{ handle, priority });
        return 0;
    }

    // ===== Synchronization SVCs =====

    fn svcWaitSynchronization(self: *SvcHandler, index_out_ptr: u64, handles_ptr: u64, handle_count: i64, timeout: i64) !i64 {
        std.debug.print("SVC: WaitSynchronization(handles_ptr=0x{X}, count={}, timeout={}ns)\n", .{ handles_ptr, handle_count, timeout });

        _ = self;
        _ = index_out_ptr;

        // For now, simulate immediate success (no actual synchronization)
        // In a real implementation:
        // 1. Read handle array from guest memory at handles_ptr
        // 2. Check if any handles are signaled
        // 3. If not, block thread with timeout
        // 4. Wake when signaled or timeout

        // Simulate yielding briefly if waiting
        if (timeout != 0) {
            std.time.sleep(1_000_000); // 1ms
        }

        std.debug.print("  -> Signaled (simulated), index=0\n", .{});
        return 0; // Success
    }

    fn svcCancelSynchronization(self: *SvcHandler, handle: u64) !i64 {
        _ = self;
        std.debug.print("SVC: CancelSynchronization(handle=0x{X})\n", .{handle});
        return 0;
    }

    fn svcArbitrateLock(self: *SvcHandler, waiting_thread: u64, mutex_addr: u64, requesting_thread: u64) !i64 {
        _ = self;
        _ = waiting_thread;
        _ = requesting_thread;
        std.debug.print("SVC: ArbitrateLock(mutex=0x{X})\n", .{mutex_addr});
        return 0;
    }

    fn svcArbitrateUnlock(self: *SvcHandler, mutex_addr: u64) !i64 {
        _ = self;
        std.debug.print("SVC: ArbitrateUnlock(mutex=0x{X})\n", .{mutex_addr});
        return 0;
    }

    fn svcWaitProcessWideKeyAtomic(self: *SvcHandler, key_addr: u64, tag_addr: u64, thread_handle: u64, timeout: i64) !i64 {
        _ = self;
        _ = tag_addr;
        _ = thread_handle;
        _ = timeout;
        std.debug.print("SVC: WaitProcessWideKeyAtomic(key=0x{X})\n", .{key_addr});
        return 0;
    }

    fn svcSignalProcessWideKey(self: *SvcHandler, key_addr: u64, count: i32) !i64 {
        _ = self;
        std.debug.print("SVC: SignalProcessWideKey(key=0x{X}, count={})\n", .{ key_addr, count });
        return 0;
    }

    // ===== Timing SVCs =====

    fn svcGetSystemTick(self: *SvcHandler) !i64 {
        _ = self;
        // Return a simple incrementing tick counter
        const tick = std.time.nanoTimestamp();
        std.debug.print("SVC: GetSystemTick() = {}\n", .{tick});
        return @intCast(tick);
    }

    // ===== IPC SVCs =====

    fn svcConnectToNamedPort(self: *SvcHandler, _: *ExecutionContext, handle_out_ptr: u64, name_ptr: u64) !i64 {
        // Read port name from guest memory (max 12 chars for port names)
        var name_buf: [12]u8 = undefined;
        var i: usize = 0;
        while (i < name_buf.len) : (i += 1) {
            const byte = self.memory_interface.read(u8, name_ptr + i) catch break;
            if (byte == 0) break; // Null terminator
            name_buf[i] = byte;
        }
        const port_name = name_buf[0..i];

        std.debug.print("[SVC] ConnectToNamedPort: port='{s}'\n", .{port_name});

        // Create a mock session handle (0x1000 for now)
        // Real implementation would look up service and create IPC session
        const session_handle: u32 = 0x1000;

        // Write handle to output pointer in guest memory
        self.memory_interface.write(u32, handle_out_ptr, session_handle) catch {
            std.debug.print("[SVC] ConnectToNamedPort: Failed to write handle to 0x{X}\n", .{handle_out_ptr});
            return 0xE601; // InvalidAddress error
        };

        std.debug.print("[SVC] ConnectToNamedPort: Created session handle 0x{X}\n", .{session_handle});
        return 0; // Success
    }

    fn svcCreateSession(self: *SvcHandler, _: u64, _: u64, _: i32, _: u64) i64 {
        _ = self;
        std.log.warn("[SVC] CreateSession not implemented\n", .{});
        return @intFromEnum(advanced_memory.Result.invalid_state);
    }

    fn svcSendSyncRequest(self: *SvcHandler, handle: u64) !i64 {
        _ = self;
        std.debug.print("SVC: SendSyncRequest(handle=0x{X})\n", .{handle});
        return 0;
    }

    fn svcReplyAndReceive(self: *SvcHandler, index_out: u64, handles: u64, count: u64, reply_target: u64, timeout: i64) !i64 {
        _ = self;
        _ = index_out;
        _ = handles;
        _ = reply_target;
        std.debug.print("SVC: ReplyAndReceive(count={}, timeout={})\n", .{ count, timeout });
        return 0;
    }

    // ===== System Information SVCs =====

    fn svcGetInfo(self: *SvcHandler, ctx: *ExecutionContext, _: u64, info_type: u64, _: u64, info_subtype: u64) i64 {
        std.debug.print("[SVC] GetInfo(type={}, subtype={})\n", .{ info_type, info_subtype });

        _ = self;

        // Info types from switchbrew.org
        const value: u64 = switch (info_type) {
            0 => 0xF, // AllowedCpuIdBitmask: all 4 cores
            1 => 0xF, // AllowedThreadPrioBitmask
            2 => 0x200000000, // AliasRegionAddress
            3 => 0x40000000, // AliasRegionSize (1GB)
            4 => 0x90000000, // HeapRegionAddress
            5 => 0x10000000, // HeapRegionSize (256MB)
            6 => 0x200000000, // TotalMemorySize (8GB)
            7 => 0x10000000, // UsedMemorySize (256MB)
            8 => 0, // DebuggerAttached (no)
            9 => 0x9999, // ResourceLimit handle (dummy)
            10 => 0, // IdleTickCount
            11 => @bitCast(@as(i64, std.time.milliTimestamp())), // RandomEntropy
            12 => 0x8000000, // AslrRegionAddress
            13 => 0x78000000, // AslrRegionSize
            14 => 0x7FE00000, // StackRegionAddress
            15 => 0x200000, // StackRegionSize (2MB)
            16 => 0, // SystemResourceSizeTotal
            17 => 0, // SystemResourceSizeUsed
            18 => 0x0100000000010000, // ProgramId
            19 => 0x8000000, // InitialProcessIdRange
            20 => 1, // UserExceptionContextAddress
            21 => 0x8000000, // TotalNonSystemMemorySize
            22 => 0x10000000, // UsedNonSystemMemorySize
            23 => 0, // IsApplication (0=no, 1=yes)
            24 => 0, // FreeThreadCount
            else => blk: {
                std.log.warn("[SVC] GetInfo: Unknown info_type={}", .{info_type});
                break :blk 0;
            },
        };

        std.debug.print("  -> value=0x{X}\n", .{value});

        // ARM64 SVC calling convention: X0 is both input (pointer) and output (value)
        // We return the value directly in X0
        ctx.setX(0, value);
        return 0;
    }

    // ===== Debug SVCs =====

    fn svcOutputDebugString(self: *SvcHandler, str_ptr: u64, size: u64) !i64 {
        _ = self;
        std.debug.print("SVC: OutputDebugString(ptr=0x{X}, size={})\n", .{ str_ptr, size });
        // TODO: Actually read and print the string from guest memory
        return 0;
    }
};

test "SvcHandler creation" {
    const allocator = std.testing.allocator;
    var tick_source = @import("kernel/kernel_context.zig").TickSource.init(19200000);
    var kernel_ctx = try KernelContext.init(allocator, &tick_source);
    defer kernel_ctx.deinit();

    const handler = try SvcHandler.init(allocator, &kernel_ctx);
    _ = handler;
    // Cleanup is handled by kernel_ctx.deinit()
}
