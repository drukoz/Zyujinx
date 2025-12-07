// decoder.zig - ARM64/ARM32 instruction decoder

const std = @import("std");
const state = @import("state.zig");
const ir = @import("ir.zig");
const decoder_arm32 = @import("decoder_arm32.zig");

const ExecutionMode = state.ExecutionMode;
const RegisterSize = state.RegisterSize;
const ConditionCode = state.ConditionCode;

/// Decoder mode
pub const DecoderMode = enum {
    single_instruction,
    single_block,
    multiple_blocks,
};

/// Base opcode interface
pub const OpCode = struct {
    address: u64,
    raw_opcode: u32,
    opcode_size: u32,
    register_size: RegisterSize,
    mode: ExecutionMode,

    pub fn init(address: u64, opcode: u32, mode: ExecutionMode) OpCode {
        return .{
            .address = address,
            .raw_opcode = opcode,
            .opcode_size = if (mode == .thumb) 2 else 4,
            .register_size = if (mode == .aarch64) .int64 else .int32,
            .mode = mode,
        };
    }

    pub fn getBitsCount(self: OpCode) u32 {
        return self.register_size.getBitsCount();
    }

    pub fn getBytesCount(self: OpCode) u32 {
        return self.register_size.getBytesCount();
    }

    pub fn getOperandType(self: OpCode) ir.OperandType {
        return ir.OperandType.fromRegisterSize(self.register_size);
    }
};

/// ARM64-specific instruction types
pub const OpCodeAlu = struct {
    base: OpCode,
    rd: u5, // Destination register
    rn: u5, // First source register
    rm: u5, // Second source register

    pub fn init(address: u64, opcode: u32) OpCodeAlu {
        return .{
            .base = OpCode.init(address, opcode, .aarch64),
            .rd = @truncate((opcode >> 0) & 0x1F),
            .rn = @truncate((opcode >> 5) & 0x1F),
            .rm = @truncate((opcode >> 16) & 0x1F),
        };
    }
};

/// ARM64 ALU with immediate
pub const OpCodeAluImm = struct {
    base: OpCode,
    rd: u5,
    rn: u5,
    imm: u64,

    pub fn init(address: u64, opcode: u32) OpCodeAluImm {
        const imm12: u12 = @truncate((opcode >> 10) & 0xFFF);
        const shift: u2 = @truncate((opcode >> 22) & 0x3);

        return .{
            .base = OpCode.init(address, opcode, .aarch64),
            .rd = @truncate((opcode >> 0) & 0x1F),
            .rn = @truncate((opcode >> 5) & 0x1F),
            .imm = @as(u64, imm12) << (@as(u6, shift) * 12),
        };
    }
};

/// Branch with immediate
pub const OpCodeBImm = struct {
    base: OpCode,
    imm: i64,

    pub fn init(address: u64, opcode: u32) OpCodeBImm {
        // Extract 26-bit immediate and sign-extend
        const imm26: i32 = @bitCast(@as(u32, opcode & 0x03FFFFFF));
        const signed_imm = imm26 << 6 >> 4; // Sign extend and scale by 4

        return .{
            .base = OpCode.init(address, opcode, .aarch64),
            .imm = signed_imm,
        };
    }

    pub fn getTargetAddress(self: OpCodeBImm) u64 {
        return @intCast(@as(i64, @bitCast(self.base.address)) + self.imm);
    }
};

/// Branch with condition
pub const OpCodeBCond = struct {
    base: OpCode,
    cond: ConditionCode,
    imm: i64,

    pub fn init(address: u64, opcode: u32) OpCodeBCond {
        const imm19: i32 = @bitCast(@as(u32, (opcode >> 5) & 0x7FFFF));
        const signed_imm = imm19 << 13 >> 11; // Sign extend and scale by 4

        return .{
            .base = OpCode.init(address, opcode, .aarch64),
            .cond = ConditionCode.fromU4(@truncate(opcode & 0xF)),
            .imm = signed_imm,
        };
    }

    pub fn getTargetAddress(self: OpCodeBCond) u64 {
        return @intCast(@as(i64, @bitCast(self.base.address)) + self.imm);
    }
};

/// Branch to register
pub const OpCodeBReg = struct {
    base: OpCode,
    rn: u5, // Register containing target address
    branch_type: BranchType,

    pub const BranchType = enum {
        br, // Branch to register
        blr, // Branch with link to register
        ret, // Return
    };

    pub fn init(address: u64, opcode: u32) OpCodeBReg {
        const opc: u2 = @truncate((opcode >> 21) & 0x3);
        const branch_type: BranchType = switch (opc) {
            0b00 => .br,
            0b01 => .blr,
            0b10 => .ret,
            else => .br,
        };

        return .{
            .base = OpCode.init(address, opcode, .aarch64),
            .rn = @truncate((opcode >> 5) & 0x1F),
            .branch_type = branch_type,
        };
    }
};

/// Compare and branch (CBZ/CBNZ)
pub const OpCodeBCompare = struct {
    base: OpCode,
    rt: u5, // Register to test
    imm: i64,
    is_zero: bool, // true for CBZ, false for CBNZ

    pub fn init(address: u64, opcode: u32) OpCodeBCompare {
        const imm19: i32 = @bitCast(@as(u32, (opcode >> 5) & 0x7FFFF));
        const signed_imm = imm19 << 13 >> 11; // Sign extend and scale by 4

        return .{
            .base = OpCode.init(address, opcode, .aarch64),
            .rt = @truncate(opcode & 0x1F),
            .imm = signed_imm,
            .is_zero = ((opcode >> 24) & 1) == 0,
        };
    }

    pub fn getTargetAddress(self: OpCodeBCompare) u64 {
        return @intCast(@as(i64, @bitCast(self.base.address)) + self.imm);
    }
};

/// System instructions
pub const OpCodeSystem = struct {
    base: OpCode,
    op: u32,

    pub fn init(address: u64, opcode: u32) OpCodeSystem {
        return .{
            .base = OpCode.init(address, opcode, .aarch64),
            .op = opcode,
        };
    }
};

/// Move wide immediate (MOVZ, MOVN, MOVK)
pub const OpCodeMovWide = struct {
    base: OpCode,
    rd: u5,
    imm: u16,
    shift: u6, // Shift amount (0, 16, 32, 48)
    mov_type: MoveType,

    pub const MoveType = enum {
        movn, // Move NOT
        movz, // Move zero
        movk, // Move keep
    };

    pub fn init(address: u64, opcode: u32) OpCodeMovWide {
        const opc: u2 = @truncate((opcode >> 29) & 0x3);
        const hw: u2 = @truncate((opcode >> 21) & 0x3);

        const mov_type: MoveType = switch (opc) {
            0b00 => .movn,
            0b10 => .movz,
            0b11 => .movk,
            else => .movz,
        };

        return .{
            .base = OpCode.init(address, opcode, .aarch64),
            .rd = @truncate(opcode & 0x1F),
            .imm = @truncate((opcode >> 5) & 0xFFFF),
            .shift = @as(u6, hw) * 16,
            .mov_type = mov_type,
        };
    }

    pub fn getImmediate(self: OpCodeMovWide) u64 {
        const shifted = @as(u64, self.imm) << self.shift;
        return switch (self.mov_type) {
            .movn => ~shifted,
            .movz, .movk => shifted,
        };
    }
};

