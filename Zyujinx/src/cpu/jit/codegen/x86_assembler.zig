// x86_assembler.zig - x86-64 machine code assembler

const std = @import("std");

/// x86-64 general purpose registers
pub const Register = enum(u8) {
    rax = 0,
    rcx = 1,
    rdx = 2,
    rbx = 3,
    rsp = 4,
    rbp = 5,
    rsi = 6,
    rdi = 7,
    r8 = 8,
    r9 = 9,
    r10 = 10,
    r11 = 11,
    r12 = 12,
    r13 = 13,
    r14 = 14,
    r15 = 15,

    pub fn needsRex(self: Register) bool {
        return @intFromEnum(self) >= 8;
    }

    pub fn encoding(self: Register) u3 {
        return @truncate(@intFromEnum(self));
    }
};

/// x86-64 XMM registers (SIMD)
pub const XmmRegister = enum(u8) {
    xmm0 = 0,
    xmm1 = 1,
    xmm2 = 2,
    xmm3 = 3,
    xmm4 = 4,
    xmm5 = 5,
    xmm6 = 6,
    xmm7 = 7,
    xmm8 = 8,
    xmm9 = 9,
    xmm10 = 10,
    xmm11 = 11,
    xmm12 = 12,
    xmm13 = 13,
    xmm14 = 14,
    xmm15 = 15,

    pub fn encoding(self: XmmRegister) u3 {
        return @truncate(@intFromEnum(self));
    }
};

/// Operand size
pub const OperandSize = enum(u8) {
    byte = 8,
    word = 16,
    dword = 32,
    qword = 64,
};

/// REX prefix builder
pub const Rex = packed struct(u8) {
    b: bool = false, // Extension of ModR/M r/m, SIB base, or opcode reg
    x: bool = false, // Extension of SIB index
    r: bool = false, // Extension of ModR/M reg
    w: bool = false, // 64-bit operand size
    fixed: u4 = 0b0100, // REX prefix marker

    pub fn build(w: bool, r: bool, x: bool, b: bool) Rex {
        return .{ .w = w, .r = r, .x = x, .b = b };
    }

    pub fn toByte(self: Rex) u8 {
        return @bitCast(self);
    }
};

/// ModR/M byte
pub const ModRm = packed struct(u8) {
    rm: u3,
    reg: u3,
    mod: u2,

    pub fn build(mod: u2, reg: u3, rm: u3) ModRm {
        return .{ .mod = mod, .reg = reg, .rm = rm };
    }

    pub fn toByte(self: ModRm) u8 {
        return @bitCast(self);
    }
};

/// SIB (Scale-Index-Base) byte
pub const Sib = packed struct(u8) {
    base: u3,
    index: u3,
    scale: u2,

    pub fn build(scale: u2, index: u3, base: u3) Sib {
        return .{ .scale = scale, .index = index, .base = base };
    }

    pub fn toByte(self: Sib) u8 {
        return @bitCast(self);
    }
};

