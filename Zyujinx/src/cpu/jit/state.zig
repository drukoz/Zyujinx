// state.zig - CPU state and execution context

const std = @import("std");

/// CPU execution mode
pub const ExecutionMode = enum(u8) {
    /// AArch64 (ARM64) mode
    aarch64,
    /// AArch32 (ARM32) mode
    aarch32,
    /// Thumb mode (16/32-bit ARM instructions)
    thumb,
};

/// Register size for operations
pub const RegisterSize = enum(u8) {
    int32,
    int64,
    simd64,
    simd128,

    pub fn getBitsCount(self: RegisterSize) u32 {
        return switch (self) {
            .int32 => 32,
            .int64 => 64,
            .simd64 => 64,
            .simd128 => 128,
        };
    }

    pub fn getBytesCount(self: RegisterSize) u32 {
        return self.getBitsCount() / 8;
    }
};

/// ARM condition codes
pub const ConditionCode = enum(u4) {
    eq = 0b0000, // Equal (Z==1)
    ne = 0b0001, // Not equal (Z==0)
    cs = 0b0010, // Carry set / unsigned higher or same (C==1)
    cc = 0b0011, // Carry clear / unsigned lower (C==0)
    mi = 0b0100, // Minus / negative (N==1)
    pl = 0b0101, // Plus / positive or zero (N==0)
    vs = 0b0110, // Overflow (V==1)
    vc = 0b0111, // No overflow (V==0)
    hi = 0b1000, // Unsigned higher (C==1 && Z==0)
    ls = 0b1001, // Unsigned lower or same (C==0 || Z==1)
    ge = 0b1010, // Signed greater or equal (N==V)
    lt = 0b1011, // Signed less than (N!=V)
    gt = 0b1100, // Signed greater than (Z==0 && N==V)
    le = 0b1101, // Signed less or equal (Z==1 || N!=V)
    al = 0b1110, // Always (unconditional)
    nv = 0b1111, // Never (reserved, acts as always)

    pub fn fromU4(value: u4) ConditionCode {
        return @enumFromInt(value);
    }
};