/// Logical operations with shifted register
pub const OpCodeAluRs = struct {
    base: OpCode,
    rd: u5,
    rn: u5,
    rm: u5,
    shift_type: ShiftType,
    shift_amount: u6,

    pub const ShiftType = enum(u2) {
        lsl = 0b00,
        lsr = 0b01,
        asr = 0b10,
        ror = 0b11,
    };

    pub fn init(address: u64, opcode: u32) OpCodeAluRs {
        const shift_bits: u2 = @truncate((opcode >> 22) & 0x3);

        return .{
            .base = OpCode.init(address, opcode, .aarch64),
            .rd = @truncate(opcode & 0x1F),
            .rn = @truncate((opcode >> 5) & 0x1F),
            .rm = @truncate((opcode >> 16) & 0x1F),
            .shift_type = @enumFromInt(shift_bits),
            .shift_amount = @truncate((opcode >> 10) & 0x3F),
        };
    }
};

/// Load/Store operations
pub const OpCodeMemImm = struct {
    base: OpCode,
    rt: u5, // Target register
    rn: u5, // Base address register
    imm: i64, // Immediate offset
    size: u2, // Access size (0=byte, 1=half, 2=word, 3=double)
    is_load: bool,
    write_back: bool, // Pre/post index mode
    post_index: bool, // true=post-index, false=pre-index

    pub fn init(address: u64, opcode: u32) OpCodeMemImm {
        const size_bits: u2 = @truncate((opcode >> 30) & 0x3);
        const imm12: u12 = @truncate((opcode >> 10) & 0xFFF);

        return .{
            .base = OpCode.init(address, opcode, .aarch64),
            .rt = @truncate((opcode >> 0) & 0x1F),
            .rn = @truncate((opcode >> 5) & 0x1F),
            .imm = @as(i64, imm12) << size_bits, // Scale by size
            .size = size_bits,
            .is_load = ((opcode >> 22) & 1) != 0,
            .write_back = false,
            .post_index = false,
        };
    }

    pub fn getAccessSize(self: OpCodeMemImm) u32 {
        return @as(u32, 1) << self.size;
    }
};

/// Load/Store with register offset
pub const OpCodeMemReg = struct {
    base: OpCode,
    rt: u5, // Target register
    rn: u5, // Base address register
    rm: u5, // Offset register
    size: u2, // Access size (0=byte, 1=half, 2=word, 3=double)
    is_load: bool,
    extend: ExtendType, // Extension type for offset register
    shift: u3, // Shift amount for offset

    pub const ExtendType = enum(u3) {
        uxtb = 0b000, // Zero-extend byte
        uxth = 0b001, // Zero-extend halfword
        uxtw = 0b010, // Zero-extend word
        uxtx = 0b011, // Zero-extend doubleword
        sxtb = 0b100, // Sign-extend byte
        sxth = 0b101, // Sign-extend halfword
        sxtw = 0b110, // Sign-extend word
        sxtx = 0b111, // Sign-extend doubleword
    };

    pub fn init(address: u64, opcode: u32) OpCodeMemReg {
        const size_bits: u2 = @truncate((opcode >> 30) & 0x3);
        const option: u3 = @truncate((opcode >> 13) & 0x7);
        const s_bit: u1 = @truncate((opcode >> 12) & 1);

        return .{
            .base = OpCode.init(address, opcode, .aarch64),
            .rt = @truncate((opcode >> 0) & 0x1F),
            .rn = @truncate((opcode >> 5) & 0x1F),
            .rm = @truncate((opcode >> 16) & 0x1F),
            .size = size_bits,
            .is_load = ((opcode >> 22) & 1) != 0,
            .extend = @enumFromInt(option),
            .shift = if (s_bit != 0) size_bits else 0,
        };
    }

    pub fn getAccessSize(self: OpCodeMemReg) u32 {
        return @as(u32, 1) << self.size;
    }
};

/// Load literal (PC-relative)
pub const OpCodeMemLit = struct {
    base: OpCode,
    rt: u5, // Target register
    imm: i64, // PC-relative offset
    size: u2, // Access size (2=word, 3=double)
    is_prefetch: bool, // true for PRFM

    pub fn init(address: u64, opcode: u32) OpCodeMemLit {
        // Extract 19-bit immediate and sign-extend
        const imm19: i32 = @bitCast(@as(u32, (opcode >> 5) & 0x7FFFF));
        const signed_imm = (imm19 << 13) >> 11; // Sign extend and scale by 4

        const opc: u2 = @truncate((opcode >> 30) & 0x3);
        const size_bits: u2 = if (opc == 0b00) 2 else 3; // 32-bit or 64-bit

        return .{
            .base = OpCode.init(address, opcode, .aarch64),
            .rt = @truncate(opcode & 0x1F),
            .imm = signed_imm,
            .size = size_bits,
            .is_prefetch = (opc == 0b11),
        };
    }

    pub fn getTargetAddress(self: OpCodeMemLit) u64 {
        return @bitCast(@as(i64, @bitCast(self.base.address)) + self.imm);
    }
};

/// Load/Store Pair
pub const OpCodeMemPair = struct {
    base: OpCode,
    rt: u5, // First register
    rt2: u5, // Second register
    rn: u5, // Base address register
    imm: i64, // Immediate offset (scaled)
    is_load: bool,
    pre_index: bool, // Pre-index or post-index mode

    pub fn init(address: u64, opcode: u32) OpCodeMemPair {
        const size: u2 = @truncate((opcode >> 30) & 0x3);
        const imm7: i8 = @bitCast(@as(u8, @truncate((opcode >> 15) & 0x7F)));
        const scale: u3 = @as(u3, 2) + @as(u3, size); // Scale factor is 4 or 8 bytes

        return .{
            .base = OpCode.init(address, opcode, .aarch64),
            .rt = @truncate(opcode & 0x1F),
            .rt2 = @truncate((opcode >> 10) & 0x1F),
            .rn = @truncate((opcode >> 5) & 0x1F),
            .imm = @as(i64, imm7) << scale,
            .is_load = ((opcode >> 22) & 1) != 0,
            .pre_index = ((opcode >> 24) & 1) != 0,
        };
    }
};