/// x86-64 Assembler
pub const X86Assembler = struct {
    code: std.ArrayList(u8),
    labels: std.AutoHashMap(u32, usize),
    relocations: std.ArrayList(Relocation),

    const Relocation = struct {
        offset: usize,
        label: u32,
        size: u8,
    };

    pub fn init(allocator: std.mem.Allocator) X86Assembler {
        return .{
            .code = std.ArrayList(u8).init(allocator),
            .labels = std.AutoHashMap(u32, usize).init(allocator),
            .relocations = std.ArrayList(Relocation).init(allocator),
        };
    }

    pub fn deinit(self: *X86Assembler) void {
        self.code.deinit();
        self.labels.deinit();
        self.relocations.deinit();
    }

    /// Get current code position
    pub fn getPosition(self: *X86Assembler) usize {
        return self.code.items.len;
    }

    /// Mark a label at current position
    pub fn markLabel(self: *X86Assembler, label: u32) !void {
        try self.labels.put(label, self.getPosition());
    }

    /// Emit a single byte
    fn emit(self: *X86Assembler, byte: u8) !void {
        try self.code.append(byte);
    }

    /// Emit multiple bytes
    fn emitBytes(self: *X86Assembler, bytes: []const u8) !void {
        try self.code.appendSlice(bytes);
    }

    /// Emit REX prefix if needed
    fn emitRex(self: *X86Assembler, w: bool, r: bool, x: bool, b: bool) !void {
        if (w or r or x or b) {
            try self.emit(Rex.build(w, r, x, b).toByte());
        }
    }

    /// Emit ModR/M byte
    fn emitModRm(self: *X86Assembler, mod: u2, reg: u3, rm: u3) !void {
        try self.emit(ModRm.build(mod, reg, rm).toByte());
    }

    /// Emit SIB byte
    fn emitSib(self: *X86Assembler, scale: u2, index: u3, base: u3) !void {
        try self.emit(Sib.build(scale, index, base).toByte());
    }

    /// Emit 32-bit immediate
    fn emitImm32(self: *X86Assembler, value: i32) !void {
        const bytes = std.mem.toBytes(value);
        try self.emitBytes(&bytes);
    }

    /// Emit 64-bit immediate
    fn emitImm64(self: *X86Assembler, value: i64) !void {
        const bytes = std.mem.toBytes(value);
        try self.emitBytes(&bytes);
    }

    // ========================================================================
    // Instruction Emission
    // ========================================================================

    /// MOV r64, r64
    pub fn movRR(self: *X86Assembler, dest: Register, src: Register) !void {
        try self.emitRex(true, src.needsRex(), false, dest.needsRex());
        try self.emit(0x89); // MOV r/m64, r64
        try self.emitModRm(0b11, src.encoding(), dest.encoding());
    }

    /// MOV r64, imm64
    pub fn movRI(self: *X86Assembler, dest: Register, imm: i64) !void {
        try self.emitRex(true, false, false, dest.needsRex());
        try self.emit(@as(u8, 0xB8) + @as(u8, dest.encoding())); // MOV r64, imm64
        try self.emitImm64(imm);
    }

    /// MOV r64, [r64 + disp32]
    pub fn movRM(self: *X86Assembler, dest: Register, base: Register, disp: i32) !void {
        try self.emitRex(true, dest.needsRex(), false, base.needsRex());
        try self.emit(0x8B); // MOV r64, r/m64

        if (disp == 0 and base != .rbp and base != .r13) {
            try self.emitModRm(0b00, dest.encoding(), base.encoding());
            if (base == .rsp or base == .r12) {
                try self.emitSib(0, 0b100, base.encoding());
            }
        } else if (disp >= -128 and disp <= 127) {
            try self.emitModRm(0b01, dest.encoding(), base.encoding());
            if (base == .rsp or base == .r12) {
                try self.emitSib(0, 0b100, base.encoding());
            }
            try self.emit(@bitCast(@as(i8, @intCast(disp))));
        } else {
            try self.emitModRm(0b10, dest.encoding(), base.encoding());
            if (base == .rsp or base == .r12) {
                try self.emitSib(0, 0b100, base.encoding());
            }
            try self.emitImm32(disp);
        }
    }

    /// MOV [r64 + disp32], r64
    pub fn movMR(self: *X86Assembler, base: Register, disp: i32, src: Register) !void {
        try self.emitRex(true, src.needsRex(), false, base.needsRex());
        try self.emit(0x89); // MOV r/m64, r64

        if (disp == 0 and base != .rbp and base != .r13) {
            try self.emitModRm(0b00, src.encoding(), base.encoding());
            if (base == .rsp or base == .r12) {
                try self.emitSib(0, 0b100, base.encoding());
            }
        } else if (disp >= -128 and disp <= 127) {
            try self.emitModRm(0b01, src.encoding(), base.encoding());
            if (base == .rsp or base == .r12) {
                try self.emitSib(0, 0b100, base.encoding());
            }
            try self.emit(@bitCast(@as(i8, @intCast(disp))));
        } else {
            try self.emitModRm(0b10, src.encoding(), base.encoding());
            if (base == .rsp or base == .r12) {
                try self.emitSib(0, 0b100, base.encoding());
            }
            try self.emitImm32(disp);
        }
    }

    /// ADD r64, r64
    pub fn addRR(self: *X86Assembler, dest: Register, src: Register) !void {
        try self.emitRex(true, src.needsRex(), false, dest.needsRex());
        try self.emit(0x01); // ADD r/m64, r64
        try self.emitModRm(0b11, src.encoding(), dest.encoding());
    }

    /// ADD r64, imm32
    pub fn addRI(self: *X86Assembler, dest: Register, imm: i32) !void {
        try self.emitRex(true, false, false, dest.needsRex());
        if (dest == .rax) {
            try self.emit(0x05); // ADD RAX, imm32
        } else {
            try self.emit(0x81); // ADD r/m64, imm32
            try self.emitModRm(0b11, 0, dest.encoding());
        }
        try self.emitImm32(imm);
    }

    /// SUB r64, r64
    pub fn subRR(self: *X86Assembler, dest: Register, src: Register) !void {
        try self.emitRex(true, src.needsRex(), false, dest.needsRex());
        try self.emit(0x29); // SUB r/m64, r64
        try self.emitModRm(0b11, src.encoding(), dest.encoding());
    }

    /// SUB r64, imm32
    pub fn subRI(self: *X86Assembler, dest: Register, imm: i32) !void {
        try self.emitRex(true, false, false, dest.needsRex());
        if (dest == .rax) {
            try self.emit(0x2D); // SUB RAX, imm32
        } else {
            try self.emit(0x81); // SUB r/m64, imm32
            try self.emitModRm(0b11, 5, dest.encoding());
        }
        try self.emitImm32(imm);
    }

    /// IMUL r64, r64
    pub fn imulRR(self: *X86Assembler, dest: Register, src: Register) !void {
        try self.emitRex(true, dest.needsRex(), false, src.needsRex());
        try self.emit(0x0F);
        try self.emit(0xAF); // IMUL r64, r/m64
        try self.emitModRm(0b11, dest.encoding(), src.encoding());
    }

    /// IMUL r64 (signed multiply RDX:RAX = RAX * r64)
    pub fn imulR(self: *X86Assembler, src: Register) !void {
        try self.emitRex(true, false, false, src.needsRex());
        try self.emit(0xF7);
        try self.emitModRm(0b11, 5, src.encoding());
    }

    /// MUL r64 (unsigned multiply RDX:RAX = RAX * r64)
    pub fn mulR(self: *X86Assembler, src: Register) !void {
        try self.emitRex(true, false, false, src.needsRex());
        try self.emit(0xF7);
        try self.emitModRm(0b11, 4, src.encoding());
    }

    /// AND r64, r64
    pub fn andRR(self: *X86Assembler, dest: Register, src: Register) !void {
        try self.emitRex(true, src.needsRex(), false, dest.needsRex());
        try self.emit(0x21); // AND r/m64, r64
        try self.emitModRm(0b11, src.encoding(), dest.encoding());
    }

    /// AND r64, imm32
    pub fn andRI(self: *X86Assembler, dest: Register, imm: i64) !void {
        try self.emitRex(true, false, false, dest.needsRex());
        if (dest == .rax and imm >= std.math.minInt(i32) and imm <= std.math.maxInt(i32)) {
            try self.emit(0x25); // AND RAX, imm32
            try self.emitImm32(@intCast(imm));
        } else {
            try self.emit(0x81); // AND r/m64, imm32
            try self.emitModRm(0b11, 4, dest.encoding());
            try self.emitImm32(@intCast(imm));
        }
    }

    /// OR r64, r64
    pub fn orRR(self: *X86Assembler, dest: Register, src: Register) !void {
        try self.emitRex(true, src.needsRex(), false, dest.needsRex());
        try self.emit(0x09); // OR r/m64, r64
        try self.emitModRm(0b11, src.encoding(), dest.encoding());
    }

    /// XOR r64, r64
    pub fn xorRR(self: *X86Assembler, dest: Register, src: Register) !void {
        try self.emitRex(true, src.needsRex(), false, dest.needsRex());
        try self.emit(0x31); // XOR r/m64, r64
        try self.emitModRm(0b11, src.encoding(), dest.encoding());
    }

    /// NOT r64
    pub fn notR(self: *X86Assembler, reg: Register) !void {
        try self.emitRex(true, false, false, reg.needsRex());
        try self.emit(0xF7); // NOT r/m64
        try self.emitModRm(0b11, 2, reg.encoding());
    }

    /// NEG r64
    pub fn negR(self: *X86Assembler, reg: Register) !void {
        try self.emitRex(true, false, false, reg.needsRex());
        try self.emit(0xF7); // NEG r/m64
        try self.emitModRm(0b11, 3, reg.encoding());
    }

    /// SHL r64, CL
    pub fn shlRC(self: *X86Assembler, reg: Register) !void {
        try self.emitRex(true, false, false, reg.needsRex());
        try self.emit(0xD3); // SHL r/m64, CL
        try self.emitModRm(0b11, 4, reg.encoding());
    }

    /// SHR r64, CL
    pub fn shrRC(self: *X86Assembler, reg: Register) !void {
        try self.emitRex(true, false, false, reg.needsRex());
        try self.emit(0xD3); // SHR r/m64, CL
        try self.emitModRm(0b11, 5, reg.encoding());
    }

    /// SHR r64, imm8 (shift right by immediate)
    pub fn shrRI(self: *X86Assembler, reg: Register, shift: u8) !void {
        try self.emitRex(true, false, false, reg.needsRex());
        if (shift == 1) {
            try self.emit(0xD1); // SHR r/m64, 1
            try self.emitModRm(0b11, 5, reg.encoding());
        } else {
            try self.emit(0xC1); // SHR r/m64, imm8
            try self.emitModRm(0b11, 5, reg.encoding());
            try self.emit(shift);
        }
    }

    /// SAR r64, CL (arithmetic right shift)
    pub fn sarRC(self: *X86Assembler, reg: Register) !void {
        try self.emitRex(true, false, false, reg.needsRex());
        try self.emit(0xD3); // SAR r/m64, CL
        try self.emitModRm(0b11, 7, reg.encoding());
    }

    /// CMP r64, r64
    pub fn cmpRR(self: *X86Assembler, left: Register, right: Register) !void {
        try self.emitRex(true, right.needsRex(), false, left.needsRex());
        try self.emit(0x39); // CMP r/m64, r64
        try self.emitModRm(0b11, right.encoding(), left.encoding());
    }

    /// TEST r64, r64
    pub fn testRR(self: *X86Assembler, left: Register, right: Register) !void {
        try self.emitRex(true, right.needsRex(), false, left.needsRex());
        try self.emit(0x85); // TEST r/m64, r64
        try self.emitModRm(0b11, right.encoding(), left.encoding());
    }

    /// PUSH r64
    pub fn pushR(self: *X86Assembler, reg: Register) !void {
        if (reg.needsRex()) {
            try self.emit(0x41); // REX.B
        }
        try self.emit(@as(u8, 0x50) + @as(u8, reg.encoding()));
    }

    /// POP r64
    pub fn popR(self: *X86Assembler, reg: Register) !void {
        if (reg.needsRex()) {
            try self.emit(0x41); // REX.B
        }
        try self.emit(@as(u8, 0x58) + @as(u8, reg.encoding()));
    }

    /// RET
    pub fn ret(self: *X86Assembler) !void {
        try self.emit(0xC3);
    }

    /// NOP
    pub fn nop(self: *X86Assembler) !void {
        try self.emit(0x90);
    }

    /// CALL rel32
    pub fn callRel(self: *X86Assembler, offset: i32) !void {
        try self.emit(0xE8);
        try self.emitImm32(offset);
    }

    /// CALL r64
    pub fn callR(self: *X86Assembler, reg: Register) !void {
        if (reg.needsRex()) {
            try self.emit(0x41); // REX.B
        }
        try self.emit(0xFF);
        try self.emitModRm(0b11, 2, reg.encoding());
    }

    /// JMP rel32
    pub fn jmpRel(self: *X86Assembler, offset: i32) !void {
        try self.emit(0xE9);
        try self.emitImm32(offset);
    }

    /// JE rel32 (jump if equal/zero)
    pub fn je(self: *X86Assembler, offset: i32) !void {
        try self.emit(0x0F);
        try self.emit(0x84);
        try self.emitImm32(offset);
    }

    /// JNE rel32 (jump if not equal/not zero)
    pub fn jne(self: *X86Assembler, offset: i32) !void {
        try self.emit(0x0F);
        try self.emit(0x85);
        try self.emitImm32(offset);
    }

    /// JL rel32 (jump if less)
    pub fn jl(self: *X86Assembler, offset: i32) !void {
        try self.emit(0x0F);
        try self.emit(0x8C);
        try self.emitImm32(offset);
    }

    /// JG rel32 (jump if greater)
    pub fn jg(self: *X86Assembler, offset: i32) !void {
        try self.emit(0x0F);
        try self.emit(0x8F);
        try self.emitImm32(offset);
    }

    /// JLE rel32 (jump if less or equal)
    pub fn jle(self: *X86Assembler, offset: i32) !void {
        try self.emit(0x0F);
        try self.emit(0x8E);
        try self.emitImm32(offset);
    }

    /// JGE rel32 (jump if greater or equal)
    pub fn jge(self: *X86Assembler, offset: i32) !void {
        try self.emit(0x0F);
        try self.emit(0x8D);
        try self.emitImm32(offset);
    }

    /// JA rel32 (jump if above - unsigned >)
    pub fn ja(self: *X86Assembler, offset: i32) !void {
        try self.emit(0x0F);
        try self.emit(0x87);
        try self.emitImm32(offset);
    }

    /// JAE rel32 (jump if above or equal - unsigned >=)
    pub fn jae(self: *X86Assembler, offset: i32) !void {
        try self.emit(0x0F);
        try self.emit(0x83);
        try self.emitImm32(offset);
    }

    /// JB rel32 (jump if below - unsigned <)
    pub fn jb(self: *X86Assembler, offset: i32) !void {
        try self.emit(0x0F);
        try self.emit(0x82);
        try self.emitImm32(offset);
    }

    /// JBE rel32 (jump if below or equal - unsigned <=)
    pub fn jbe(self: *X86Assembler, offset: i32) !void {
        try self.emit(0x0F);
        try self.emit(0x86);
        try self.emitImm32(offset);
    }

    /// JNS rel32 (jump if not signed - positive or zero)
    pub fn jns(self: *X86Assembler, offset: i32) !void {
        try self.emit(0x0F);
        try self.emit(0x79);
        try self.emitImm32(offset);
    }

    /// ROR r64, CL (rotate right)
    pub fn rorRC(self: *X86Assembler, reg: Register) !void {
        try self.emitRex(true, false, false, reg.needsRex());
        try self.emit(0xD3); // ROR r/m64, CL
        try self.emitModRm(0b11, 1, reg.encoding());
    }

    /// BSWAP r64 (byte swap)
    pub fn bswapR(self: *X86Assembler, reg: Register) !void {
        try self.emitRex(true, false, false, reg.needsRex());
        try self.emit(0x0F);
        try self.emit(@as(u8, 0xC8) + @as(u8, reg.encoding()));
    }

    /// BSR r64, r64 (bit scan reverse - count leading zeros)
    pub fn bsrRR(self: *X86Assembler, dest: Register, src: Register) !void {
        try self.emitRex(true, dest.needsRex(), false, src.needsRex());
        try self.emit(0x0F);
        try self.emit(0xBD);
        try self.emitModRm(0b11, dest.encoding(), src.encoding());
    }

    /// LZCNT r64, r64 (leading zero count)
    pub fn lzcntRR(self: *X86Assembler, dest: Register, src: Register) !void {
        try self.emit(0xF3); // Prefix
        try self.emitRex(true, dest.needsRex(), false, src.needsRex());
        try self.emit(0x0F);
        try self.emit(0xBD);
        try self.emitModRm(0b11, dest.encoding(), src.encoding());
    }

    /// DIV r64 (unsigned divide RDX:RAX by r64)
    pub fn divR(self: *X86Assembler, divisor: Register) !void {
        try self.emitRex(true, false, false, divisor.needsRex());
        try self.emit(0xF7);
        try self.emitModRm(0b11, 6, divisor.encoding());
    }

    /// IDIV r64 (signed divide RDX:RAX by r64)
    pub fn idivR(self: *X86Assembler, divisor: Register) !void {
        try self.emitRex(true, false, false, divisor.needsRex());
        try self.emit(0xF7);
        try self.emitModRm(0b11, 7, divisor.encoding());
    }

    /// CQO (sign extend RAX to RDX:RAX)
    pub fn cqo(self: *X86Assembler) !void {
        try self.emit(0x48); // REX.W
        try self.emit(0x99);
    }

    /// XOR r32, r32 (clear RDX for unsigned division)
    pub fn xorR32R32(self: *X86Assembler, dest: Register, src: Register) !void {
        if (dest.needsRex() or src.needsRex()) {
            try self.emitRex(false, src.needsRex(), false, dest.needsRex());
        }
        try self.emit(0x31); // XOR r/m32, r32
        try self.emitModRm(0b11, src.encoding(), dest.encoding());
    }

    /// MOVZX r64, r8 (zero extend byte to 64-bit)
    pub fn movzxR64R8(self: *X86Assembler, dest: Register, src: Register) !void {
        try self.emitRex(true, dest.needsRex(), false, src.needsRex());
        try self.emit(0x0F);
        try self.emit(0xB6);
        try self.emitModRm(0b11, dest.encoding(), src.encoding());
    }

    /// MOVZX r64, r16 (zero extend word to 64-bit)
    pub fn movzxR64R16(self: *X86Assembler, dest: Register, src: Register) !void {
        try self.emitRex(true, dest.needsRex(), false, src.needsRex());
        try self.emit(0x0F);
        try self.emit(0xB7);
        try self.emitModRm(0b11, dest.encoding(), src.encoding());
    }

    /// MOVSXD r64, r32 (sign extend dword to 64-bit)
    pub fn movsxdR64R32(self: *X86Assembler, dest: Register, src: Register) !void {
        try self.emitRex(true, dest.needsRex(), false, src.needsRex());
        try self.emit(0x63);
        try self.emitModRm(0b11, dest.encoding(), src.encoding());
    }

    /// MOVSX r64, r8 (sign extend byte to 64-bit)
    pub fn movsxR64R8(self: *X86Assembler, dest: Register, src: Register) !void {
        try self.emitRex(true, dest.needsRex(), false, src.needsRex());
        try self.emit(0x0F);
        try self.emit(0xBE);
        try self.emitModRm(0b11, dest.encoding(), src.encoding());
    }

    /// MOVSX r64, r16 (sign extend word to 64-bit)
    pub fn movsxR64R16(self: *X86Assembler, dest: Register, src: Register) !void {
        try self.emitRex(true, dest.needsRex(), false, src.needsRex());
        try self.emit(0x0F);
        try self.emit(0xBF);
        try self.emitModRm(0b11, dest.encoding(), src.encoding());
    }

    /// CMOVZ r64, r64 (conditional move if zero)
    pub fn cmovzRR(self: *X86Assembler, dest: Register, src: Register) !void {
        try self.emitRex(true, dest.needsRex(), false, src.needsRex());
        try self.emit(0x0F);
        try self.emit(0x44);
        try self.emitModRm(0b11, dest.encoding(), src.encoding());
    }

    /// CMOVNZ r64, r64 (conditional move if not zero)
    pub fn cmovnzRR(self: *X86Assembler, dest: Register, src: Register) !void {
        try self.emitRex(true, dest.needsRex(), false, src.needsRex());
        try self.emit(0x0F);
        try self.emit(0x45);
        try self.emitModRm(0b11, dest.encoding(), src.encoding());
    }

    /// SETCC r8 (set byte on condition - example: SETZ)
    pub fn setzR(self: *X86Assembler, reg: Register) !void {
        if (reg.needsRex()) {
            try self.emitRex(false, false, false, true);
        }
        try self.emit(0x0F);
        try self.emit(0x94); // SETZ
        try self.emitModRm(0b11, 0, reg.encoding());
    }

    /// MFENCE (memory fence)
    pub fn mfence(self: *X86Assembler) !void {
        try self.emit(0x0F);
        try self.emit(0xAE);
        try self.emit(0xF0);
    }

    /// LOCK prefix
    pub fn lock(self: *X86Assembler) !void {
        try self.emit(0xF0);
    }

    /// CMPXCHG [r64], r64 (compare and exchange)
    pub fn cmpxchgMR(self: *X86Assembler, base: Register, src: Register) !void {
        try self.lock();
        try self.emitRex(true, src.needsRex(), false, base.needsRex());
        try self.emit(0x0F);
        try self.emit(0xB1);
        try self.emitModRm(0b00, src.encoding(), base.encoding());
        if (base == .rsp or base == .r12) {
            try self.emitSib(0, 0b100, base.encoding());
        }
    }

    /// MOVB [r64 + disp], r8 (move byte to memory)
    pub fn movbMR(self: *X86Assembler, base: Register, disp: i32, src: Register) !void {
        if (base.needsRex() or src.needsRex()) {
            try self.emitRex(false, src.needsRex(), false, base.needsRex());
        }
        try self.emit(0x88); // MOV r/m8, r8

        if (disp == 0 and base != .rbp and base != .r13) {
            try self.emitModRm(0b00, src.encoding(), base.encoding());
            if (base == .rsp or base == .r12) {
                try self.emitSib(0, 0b100, base.encoding());
            }
        } else if (disp >= -128 and disp <= 127) {
            try self.emitModRm(0b01, src.encoding(), base.encoding());
            if (base == .rsp or base == .r12) {
                try self.emitSib(0, 0b100, base.encoding());
            }
            try self.emit(@bitCast(@as(i8, @intCast(disp))));
        } else {
            try self.emitModRm(0b10, src.encoding(), base.encoding());
            if (base == .rsp or base == .r12) {
                try self.emitSib(0, 0b100, base.encoding());
            }
            try self.emitImm32(disp);
        }
    }

    /// MOVW [r64 + disp], r16 (move word to memory)
    pub fn movwMR(self: *X86Assembler, base: Register, disp: i32, src: Register) !void {
        try self.emit(0x66); // Operand size override prefix
        if (base.needsRex() or src.needsRex()) {
            try self.emitRex(false, src.needsRex(), false, base.needsRex());
        }
        try self.emit(0x89); // MOV r/m16, r16

        if (disp == 0 and base != .rbp and base != .r13) {
            try self.emitModRm(0b00, src.encoding(), base.encoding());
            if (base == .rsp or base == .r12) {
                try self.emitSib(0, 0b100, base.encoding());
            }
        } else if (disp >= -128 and disp <= 127) {
            try self.emitModRm(0b01, src.encoding(), base.encoding());
            if (base == .rsp or base == .r12) {
                try self.emitSib(0, 0b100, base.encoding());
            }
            try self.emit(@bitCast(@as(i8, @intCast(disp))));
        } else {
            try self.emitModRm(0b10, src.encoding(), base.encoding());
            if (base == .rsp or base == .r12) {
                try self.emitSib(0, 0b100, base.encoding());
            }
            try self.emitImm32(disp);
        }
    }

    /// MOVB r8, [r64 + disp] (move byte from memory)
    pub fn movbRM(self: *X86Assembler, dest: Register, base: Register, disp: i32) !void {
        if (dest.needsRex() or base.needsRex()) {
            try self.emitRex(false, dest.needsRex(), false, base.needsRex());
        }
        try self.emit(0x8A); // MOV r8, r/m8

        if (disp == 0 and base != .rbp and base != .r13) {
            try self.emitModRm(0b00, dest.encoding(), base.encoding());
            if (base == .rsp or base == .r12) {
                try self.emitSib(0, 0b100, base.encoding());
            }
        } else if (disp >= -128 and disp <= 127) {
            try self.emitModRm(0b01, dest.encoding(), base.encoding());
            if (base == .rsp or base == .r12) {
                try self.emitSib(0, 0b100, base.encoding());
            }
            try self.emit(@bitCast(@as(i8, @intCast(disp))));
        } else {
            try self.emitModRm(0b10, dest.encoding(), base.encoding());
            if (base == .rsp or base == .r12) {
                try self.emitSib(0, 0b100, base.encoding());
            }
            try self.emitImm32(disp);
        }
    }

    /// MOVW r16, [r64 + disp] (move word from memory)
    pub fn movwRM(self: *X86Assembler, dest: Register, base: Register, disp: i32) !void {
        try self.emit(0x66); // Operand size override prefix
        if (dest.needsRex() or base.needsRex()) {
            try self.emitRex(false, dest.needsRex(), false, base.needsRex());
        }
        try self.emit(0x8B); // MOV r16, r/m16

        if (disp == 0 and base != .rbp and base != .r13) {
            try self.emitModRm(0b00, dest.encoding(), base.encoding());
            if (base == .rsp or base == .r12) {
                try self.emitSib(0, 0b100, base.encoding());
            }
        } else if (disp >= -128 and disp <= 127) {
            try self.emitModRm(0b01, dest.encoding(), base.encoding());
            if (base == .rsp or base == .r12) {
                try self.emitSib(0, 0b100, base.encoding());
            }
            try self.emit(@bitCast(@as(i8, @intCast(disp))));
        } else {
            try self.emitModRm(0b10, dest.encoding(), base.encoding());
            if (base == .rsp or base == .r12) {
                try self.emitSib(0, 0b100, base.encoding());
            }
            try self.emitImm32(disp);
        }
    }

    // ========================================================================
    // SSE/AVX Instructions for SIMD and Floating-Point
    // ========================================================================

    /// MOVDQA xmm, xmm (move aligned packed integers)
    pub fn movdqaXmmXmm(self: *X86Assembler, dest: XmmRegister, src: XmmRegister) !void {
        try self.emit(0x66); // Prefix for packed integers
        const dest_ext = @intFromEnum(dest) >= 8;
        const src_ext = @intFromEnum(src) >= 8;
        if (dest_ext or src_ext) {
            try self.emitRex(false, dest_ext, false, src_ext);
        }
        try self.emit(0x0F);
        try self.emit(0x6F); // MOVDQA
        try self.emitModRm(0b11, dest.encoding(), src.encoding());
    }

    /// MOVDQU xmm, [r64] (move unaligned packed integers from memory)
    pub fn movdquXmmM(self: *X86Assembler, dest: XmmRegister, base: Register) !void {
        try self.emit(0xF3); // Prefix for unaligned
        const dest_ext = @intFromEnum(dest) >= 8;
        if (dest_ext or base.needsRex()) {
            try self.emitRex(false, dest_ext, false, base.needsRex());
        }
        try self.emit(0x0F);
        try self.emit(0x6F); // MOVDQU
        try self.emitModRm(0b00, dest.encoding(), base.encoding());
        if (base == .rsp or base == .r12) {
            try self.emitSib(0, 0b100, base.encoding());
        }
    }

    /// MOVDQU [r64], xmm (move unaligned packed integers to memory)
    pub fn movdquMXmm(self: *X86Assembler, base: Register, src: XmmRegister) !void {
        try self.emit(0xF3); // Prefix for unaligned
        const src_ext = @intFromEnum(src) >= 8;
        if (src_ext or base.needsRex()) {
            try self.emitRex(false, src_ext, false, base.needsRex());
        }
        try self.emit(0x0F);
        try self.emit(0x7F); // MOVDQU
        try self.emitModRm(0b00, src.encoding(), base.encoding());
        if (base == .rsp or base == .r12) {
            try self.emitSib(0, 0b100, base.encoding());
        }
    }

    /// PINSRB xmm, r32, imm8 (insert byte)
    pub fn pinsrbXmmRImm(self: *X86Assembler, dest: XmmRegister, src: Register, index: u8) !void {
        try self.emit(0x66); // Prefix
        const dest_ext = @intFromEnum(dest) >= 8;
        if (dest_ext or src.needsRex()) {
            try self.emitRex(false, dest_ext, false, src.needsRex());
        }
        try self.emit(0x0F);
        try self.emit(0x3A);
        try self.emit(0x20); // PINSRB
        try self.emitModRm(0b11, dest.encoding(), src.encoding());
        try self.emit(index);
    }

    /// PINSRW xmm, r32, imm8 (insert word)
    pub fn pinsrwXmmRImm(self: *X86Assembler, dest: XmmRegister, src: Register, index: u8) !void {
        try self.emit(0x66); // Prefix
        const dest_ext = @intFromEnum(dest) >= 8;
        if (dest_ext or src.needsRex()) {
            try self.emitRex(false, dest_ext, false, src.needsRex());
        }
        try self.emit(0x0F);
        try self.emit(0xC4); // PINSRW
        try self.emitModRm(0b11, dest.encoding(), src.encoding());
        try self.emit(index);
    }

    /// PINSRD xmm, r32, imm8 (insert dword)
    pub fn pinsrdXmmRImm(self: *X86Assembler, dest: XmmRegister, src: Register, index: u8) !void {
        try self.emit(0x66); // Prefix
        const dest_ext = @intFromEnum(dest) >= 8;
        if (dest_ext or src.needsRex()) {
            try self.emitRex(false, dest_ext, false, src.needsRex());
        }
        try self.emit(0x0F);
        try self.emit(0x3A);
        try self.emit(0x22); // PINSRD
        try self.emitModRm(0b11, dest.encoding(), src.encoding());
        try self.emit(index);
    }

    /// PINSRQ xmm, r64, imm8 (insert qword)
    pub fn pinsrqXmmRImm(self: *X86Assembler, dest: XmmRegister, src: Register, index: u8) !void {
        try self.emit(0x66); // Prefix
        const dest_ext = @intFromEnum(dest) >= 8;
        try self.emitRex(true, dest_ext, false, src.needsRex()); // REX.W for 64-bit
        try self.emit(0x0F);
        try self.emit(0x3A);
        try self.emit(0x22); // PINSRQ (same opcode as PINSRD, but with REX.W)
        try self.emitModRm(0b11, dest.encoding(), src.encoding());
        try self.emit(index);
    }

    /// PEXTRB r32, xmm, imm8 (extract byte)
    pub fn pextrbRXmmImm(self: *X86Assembler, dest: Register, src: XmmRegister, index: u8) !void {
        try self.emit(0x66); // Prefix
        const src_ext = @intFromEnum(src) >= 8;
        if (dest.needsRex() or src_ext) {
            try self.emitRex(false, src_ext, false, dest.needsRex());
        }
        try self.emit(0x0F);
        try self.emit(0x3A);
        try self.emit(0x14); // PEXTRB
        try self.emitModRm(0b11, src.encoding(), dest.encoding());
        try self.emit(index);
    }

    /// PEXTRW r32, xmm, imm8 (extract word)
    pub fn pextrwRXmmImm(self: *X86Assembler, dest: Register, src: XmmRegister, index: u8) !void {
        try self.emit(0x66); // Prefix
        const src_ext = @intFromEnum(src) >= 8;
        if (dest.needsRex() or src_ext) {
            try self.emitRex(false, src_ext, false, dest.needsRex());
        }
        try self.emit(0x0F);
        try self.emit(0xC5); // PEXTRW
        try self.emitModRm(0b11, src.encoding(), dest.encoding());
        try self.emit(index);
    }

    /// PEXTRD r32, xmm, imm8 (extract dword)
    pub fn pextrdRXmmImm(self: *X86Assembler, dest: Register, src: XmmRegister, index: u8) !void {
        try self.emit(0x66); // Prefix
        const src_ext = @intFromEnum(src) >= 8;
        if (dest.needsRex() or src_ext) {
            try self.emitRex(false, src_ext, false, dest.needsRex());
        }
        try self.emit(0x0F);
        try self.emit(0x3A);
        try self.emit(0x16); // PEXTRD
        try self.emitModRm(0b11, src.encoding(), dest.encoding());
        try self.emit(index);
    }

    /// PEXTRQ r64, xmm, imm8 (extract qword)
    pub fn pextrqRXmmImm(self: *X86Assembler, dest: Register, src: XmmRegister, index: u8) !void {
        try self.emit(0x66); // Prefix
        const src_ext = @intFromEnum(src) >= 8;
        try self.emitRex(true, src_ext, false, dest.needsRex()); // REX.W for 64-bit
        try self.emit(0x0F);
        try self.emit(0x3A);
        try self.emit(0x16); // PEXTRQ (same opcode as PEXTRD, but with REX.W)
        try self.emitModRm(0b11, src.encoding(), dest.encoding());
        try self.emit(index);
    }

    /// PXOR xmm, xmm (XOR packed integers - used for zeroing)
    pub fn pxorXmmXmm(self: *X86Assembler, dest: XmmRegister, src: XmmRegister) !void {
        try self.emit(0x66); // Prefix
        const dest_ext = @intFromEnum(dest) >= 8;
        const src_ext = @intFromEnum(src) >= 8;
        if (dest_ext or src_ext) {
            try self.emitRex(false, dest_ext, false, src_ext);
        }
        try self.emit(0x0F);
        try self.emit(0xEF); // PXOR
        try self.emitModRm(0b11, dest.encoding(), src.encoding());
    }

    /// PCMPEQD xmm, xmm (compare packed dwords for equality - used for setting all 1s)
    pub fn pcmpeqdXmmXmm(self: *X86Assembler, dest: XmmRegister, src: XmmRegister) !void {
        try self.emit(0x66); // Prefix
        const dest_ext = @intFromEnum(dest) >= 8;
        const src_ext = @intFromEnum(src) >= 8;
        if (dest_ext or src_ext) {
            try self.emitRex(false, dest_ext, false, src_ext);
        }
        try self.emit(0x0F);
        try self.emit(0x76); // PCMPEQD
        try self.emitModRm(0b11, dest.encoding(), src.encoding());
    }

    /// CVTSI2SS xmm, r64 (convert signed int to scalar single-precision float)
    pub fn cvtsi2ssXmmR(self: *X86Assembler, dest: XmmRegister, src: Register) !void {
        try self.emit(0xF3); // Prefix for scalar single
        const dest_ext = @intFromEnum(dest) >= 8;
        try self.emitRex(true, dest_ext, false, src.needsRex()); // REX.W for 64-bit source
        try self.emit(0x0F);
        try self.emit(0x2A); // CVTSI2SS
        try self.emitModRm(0b11, dest.encoding(), src.encoding());
    }

    /// CVTSI2SD xmm, r64 (convert signed int to scalar double-precision float)
    pub fn cvtsi2sdXmmR(self: *X86Assembler, dest: XmmRegister, src: Register) !void {
        try self.emit(0xF2); // Prefix for scalar double
        const dest_ext = @intFromEnum(dest) >= 8;
        try self.emitRex(true, dest_ext, false, src.needsRex()); // REX.W for 64-bit source
        try self.emit(0x0F);
        try self.emit(0x2A); // CVTSI2SD
        try self.emitModRm(0b11, dest.encoding(), src.encoding());
    }

    /// CVTTSS2SI r64, xmm (convert scalar single to signed int with truncation)
    pub fn cvttss2siRXmm(self: *X86Assembler, dest: Register, src: XmmRegister) !void {
        try self.emit(0xF3); // Prefix for scalar single
        const src_ext = @intFromEnum(src) >= 8;
        try self.emitRex(true, dest.needsRex(), false, src_ext); // REX.W for 64-bit dest
        try self.emit(0x0F);
        try self.emit(0x2C); // CVTTSS2SI
        try self.emitModRm(0b11, dest.encoding(), src.encoding());
    }

    /// CVTTSD2SI r64, xmm (convert scalar double to signed int with truncation)
    pub fn cvttsd2siRXmm(self: *X86Assembler, dest: Register, src: XmmRegister) !void {
        try self.emit(0xF2); // Prefix for scalar double
        const src_ext = @intFromEnum(src) >= 8;
        try self.emitRex(true, dest.needsRex(), false, src_ext); // REX.W for 64-bit dest
        try self.emit(0x0F);
        try self.emit(0x2C); // CVTTSD2SI
        try self.emitModRm(0b11, dest.encoding(), src.encoding());
    }

    /// ADDSD xmm, xmm (add scalar double-precision floating-point values)
    pub fn addsdXmmXmm(self: *X86Assembler, dest: XmmRegister, src: XmmRegister) !void {
        try self.emit(0xF2); // Prefix for scalar double
        const dest_ext = @intFromEnum(dest) >= 8;
        const src_ext = @intFromEnum(src) >= 8;
        if (dest_ext or src_ext) {
            try self.emitRex(false, dest_ext, false, src_ext);
        }
        try self.emit(0x0F);
        try self.emit(0x58); // ADDSD
        try self.emitModRm(0b11, dest.encoding(), src.encoding());
    }

    /// SUBSD xmm, xmm (subtract scalar double-precision floating-point values)
    pub fn subsdXmmXmm(self: *X86Assembler, dest: XmmRegister, src: XmmRegister) !void {
        try self.emit(0xF2);
        const dest_ext = @intFromEnum(dest) >= 8;
        const src_ext = @intFromEnum(src) >= 8;
        if (dest_ext or src_ext) {
            try self.emitRex(false, dest_ext, false, src_ext);
        }
        try self.emit(0x0F);
        try self.emit(0x5C); // SUBSD
        try self.emitModRm(0b11, dest.encoding(), src.encoding());
    }

    /// MULSD xmm, xmm (multiply scalar double-precision floating-point values)
    pub fn mulsdXmmXmm(self: *X86Assembler, dest: XmmRegister, src: XmmRegister) !void {
        try self.emit(0xF2);
        const dest_ext = @intFromEnum(dest) >= 8;
        const src_ext = @intFromEnum(src) >= 8;
        if (dest_ext or src_ext) {
            try self.emitRex(false, dest_ext, false, src_ext);
        }
        try self.emit(0x0F);
        try self.emit(0x59); // MULSD
        try self.emitModRm(0b11, dest.encoding(), src.encoding());
    }

    /// DIVSD xmm, xmm (divide scalar double-precision floating-point values)
    pub fn divsdXmmXmm(self: *X86Assembler, dest: XmmRegister, src: XmmRegister) !void {
        try self.emit(0xF2);
        const dest_ext = @intFromEnum(dest) >= 8;
        const src_ext = @intFromEnum(src) >= 8;
        if (dest_ext or src_ext) {
            try self.emitRex(false, dest_ext, false, src_ext);
        }
        try self.emit(0x0F);
        try self.emit(0x5E); // DIVSD
        try self.emitModRm(0b11, dest.encoding(), src.encoding());
    }

    /// SQRTSD xmm, xmm (square root of scalar double-precision floating-point value)
    pub fn sqrtsdXmmXmm(self: *X86Assembler, dest: XmmRegister, src: XmmRegister) !void {
        try self.emit(0xF2);
        const dest_ext = @intFromEnum(dest) >= 8;
        const src_ext = @intFromEnum(src) >= 8;
        if (dest_ext or src_ext) {
            try self.emitRex(false, dest_ext, false, src_ext);
        }
        try self.emit(0x0F);
        try self.emit(0x51); // SQRTSD
        try self.emitModRm(0b11, dest.encoding(), src.encoding());
    }

    /// MAXSD xmm, xmm (maximum of scalar double-precision floating-point values)
    pub fn maxsdXmmXmm(self: *X86Assembler, dest: XmmRegister, src: XmmRegister) !void {
        try self.emit(0xF2);
        const dest_ext = @intFromEnum(dest) >= 8;
        const src_ext = @intFromEnum(src) >= 8;
        if (dest_ext or src_ext) {
            try self.emitRex(false, dest_ext, false, src_ext);
        }
        try self.emit(0x0F);
        try self.emit(0x5F); // MAXSD
        try self.emitModRm(0b11, dest.encoding(), src.encoding());
    }

    /// MINSD xmm, xmm (minimum of scalar double-precision floating-point values)
    pub fn minsdXmmXmm(self: *X86Assembler, dest: XmmRegister, src: XmmRegister) !void {
        try self.emit(0xF2);
        const dest_ext = @intFromEnum(dest) >= 8;
        const src_ext = @intFromEnum(src) >= 8;
        if (dest_ext or src_ext) {
            try self.emitRex(false, dest_ext, false, src_ext);
        }
        try self.emit(0x0F);
        try self.emit(0x5D); // MINSD
        try self.emitModRm(0b11, dest.encoding(), src.encoding());
    }

    /// COMISD xmm, xmm (compare scalar double-precision floating-point values and set EFLAGS)
    pub fn comisdXmmXmm(self: *X86Assembler, src1: XmmRegister, src2: XmmRegister) !void {
        try self.emit(0x66);
        const src1_ext = @intFromEnum(src1) >= 8;
        const src2_ext = @intFromEnum(src2) >= 8;
        if (src1_ext or src2_ext) {
            try self.emitRex(false, src1_ext, false, src2_ext);
        }
        try self.emit(0x0F);
        try self.emit(0x2F); // COMISD
        try self.emitModRm(0b11, src1.encoding(), src2.encoding());
    }

    /// ADDSS xmm, xmm (add scalar single-precision floating-point values)
    pub fn addssXmmXmm(self: *X86Assembler, dest: XmmRegister, src: XmmRegister) !void {
        try self.emit(0xF3); // Prefix for scalar single
        const dest_ext = @intFromEnum(dest) >= 8;
        const src_ext = @intFromEnum(src) >= 8;
        if (dest_ext or src_ext) {
            try self.emitRex(false, dest_ext, false, src_ext);
        }
        try self.emit(0x0F);
        try self.emit(0x58); // ADDSS
        try self.emitModRm(0b11, dest.encoding(), src.encoding());
    }

    /// SUBSS xmm, xmm (subtract scalar single-precision floating-point values)
    pub fn subssXmmXmm(self: *X86Assembler, dest: XmmRegister, src: XmmRegister) !void {
        try self.emit(0xF3);
        const dest_ext = @intFromEnum(dest) >= 8;
        const src_ext = @intFromEnum(src) >= 8;
        if (dest_ext or src_ext) {
            try self.emitRex(false, dest_ext, false, src_ext);
        }
        try self.emit(0x0F);
        try self.emit(0x5C); // SUBSS
        try self.emitModRm(0b11, dest.encoding(), src.encoding());
    }

    /// MULSS xmm, xmm (multiply scalar single-precision floating-point values)
    pub fn mulssXmmXmm(self: *X86Assembler, dest: XmmRegister, src: XmmRegister) !void {
        try self.emit(0xF3);
        const dest_ext = @intFromEnum(dest) >= 8;
        const src_ext = @intFromEnum(src) >= 8;
        if (dest_ext or src_ext) {
            try self.emitRex(false, dest_ext, false, src_ext);
        }
        try self.emit(0x0F);
        try self.emit(0x59); // MULSS
        try self.emitModRm(0b11, dest.encoding(), src.encoding());
    }

    /// DIVSS xmm, xmm (divide scalar single-precision floating-point values)
    pub fn divssXmmXmm(self: *X86Assembler, dest: XmmRegister, src: XmmRegister) !void {
        try self.emit(0xF3);
        const dest_ext = @intFromEnum(dest) >= 8;
        const src_ext = @intFromEnum(src) >= 8;
        if (dest_ext or src_ext) {
            try self.emitRex(false, dest_ext, false, src_ext);
        }
        try self.emit(0x0F);
        try self.emit(0x5E); // DIVSS
        try self.emitModRm(0b11, dest.encoding(), src.encoding());
    }

    /// SQRTSS xmm, xmm (square root of scalar single-precision floating-point value)
    pub fn sqrtssXmmXmm(self: *X86Assembler, dest: XmmRegister, src: XmmRegister) !void {
        try self.emit(0xF3);
        const dest_ext = @intFromEnum(dest) >= 8;
        const src_ext = @intFromEnum(src) >= 8;
        if (dest_ext or src_ext) {
            try self.emitRex(false, dest_ext, false, src_ext);
        }
        try self.emit(0x0F);
        try self.emit(0x51); // SQRTSS
        try self.emitModRm(0b11, dest.encoding(), src.encoding());
    }

    /// MAXSS xmm, xmm (maximum of scalar single-precision floating-point values)
    pub fn maxssXmmXmm(self: *X86Assembler, dest: XmmRegister, src: XmmRegister) !void {
        try self.emit(0xF3);
        const dest_ext = @intFromEnum(dest) >= 8;
        const src_ext = @intFromEnum(src) >= 8;
        if (dest_ext or src_ext) {
            try self.emitRex(false, dest_ext, false, src_ext);
        }
        try self.emit(0x0F);
        try self.emit(0x5F); // MAXSS
        try self.emitModRm(0b11, dest.encoding(), src.encoding());
    }

    /// MINSS xmm, xmm (minimum of scalar single-precision floating-point values)
    pub fn minssXmmXmm(self: *X86Assembler, dest: XmmRegister, src: XmmRegister) !void {
        try self.emit(0xF3);
        const dest_ext = @intFromEnum(dest) >= 8;
        const src_ext = @intFromEnum(src) >= 8;
        if (dest_ext or src_ext) {
            try self.emitRex(false, dest_ext, false, src_ext);
        }
        try self.emit(0x0F);
        try self.emit(0x5D); // MINSS
        try self.emitModRm(0b11, dest.encoding(), src.encoding());
    }

    /// COMISS xmm, xmm (compare scalar single-precision floating-point values and set EFLAGS)
    pub fn comissXmmXmm(self: *X86Assembler, src1: XmmRegister, src2: XmmRegister) !void {
        const src1_ext = @intFromEnum(src1) >= 8;
        const src2_ext = @intFromEnum(src2) >= 8;
        if (src1_ext or src2_ext) {
            try self.emitRex(false, src1_ext, false, src2_ext);
        }
        try self.emit(0x0F);
        try self.emit(0x2F); // COMISS
        try self.emitModRm(0b11, src1.encoding(), src2.encoding());
    }

    /// CVTSS2SD xmm, xmm (convert scalar single-precision to double-precision)
    pub fn cvtss2sdXmmXmm(self: *X86Assembler, dest: XmmRegister, src: XmmRegister) !void {
        try self.emit(0xF3);
        const dest_ext = @intFromEnum(dest) >= 8;
        const src_ext = @intFromEnum(src) >= 8;
        if (dest_ext or src_ext) {
            try self.emitRex(false, dest_ext, false, src_ext);
        }
        try self.emit(0x0F);
        try self.emit(0x5A); // CVTSS2SD
        try self.emitModRm(0b11, dest.encoding(), src.encoding());
    }

    /// CVTSD2SS xmm, xmm (convert scalar double-precision to single-precision)
    pub fn cvtsd2ssXmmXmm(self: *X86Assembler, dest: XmmRegister, src: XmmRegister) !void {
        try self.emit(0xF2);
        const dest_ext = @intFromEnum(dest) >= 8;
        const src_ext = @intFromEnum(src) >= 8;
        if (dest_ext or src_ext) {
            try self.emitRex(false, dest_ext, false, src_ext);
        }
        try self.emit(0x0F);
        try self.emit(0x5A); // CVTSD2SS
        try self.emitModRm(0b11, dest.encoding(), src.encoding());
    }

    /// CVTTPS2DQ xmm, xmm (convert packed single-precision FP to packed dword integers with truncation)
    pub fn cvttps2dqXmmXmm(self: *X86Assembler, dest: XmmRegister, src: XmmRegister) !void {
        try self.emit(0xF3);
        const dest_ext = @intFromEnum(dest) >= 8;
        const src_ext = @intFromEnum(src) >= 8;
        if (dest_ext or src_ext) {
            try self.emitRex(false, dest_ext, false, src_ext);
        }
        try self.emit(0x0F);
        try self.emit(0x5B); // CVTTPS2DQ
        try self.emitModRm(0b11, dest.encoding(), src.encoding());
    }

    /// CVTTPD2DQ xmm, xmm (convert packed double-precision FP to packed dword integers with truncation)
    pub fn cvttpd2dqXmmXmm(self: *X86Assembler, dest: XmmRegister, src: XmmRegister) !void {
        try self.emit(0x66);
        const dest_ext = @intFromEnum(dest) >= 8;
        const src_ext = @intFromEnum(src) >= 8;
        if (dest_ext or src_ext) {
            try self.emitRex(false, dest_ext, false, src_ext);
        }
        try self.emit(0x0F);
        try self.emit(0xE6); // CVTTPD2DQ
        try self.emitModRm(0b11, dest.encoding(), src.encoding());
    }

    /// CVTDQ2PS xmm, xmm (convert packed dword integers to packed single-precision FP)
    pub fn cvtdq2psXmmXmm(self: *X86Assembler, dest: XmmRegister, src: XmmRegister) !void {
        const dest_ext = @intFromEnum(dest) >= 8;
        const src_ext = @intFromEnum(src) >= 8;
        if (dest_ext or src_ext) {
            try self.emitRex(false, dest_ext, false, src_ext);
        }
        try self.emit(0x0F);
        try self.emit(0x5B); // CVTDQ2PS
        try self.emitModRm(0b11, dest.encoding(), src.encoding());
    }

    /// CVTDQ2PD xmm, xmm (convert packed dword integers to packed double-precision FP)
    pub fn cvtdq2pdXmmXmm(self: *X86Assembler, dest: XmmRegister, src: XmmRegister) !void {
        try self.emit(0xF3);
        const dest_ext = @intFromEnum(dest) >= 8;
        const src_ext = @intFromEnum(src) >= 8;
        if (dest_ext or src_ext) {
            try self.emitRex(false, dest_ext, false, src_ext);
        }
        try self.emit(0x0F);
        try self.emit(0xE6); // CVTDQ2PD
        try self.emitModRm(0b11, dest.encoding(), src.encoding());
    }

    /// MOVSD xmm, xmm (move scalar double-precision floating-point value)
    pub fn movsdXmmXmm(self: *X86Assembler, dest: XmmRegister, src: XmmRegister) !void {
        try self.emit(0xF2);
        const dest_ext = @intFromEnum(dest) >= 8;
        const src_ext = @intFromEnum(src) >= 8;
        if (dest_ext or src_ext) {
            try self.emitRex(false, dest_ext, false, src_ext);
        }
        try self.emit(0x0F);
        try self.emit(0x10); // MOVSD
        try self.emitModRm(0b11, dest.encoding(), src.encoding());
    }

    /// MOVSS xmm, xmm (move scalar single-precision floating-point value)
    pub fn movssXmmXmm(self: *X86Assembler, dest: XmmRegister, src: XmmRegister) !void {
        try self.emit(0xF3);
        const dest_ext = @intFromEnum(dest) >= 8;
        const src_ext = @intFromEnum(src) >= 8;
        if (dest_ext or src_ext) {
            try self.emitRex(false, dest_ext, false, src_ext);
        }
        try self.emit(0x0F);
        try self.emit(0x10); // MOVSS
        try self.emitModRm(0b11, dest.encoding(), src.encoding());
    }

    /// MOVAPS xmm, xmm (move aligned packed single-precision floating-point values)
    pub fn movapsXmmXmm(self: *X86Assembler, dest: XmmRegister, src: XmmRegister) !void {
        const dest_ext = @intFromEnum(dest) >= 8;
        const src_ext = @intFromEnum(src) >= 8;
        if (dest_ext or src_ext) {
            try self.emitRex(false, dest_ext, false, src_ext);
        }
        try self.emit(0x0F);
        try self.emit(0x28); // MOVAPS
        try self.emitModRm(0b11, dest.encoding(), src.encoding());
    }

    /// MOVAPD xmm, xmm (move aligned packed double-precision floating-point values)
    pub fn movapdXmmXmm(self: *X86Assembler, dest: XmmRegister, src: XmmRegister) !void {
        try self.emit(0x66);
        const dest_ext = @intFromEnum(dest) >= 8;
        const src_ext = @intFromEnum(src) >= 8;
        if (dest_ext or src_ext) {
            try self.emitRex(false, dest_ext, false, src_ext);
        }
        try self.emit(0x0F);
        try self.emit(0x28); // MOVAPD
        try self.emitModRm(0b11, dest.encoding(), src.encoding());
    }

    /// ANDPS xmm, xmm (bitwise AND of packed single-precision floating-point values)
    pub fn andpsXmmXmm(self: *X86Assembler, dest: XmmRegister, src: XmmRegister) !void {
        const dest_ext = @intFromEnum(dest) >= 8;
        const src_ext = @intFromEnum(src) >= 8;
        if (dest_ext or src_ext) {
            try self.emitRex(false, dest_ext, false, src_ext);
        }
        try self.emit(0x0F);
        try self.emit(0x54); // ANDPS
        try self.emitModRm(0b11, dest.encoding(), src.encoding());
    }

    /// ANDPD xmm, xmm (bitwise AND of packed double-precision floating-point values)
    pub fn andpdXmmXmm(self: *X86Assembler, dest: XmmRegister, src: XmmRegister) !void {
        try self.emit(0x66);
        const dest_ext = @intFromEnum(dest) >= 8;
        const src_ext = @intFromEnum(src) >= 8;
        if (dest_ext or src_ext) {
            try self.emitRex(false, dest_ext, false, src_ext);
        }
        try self.emit(0x0F);
        try self.emit(0x54); // ANDPD
        try self.emitModRm(0b11, dest.encoding(), src.encoding());
    }

    /// ORPS xmm, xmm (bitwise OR of packed single-precision floating-point values)
    pub fn orpsXmmXmm(self: *X86Assembler, dest: XmmRegister, src: XmmRegister) !void {
        const dest_ext = @intFromEnum(dest) >= 8;
        const src_ext = @intFromEnum(src) >= 8;
        if (dest_ext or src_ext) {
            try self.emitRex(false, dest_ext, false, src_ext);
        }
        try self.emit(0x0F);
        try self.emit(0x56); // ORPS
        try self.emitModRm(0b11, dest.encoding(), src.encoding());
    }

    /// ORPD xmm, xmm (bitwise OR of packed double-precision floating-point values)
    pub fn orpdXmmXmm(self: *X86Assembler, dest: XmmRegister, src: XmmRegister) !void {
        try self.emit(0x66);
        const dest_ext = @intFromEnum(dest) >= 8;
        const src_ext = @intFromEnum(src) >= 8;
        if (dest_ext or src_ext) {
            try self.emitRex(false, dest_ext, false, src_ext);
        }
        try self.emit(0x0F);
        try self.emit(0x56); // ORPD
        try self.emitModRm(0b11, dest.encoding(), src.encoding());
    }

    /// XORPS xmm, xmm (bitwise XOR of packed single-precision floating-point values)
    pub fn xorpsXmmXmm(self: *X86Assembler, dest: XmmRegister, src: XmmRegister) !void {
        const dest_ext = @intFromEnum(dest) >= 8;
        const src_ext = @intFromEnum(src) >= 8;
        if (dest_ext or src_ext) {
            try self.emitRex(false, dest_ext, false, src_ext);
        }
        try self.emit(0x0F);
        try self.emit(0x57); // XORPS
        try self.emitModRm(0b11, dest.encoding(), src.encoding());
    }

    /// XORPD xmm, xmm (bitwise XOR of packed double-precision floating-point values)
    pub fn xorpdXmmXmm(self: *X86Assembler, dest: XmmRegister, src: XmmRegister) !void {
        try self.emit(0x66);
        const dest_ext = @intFromEnum(dest) >= 8;
        const src_ext = @intFromEnum(src) >= 8;
        if (dest_ext or src_ext) {
            try self.emitRex(false, dest_ext, false, src_ext);
        }
        try self.emit(0x0F);
        try self.emit(0x57); // XORPD
        try self.emitModRm(0b11, dest.encoding(), src.encoding());
    }

    /// MOVD xmm, r32 (move dword to xmm)
    pub fn movdXmmR(self: *X86Assembler, dest: XmmRegister, src: Register) !void {
        try self.emit(0x66); // Prefix
        const dest_ext = @intFromEnum(dest) >= 8;
        if (dest_ext or src.needsRex()) {
            try self.emitRex(false, dest_ext, false, src.needsRex());
        }
        try self.emit(0x0F);
        try self.emit(0x6E); // MOVD
        try self.emitModRm(0b11, dest.encoding(), src.encoding());
    }

    /// MOVD r32, xmm (move dword from xmm)
    pub fn movdRXmm(self: *X86Assembler, dest: Register, src: XmmRegister) !void {
        try self.emit(0x66); // Prefix
        const src_ext = @intFromEnum(src) >= 8;
        if (dest.needsRex() or src_ext) {
            try self.emitRex(false, src_ext, false, dest.needsRex());
        }
        try self.emit(0x0F);
        try self.emit(0x7E); // MOVD
        try self.emitModRm(0b11, src.encoding(), dest.encoding());
    }

    /// MOVQ xmm, r64 (move qword to xmm)
    pub fn movqXmmR(self: *X86Assembler, dest: XmmRegister, src: Register) !void {
        try self.emit(0x66); // Prefix
        const dest_ext = @intFromEnum(dest) >= 8;
        try self.emitRex(true, dest_ext, false, src.needsRex()); // REX.W for 64-bit
        try self.emit(0x0F);
        try self.emit(0x6E); // MOVQ
        try self.emitModRm(0b11, dest.encoding(), src.encoding());
    }

    /// MOVQ r64, xmm (move qword from xmm)
    pub fn movqRXmm(self: *X86Assembler, dest: Register, src: XmmRegister) !void {
        try self.emit(0x66); // Prefix
        const src_ext = @intFromEnum(src) >= 8;
        try self.emitRex(true, src_ext, false, dest.needsRex()); // REX.W for 64-bit
        try self.emit(0x0F);
        try self.emit(0x7E); // MOVQ
        try self.emitModRm(0b11, src.encoding(), dest.encoding());
    }

    /// Get final machine code
    pub fn getCode(self: *X86Assembler) []const u8 {
        return self.code.items;
    }

    /// Get mutable machine code (for branch fixups)
    pub fn getCodeMut(self: *X86Assembler) []u8 {
        return self.code.items;
    }
};

test "X86Assembler basic instructions" {
    var assembler = X86Assembler.init(std.testing.allocator);
    defer assembler.deinit();

    // MOV RAX, RBX
    try assembler.movRR(.rax, .rbx);

    // ADD RAX, 42
    try assembler.addRI(.rax, 42);

    // RET
    try assembler.ret();

    const code = assembler.getCode();
    try std.testing.expect(code.len > 0);
}

test "X86Assembler REX prefix" {
    var asmb = X86Assembler.init(std.testing.allocator);
    defer asmb.deinit();

    // MOV R8, R9 (requires REX)
    try asmb.movRR(.r8, .r9);

    const code = asmb.getCode();
    try std.testing.expect(code[0] == 0x4D); // REX.WRB
}