/// CPU register file (ARM64)
pub const CpuContext = struct {
    // General purpose registers (X0-X30)
    x: [31]u64,
    // Stack pointer
    sp: u64,
    // Program counter
    pc: u64,
    // PSTATE (processor state)
    pstate: u64,

    // SIMD/FP registers (V0-V31, 128-bit each)
    v: [32]u128,

    // System registers
    tpidr_el0: u64,
    tpidrro_el0: u64,
    ctr_el0: u64,
    dczid_el0: u64,

    // Floating-point control and status registers
    fpcr: u32, // Floating-Point Control Register
    fpsr: u32, // Floating-Point Status Register

    // Execution mode
    mode: ExecutionMode,

    /// Initialize a new CPU context
    pub fn init() CpuContext {
        return .{
            .x = [_]u64{0} ** 31,
            .sp = 0,
            .pc = 0,
            .pstate = 0,
            .v = [_]u128{0} ** 32,
            .tpidr_el0 = 0,
            .tpidrro_el0 = 0,
            .ctr_el0 = 0,
            .dczid_el0 = 0,
            .fpcr = 0,
            .fpsr = 0,
            .mode = .aarch64,
        };
    }

    /// Get a general purpose register value
    pub fn getX(self: *const CpuContext, reg: u5) u64 {
        if (reg == 31) return self.sp;
        return self.x[reg];
    }

    /// Set a general purpose register value
    pub fn setX(self: *CpuContext, reg: u5, value: u64) void {
        if (reg == 31) {
            self.sp = value;
        } else {
            self.x[reg] = value;
        }
    }

    /// Get a 32-bit general purpose register value
    pub fn getW(self: *const CpuContext, reg: u5) u32 {
        return @truncate(self.getX(reg));
    }

    /// Set a 32-bit general purpose register value
    pub fn setW(self: *CpuContext, reg: u5, value: u32) void {
        if (reg == 31) {
            self.sp = value;
        } else {
            self.x[reg] = value;
        }
    }

    /// Get NZCV flags from PSTATE
    pub fn getNZCV(self: *const CpuContext) u4 {
        return @truncate(self.pstate >> 28);
    }

    /// Set NZCV flags in PSTATE
    pub fn setNZCV(self: *CpuContext, nzcv: u4) void {
        self.pstate = (self.pstate & 0x0FFFFFFF) | (@as(u64, nzcv) << 28);
    }

    /// Check if negative flag is set
    pub fn isNegative(self: *const CpuContext) bool {
        return (self.pstate & (1 << 31)) != 0;
    }

    /// Check if zero flag is set
    pub fn isZero(self: *const CpuContext) bool {
        return (self.pstate & (1 << 30)) != 0;
    }

    /// Check if carry flag is set
    pub fn isCarry(self: *const CpuContext) bool {
        return (self.pstate & (1 << 29)) != 0;
    }

    /// Check if overflow flag is set
    pub fn isOverflow(self: *const CpuContext) bool {
        return (self.pstate & (1 << 28)) != 0;
    }

    /// Evaluate a condition code
    pub fn evaluateCondition(self: *const CpuContext, cond: ConditionCode) bool {
        return switch (cond) {
            .eq => self.isZero(),
            .ne => !self.isZero(),
            .cs => self.isCarry(),
            .cc => !self.isCarry(),
            .mi => self.isNegative(),
            .pl => !self.isNegative(),
            .vs => self.isOverflow(),
            .vc => !self.isOverflow(),
            .hi => self.isCarry() and !self.isZero(),
            .ls => !self.isCarry() or self.isZero(),
            .ge => self.isNegative() == self.isOverflow(),
            .lt => self.isNegative() != self.isOverflow(),
            .gt => !self.isZero() and (self.isNegative() == self.isOverflow()),
            .le => self.isZero() or (self.isNegative() != self.isOverflow()),
            .al, .nv => true,
        };
    }

    /// Get a single-precision floating-point register (32-bit)
    pub fn getS(self: *const CpuContext, reg: u5) f32 {
        const bits: u32 = @truncate(self.v[reg]);
        return @bitCast(bits);
    }

    /// Set a single-precision floating-point register (32-bit)
    pub fn setS(self: *CpuContext, reg: u5, value: f32) void {
        const bits: u32 = @bitCast(value);
        // Zero upper bits when writing single precision
        self.v[reg] = bits;
    }

    /// Get a double-precision floating-point register (64-bit)
    pub fn getD(self: *const CpuContext, reg: u5) f64 {
        const bits: u64 = @truncate(self.v[reg]);
        return @bitCast(bits);
    }

    /// Set a double-precision floating-point register (64-bit)
    pub fn setD(self: *CpuContext, reg: u5, value: f64) void {
        const bits: u64 = @bitCast(value);
        // Zero upper bits when writing double precision
        self.v[reg] = bits;
    }

    /// Get a full 128-bit SIMD/vector register
    pub fn getV(self: *const CpuContext, reg: u5) u128 {
        return self.v[reg];
    }

    /// Set a full 128-bit SIMD/vector register
    pub fn setV(self: *CpuContext, reg: u5, value: u128) void {
        self.v[reg] = value;
    }
};

test "CpuContext initialization" {
    const ctx = CpuContext.init();
    try std.testing.expectEqual(@as(u64, 0), ctx.pc);
    try std.testing.expectEqual(ExecutionMode.aarch64, ctx.mode);
}

test "CpuContext register access" {
    var ctx = CpuContext.init();

    ctx.setX(5, 0x123456789ABCDEF0);
    try std.testing.expectEqual(@as(u64, 0x123456789ABCDEF0), ctx.getX(5));

    ctx.setW(10, 0xDEADBEEF);
    try std.testing.expectEqual(@as(u32, 0xDEADBEEF), ctx.getW(10));
}

test "Condition code evaluation" {
    var ctx = CpuContext.init();

    // Set zero flag
    ctx.setNZCV(0b0100);
    try std.testing.expect(ctx.evaluateCondition(.eq));
    try std.testing.expect(!ctx.evaluateCondition(.ne));

    // Always condition
    try std.testing.expect(ctx.evaluateCondition(.al));
}