/// Prefetch memory (PRFM)
pub const OpCodePrefetch = struct {
    base: OpCode,
    prfop: u5, // Prefetch operation (Rt field repurposed)
    addressing: AddressingMode,

    // For immediate/unscaled addressing
    rn: u5, // Base address register
    imm: i64, // Immediate offset

    // For register addressing
    rm: u5, // Offset register
    extend: OpCodeMemReg.ExtendType,
    shift: u3,

    pub const AddressingMode = enum {
        immediate, // PRFM (immediate)
        literal, // PRFM (literal) - PC-relative
        register, // PRFM (register)
        unscaled, // PRFUM (unscaled offset)
    };

    pub const PrefetchOp = enum(u5) {
        pld_l1_keep = 0b00000, // Prefetch for load, L1 cache, temporal locality
        pli_l1_keep = 0b00001, // Prefetch for instruction, L1 cache, temporal locality
        pld_l1_strm = 0b00010, // Prefetch for load, L1 cache, streaming
        pli_l1_strm = 0b00011, // Prefetch for instruction, L1 cache, streaming
        pld_l2_keep = 0b00100, // Prefetch for load, L2 cache, temporal locality
        pli_l2_keep = 0b00101, // Prefetch for instruction, L2 cache, temporal locality
        pld_l2_strm = 0b00110, // Prefetch for load, L2 cache, streaming
        pli_l2_strm = 0b00111, // Prefetch for instruction, L2 cache, streaming
        pld_l3_keep = 0b01000, // Prefetch for load, L3 cache, temporal locality
        pli_l3_keep = 0b01001, // Prefetch for instruction, L3 cache, temporal locality
        pld_l3_strm = 0b01010, // Prefetch for load, L3 cache, streaming
        pli_l3_strm = 0b01011, // Prefetch for instruction, L3 cache, streaming
        pst_l1_keep = 0b10000, // Prefetch for store, L1 cache, temporal locality
        pst_l1_strm = 0b10010, // Prefetch for store, L1 cache, streaming
        pst_l2_keep = 0b10100, // Prefetch for store, L2 cache, temporal locality
        pst_l2_strm = 0b10110, // Prefetch for store, L2 cache, streaming
        pst_l3_keep = 0b11000, // Prefetch for store, L3 cache, temporal locality
        pst_l3_strm = 0b11010, // Prefetch for store, L3 cache, streaming
        _,
    };

    pub fn initImmediate(address: u64, opcode: u32) OpCodePrefetch {
        const imm12: u12 = @truncate((opcode >> 10) & 0xFFF);
        return .{
            .base = OpCode.init(address, opcode, .aarch64),
            .prfop = @truncate(opcode & 0x1F),
            .addressing = .immediate,
            .rn = @truncate((opcode >> 5) & 0x1F),
            .imm = @as(i64, imm12) << 3, // Scale by 8 for 64-bit addressing
            .rm = 0,
            .extend = .uxtx,
            .shift = 0,
        };
    }

    pub fn initLiteral(address: u64, opcode: u32) OpCodePrefetch {
        // Extract 19-bit immediate and sign-extend
        const imm19: i32 = @bitCast(@as(u32, (opcode >> 5) & 0x7FFFF));
        const signed_imm = (imm19 << 13) >> 11; // Sign extend and scale by 4

        return .{
            .base = OpCode.init(address, opcode, .aarch64),
            .prfop = @truncate(opcode & 0x1F),
            .addressing = .literal,
            .rn = 31, // XZR/SP (not used for PC-relative)
            .imm = signed_imm,
            .rm = 0,
            .extend = .uxtx,
            .shift = 0,
        };
    }

    pub fn initRegister(address: u64, opcode: u32) OpCodePrefetch {
        const option: u3 = @truncate((opcode >> 13) & 0x7);
        const s_bit: u1 = @truncate((opcode >> 12) & 1);

        return .{
            .base = OpCode.init(address, opcode, .aarch64),
            .prfop = @truncate(opcode & 0x1F),
            .addressing = .register,
            .rn = @truncate((opcode >> 5) & 0x1F),
            .imm = 0,
            .rm = @truncate((opcode >> 16) & 0x1F),
            .extend = @enumFromInt(option),
            .shift = if (s_bit != 0) 3 else 0, // Shift by 3 for 8-byte scale
        };
    }

    pub fn initUnscaled(address: u64, opcode: u32) OpCodePrefetch {
        // PRFUM - unscaled offset (9-bit signed immediate)
        // Extract 9 bits and sign-extend to i16
        const imm9_raw: u9 = @truncate((opcode >> 12) & 0x1FF);
        const imm9_signed: i9 = @bitCast(imm9_raw);
        const imm9: i64 = @as(i64, imm9_signed); // Sign-extends automatically

        return .{
            .base = OpCode.init(address, opcode, .aarch64),
            .prfop = @truncate(opcode & 0x1F),
            .addressing = .unscaled,
            .rn = @truncate((opcode >> 5) & 0x1F),
            .imm = imm9,
            .rm = 0,
            .extend = .uxtx,
            .shift = 0,
        };
    }

    pub fn getTargetAddress(self: OpCodePrefetch) u64 {
        if (self.addressing == .literal) {
            return @bitCast(@as(i64, @bitCast(self.base.address)) + self.imm);
        }
        return 0; // For other modes, address is computed at runtime
    }
};

/// Atomic memory operations (LDADD, LDCLR, LDEOR, etc.)
pub const OpCodeAtomic = struct {
    base: OpCode,
    rs: u5, // Source register (data)
    rt: u5, // Target register (result)
    rn: u5, // Address register
    op: AtomicOp,
    size: u2, // 0=byte, 1=half, 2=word, 3=double
    acquire: bool,
    release: bool,

    pub const AtomicOp = enum {
        add,
        clr,
        eor,
        set,
        smax,
        smin,
        umax,
        umin,
        swp,
    };

    pub fn init(address: u64, opcode: u32) OpCodeAtomic {
        const opc: u3 = @truncate((opcode >> 12) & 0x7);
        const op_enum: AtomicOp = switch (opc) {
            0b000 => .add,
            0b001 => .clr,
            0b010 => .eor,
            0b011 => .set,
            0b100 => .smax,
            0b101 => .smin,
            0b110 => .umax,
            0b111 => .umin,
        };

        return .{
            .base = OpCode.init(address, opcode, .aarch64),
            .rs = @truncate((opcode >> 16) & 0x1F),
            .rt = @truncate(opcode & 0x1F),
            .rn = @truncate((opcode >> 5) & 0x1F),
            .op = op_enum,
            .size = @truncate((opcode >> 30) & 0x3),
            .acquire = ((opcode >> 23) & 1) != 0,
            .release = ((opcode >> 22) & 1) != 0,
        };
    }
};

/// Exclusive load/store (LDXR, STXR, LDAXR, STLXR, LDAR, STLR)
pub const OpCodeMemEx = struct {
    base: OpCode,
    rt: u5, // Target/source register
    rt2: u5, // Second register (for pair operations)
    rn: u5, // Address register
    rs: u5, // Status register (for stores)
    is_load: bool,
    is_pair: bool, // true for LDXP/STXP/LDAXP/STLXP
    size: u2,
    acquire: bool,
    release: bool,
    is_exclusive: bool, // false for non-exclusive LDAR/STLR

    pub fn init(address: u64, opcode: u32) OpCodeMemEx {
        const o0 = (opcode >> 15) & 1; // Acquire/Release bit
        const l_bit = (opcode >> 22) & 1; // Load bit
        const o1 = (opcode >> 21) & 1; // Pair bit
        const size_bits: u2 = @truncate((opcode >> 30) & 0x3);

        // Decode acquire/release semantics
        // Bit 15 in exclusive operations indicates:
        // - For loads: acquire (LDAXR, LDAR)
        // - For stores: release (STLXR, STLR)
        const is_load_op = l_bit != 0;
        const has_ordering = o0 != 0;

        // Determine if this is a pure load-acquire/store-release (non-exclusive)
        // LDAR: size 1x, opc=110, L=1, o0=1
        // STLR: size 1x, opc=100, L=0, o0=1
        const is_non_exclusive = ((opcode >> 23) & 1) != 0; // Bit 23 distinguishes LDAR/STLR

        return .{
            .base = OpCode.init(address, opcode, .aarch64),
            .rt = @truncate(opcode & 0x1F),
            .rt2 = @truncate((opcode >> 10) & 0x1F),
            .rn = @truncate((opcode >> 5) & 0x1F),
            .rs = @truncate((opcode >> 16) & 0x1F),
            .is_load = is_load_op,
            .is_pair = o1 != 0,
            .size = size_bits,
            .acquire = is_load_op and has_ordering,
            .release = !is_load_op and has_ordering,
            .is_exclusive = !is_non_exclusive,
        };
    }

    pub fn getAccessSize(self: OpCodeMemEx) u32 {
        const base_size = @as(u32, 1) << self.size;
        return if (self.is_pair) base_size * 2 else base_size;
    }
};

