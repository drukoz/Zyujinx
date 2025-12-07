//! Execution context for CPU thread register state and control
//! Equivalent to IExecutionContext in Ryujinx.Cpu

const std = @import("std");
const state = @import("jit/state.zig");
const CpuContext = state.CpuContext;

/// Exception callback function types
pub const ExceptionCallbackNoArgs = *const fn (ctx: *ExecutionContext) void;
pub const ExceptionCallback = *const fn (ctx: *ExecutionContext, address: u64, imm: i32) void;

/// Handlers for various CPU exceptions
pub const ExceptionCallbacks = struct {
    /// Handler for CPU interrupts triggered via requestInterrupt()
    interrupt_callback: ?ExceptionCallbackNoArgs = null,
    /// Handler for CPU software interrupts (ARM BRK instruction)
    break_callback: ?ExceptionCallback = null,
    /// Handler for single-step debugging
    step_callback: ?ExceptionCallbackNoArgs = null,
    /// Handler for supervisor calls (ARM SVC instruction)
    supervisor_callback: ?ExceptionCallback = null,
    /// Handler for undefined ARM instructions
    undefined_callback: ?ExceptionCallback = null,
};

/// CPU execution context - stores thread CPU register state
pub const ExecutionContext = struct {
    /// Allocator for dynamic allocations
    allocator: std.mem.Allocator,

    /// CPU register state
    cpu_state: CpuContext,

    /// Exception callbacks
    callbacks: ExceptionCallbacks,

    /// Thread UID
    thread_uid: u64,

    /// Running flag - indicates if CPU is still executing
    running: std.atomic.Value(bool),

    /// Interrupt requested flag
    interrupt_requested: std.atomic.Value(bool),

    /// Debug step requested flag
    debug_step_requested: std.atomic.Value(bool),

    /// Debug PC (only valid when stopped for debugging)
    debug_pc: u64,

    const Self = @This();

    /// Initialize a new execution context
    pub fn init(allocator: std.mem.Allocator, callbacks: ExceptionCallbacks) !*Self {
        const ctx = try allocator.create(Self);
        ctx.* = .{
            .allocator = allocator,
            .cpu_state = CpuContext.init(),
            .callbacks = callbacks,
            .thread_uid = 0,
            .running = std.atomic.Value(bool).init(false),
            .interrupt_requested = std.atomic.Value(bool).init(false),
            .debug_step_requested = std.atomic.Value(bool).init(false),
            .debug_pc = 0,
        };
        return ctx;
    }

    /// Cleanup and free execution context
    pub fn deinit(self: *Self) void {
        self.allocator.destroy(self);
    }

    // ======== Register Access ========

    /// Get current program counter
    pub fn getPc(self: *const Self) u64 {
        return self.cpu_state.pc;
    }

    /// Set program counter
    pub fn setPc(self: *Self, value: u64) void {
        self.cpu_state.pc = value;
    }

    /// Get stack pointer
    pub fn getStackPointer(self: *const Self) u64 {
        return self.cpu_state.sp;
    }

    /// Set stack pointer
    pub fn setStackPointer(self: *Self, value: u64) void {
        self.cpu_state.sp = value;
    }

    /// Get thread ID register (EL0)
    pub fn getTpidrEl0(self: *const Self) i64 {
        return @bitCast(self.cpu_state.tpidr_el0);
    }

    /// Set thread ID register (EL0)
    pub fn setTpidrEl0(self: *Self, value: i64) void {
        self.cpu_state.tpidr_el0 = @bitCast(value);
    }

    /// Get thread ID register (read-only, EL0)
    pub fn getTpidrroEl0(self: *const Self) i64 {
        return @bitCast(self.cpu_state.tpidrro_el0);
    }

    /// Set thread ID register (read-only, EL0)
    pub fn setTpidrroEl0(self: *Self, value: i64) void {
        self.cpu_state.tpidrro_el0 = @bitCast(value);
    }

    /// Get processor state register
    pub fn getPstate(self: *const Self) u32 {
        return @truncate(self.cpu_state.pstate);
    }

    /// Set processor state register
    pub fn setPstate(self: *Self, value: u32) void {
        self.cpu_state.pstate = value;
    }

    /// Get floating-point control register
    pub fn getFpcr(self: *const Self) u32 {
        return self.cpu_state.fpcr;
    }

    /// Set floating-point control register
    pub fn setFpcr(self: *Self, value: u32) void {
        // FPCR mask: 0x07C09F00 (from ARMeilleure FPCR.Mask)
        // Covers: Ahp(26), Dn(25), Fz(24), RMode(23:22), Ide(15), Ixe(12), Ufe(11), Ofe(10), Dze(9), Ioe(8)
        const fpcr_mask: u32 = 0x07C09F00;
        self.cpu_state.fpcr = value & fpcr_mask;
    }

    /// Get floating-point status register
    pub fn getFpsr(self: *const Self) u32 {
        return self.cpu_state.fpsr;
    }

    /// Set floating-point status register
    pub fn setFpsr(self: *Self, value: u32) void {
        // FPSR mask: 0x0800009F (from ARMeilleure FPSR.Mask)
        // Covers: Qc(27), Idc(7), Ixc(4), Ufc(3), Ofc(2), Dzc(1), Ioc(0)
        const fpsr_mask: u32 = 0x0800009F;
        self.cpu_state.fpsr = value & fpsr_mask;
    }

    /// Check if running in AArch32 mode
    pub fn isAarch32(self: *const Self) bool {
        return self.cpu_state.mode != .aarch64;
    }

    /// Set execution mode
    pub fn setAarch32(self: *Self, is_aarch32: bool) void {
        self.cpu_state.mode = if (is_aarch32) .aarch32 else .aarch64;
    }

    /// Get general-purpose register X (index 0-31, where 31 is SP)
    pub fn getX(self: *const Self, index: u5) u64 {
        return self.cpu_state.getX(index);
    }

    /// Set general-purpose register X (index 0-31, where 31 is SP)
    pub fn setX(self: *Self, index: u5, value: u64) void {
        self.cpu_state.setX(index, value);
    }

    /// Get SIMD/FP register V (index 0-31)
    pub fn getV(self: *const Self, index: u5) u128 {
        return self.cpu_state.v[index];
    }

    /// Set SIMD/FP register V (index 0-31)
    pub fn setV(self: *Self, index: u5, value: u128) void {
        self.cpu_state.v[index] = value;
    }

    // ======== Execution Control ========

    /// Check if CPU is still running
    pub fn isRunning(self: *const Self) bool {
        return self.running.load(.acquire);
    }

    /// Request the thread to pause and call interrupt callback
    pub fn requestInterrupt(self: *Self) void {
        self.interrupt_requested.store(true, .release);
    }

    /// Request the thread to stop running guest code
    pub fn stopRunning(self: *Self) void {
        self.running.store(false, .release);
    }

    /// Request single-step debugging
    pub fn requestDebugStep(self: *Self) void {
        self.debug_step_requested.store(true, .release);
        self.interrupt_requested.store(true, .release);
    }

    /// Clear interrupt request
    pub fn clearInterrupt(self: *Self) void {
        self.interrupt_requested.store(false, .release);
    }

    /// Check if interrupt is requested
    pub fn isInterruptRequested(self: *const Self) bool {
        return self.interrupt_requested.load(.acquire);
    }

    /// Check if debug step is requested
    pub fn isDebugStepRequested(self: *const Self) bool {
        return self.debug_step_requested.load(.acquire);
    }

    /// Clear debug step request
    pub fn clearDebugStep(self: *Self) void {
        self.debug_step_requested.store(false, .release);
    }

    /// Begin execution
    pub fn beginExecution(self: *Self) void {
        self.running.store(true, .release);
    }

    // ======== Exception Handling ========

    /// Invoke interrupt callback if set
    pub fn handleInterrupt(self: *Self) void {
        if (self.callbacks.interrupt_callback) |callback| {
            callback(self);
        }
        self.clearInterrupt();
    }

    /// Invoke break callback if set
    pub fn handleBreak(self: *Self, address: u64, imm: i32) void {
        if (self.callbacks.break_callback) |callback| {
            callback(self, address, imm);
        }
    }

    /// Invoke step callback if set
    pub fn handleStep(self: *Self) void {
        if (self.callbacks.step_callback) |callback| {
            callback(self);
        }
        self.clearDebugStep();
    }

    /// Invoke supervisor call callback if set
    pub fn handleSvc(self: *Self, address: u64, imm: i32) void {
        if (self.callbacks.supervisor_callback) |callback| {
            callback(self, address, imm);
        }
    }

    /// Invoke undefined instruction callback if set
    pub fn handleUndefined(self: *Self, address: u64, instruction: i32) void {
        if (self.callbacks.undefined_callback) |callback| {
            callback(self, address, instruction);
        }
    }
};