/// Floating-point operations
pub const OpCodeFP = struct {
    base: OpCode,
    rd: u5, // Destination register (V register)
    rn: u5, // First source register
    rm: u5, // Second source register
    fp_type: FPType,
    op: FPOp,

    pub const FPType = enum(u2) {
        single = 0b00, // 32-bit float
        double = 0b01, // 64-bit float
        half = 0b11, // 16-bit float
    };

    pub const FPOp = enum {
        fadd,
        fsub,
        fmul,
        fdiv,
        fmax,
        fmin,
        fmadd,
        fmsub,
        fnmadd,
        fnmsub,
        fcmp,
        fcmpe,
        fcsel,
        fabs,
        fneg,
        fsqrt,
        fcvt,
        scvtf, // Signed integer to float
        ucvtf, // Unsigned integer to float
        fcvtzs, // Float to signed integer (round toward zero)
        fcvtzu, // Float to unsigned integer (round toward zero)
        fmov,
    };

    pub fn init(address: u64, opcode: u32, op: FPOp) OpCodeFP {
        const ftype: u2 = @truncate((opcode >> 22) & 0x3);

        return .{
            .base = OpCode.init(address, opcode, .aarch64),
            .rd = @truncate(opcode & 0x1F),
            .rn = @truncate((opcode >> 5) & 0x1F),
            .rm = @truncate((opcode >> 16) & 0x1F),
            .fp_type = @enumFromInt(ftype),
            .op = op,
        };
    }
};

/// SIMD/NEON vector operations
pub const OpCodeSimd = struct {
    base: OpCode,
    rd: u5, // Destination vector register
    rn: u5, // First source vector register
    rm: u5, // Second source vector register
    op: SimdOp,
    size: u2, // Element size (0=8bit, 1=16bit, 2=32bit, 3=64bit)
    q: bool, // 0=64bit vector (D), 1=128bit vector (Q)

    pub const SimdOp = enum {
        // Arithmetic
        add,
        sub,
        mul,
        mla, // Multiply-accumulate
        mls, // Multiply-subtract
        addp, // Pairwise add
        // Logical
        and_,
        orr,
        eor,
        bic,
        // Comparison
        cmeq,
        cmge,
        cmgt,
        cmle,
        cmlt,
        // Shift
        shl,
        sshr,
        ushr,
        ssra,
        usra,
        // Float
        fadd,
        fsub,
        fmul,
        fdiv,
        fmax,
        fmin,
        // Data movement
        mov,
        dup,
        ins,
        ext,
        // Table lookup
        tbl,
        tbx,
    };

    pub fn init(address: u64, opcode: u32, op: SimdOp) OpCodeSimd {
        return .{
            .base = OpCode.init(address, opcode, .aarch64),
            .rd = @truncate(opcode & 0x1F),
            .rn = @truncate((opcode >> 5) & 0x1F),
            .rm = @truncate((opcode >> 16) & 0x1F),
            .op = op,
            .size = @truncate((opcode >> 22) & 0x3),
            .q = ((opcode >> 30) & 1) != 0,
        };
    }
};

/// Multiply-accumulate operations
pub const OpCodeMul = struct {
    base: OpCode,
    rd: u5, // Destination
    rn: u5, // First multiplicand
    rm: u5, // Second multiplicand
    ra: u5, // Addend/accumulator
    op: MulOp,

    pub const MulOp = enum {
        madd, // Multiply-add
        msub, // Multiply-subtract
        smull, // Signed multiply long
        umull, // Unsigned multiply long
        smulh, // Signed multiply high
        umulh, // Unsigned multiply high
    };

    pub fn init(address: u64, opcode: u32, op: MulOp) OpCodeMul {
        return .{
            .base = OpCode.init(address, opcode, .aarch64),
            .rd = @truncate(opcode & 0x1F),
            .rn = @truncate((opcode >> 5) & 0x1F),
            .rm = @truncate((opcode >> 16) & 0x1F),
            .ra = @truncate((opcode >> 10) & 0x1F),
            .op = op,
        };
    }
};

/// Conditional select operations (CSEL, CSINC, CSINV, CSNEG)
pub const OpCodeConditionalSelect = struct {
    base: OpCode,
    rd: u5,
    rn: u5, // First source register
    rm: u5, // Second source register
    cond: ConditionCode,
    op: CondSelectOp,

    pub const CondSelectOp = enum {
        csel, // Conditional select
        csinc, // Conditional select increment
        csinv, // Conditional select invert
        csneg, // Conditional select negate
    };

    pub fn init(address: u64, opcode: u32) OpCodeConditionalSelect {
        const op2: u2 = @truncate((opcode >> 10) & 0x3);
        const cond_enum: CondSelectOp = switch (op2) {
            0b00 => .csel,
            0b01 => .csinc,
            0b10 => .csinv,
            0b11 => .csneg,
        };

        return .{
            .base = OpCode.init(address, opcode, .aarch64),
            .rd = @truncate(opcode & 0x1F),
            .rn = @truncate((opcode >> 5) & 0x1F),
            .rm = @truncate((opcode >> 16) & 0x1F),
            .cond = ConditionCode.fromU4(@truncate((opcode >> 12) & 0xF)),
            .op = cond_enum,
        };
    }
};

/// Conditional compare operations (CCMN, CCMP)
pub const OpCodeConditionalCompare = struct {
    base: OpCode,
    rn: u5, // First source register
    rm_or_imm: u5, // Second source register or immediate
    nzcv: u4, // Flags to set if condition is false
    cond: ConditionCode,
    is_immediate: bool,
    is_adds: bool, // true for CCMN (adds), false for CCMP (subs)

    pub fn init(address: u64, opcode: u32) OpCodeConditionalCompare {
        const is_imm = ((opcode >> 11) & 1) != 0;
        const is_ccmn = ((opcode >> 30) & 1) == 0; // 0 for CCMN, 1 for CCMP

        return .{
            .base = OpCode.init(address, opcode, .aarch64),
            .rn = @truncate((opcode >> 5) & 0x1F),
            .rm_or_imm = @truncate((opcode >> 16) & 0x1F),
            .nzcv = @truncate(opcode & 0xF),
            .cond = ConditionCode.fromU4(@truncate((opcode >> 12) & 0xF)),
            .is_immediate = is_imm,
            .is_adds = is_ccmn,
        };
    }
};

/// Tagged arithmetic operations (ADDG, SUBG, SUBP, GMI)
pub const OpCodeTaggedArithmetic = struct {
    base: OpCode,
    rd: u5,
    rn: u5,
    rm: u5, // Used for SUBP, GMI
    uimm6: u6, // Offset granules (ADDG, SUBG)
    uimm4: u4, // Tag offset (ADDG, SUBG)
    op: TaggedOp,

    pub const TaggedOp = enum {
        addg, // Add with tag
        subg, // Subtract pointer with tag
        subp, // Subtract pointer (no tag)
        gmi, // Tag mask insert
    };

    pub fn init(address: u64, opcode: u32, op: TaggedOp) OpCodeTaggedArithmetic {
        return .{
            .base = OpCode.init(address, opcode, .aarch64),
            .rd = @truncate(opcode & 0x1F),
            .rn = @truncate((opcode >> 5) & 0x1F),
            .rm = @truncate((opcode >> 16) & 0x1F),
            .uimm6 = @truncate((opcode >> 16) & 0x3F),
            .uimm4 = @truncate((opcode >> 10) & 0xF),
            .op = op,
        };
    }
};

/// Bit manipulation operations
pub const OpCodeBitfield = struct {
    base: OpCode,
    rd: u5,
    rn: u5,
    immr: u6, // Right rotate amount
    imms: u6, // Leftmost bit position
    op: BitfieldOp,

    pub const BitfieldOp = enum {
        sbfm, // Signed bitfield move
        bfm, // Bitfield move
        ubfm, // Unsigned bitfield move
    };

    pub fn init(address: u64, opcode: u32, op: BitfieldOp) OpCodeBitfield {
        return .{
            .base = OpCode.init(address, opcode, .aarch64),
            .rd = @truncate(opcode & 0x1F),
            .rn = @truncate((opcode >> 5) & 0x1F),
            .immr = @truncate((opcode >> 16) & 0x3F),
            .imms = @truncate((opcode >> 10) & 0x3F),
            .op = op,
        };
    }
};

/// Cryptographic operations (AES, SHA)
pub const OpCodeCrypto = struct {
    base: OpCode,
    rd: u5,
    rn: u5,
    rm: u5,
    op: CryptoOp,

    pub const CryptoOp = enum {
        // AES
        aese, // AES single round encryption
        aesd, // AES single round decryption
        aesmc, // AES mix columns
        aesimc, // AES inverse mix columns
        // SHA
        sha1c,
        sha1p,
        sha1m,
        sha1h,
        sha1su0,
        sha1su1,
        sha256h,
        sha256h2,
        sha256su0,
        sha256su1,
    };

    pub fn init(address: u64, opcode: u32, op: CryptoOp) OpCodeCrypto {
        return .{
            .base = OpCode.init(address, opcode, .aarch64),
            .rd = @truncate(opcode & 0x1F),
            .rn = @truncate((opcode >> 5) & 0x1F),
            .rm = @truncate((opcode >> 16) & 0x1F),
            .op = op,
        };
    }
};