test "ExecutionContext creation" {
    const allocator = std.testing.allocator;

    const callbacks = ExceptionCallbacks{};
    const ctx = try ExecutionContext.init(allocator, callbacks);
    defer ctx.deinit();

    try std.testing.expectEqual(@as(u64, 0), ctx.getPc());
    try std.testing.expect(!ctx.isRunning());
    try std.testing.expect(!ctx.isAarch32());
}

test "ExecutionContext register access" {
    const allocator = std.testing.allocator;

    const callbacks = ExceptionCallbacks{};
    const ctx = try ExecutionContext.init(allocator, callbacks);
    defer ctx.deinit();

    ctx.setX(10, 0xDEADBEEF);
    try std.testing.expectEqual(@as(u64, 0xDEADBEEF), ctx.getX(10));

    ctx.setPc(0x80000000);
    try std.testing.expectEqual(@as(u64, 0x80000000), ctx.getPc());
}

test "ExecutionContext control flow" {
    const allocator = std.testing.allocator;

    const callbacks = ExceptionCallbacks{};
    const ctx = try ExecutionContext.init(allocator, callbacks);
    defer ctx.deinit();

    ctx.beginExecution();
    try std.testing.expect(ctx.isRunning());

    ctx.requestInterrupt();
    try std.testing.expect(ctx.isInterruptRequested());

    ctx.stopRunning();
    try std.testing.expect(!ctx.isRunning());
}

test "ExecutionContext FPCR/FPSR" {
    const allocator = std.testing.allocator;

    const callbacks = ExceptionCallbacks{};
    const ctx = try ExecutionContext.init(allocator, callbacks);
    defer ctx.deinit();

    // Test FPCR with valid bits
    ctx.setFpcr(0xFFFFFFFF);
    // Should be masked to 0x07C09F00
    try std.testing.expectEqual(@as(u32, 0x07C09F00), ctx.getFpcr());

    // Test FPSR with valid bits
    ctx.setFpsr(0xFFFFFFFF);
    // Should be masked to 0x0800009F
    try std.testing.expectEqual(@as(u32, 0x0800009F), ctx.getFpsr());

    // Test setting specific values
    ctx.setFpcr(0x01000000); // Set Fz bit (bit 24)
    try std.testing.expectEqual(@as(u32, 0x01000000), ctx.getFpcr());

    ctx.setFpsr(0x00000010); // Set Ixc bit (bit 4)
    try std.testing.expectEqual(@as(u32, 0x00000010), ctx.getFpsr());
}