/// Decoder for ARM64/ARM32 instructions
pub const Decoder = struct {
    allocator: std.mem.Allocator,
    mode: ExecutionMode,
    decoder_mode: DecoderMode,

    pub fn init(allocator: std.mem.Allocator, mode: ExecutionMode, decoder_mode: DecoderMode) Decoder {
        return .{
            .allocator = allocator,
            .mode = mode,
            .decoder_mode = decoder_mode,
        };
    }

    /// Decode a single instruction at the given address
    pub fn decode(self: *Decoder, address: u64, opcode: u32) !OpCode {
        // ARM32/Thumb-2 decoding
        if (self.mode == .aarch32 or self.mode == .thumb) {
            const is_thumb = (self.mode == .thumb);
            const decoded_arm32 = decoder_arm32.decodeArm32(address, opcode, is_thumb);
            if (decoded_arm32) |_| {
                return OpCode.init(address, opcode, self.mode);
            }
            // Return generic opcode if no match found
            return OpCode.init(address, opcode, self.mode);
        }

        // Comprehensive opcode classification for ARM64
        if (self.mode == .aarch64) {
            // ARM64 instruction encoding uses bits [28:25] for primary classification
            const op0 = (opcode >> 25) & 0xF;
            const op1 = (opcode >> 26) & 0x3F; // Full 6-bit for more specific matching

            // Detailed ARM64 instruction decoding based on ARM Architecture Reference Manual
            return switch (op0) {
                // Reserved/Unallocated
                0b0000 => blk: {
                    if ((opcode & 0x1F000000) == 0x00000000) {
                        // UDF (Permanently Undefined)
                        _ = OpCodeSystem.init(address, opcode);
                    }
                    break :blk OpCode.init(address, opcode, .aarch64);
                },

                // Data processing - immediate
                0b0001, 0b0010 => blk: {
                    const op2 = (opcode >> 23) & 0x7;
                    if (op2 <= 0b010) {
                        // PC-rel. addressing (ADR, ADRP)
                        _ = OpCodeAluImm.init(address, opcode);
                    } else if (op2 == 0b100) {
                        // Add/subtract (immediate)
                        _ = OpCodeAluImm.init(address, opcode);
                    } else if (op2 == 0b101) {
                        // Add/subtract (immediate, with tags) - ADDG, SUBG
                        const opc = (opcode >> 30) & 0x3;
                        if (opc == 0b10 and ((opcode >> 29) & 1) == 1) {
                            // ADDG instruction
                            _ = OpCodeTaggedArithmetic.init(address, opcode, .addg);
                        } else if (opc == 0b11 and ((opcode >> 29) & 1) == 1) {
                            // SUBG instruction
                            _ = OpCodeTaggedArithmetic.init(address, opcode, .subg);
                        } else {
                            _ = OpCodeAluImm.init(address, opcode);
                        }
                    } else if (op2 == 0b110) {
                        // Logical (immediate)
                        _ = OpCodeAluImm.init(address, opcode);
                    } else if (op2 == 0b111) {
                        // Move wide (immediate) - MOVZ, MOVN, MOVK
                        _ = OpCodeMovWide.init(address, opcode);
                    }
                    break :blk OpCode.init(address, opcode, .aarch64);
                },

                // Branch, exception generation and system instructions
                0b0101 => blk: {
                    if ((op1 & 0b111100) == 0b010100) {
                        // Compare and branch (immediate) - CBZ, CBNZ
                        _ = OpCodeBCompare.init(address, opcode);
                    } else if ((op1 & 0b111100) == 0b011100) {
                        // Test and branch (immediate) - TBZ, TBNZ
                        _ = OpCodeBCompare.init(address, opcode);
                    } else if (op1 == 0b000101) {
                        // Unconditional branch (immediate) - B
                        _ = OpCodeBImm.init(address, opcode);
                    } else if (op1 == 0b100101) {
                        // Branch with link - BL
                        _ = OpCodeBImm.init(address, opcode);
                    } else if ((op1 & 0b111110) == 0b010101) {
                        // Conditional branch (immediate) - B.cond
                        _ = OpCodeBCond.init(address, opcode);
                    } else if ((op1 & 0b111110) == 0b110100) {
                        // Exception generation
                        _ = OpCodeSystem.init(address, opcode);
                    } else if ((op1 & 0b111111) == 0b110101) {
                        // System instructions with register argument
                        _ = OpCodeSystem.init(address, opcode);
                    } else if ((op1 & 0b111110) == 0b110110) {
                        // Unconditional branch (register) - BR, BLR, RET
                        _ = OpCodeBReg.init(address, opcode);
                    }
                    break :blk OpCode.init(address, opcode, .aarch64);
                },

                // Loads and stores
                0b0100, 0b0110, 0b1100, 0b1110 => blk: {
                    const ls_op0 = (opcode >> 28) & 0xF;
                    const ls_op2 = (opcode >> 23) & 0x3;
                    const ls_op3 = (opcode >> 16) & 0x3F;
                    const ls_op4 = (opcode >> 10) & 0x3;

                    // Load/Store exclusive/ordered
                    // Pattern: 001000xx0xxxxxxx1xxxxxxxxxxxxx (STXR, STLXR, STXP, STLXP)
                    // Pattern: 001000xx1xxxxxxx1xxxxxxxxxxxxx (LDXR, LDAXR, LDXP, LDAXP)
                    // Pattern: 001000x10xxxxxxx1xxxxxxxxxxxxx (STLR - Store-Release)
                    // Pattern: 001000x11xxxxxxx1xxxxxxxxxxxxx (LDAR - Load-Acquire)
                    if ((opcode >> 24) & 0x3F == 0b001000 and ((opcode >> 15) & 1) != 0) {
                        _ = OpCodeMemEx.init(address, opcode);
                    }
                    // Load register literal (PC-relative)
                    // Pattern: xx011000xxxxxxxxxxxxxxxxxxxxxxxx (LDR literal, LDRSW literal, PRFM literal)
                    else if ((opcode >> 24) & 0x3F == 0b011000) {
                        const opc = (opcode >> 30) & 0x3;
                        if (opc == 0b11) {
                            // PRFM (literal)
                            _ = OpCodePrefetch.initLiteral(address, opcode);
                        } else {
                            // LDR/LDRSW (literal)
                            _ = OpCodeMemLit.init(address, opcode);
                        }
                    }
                    // Load/store pair
                    // Pattern: xx10100xxxxxxxxxxxxxxxxxxxxx (LDP, LDPSW, STP)
                    else if ((opcode >> 27) & 0x1F == 0b10101) {
                        _ = OpCodeMemPair.init(address, opcode);
                    }
                    // Atomic memory operations
                    // Pattern: xx111000001xxxxxxxxx00xxxxxxxxxx (LDADD, LDCLR, LDEOR, LDSET, etc.)
                    else if ((ls_op0 & 0b0011) == 0b0011 and ls_op2 == 0b00 and ls_op3 == 0b000001 and ls_op4 == 0b00) {
                        _ = OpCodeAtomic.init(address, opcode);
                    }
                    // Load/store register (unscaled immediate)
                    // Pattern: xx111000x00xxxxxxxxxxxxxxxxxxxxx (LDUR, STUR, LDURSW, PRFUM)
                    else if ((opcode >> 21) & 0x7F == 0b1110000) {
                        const size = (opcode >> 30) & 0x3;
                        const opc = (opcode >> 22) & 0x3;
                        if (size == 0b11 and opc == 0b10) {
                            // PRFUM (prefetch unscaled)
                            _ = OpCodePrefetch.initUnscaled(address, opcode);
                        } else {
                            // LDUR, STUR, etc.
                            _ = OpCodeMemImm.init(address, opcode);
                        }
                    }
                    // Load/store register (immediate post-indexed)
                    // Pattern: xx111000x00xxxxxxxxx01xxxxxxxxxx
                    else if ((opcode >> 21) & 0x7F == 0b1110000 and ((opcode >> 10) & 0x3) == 0b01) {
                        _ = OpCodeMemImm.init(address, opcode);
                    }
                    // Load/store register (immediate pre-indexed)
                    // Pattern: xx111000x00xxxxxxxxx11xxxxxxxxxx
                    else if ((opcode >> 21) & 0x7F == 0b1110000 and ((opcode >> 10) & 0x3) == 0b11) {
                        _ = OpCodeMemImm.init(address, opcode);
                    }
                    // Load/store register (register offset)
                    // Pattern: xx111000x01xxxxxxxxx10xxxxxxxxxx
                    else if ((opcode >> 21) & 0x7F == 0b1110001 and ((opcode >> 10) & 0x3) == 0b10) {
                        const size = (opcode >> 30) & 0x3;
                        const opc = (opcode >> 22) & 0x3;
                        if (size == 0b11 and opc == 0b10) {
                            // PRFM (register)
                            _ = OpCodePrefetch.initRegister(address, opcode);
                        } else {
                            // LDR, STR, etc. with register offset
                            _ = OpCodeMemReg.init(address, opcode);
                        }
                    }
                    // Load/store register (unsigned immediate)
                    // Pattern: xx11100x1xxxxxxxxxxxxxxxxxxxxxxx (LDR, STR, LDRH, STRH, LDRB, STRB, etc.)
                    else if ((opcode >> 24) & 0x3F == 0b111001) {
                        const size = (opcode >> 30) & 0x3;
                        const opc = (opcode >> 22) & 0x3;
                        if (size == 0b11 and opc == 0b10) {
                            // PRFM (immediate)
                            _ = OpCodePrefetch.initImmediate(address, opcode);
                        } else {
                            // LDR, STR, etc. with unsigned immediate
                            _ = OpCodeMemImm.init(address, opcode);
                        }
                    }
                    // Fallback for any other load/store patterns
                    else {
                        _ = OpCodeMemImm.init(address, opcode);
                    }
                    break :blk OpCode.init(address, opcode, .aarch64);
                },

                // Data processing - register
                0b0111 => blk: {
                    const fp_op1 = (opcode >> 28) & 0xF;
                    const fp_op2 = (opcode >> 19) & 0x1F;

                    // Floating-point data processing
                    if ((fp_op1 & 0b0101) == 0b0101 and (fp_op2 & 0b10000) == 0) {
                        const opcode_bits = (opcode >> 12) & 0xF;

                        if (opcode_bits == 0b0000) {
                            _ = OpCodeFP.init(address, opcode, .fmul);
                        } else if (opcode_bits == 0b0001) {
                            _ = OpCodeFP.init(address, opcode, .fdiv);
                        } else if (opcode_bits == 0b0010) {
                            _ = OpCodeFP.init(address, opcode, .fadd);
                        } else if (opcode_bits == 0b0011) {
                            _ = OpCodeFP.init(address, opcode, .fsub);
                        } else if (opcode_bits == 0b0100) {
                            _ = OpCodeFP.init(address, opcode, .fmax);
                        } else if (opcode_bits == 0b0101) {
                            _ = OpCodeFP.init(address, opcode, .fmin);
                        } else if (opcode_bits == 0b1000) {
                            _ = OpCodeFP.init(address, opcode, .fcvt);
                        } else if (opcode_bits == 0b1100) {
                            _ = OpCodeFP.init(address, opcode, .fabs);
                        } else if (opcode_bits == 0b1101) {
                            _ = OpCodeFP.init(address, opcode, .fneg);
                        } else {
                            _ = OpCodeFP.init(address, opcode, .fmov);
                        }
                    }
                    // Crypto extensions (AES, SHA)
                    else if ((fp_op1 & 0b0101) == 0b0101 and (fp_op2 & 0b11100) == 0b11000) {
                        const size = (opcode >> 22) & 0x3;
                        const opcode_bits = (opcode >> 12) & 0x1F;

                        if (size == 0b00) { // AES
                            if (opcode_bits == 0b00100) {
                                _ = OpCodeCrypto.init(address, opcode, .aese);
                            } else if (opcode_bits == 0b00101) {
                                _ = OpCodeCrypto.init(address, opcode, .aesd);
                            } else if (opcode_bits == 0b00110) {
                                _ = OpCodeCrypto.init(address, opcode, .aesmc);
                            } else if (opcode_bits == 0b00111) {
                                _ = OpCodeCrypto.init(address, opcode, .aesimc);
                            }
                        } else if (size == 0b01) { // SHA1 & SHA256
                            if (opcode_bits == 0b00000) {
                                _ = OpCodeCrypto.init(address, opcode, .sha1c);
                            } else if (opcode_bits == 0b00001) {
                                _ = OpCodeCrypto.init(address, opcode, .sha1p);
                            } else if (opcode_bits == 0b00010) {
                                _ = OpCodeCrypto.init(address, opcode, .sha1m);
                            } else if (opcode_bits == 0b00011) {
                                _ = OpCodeCrypto.init(address, opcode, .sha1su0);
                            } else if (opcode_bits == 0b00100) {
                                _ = OpCodeCrypto.init(address, opcode, .sha256h);
                            } else if (opcode_bits == 0b00101) {
                                _ = OpCodeCrypto.init(address, opcode, .sha256h2);
                            } else if (opcode_bits == 0b00110) {
                                _ = OpCodeCrypto.init(address, opcode, .sha256su1);
                            } else if (opcode_bits == 0b10000) {
                                _ = OpCodeCrypto.init(address, opcode, .sha1h);
                            } else if (opcode_bits == 0b10001) {
                                _ = OpCodeCrypto.init(address, opcode, .sha1su1);
                            } else if (opcode_bits == 0b10010) {
                                _ = OpCodeCrypto.init(address, opcode, .sha256su0);
                            }
                        }
                    }
                    // Advanced SIMD (fallback)
                    else {
                        _ = OpCodeSystem.init(address, opcode);
                    }
                    break :blk OpCode.init(address, opcode, .aarch64);
                },

                0b1111 => blk: {
                    const fp2_op1 = (opcode >> 28) & 0xF;
                    const fp2_op2 = (opcode >> 19) & 0x1F;

                    if ((fp2_op1 & 0b0101) == 0b0101 and (fp2_op2 & 0b10000) == 0) {
                        const opcode_bits = (opcode >> 12) & 0xF;

                        if (opcode_bits == 0b0000) {
                            _ = OpCodeFP.init(address, opcode, .fmul);
                        } else if (opcode_bits == 0b0001) {
                            _ = OpCodeFP.init(address, opcode, .fdiv);
                        } else if (opcode_bits == 0b0010) {
                            _ = OpCodeFP.init(address, opcode, .fadd);
                        } else if (opcode_bits == 0b0011) {
                            _ = OpCodeFP.init(address, opcode, .fsub);
                        } else if (opcode_bits == 0b0100) {
                            _ = OpCodeFP.init(address, opcode, .fmax);
                        } else if (opcode_bits == 0b0101) {
                            _ = OpCodeFP.init(address, opcode, .fmin);
                        } else if (opcode_bits == 0b1000) {
                            _ = OpCodeFP.init(address, opcode, .fcvt);
                        } else if (opcode_bits == 0b1100) {
                            _ = OpCodeFP.init(address, opcode, .fabs);
                        } else if (opcode_bits == 0b1101) {
                            _ = OpCodeFP.init(address, opcode, .fneg);
                        } else {
                            _ = OpCodeFP.init(address, opcode, .fmov);
                        }
                    }
                    // Crypto extensions (AES, SHA)
                    else if ((fp2_op1 & 0b0101) == 0b0101 and (fp2_op2 & 0b11100) == 0b11000) {
                        const size = (opcode >> 22) & 0x3;
                        const opcode_bits = (opcode >> 12) & 0x1F;

                        if (size == 0b00) { // AES
                            if (opcode_bits == 0b00100) {
                                _ = OpCodeCrypto.init(address, opcode, .aese);
                            } else if (opcode_bits == 0b00101) {
                                _ = OpCodeCrypto.init(address, opcode, .aesd);
                            } else if (opcode_bits == 0b00110) {
                                _ = OpCodeCrypto.init(address, opcode, .aesmc);
                            } else if (opcode_bits == 0b00111) {
                                _ = OpCodeCrypto.init(address, opcode, .aesimc);
                            }
                        } else if (size == 0b01) { // SHA1 & SHA256
                            if (opcode_bits == 0b00000) {
                                _ = OpCodeCrypto.init(address, opcode, .sha1c);
                            } else if (opcode_bits == 0b00001) {
                                _ = OpCodeCrypto.init(address, opcode, .sha1p);
                            } else if (opcode_bits == 0b00010) {
                                _ = OpCodeCrypto.init(address, opcode, .sha1m);
                            } else if (opcode_bits == 0b00011) {
                                _ = OpCodeCrypto.init(address, opcode, .sha1su0);
                            } else if (opcode_bits == 0b00100) {
                                _ = OpCodeCrypto.init(address, opcode, .sha256h);
                            } else if (opcode_bits == 0b00101) {
                                _ = OpCodeCrypto.init(address, opcode, .sha256h2);
                            } else if (opcode_bits == 0b00110) {
                                _ = OpCodeCrypto.init(address, opcode, .sha256su1);
                            } else if (opcode_bits == 0b10000) {
                                _ = OpCodeCrypto.init(address, opcode, .sha1h);
                            } else if (opcode_bits == 0b10001) {
                                _ = OpCodeCrypto.init(address, opcode, .sha1su1);
                            } else if (opcode_bits == 0b10010) {
                                _ = OpCodeCrypto.init(address, opcode, .sha256su0);
                            }
                        }
                    }
                    // Advanced SIMD (fallback)
                    else {
                        _ = OpCodeSystem.init(address, opcode);
                    }
                    break :blk OpCode.init(address, opcode, .aarch64);
                },

                // Data processing - register (3-source, 2-source, 1-source)
                0b1010 => blk: {
                    const op2 = (opcode >> 21) & 0xF;
                    const op31 = (opcode >> 15) & 0x1;

                    // Check for 3-source data processing (multiply-accumulate)
                    if (((opcode >> 24) & 0x1F) == 0b11011) {
                        const o0 = (opcode >> 15) & 0x1;
                        const op54 = (opcode >> 29) & 0x3;

                        if (op54 == 0b00) {
                            if (o0 == 0) {
                                _ = OpCodeMul.init(address, opcode, .madd);
                            } else {
                                _ = OpCodeMul.init(address, opcode, .msub);
                            }
                        } else if (op54 == 0b01) {
                            _ = OpCodeMul.init(address, opcode, .smulh);
                        } else if (op54 == 0b10) {
                            _ = OpCodeMul.init(address, opcode, .smull);
                        } else if (op54 == 0b11) {
                            _ = OpCodeMul.init(address, opcode, .umulh);
                        }
                    }
                    // Bitfield operations
                    else if (op2 == 0b1001 and op31 == 0) {
                        const opc = (opcode >> 29) & 0x3;
                        if (opc == 0b00) {
                            _ = OpCodeBitfield.init(address, opcode, .sbfm);
                        } else if (opc == 0b01) {
                            _ = OpCodeBitfield.init(address, opcode, .bfm);
                        } else if (opc == 0b10) {
                            _ = OpCodeBitfield.init(address, opcode, .ubfm);
                        }
                    } else if (op2 <= 0b0111) {
                        // Logical (shifted register) - AND, ORR, EOR, ANDS
                        _ = OpCodeAluRs.init(address, opcode);
                    } else if (op2 == 0b1000) {
                        // Add/subtract (shifted register)
                        _ = OpCodeAluRs.init(address, opcode);
                    } else if (op2 == 0b1001) {
                        // Add/subtract (extended register)
                        _ = OpCodeAlu.init(address, opcode);
                    } else if (op2 == 0b1010) {
                        // Add/subtract (with carry)
                        _ = OpCodeAlu.init(address, opcode);
                    } else if (op2 == 0b1011) {
                        // Conditional compare/select
                        const op3 = (opcode >> 4) & 0x3;
                        if (op3 == 0b00 and ((opcode >> 10) & 0x3) == 0b00) {
                            // CCMN/CCMP - Conditional compare
                            _ = OpCodeConditionalCompare.init(address, opcode);
                        } else if (op3 == 0b00) {
                            // CSEL, CSINC, CSINV, CSNEG - Conditional select
                            _ = OpCodeConditionalSelect.init(address, opcode);
                        } else {
                            _ = OpCodeAlu.init(address, opcode);
                        }
                    } else if (op2 >= 0b1100) {
                        // Data-processing (2 source/1 source)
                        _ = OpCodeAlu.init(address, opcode);
                    }
                    break :blk OpCode.init(address, opcode, .aarch64);
                },

                // Data processing - scalar FP and advanced SIMD
                0b1101 => blk: {
                    const simd_op0 = (opcode >> 28) & 0xF;

                    // Advanced SIMD vector operations
                    if ((simd_op0 & 0b0101) == 0b0000) {
                        const size = (opcode >> 22) & 0x3;
                        const opcode_bits = (opcode >> 11) & 0x1F;

                        // Vector arithmetic
                        if (opcode_bits == 0b10000) {
                            _ = OpCodeSimd.init(address, opcode, .add);
                        } else if (opcode_bits == 0b10001) {
                            _ = OpCodeSimd.init(address, opcode, .sub);
                        } else if (opcode_bits == 0b10011) {
                            _ = OpCodeSimd.init(address, opcode, .mul);
                        } else if (opcode_bits == 0b00011) {
                            _ = OpCodeSimd.init(address, opcode, .and_);
                        } else if (opcode_bits == 0b00101) {
                            _ = OpCodeSimd.init(address, opcode, .orr);
                        } else if (opcode_bits == 0b00111) {
                            _ = OpCodeSimd.init(address, opcode, .eor);
                        }
                        // Vector floating-point
                        else if (opcode_bits == 0b11010 and (size & 0b01) != 0) {
                            _ = OpCodeSimd.init(address, opcode, .fadd);
                        } else if (opcode_bits == 0b11010 and (size & 0b01) == 0) {
                            _ = OpCodeSimd.init(address, opcode, .fsub);
                        } else if (opcode_bits == 0b11011) {
                            _ = OpCodeSimd.init(address, opcode, .fmul);
                        } else if (opcode_bits == 0b11111) {
                            _ = OpCodeSimd.init(address, opcode, .fdiv);
                        } else {
                            _ = OpCodeSimd.init(address, opcode, .mov);
                        }
                    }
                    // Scalar floating-point fallback
                    else {
                        _ = OpCodeFP.init(address, opcode, .fmov);
                    }
                    break :blk OpCode.init(address, opcode, .aarch64);
                },

                // Default case for any unrecognized patterns
                else => OpCode.init(address, opcode, .aarch64),
            };
        }

        // For ARM32/Thumb modes - placeholder for future implementation
        return OpCode.init(address, opcode, self.mode);
    }

    /// Decode a block of instructions
    pub fn decodeBlock(
        self: *Decoder,
        start_address: u64,
        memory: []const u8,
        max_instructions: usize,
    ) !std.ArrayList(OpCode) {
        var instructions = std.ArrayList(OpCode).init(self.allocator);
        errdefer instructions.deinit();

        var address = start_address;
        var count: usize = 0;
        const instruction_size: u64 = if (self.mode == .thumb) 2 else 4;

        while (count < max_instructions) {
            const offset = address - start_address;
            if (offset + instruction_size > memory.len) break;

            const opcode = if (instruction_size == 4)
                std.mem.readInt(u32, memory[offset..][0..4], .little)
            else
                @as(u32, std.mem.readInt(u16, memory[offset..][0..2], .little));

            const decoded = try self.decode(address, opcode);
            try instructions.append(decoded);

            address += instruction_size;
            count += 1;

            // Stop at branches in single-block mode
            if (self.decoder_mode == .single_block) {
                if (self.isBranch(opcode)) break;
            } else if (self.decoder_mode == .single_instruction) {
                break;
            }
        }

        return instructions;
    }

    /// Check if an opcode is a branch instruction
    fn isBranch(self: *Decoder, opcode: u32) bool {
        if (self.mode == .aarch64) {
            const op0 = (opcode >> 26) & 0x3F;

            // Comprehensive branch detection for ARM64
            // Check for various branch instruction patterns
            return op0 == 0b000101 or // B (unconditional)
                op0 == 0b100101 or // BL (branch with link)
                (op0 & 0b111100) == 0b101100 or // CBZ/CBNZ (compare and branch)
                (op0 & 0b111110) == 0b010100 or // B.cond (conditional branch) or TBZ/TBNZ
                (op0 & 0b111110) == 0b110100; // BR/BLR/RET (branch to register)
        } else if (self.mode == .aarch32 or self.mode == .thumb) {
            // ARM32/Thumb branch detection
            const op_class = (opcode >> 25) & 0x7;

            // B, BL, BX, BLX instructions
            if (op_class == 0b101) return true; // B or BL
            if (op_class == 0b001 and ((opcode >> 4) & 0xF) == 0b0001) return true; // BX, BLX
        }
        return false;
    }
};

test "OpCode initialization" {
    const opcode = OpCode.init(0x1000, 0x91000000, .aarch64);
    try std.testing.expectEqual(@as(u64, 0x1000), opcode.address);
    try std.testing.expectEqual(@as(u32, 4), opcode.opcode_size);
}

test "OpCodeAlu decoding" {
    // ADD X0, X1, X2 = 0x8B020020
    const alu = OpCodeAlu.init(0x1000, 0x8B020020);
    try std.testing.expectEqual(@as(u5, 0), alu.rd); // X0
    try std.testing.expectEqual(@as(u5, 1), alu.rn); // X1
    try std.testing.expectEqual(@as(u5, 2), alu.rm); // X2
}

test "OpCodeBImm decoding" {
    // B #0x1000 (forward branch)
    const branch = OpCodeBImm.init(0x1000, 0x14000400);
    const target = branch.getTargetAddress();
    try std.testing.expect(target > 0x1000);
}

test "Decoder basic usage" {
    const allocator = std.testing.allocator;
    var decoder = Decoder.init(allocator, .aarch64, .single_instruction);

    const opcode = try decoder.decode(0x1000, 0x91000000);
    try std.testing.expectEqual(ExecutionMode.aarch64, opcode.mode);
}

test "OpCodeBReg decoding" {
    // BR X30 (return) = 0xD61F03C0
    const branch_reg = OpCodeBReg.init(0x1000, 0xD61F03C0);
    try std.testing.expectEqual(@as(u5, 30), branch_reg.rn);
}

test "OpCodeBCompare decoding" {
    // CBZ X0, #0x20 = 0xB4000100
    const cbz = OpCodeBCompare.init(0x1000, 0xB4000100);
    try std.testing.expectEqual(@as(u5, 0), cbz.rt);
    try std.testing.expect(cbz.is_zero);
}

test "OpCodeMovWide decoding" {
    // MOVZ X0, #0x1234, LSL #16 = 0xD2A24680
    const movz = OpCodeMovWide.init(0x1000, 0xD2A24680);
    try std.testing.expectEqual(@as(u5, 0), movz.rd);
    try std.testing.expectEqual(OpCodeMovWide.MoveType.movz, movz.mov_type);
}

test "OpCodeAluRs decoding" {
    // LSL X0, X1, #5 = 0xD37EF420
    const alu_shifted = OpCodeAluRs.init(0x1000, 0xD37EF420);
    try std.testing.expectEqual(@as(u5, 0), alu_shifted.rd);
    try std.testing.expectEqual(@as(u5, 1), alu_shifted.rn);
}

test "Decoder branch detection" {
    const allocator = std.testing.allocator;
    var decoder = Decoder.init(allocator, .aarch64, .single_instruction);

    // Test various branch instructions
    try std.testing.expect(decoder.isBranch(0x14000000)); // B
    try std.testing.expect(decoder.isBranch(0x94000000)); // BL
    try std.testing.expect(decoder.isBranch(0xB4000000)); // CBZ
    try std.testing.expect(decoder.isBranch(0x54000000)); // B.cond
    try std.testing.expect(decoder.isBranch(0xD61F0000)); // BR

    // Test non-branch instructions
    try std.testing.expect(!decoder.isBranch(0x91000000)); // ADD (imm)
    try std.testing.expect(!decoder.isBranch(0x8B000000)); // ADD (reg)
}
