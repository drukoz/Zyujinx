// translator.zig - Translates ARM instructions to IR

const std = @import("std");
const decoder = @import("decoder.zig");
const ir = @import("ir.zig");
const state = @import("state.zig");

const OpCode = decoder.OpCode;
const OpCodeAlu = decoder.OpCodeAlu;
const OpCodeAluImm = decoder.OpCodeAluImm;
const OpCodeAluRs = decoder.OpCodeAluRs;
const OpCodeBImm = decoder.OpCodeBImm;
const OpCodeBCond = decoder.OpCodeBCond;
const OpCodeBReg = decoder.OpCodeBReg;
const OpCodeBCompare = decoder.OpCodeBCompare;
const OpCodeMemImm = decoder.OpCodeMemImm;
const OpCodeMovWide = decoder.OpCodeMovWide;
const OpCodeConditionalSelect = decoder.OpCodeConditionalSelect;
const OpCodeConditionalCompare = decoder.OpCodeConditionalCompare;
const OpCodeTaggedArithmetic = decoder.OpCodeTaggedArithmetic;
const OpCodeSystem = decoder.OpCodeSystem;
const Decoder = decoder.Decoder;
const DecoderMode = decoder.DecoderMode;
const BasicBlock = ir.BasicBlock;
const ControlFlowGraph = ir.ControlFlowGraph;
const Operation = ir.Operation;
const Operand = ir.Operand;
const Instruction = ir.Instruction;
const ExecutionMode = state.ExecutionMode;
const ConditionCode = state.ConditionCode;

/// Decode ARM64 logical immediate bitmasks
fn decodeLogicalImmediate(n: u1, imms: u6, immr: u6, is_64bit: bool) ?u64 {
    const len: u6 = blk: {
        if (n == 1) break :blk 6;
        const imms_not = ~imms;
        if ((imms_not & 0b100000) != 0) break :blk 5;
        if ((imms_not & 0b010000) != 0) break :blk 4;
        if ((imms_not & 0b001000) != 0) break :blk 3;
        if ((imms_not & 0b000100) != 0) break :blk 2;
        if ((imms_not & 0b000010) != 0) break :blk 1;
        if ((imms_not & 0b000001) != 0) break :blk 0;
        return null; // Reserved value
    };

    const levels: u32 = @as(u32, 1) << @as(u5, @truncate(len));
    const s = imms & (levels - 1);
    const r = immr & (levels - 1);
    const esize: u32 = @as(u32, 1) << @as(u5, @truncate(len));

    const max_size: u32 = if (is_64bit) 64 else 32;
    if (esize > max_size) return null;
    if (s == levels - 1) return null; // All ones pattern is reserved

    // Create element with consecutive ones
    const welem_bits = (@as(u64, 1) << @as(u6, @truncate(s + 1))) - 1;
    // Rotate right
    const wmask_rot = (welem_bits >> @as(u6, @truncate(r))) | (welem_bits << @as(u6, @truncate(esize - r)));
    const wmask_element = wmask_rot & ((@as(u64, 1) << @as(u6, @truncate(esize))) - 1);

    // Replicate across the full width
    var wmask: u64 = 0;
    var pos: u6 = 0;
    while (pos < 64) : (pos += @as(u6, @truncate(esize))) {
        wmask |= wmask_element << pos;
    }

    if (!is_64bit) {
        wmask &= 0xFFFFFFFF;
    }

    return wmask;
}

/// Translation context
pub const TranslationContext = struct {
    allocator: std.mem.Allocator,
    cfg: ControlFlowGraph,
    current_block: ?*BasicBlock,
    register_counter: u32,
    /// Maps ARM physical registers to IR virtual registers
    register_map: std.AutoHashMap(u32, u32),

    pub fn init(allocator: std.mem.Allocator) TranslationContext {
        return .{
            .allocator = allocator,
            .cfg = ControlFlowGraph.init(allocator),
            .current_block = null,
            .register_counter = 0,
            .register_map = std.AutoHashMap(u32, u32).init(allocator),
        };
    }

    pub fn deinit(self: *TranslationContext) void {
        self.cfg.deinit();
        self.register_map.deinit();
    }

    /// Allocate a new virtual register
    pub fn allocRegister(self: *TranslationContext, operand_type: ir.OperandType) Operand {
        const reg = self.register_counter;
        self.register_counter += 1;
        return Operand.register(reg, operand_type);
    }

    /// Create a new basic block
    pub fn createBlock(self: *TranslationContext, address: u64) !*BasicBlock {
        const block = try self.cfg.createBlock(address);
        self.current_block = block;
        return block;
    }

    /// Emit an operation to the current block
    pub fn emit(self: *TranslationContext, operation: Operation) !void {
        if (self.current_block) |block| {
            try block.append(operation);
        } else {
            return error.NoCurrentBlock;
        }
    }

    /// Get ARM register as IR operand
    pub fn getRegister(self: *TranslationContext, reg: u5, operand_type: ir.OperandType) Operand {
        // Create a unique key combining register number and type
        const type_bits: u32 = @intFromEnum(operand_type);
        const key = (@as(u32, reg) << 8) | type_bits;

        // Check if we already have a mapping for this register
        if (self.register_map.get(key)) |virt_reg| {
            return Operand.register(virt_reg, operand_type);
        }

        // Allocate a new virtual register and track the mapping
        const virt_reg = self.register_counter;
        self.register_counter += 1;
        self.register_map.put(key, virt_reg) catch {
            // If mapping fails, fall back to direct mapping
            return Operand.register(reg, operand_type);
        };

        return Operand.register(virt_reg, operand_type);
    }
};

/// Main translator
pub const Translator = struct {
    allocator: std.mem.Allocator,
    decoder: Decoder,

    pub fn init(allocator: std.mem.Allocator, mode: ExecutionMode) Translator {
        return .{
            .allocator = allocator,
            .decoder = Decoder.init(allocator, mode, .multiple_blocks),
        };
    }

    /// Translate a single ARM instruction to IR
    pub fn translateInstruction(
        self: *Translator,
        ctx: *TranslationContext,
        opcode: OpCode,
    ) !void {
        if (opcode.mode == .aarch64) {
            try self.translateArm64(ctx, opcode);
        } else {
            try self.translateArm32(ctx, opcode);
        }
    }

    /// Translate ARM64 instruction
    fn translateArm64(self: *Translator, ctx: *TranslationContext, opcode: OpCode) !void {
        const op_class = (opcode.raw_opcode >> 25) & 0xF;

        switch (op_class) {
            0b0001, 0b0010 => {
                // Data processing - immediate
                const op2 = (opcode.raw_opcode >> 23) & 0x7;

                if (op2 <= 0b010) {
                    // PC-relative addressing (ADR, ADRP)
                    try self.translatePCRelAddressing(ctx, opcode);
                } else if (op2 == 0b100) {
                    // Add/subtract (immediate)
                    try self.translateAluImm(ctx, opcode);
                } else if (op2 == 0b101) {
                    // Add/subtract (immediate, with tags) or normal immediate
                    const opc = (opcode.raw_opcode >> 30) & 0x3;
                    if ((opc == 0b10 or opc == 0b11) and ((opcode.raw_opcode >> 29) & 1) == 1) {
                        // ADDG/SUBG - Tagged arithmetic
                        try self.translateTaggedArithmetic(ctx, opcode);
                    } else {
                        // Normal immediate ALU
                        try self.translateAluImm(ctx, opcode);
                    }
                } else if (op2 == 0b110) {
                    // Logical (immediate)
                    try self.translateLogicalImm(ctx, opcode);
                } else if (op2 == 0b111) {
                    // Move wide (immediate)
                    try self.translateMovWide(ctx, opcode);
                }
            },
            0b0101 => {
                // Branches and system instructions
                const op1 = (opcode.raw_opcode >> 26) & 0x3F;

                if ((op1 & 0b111100) == 0b010100) {
                    // Compare and branch (CBZ, CBNZ)
                    try self.translateCompareAndBranch(ctx, opcode);
                } else if ((op1 & 0b111100) == 0b011100) {
                    // Test and branch (TBZ, TBNZ)
                    try self.translateTestAndBranch(ctx, opcode);
                } else if (op1 == 0b000101 or op1 == 0b100101) {
                    // Unconditional branch (B, BL)
                    try self.translateBranchImm(ctx, opcode);
                } else if ((op1 & 0b111110) == 0b010101) {
                    // Conditional branch
                    try self.translateBranchCond(ctx, opcode);
                } else if ((op1 & 0b111110) == 0b110110) {
                    // Branch to register (BR, BLR, RET)
                    try self.translateBranchReg(ctx, opcode);
                } else {
                    // System instructions
                    try self.translateSystem(ctx, opcode);
                }
            },
            0b0100, 0b0110, 0b1100, 0b1110 => {
                // Loads and stores
                try self.translateLoadStore(ctx, opcode);
            },
            0b1010, 0b1011 => {
                // Data processing - register
                const op2 = (opcode.raw_opcode >> 21) & 0xF;

                if (op2 <= 0b0111) {
                    // Logical (shifted register)
                    try self.translateLogicalShifted(ctx, opcode);
                } else if (op2 == 0b1000) {
                    // Add/subtract (shifted register)
                    try self.translateAluShifted(ctx, opcode);
                } else if (op2 == 0b1001) {
                    // Add/subtract (extended register)
                    try self.translateAluExtended(ctx, opcode);
                } else if (op2 == 0b1010) {
                    // Add/subtract (with carry)
                    try self.translateAluCarry(ctx, opcode);
                } else if (op2 == 0b1011) {
                    // Conditional compare/select - check specific operation
                    const op3 = (opcode.raw_opcode >> 4) & 0x3;
                    if (op3 == 0b00 and ((opcode.raw_opcode >> 10) & 0x3) == 0b00) {
                        // CCMN/CCMP - Conditional compare
                        try self.translateConditionalCompare(ctx, opcode);
                    } else if (op3 == 0b00) {
                        // CSEL, CSINC, CSINV, CSNEG - Conditional select
                        try self.translateConditionalSelect(ctx, opcode);
                    } else {
                        // Other conditional operations
                        try self.translateConditional(ctx, opcode);
                    }
                } else {
                    // Data-processing (2 source / 1 source)
                    try self.translateDataProcessing(ctx, opcode);
                }
            },
            0b0111, 0b1111, 0b1101 => {
                // SIMD and floating-point operations
                try self.translateSIMD(ctx, opcode);
            },
            else => {
                // Unrecognized instruction class - emit undefined instruction trap
                const trap_code = Operand.constant(u32, 0xDEAD0000 | @as(u32, op_class));
                try ctx.emit(Operation.with1(.extended, trap_code));
            },
        }
    }

    /// Translate PC-relative addressing (ADR, ADRP)
    fn translatePCRelAddressing(_: *Translator, ctx: *TranslationContext, opcode: OpCode) !void {
        const rd: u5 = @truncate(opcode.raw_opcode & 0x1F);
        const immlo: u2 = @truncate((opcode.raw_opcode >> 29) & 0x3);
        const immhi: i19 = @truncate(@as(i32, @bitCast(opcode.raw_opcode)) >> 5);
        const is_adrp = ((opcode.raw_opcode >> 31) & 1) != 0;

        // Compute offset
        const offset: i64 = (@as(i64, immhi) << 2) | @as(i64, immlo);
        const base_addr = if (is_adrp) opcode.address & ~@as(u64, 0xFFF) else opcode.address;
        const target_addr = if (is_adrp)
            @as(u64, @intCast(@as(i64, @bitCast(base_addr)) + (offset << 12)))
        else
            @as(u64, @intCast(@as(i64, @bitCast(base_addr)) + offset));

        const dest = ctx.getRegister(rd, .i64);
        const addr_operand = Operand.constant(u64, target_addr);

        try ctx.emit(Operation.with2(.copy, dest, addr_operand));
    }

    /// Translate ALU with immediate
    fn translateAluImm(self: *Translator, ctx: *TranslationContext, opcode: OpCode) !void {
        _ = self;

        const alu_imm = OpCodeAluImm.init(opcode.address, opcode.raw_opcode);
        const dest = ctx.getRegister(alu_imm.rd, opcode.getOperandType());
        const src = ctx.getRegister(alu_imm.rn, opcode.getOperandType());
        const imm = Operand.constant(u64, alu_imm.imm);

        // Determine operation from opcode bits
        const opc = (opcode.raw_opcode >> 29) & 0x3;
        const set_flags = (opc & 0b01) != 0;

        const inst: Instruction = switch (opc) {
            0b00, 0b01 => .add, // ADD/ADDS
            0b10, 0b11 => .subtract, // SUB/SUBS
            else => .add,
        };

        try ctx.emit(Operation.with3(inst, dest, src, imm));

        if (set_flags) {
            // Update NZCV flags based on result
            const zero = Operand.constant(u64, 0);
            try ctx.emit(Operation.with3(.compare, dest, dest, zero));
        }
    }

    /// Translate logical immediate operations
    fn translateLogicalImm(self: *Translator, ctx: *TranslationContext, opcode: OpCode) !void {
        _ = self;

        const rd: u5 = @truncate(opcode.raw_opcode & 0x1F);
        const rn: u5 = @truncate((opcode.raw_opcode >> 5) & 0x1F);
        const imms: u6 = @truncate((opcode.raw_opcode >> 10) & 0x3F);
        const immr: u6 = @truncate((opcode.raw_opcode >> 16) & 0x3F);
        const n: u1 = @truncate((opcode.raw_opcode >> 22) & 0x1);
        const is_64bit = ((opcode.raw_opcode >> 31) & 1) != 0;

        // Decode logical immediate using proper bitmask algorithm
        const imm_val = decodeLogicalImmediate(n, imms, immr, is_64bit) orelse {
            // Invalid encoding - emit nop
            return;
        };

        const dest = ctx.getRegister(rd, opcode.getOperandType());
        const src = ctx.getRegister(rn, opcode.getOperandType());
        const imm = Operand.constant(u64, imm_val);

        const opc = (opcode.raw_opcode >> 29) & 0x3;
        const set_flags = (opc == 0b11);
        const inst: Instruction = switch (opc) {
            0b00 => .bitwise_and, // AND
            0b01 => .bitwise_or, // ORR
            0b10 => .bitwise_xor, // EOR
            0b11 => .bitwise_and, // ANDS (with flags)
            else => .bitwise_and,
        };

        try ctx.emit(Operation.with3(inst, dest, src, imm));

        if (set_flags) {
            // Update N and Z flags based on result
            const zero = Operand.constant(u64, 0);
            try ctx.emit(Operation.with3(.compare, dest, dest, zero));
        }
    }

    /// Translate move wide immediate (MOVZ, MOVN, MOVK)
    fn translateMovWide(self: *Translator, ctx: *TranslationContext, opcode: OpCode) !void {
        _ = self;

        const mov = OpCodeMovWide.init(opcode.address, opcode.raw_opcode);
        const dest = ctx.getRegister(mov.rd, opcode.getOperandType());
        const imm_val = mov.getImmediate();
        const imm = Operand.constant(u64, imm_val);

        switch (mov.mov_type) {
            .movz, .movn => {
                // Direct move
                try ctx.emit(Operation.with2(.copy, dest, imm));
            },
            .movk => {
                // Move with keep - need to read existing value and modify
                const shifted = Operand.constant(u64, @as(u64, mov.imm) << mov.shift);
                const mask_bits = ~(@as(u64, 0xFFFF) << mov.shift);
                const mask = Operand.constant(u64, mask_bits);

                // dest = (dest & mask) | shifted
                const temp = ctx.allocRegister(opcode.getOperandType());
                try ctx.emit(Operation.with3(.bitwise_and, temp, dest, mask));
                try ctx.emit(Operation.with3(.bitwise_or, dest, temp, shifted));
            },
        }
    }

    /// Translate compare and branch (CBZ, CBNZ)
    fn translateCompareAndBranch(self: *Translator, ctx: *TranslationContext, opcode: OpCode) !void {
        _ = self;
        const cbz = OpCodeBCompare.init(opcode.address, opcode.raw_opcode);
        const reg = ctx.getRegister(cbz.rt, opcode.getOperandType());
        const zero = Operand.constant(u64, 0);
        const target = Operand.constant(u64, cbz.getTargetAddress());

        // Compare register with zero
        const cmp_result = ctx.allocRegister(.i32);
        try ctx.emit(Operation.with3(.compare, cmp_result, reg, zero));

        // Branch if condition matches: CBZ branches if zero, CBNZ branches if non-zero
        if (cbz.is_zero) {
            // CBZ: branch if equal to zero
            try ctx.emit(Operation.with2(.branch_if, cmp_result, target));
        } else {
            // CBNZ: branch if not equal to zero (invert comparison)
            const inverted = ctx.allocRegister(.i32);
            const one = Operand.constant(u32, 1);
            try ctx.emit(Operation.with3(.bitwise_xor, inverted, cmp_result, one));
            try ctx.emit(Operation.with2(.branch_if, inverted, target));
        }
    }

    /// Translate test and branch (TBZ, TBNZ)
    fn translateTestAndBranch(self: *Translator, ctx: *TranslationContext, opcode: OpCode) !void {
        _ = self;

        const rt: u5 = @truncate(opcode.raw_opcode & 0x1F);
        const bit_pos: u6 = @truncate(((opcode.raw_opcode >> 19) & 0x1F) | (((opcode.raw_opcode >> 31) & 1) << 5));
        const imm14: i32 = @bitCast(@as(u32, (opcode.raw_opcode >> 5) & 0x3FFF));
        const offset = imm14 << 18 >> 16; // Sign extend and scale by 4
        const target_addr = @as(u64, @intCast(@as(i64, @bitCast(opcode.address)) + offset));
        const is_zero = ((opcode.raw_opcode >> 24) & 1) == 0;

        const reg = ctx.getRegister(rt, opcode.getOperandType());
        const bit_mask = Operand.constant(u64, @as(u64, 1) << bit_pos);
        const target = Operand.constant(u64, target_addr);

        // Test bit: (reg & (1 << bit_pos)) != 0
        const test_result = ctx.allocRegister(.i64);
        try ctx.emit(Operation.with3(.bitwise_and, test_result, reg, bit_mask));

        // Compare with zero
        const zero = Operand.constant(u64, 0);
        const cmp_result = ctx.allocRegister(.i32);
        try ctx.emit(Operation.with3(.compare, cmp_result, test_result, zero));

        // Branch based on condition: TBZ branches if bit is zero, TBNZ if bit is non-zero
        if (is_zero) {
            // TBZ: branch if bit is zero
            try ctx.emit(Operation.with2(.branch_if, cmp_result, target));
        } else {
            // TBNZ: branch if bit is non-zero (invert comparison)
            const inverted = ctx.allocRegister(.i32);
            const one = Operand.constant(u32, 1);
            try ctx.emit(Operation.with3(.bitwise_xor, inverted, cmp_result, one));
            try ctx.emit(Operation.with2(.branch_if, inverted, target));
        }
    }

    /// Translate unconditional branch (B, BL)
    fn translateBranchImm(self: *Translator, ctx: *TranslationContext, opcode: OpCode) !void {
        _ = self;

        const branch = OpCodeBImm.init(opcode.address, opcode.raw_opcode);
        const target = Operand.constant(u64, branch.getTargetAddress());
        const is_link = ((opcode.raw_opcode >> 31) & 1) != 0;

        if (is_link) {
            // BL - save return address in X30
            const lr = ctx.getRegister(30, .i64);
            const return_addr = Operand.constant(u64, opcode.address + 4);
            try ctx.emit(Operation.with2(.copy, lr, return_addr));
            try ctx.emit(Operation.with1(.call, target));
        } else {
            // B - unconditional branch
            try ctx.emit(Operation.with1(.branch_if, target));
        }
    }

    /// Translate conditional branch (B.cond)
    fn translateBranchCond(self: *Translator, ctx: *TranslationContext, opcode: OpCode) !void {
        const branch = OpCodeBCond.init(opcode.address, opcode.raw_opcode);
        const target = Operand.constant(u64, branch.getTargetAddress());

        // Load NZCV flags from CPU context
        const pstate_reg = ctx.allocRegister(.i64);
        try ctx.emit(Operation.with2(.load_from_context, pstate_reg, Operand.constant(u32, 0))); // Offset for pstate

        // Extract individual flags: N(31), Z(30), C(29), V(28)
        const n_flag = ctx.allocRegister(.i32);
        const z_flag = ctx.allocRegister(.i32);
        const c_flag = ctx.allocRegister(.i32);
        const v_flag = ctx.allocRegister(.i32);

        const n_mask = Operand.constant(u64, 1 << 31);
        const z_mask = Operand.constant(u64, 1 << 30);
        const c_mask = Operand.constant(u64, 1 << 29);
        const v_mask = Operand.constant(u64, 1 << 28);
        const shift_31 = Operand.constant(u32, 31);
        const shift_30 = Operand.constant(u32, 30);
        const shift_29 = Operand.constant(u32, 29);
        const shift_28 = Operand.constant(u32, 28);

        const n_temp = ctx.allocRegister(.i64);
        const z_temp = ctx.allocRegister(.i64);
        const c_temp = ctx.allocRegister(.i64);
        const v_temp = ctx.allocRegister(.i64);

        try ctx.emit(Operation.with3(.bitwise_and, n_temp, pstate_reg, n_mask));
        try ctx.emit(Operation.with3(.shift_right_ui, n_flag, n_temp, shift_31));
        try ctx.emit(Operation.with3(.bitwise_and, z_temp, pstate_reg, z_mask));
        try ctx.emit(Operation.with3(.shift_right_ui, z_flag, z_temp, shift_30));
        try ctx.emit(Operation.with3(.bitwise_and, c_temp, pstate_reg, c_mask));
        try ctx.emit(Operation.with3(.shift_right_ui, c_flag, c_temp, shift_29));
        try ctx.emit(Operation.with3(.bitwise_and, v_temp, pstate_reg, v_mask));
        try ctx.emit(Operation.with3(.shift_right_ui, v_flag, v_temp, shift_28));

        // Evaluate condition based on NZCV flags
        const cond_result = try self.evaluateCondition(ctx, branch.cond, n_flag, z_flag, c_flag, v_flag);

        try ctx.emit(Operation.with2(.branch_if, cond_result, target));
    }

    /// Translate branch to register (BR, BLR, RET)
    fn translateBranchReg(self: *Translator, ctx: *TranslationContext, opcode: OpCode) !void {
        _ = self;

        const branch = OpCodeBReg.init(opcode.address, opcode.raw_opcode);
        const target_reg = ctx.getRegister(branch.rn, .i64);

        switch (branch.branch_type) {
            .br => {
                // BR - branch to register
                try ctx.emit(Operation.with1(.branch_if, target_reg));
            },
            .blr => {
                // BLR - branch with link to register
                const lr = ctx.getRegister(30, .i64);
                const return_addr = Operand.constant(u64, opcode.address + 4);
                try ctx.emit(Operation.with2(.copy, lr, return_addr));
                try ctx.emit(Operation.with1(.call, target_reg));
            },
            .ret => {
                // RET - return
                try ctx.emit(Operation.with1(.ret, target_reg));
            },
        }
    }

    /// Evaluate ARM condition code based on NZCV flags
    fn evaluateCondition(
        _: *Translator,
        ctx: *TranslationContext,
        cond: ConditionCode,
        n: Operand,
        z: Operand,
        c: Operand,
        v: Operand,
    ) !Operand {
        const result = ctx.allocRegister(.i32);
        const one = Operand.constant(u32, 1);

        switch (cond) {
            .eq => { // Z == 1
                try ctx.emit(Operation.with2(.copy, result, z));
            },
            .ne => { // Z == 0
                try ctx.emit(Operation.with3(.bitwise_xor, result, z, one));
            },
            .cs => { // C == 1 (unsigned higher or same)
                try ctx.emit(Operation.with2(.copy, result, c));
            },
            .cc => { // C == 0 (unsigned lower)
                try ctx.emit(Operation.with3(.bitwise_xor, result, c, one));
            },
            .mi => { // N == 1 (negative)
                try ctx.emit(Operation.with2(.copy, result, n));
            },
            .pl => { // N == 0 (positive or zero)
                try ctx.emit(Operation.with3(.bitwise_xor, result, n, one));
            },
            .vs => { // V == 1 (overflow)
                try ctx.emit(Operation.with2(.copy, result, v));
            },
            .vc => { // V == 0 (no overflow)
                try ctx.emit(Operation.with3(.bitwise_xor, result, v, one));
            },
            .hi => { // C == 1 && Z == 0 (unsigned higher)
                const not_z = ctx.allocRegister(.i32);
                try ctx.emit(Operation.with3(.bitwise_xor, not_z, z, one));
                try ctx.emit(Operation.with3(.bitwise_and, result, c, not_z));
            },
            .ls => { // C == 0 || Z == 1 (unsigned lower or same)
                const not_c = ctx.allocRegister(.i32);
                try ctx.emit(Operation.with3(.bitwise_xor, not_c, c, one));
                try ctx.emit(Operation.with3(.bitwise_or, result, not_c, z));
            },
            .ge => { // N == V (signed greater or equal)
                const n_xor_v = ctx.allocRegister(.i32);
                try ctx.emit(Operation.with3(.bitwise_xor, n_xor_v, n, v));
                try ctx.emit(Operation.with3(.bitwise_xor, result, n_xor_v, one));
            },
            .lt => { // N != V (signed less than)
                try ctx.emit(Operation.with3(.bitwise_xor, result, n, v));
            },
            .gt => { // Z == 0 && N == V (signed greater than)
                const not_z = ctx.allocRegister(.i32);
                const n_eq_v = ctx.allocRegister(.i32);
                const n_xor_v = ctx.allocRegister(.i32);
                try ctx.emit(Operation.with3(.bitwise_xor, not_z, z, one));
                try ctx.emit(Operation.with3(.bitwise_xor, n_xor_v, n, v));
                try ctx.emit(Operation.with3(.bitwise_xor, n_eq_v, n_xor_v, one));
                try ctx.emit(Operation.with3(.bitwise_and, result, not_z, n_eq_v));
            },
            .le => { // Z == 1 || N != V (signed less or equal)
                const n_xor_v = ctx.allocRegister(.i32);
                try ctx.emit(Operation.with3(.bitwise_xor, n_xor_v, n, v));
                try ctx.emit(Operation.with3(.bitwise_or, result, z, n_xor_v));
            },
            .al => { // Always
                try ctx.emit(Operation.with2(.copy, result, one));
            },
            .nv => { // Never (treated as always in ARMv8)
                try ctx.emit(Operation.with2(.copy, result, one));
            },
        }

        return result;
    }

    /// Translate system instructions
    fn translateSystem(self: *Translator, ctx: *TranslationContext, opcode: OpCode) !void {
        _ = self;

        // Check for exception generation instructions (SVC, HVC, SMC, BRK, HLT)
        if ((opcode.raw_opcode & 0xFF000000) == 0xD4000000) {
            const opc = (opcode.raw_opcode >> 21) & 0x7;
            const imm16 = (opcode.raw_opcode >> 5) & 0xFFFF;

            // Encode exception type and immediate in extended instruction
            const exception_code = switch (opc) {
                0b000 => @as(u32, 0xD4000001), // SVC - bits match instruction pattern
                0b001 => @as(u32, 0xD4000002), // HVC
                0b010 => @as(u32, 0xD4000003), // SMC
                0b100 => @as(u32, 0xD4200000), // BRK (breakpoint)
                0b101 => @as(u32, 0xD4400000), // HLT (halt)
                else => @as(u32, 0xDEADEEEE), // Unknown exception
            };

            const exception_op = Operand.constant(u32, exception_code | imm16);
            try ctx.emit(Operation.with1(.extended, exception_op));
            return;
        }

        const op1 = (opcode.raw_opcode >> 16) & 0x7;
        const crn = (opcode.raw_opcode >> 12) & 0xF;
        const crm = (opcode.raw_opcode >> 8) & 0xF;
        const op2 = (opcode.raw_opcode >> 5) & 0x7;
        const rt: u5 = @truncate(opcode.raw_opcode & 0x1F);

        // Check for hint instructions (NOP, YIELD, WFE, WFI, SEV, SEVL)
        if ((opcode.raw_opcode & 0xFFFFFFE0) == 0xD503201F) {
            // Hint instructions: 0=NOP, 1=YIELD, 2=WFE, 3=WFI, 4=SEV, 5=SEVL
            // For JIT, these are essentially no-ops or yield hints
            // We don't generate code for these
            return;
        }

        // Check for barrier instructions
        if (op1 == 0 and crn == 7) {
            // Data/Instruction cache operations and barriers
            if (crm == 11) {
                // DSB, DMB, ISB variants (op2 differentiates them)
                try ctx.emit(Operation.init(.memory_barrier));
                return;
            }
            // Other cache operations - treat as barriers for safety
            if (crm >= 5 and crm <= 14) {
                try ctx.emit(Operation.init(.memory_barrier));
                return;
            }
        }

        // MSR (move to system register)
        if ((opcode.raw_opcode >> 21) & 1 == 0) {
            const src = ctx.getRegister(rt, .i64);
            const sys_reg_id = Operand.constant(u32, (@as(u32, op1) << 16) | (@as(u32, crn) << 12) | (@as(u32, crm) << 8) | op2);
            try ctx.emit(Operation.with2(.store_to_context, sys_reg_id, src));
        } else {
            // MRS (move from system register)
            const dest = ctx.getRegister(rt, .i64);
            const sys_reg_id = Operand.constant(u32, (@as(u32, op1) << 16) | (@as(u32, crn) << 12) | (@as(u32, crm) << 8) | op2);
            try ctx.emit(Operation.with2(.load_from_context, dest, sys_reg_id));
        }
    }

    /// Translate load/store operations
    fn translateLoadStore(self: *Translator, ctx: *TranslationContext, opcode: OpCode) !void {
        _ = self;

        const mem = OpCodeMemImm.init(opcode.address, opcode.raw_opcode);
        const reg = ctx.getRegister(mem.rt, opcode.getOperandType());
        const base = ctx.getRegister(mem.rn, opcode.getOperandType());
        const offset = Operand.constant(i64, mem.imm);

        // Calculate effective address
        const addr = ctx.allocRegister(.i64);
        try ctx.emit(Operation.with3(.add, addr, base, offset));

        if (mem.is_load) {
            // Load operation
            const inst: Instruction = switch (mem.size) {
                0 => .load_8,
                1 => .load_16,
                2 => .load,
                3 => .load,
            };
            try ctx.emit(Operation.with2(inst, reg, addr));
        } else {
            // Store operation
            const inst: Instruction = switch (mem.size) {
                0 => .store_8,
                1 => .store_16,
                2 => .store,
                3 => .store,
            };
            try ctx.emit(Operation.with2(inst, addr, reg));
        }
    }

    /// Translate logical operations with shifted register
    fn translateLogicalShifted(self: *Translator, ctx: *TranslationContext, opcode: OpCode) !void {
        _ = self;

        const alu = OpCodeAluRs.init(opcode.address, opcode.raw_opcode);
        const dest = ctx.getRegister(alu.rd, opcode.getOperandType());
        const src1 = ctx.getRegister(alu.rn, opcode.getOperandType());
        const src2_reg = ctx.getRegister(alu.rm, opcode.getOperandType());

        // Apply shift to src2
        const src2 = if (alu.shift_amount > 0) blk: {
            const shifted = ctx.allocRegister(opcode.getOperandType());
            const shift_amt = Operand.constant(u32, alu.shift_amount);

            const shift_inst: Instruction = switch (alu.shift_type) {
                .lsl => .shift_left,
                .lsr => .shift_right_ui,
                .asr => .shift_right_si,
                .ror => .rotate_right,
            };

            try ctx.emit(Operation.with3(shift_inst, shifted, src2_reg, shift_amt));
            break :blk shifted;
        } else src2_reg;

        // Determine logical operation
        const opc = (opcode.raw_opcode >> 29) & 0x3;
        const set_flags = (opc == 0b11);
        const inst: Instruction = switch (opc) {
            0b00 => .bitwise_and,
            0b01 => .bitwise_or,
            0b10 => .bitwise_xor,
            0b11 => .bitwise_and, // ANDS with flags
            else => .bitwise_and,
        };

        try ctx.emit(Operation.with3(inst, dest, src1, src2));

        if (set_flags) {
            const zero = Operand.constant(u64, 0);
            try ctx.emit(Operation.with3(.compare, dest, dest, zero));
        }
    }

    /// Translate ALU with shifted register
    fn translateAluShifted(self: *Translator, ctx: *TranslationContext, opcode: OpCode) !void {
        _ = self;

        const alu = OpCodeAluRs.init(opcode.address, opcode.raw_opcode);
        const dest = ctx.getRegister(alu.rd, opcode.getOperandType());
        const src1 = ctx.getRegister(alu.rn, opcode.getOperandType());
        const src2_reg = ctx.getRegister(alu.rm, opcode.getOperandType());

        // Apply shift to src2
        const src2 = if (alu.shift_amount > 0) blk: {
            const shifted = ctx.allocRegister(opcode.getOperandType());
            const shift_amt = Operand.constant(u32, alu.shift_amount);

            const shift_inst: Instruction = switch (alu.shift_type) {
                .lsl => .shift_left,
                .lsr => .shift_right_ui,
                .asr => .shift_right_si,
                .ror => .rotate_right,
            };

            try ctx.emit(Operation.with3(shift_inst, shifted, src2_reg, shift_amt));
            break :blk shifted;
        } else src2_reg;

        // Determine operation
        const opc = (opcode.raw_opcode >> 29) & 0x3;
        const set_flags = (opc & 0b01) != 0;
        const inst: Instruction = switch (opc) {
            0b00, 0b01 => .add, // ADD/ADDS
            0b10, 0b11 => .subtract, // SUB/SUBS
            else => .add,
        };

        try ctx.emit(Operation.with3(inst, dest, src1, src2));

        if (set_flags) {
            const zero = Operand.constant(u64, 0);
            try ctx.emit(Operation.with3(.compare, dest, dest, zero));
        }
    }

    /// Translate ALU with extended register
    fn translateAluExtended(self: *Translator, ctx: *TranslationContext, opcode: OpCode) !void {
        _ = self;

        const alu = OpCodeAlu.init(opcode.address, opcode.raw_opcode);
        const dest = ctx.getRegister(alu.rd, opcode.getOperandType());
        const src1 = ctx.getRegister(alu.rn, opcode.getOperandType());
        const src2_base = ctx.getRegister(alu.rm, opcode.getOperandType());

        // Extract extension type and shift amount
        const extend_type = (opcode.raw_opcode >> 13) & 0x7;
        const shift_amt = (opcode.raw_opcode >> 10) & 0x7;
        const opc = (opcode.raw_opcode >> 29) & 0x3;
        const set_flags = (opc & 0b01) != 0;

        // Apply extension to src2
        const src2_extended = ctx.allocRegister(opcode.getOperandType());

        switch (extend_type) {
            0b000 => { // UXTB - zero-extend byte
                const mask = Operand.constant(u64, 0xFF);
                try ctx.emit(Operation.with3(.bitwise_and, src2_extended, src2_base, mask));
            },
            0b001 => { // UXTH - zero-extend halfword
                const mask = Operand.constant(u64, 0xFFFF);
                try ctx.emit(Operation.with3(.bitwise_and, src2_extended, src2_base, mask));
            },
            0b010 => { // UXTW - zero-extend word
                const mask = Operand.constant(u64, 0xFFFFFFFF);
                try ctx.emit(Operation.with3(.bitwise_and, src2_extended, src2_base, mask));
            },
            0b011 => { // UXTX - no extension (64-bit)
                try ctx.emit(Operation.with2(.copy, src2_extended, src2_base));
            },
            0b100 => { // SXTB - sign-extend byte
                const mask = Operand.constant(u64, 0xFF);
                const masked = ctx.allocRegister(.i64);
                const sign_bit = ctx.allocRegister(.i64);
                const sign_mask = Operand.constant(u64, 0x80);
                try ctx.emit(Operation.with3(.bitwise_and, masked, src2_base, mask));
                try ctx.emit(Operation.with3(.bitwise_and, sign_bit, masked, sign_mask));
                // If sign bit set, OR with 0xFFFFFFFFFFFFFF00
                const extend_mask = Operand.constant(u64, 0xFFFFFFFFFFFFFF00);
                const cmp_zero = ctx.allocRegister(.i32);
                const zero = Operand.constant(u64, 0);
                try ctx.emit(Operation.with3(.compare, cmp_zero, sign_bit, zero));
                try ctx.emit(Operation.with3(.conditional_select, src2_extended, masked, extend_mask));
            },
            0b101 => { // SXTH - sign-extend halfword
                const mask = Operand.constant(u64, 0xFFFF);
                const masked = ctx.allocRegister(.i64);
                const sign_bit = ctx.allocRegister(.i64);
                const sign_mask = Operand.constant(u64, 0x8000);
                try ctx.emit(Operation.with3(.bitwise_and, masked, src2_base, mask));
                try ctx.emit(Operation.with3(.bitwise_and, sign_bit, masked, sign_mask));
                const extend_mask = Operand.constant(u64, 0xFFFFFFFFFFFF0000);
                const cmp_zero = ctx.allocRegister(.i32);
                const zero = Operand.constant(u64, 0);
                try ctx.emit(Operation.with3(.compare, cmp_zero, sign_bit, zero));
                try ctx.emit(Operation.with3(.conditional_select, src2_extended, masked, extend_mask));
            },
            0b110 => { // SXTW - sign-extend word
                const mask = Operand.constant(u64, 0xFFFFFFFF);
                const masked = ctx.allocRegister(.i64);
                const sign_bit = ctx.allocRegister(.i64);
                const sign_mask = Operand.constant(u64, 0x80000000);
                try ctx.emit(Operation.with3(.bitwise_and, masked, src2_base, mask));
                try ctx.emit(Operation.with3(.bitwise_and, sign_bit, masked, sign_mask));
                const extend_mask = Operand.constant(u64, 0xFFFFFFFF00000000);
                const cmp_zero = ctx.allocRegister(.i32);
                const zero = Operand.constant(u64, 0);
                try ctx.emit(Operation.with3(.compare, cmp_zero, sign_bit, zero));
                try ctx.emit(Operation.with3(.conditional_select, src2_extended, masked, extend_mask));
            },
            0b111 => { // SXTX - no extension (64-bit)
                try ctx.emit(Operation.with2(.copy, src2_extended, src2_base));
            },
            else => {
                try ctx.emit(Operation.with2(.copy, src2_extended, src2_base));
            },
        }

        // Apply left shift if specified
        const src2 = if (shift_amt > 0) blk: {
            const shifted = ctx.allocRegister(opcode.getOperandType());
            const shift_operand = Operand.constant(u32, @as(u32, shift_amt));
            try ctx.emit(Operation.with3(.shift_left, shifted, src2_extended, shift_operand));
            break :blk shifted;
        } else src2_extended;

        const inst: Instruction = if ((opc & 0b10) != 0) .subtract else .add;
        try ctx.emit(Operation.with3(inst, dest, src1, src2));

        if (set_flags) {
            const zero = Operand.constant(u64, 0);
            try ctx.emit(Operation.with3(.compare, dest, dest, zero));
        }
    }

    /// Translate ALU with carry
    fn translateAluCarry(self: *Translator, ctx: *TranslationContext, opcode: OpCode) !void {
        _ = self;

        const alu = OpCodeAlu.init(opcode.address, opcode.raw_opcode);
        const dest = ctx.getRegister(alu.rd, opcode.getOperandType());
        const src1 = ctx.getRegister(alu.rn, opcode.getOperandType());
        const src2 = ctx.getRegister(alu.rm, opcode.getOperandType());
        const opc = (opcode.raw_opcode >> 29) & 0x3;
        const set_flags = (opc & 0b01) != 0;

        // Load carry flag from PSTATE
        const pstate_reg = ctx.allocRegister(.i64);
        try ctx.emit(Operation.with2(.load_from_context, pstate_reg, Operand.constant(u32, 0)));

        // Extract carry bit (bit 29 of PSTATE)
        const carry_bit = ctx.allocRegister(.i64);
        const carry_mask = Operand.constant(u64, 1 << 29);
        try ctx.emit(Operation.with3(.bitwise_and, carry_bit, pstate_reg, carry_mask));
        const carry_shift = Operand.constant(u32, 29);
        try ctx.emit(Operation.with3(.shift_right_ui, carry_bit, carry_bit, carry_shift));

        // Perform operation with carry
        const temp = ctx.allocRegister(opcode.getOperandType());
        if ((opc & 0b10) != 0) {
            // SBC/SBCS: dest = src1 - src2 - !carry
            try ctx.emit(Operation.with3(.subtract, temp, src1, src2));
            const not_carry = ctx.allocRegister(.i64);
            const one = Operand.constant(u64, 1);
            try ctx.emit(Operation.with3(.bitwise_xor, not_carry, carry_bit, one));
            try ctx.emit(Operation.with3(.subtract, dest, temp, not_carry));
        } else {
            // ADC/ADCS: dest = src1 + src2 + carry
            try ctx.emit(Operation.with3(.add, temp, src1, src2));
            try ctx.emit(Operation.with3(.add, dest, temp, carry_bit));
        }

        if (set_flags) {
            // Update NZCV flags
            const zero = Operand.constant(u64, 0);
            try ctx.emit(Operation.with3(.compare, dest, dest, zero));
        }
    }

    /// Translate conditional operations
    fn translateConditional(self: *Translator, ctx: *TranslationContext, opcode: OpCode) !void {
        const rd: u5 = @truncate(opcode.raw_opcode & 0x1F);
        const rn: u5 = @truncate((opcode.raw_opcode >> 5) & 0x1F);
        const rm: u5 = @truncate((opcode.raw_opcode >> 16) & 0x1F);
        const cond_bits: u4 = @truncate((opcode.raw_opcode >> 12) & 0xF);
        const op_type = (opcode.raw_opcode >> 10) & 0x3;

        const dest = ctx.getRegister(rd, opcode.getOperandType());
        const src1 = ctx.getRegister(rn, opcode.getOperandType());
        const src2 = ctx.getRegister(rm, opcode.getOperandType());

        // Load PSTATE and extract NZCV flags
        const pstate_reg = ctx.allocRegister(.i64);
        try ctx.emit(Operation.with2(.load_from_context, pstate_reg, Operand.constant(u32, 0)));

        const n_flag = ctx.allocRegister(.i32);
        const z_flag = ctx.allocRegister(.i32);
        const c_flag = ctx.allocRegister(.i32);
        const v_flag = ctx.allocRegister(.i32);

        const n_mask = Operand.constant(u64, 1 << 31);
        const z_mask = Operand.constant(u64, 1 << 30);
        const c_mask = Operand.constant(u64, 1 << 29);
        const v_mask = Operand.constant(u64, 1 << 28);
        const shift_31 = Operand.constant(u32, 31);
        const shift_30 = Operand.constant(u32, 30);
        const shift_29 = Operand.constant(u32, 29);
        const shift_28 = Operand.constant(u32, 28);

        const n_temp = ctx.allocRegister(.i64);
        const z_temp = ctx.allocRegister(.i64);
        const c_temp = ctx.allocRegister(.i64);
        const v_temp = ctx.allocRegister(.i64);

        try ctx.emit(Operation.with3(.bitwise_and, n_temp, pstate_reg, n_mask));
        try ctx.emit(Operation.with3(.shift_right_ui, n_flag, n_temp, shift_31));
        try ctx.emit(Operation.with3(.bitwise_and, z_temp, pstate_reg, z_mask));
        try ctx.emit(Operation.with3(.shift_right_ui, z_flag, z_temp, shift_30));
        try ctx.emit(Operation.with3(.bitwise_and, c_temp, pstate_reg, c_mask));
        try ctx.emit(Operation.with3(.shift_right_ui, c_flag, c_temp, shift_29));
        try ctx.emit(Operation.with3(.bitwise_and, v_temp, pstate_reg, v_mask));
        try ctx.emit(Operation.with3(.shift_right_ui, v_flag, v_temp, shift_28));

        // Evaluate condition code
        const cond: ConditionCode = @enumFromInt(cond_bits);
        const cond_result = try self.evaluateCondition(ctx, cond, n_flag, z_flag, c_flag, v_flag);

        // Prepare alternative value based on operation type
        const alt_value = switch (op_type) {
            0 => src2, // CSEL: use src2 as-is
            1 => blk: { // CSINC: src2 + 1
                const incremented = ctx.allocRegister(opcode.getOperandType());
                const one = Operand.constant(u64, 1);
                try ctx.emit(Operation.with3(.add, incremented, src2, one));
                break :blk incremented;
            },
            2 => blk: { // CSINV: ~src2
                const inverted = ctx.allocRegister(opcode.getOperandType());
                const all_ones = Operand.constant(u64, 0xFFFFFFFFFFFFFFFF);
                try ctx.emit(Operation.with3(.bitwise_xor, inverted, src2, all_ones));
                break :blk inverted;
            },
            3 => blk: { // CSNEG: -src2
                const negated = ctx.allocRegister(opcode.getOperandType());
                const zero = Operand.constant(u64, 0);
                try ctx.emit(Operation.with3(.subtract, negated, zero, src2));
                break :blk negated;
            },
            else => src2,
        };

        // Select based on condition: dest = cond_result ? src1 : alt_value
        // Store cond_result for backend to use in conditional move
        const cond_storage = ctx.allocRegister(.i32);
        try ctx.emit(Operation.with2(.copy, cond_storage, cond_result));
        try ctx.emit(Operation.with3(.conditional_select, dest, src1, alt_value));
    }

    /// Translate conditional select operations (CSEL, CSINC, CSINV, CSNEG)
    fn translateConditionalSelect(self: *Translator, ctx: *TranslationContext, opcode: OpCode) !void {
        const csel = OpCodeConditionalSelect.init(opcode.address, opcode.raw_opcode);
        const dest = ctx.getRegister(csel.rd, opcode.getOperandType());
        const src1 = ctx.getRegister(csel.rn, opcode.getOperandType());
        const src2 = ctx.getRegister(csel.rm, opcode.getOperandType());

        // Evaluate condition
        const cond_result = try self.loadAndEvaluateCondition(ctx, csel.cond);

        // Prepare alternative value based on operation type
        const alt_value = switch (csel.op) {
            .csel => src2, // Use src2 as-is
            .csinc => blk: { // src2 + 1
                const incremented = ctx.allocRegister(opcode.getOperandType());
                const one = Operand.constant(u64, 1);
                try ctx.emit(Operation.with3(.add, incremented, src2, one));
                break :blk incremented;
            },
            .csinv => blk: { // ~src2
                const inverted = ctx.allocRegister(opcode.getOperandType());
                try ctx.emit(Operation.with2(.bitwise_not, inverted, src2));
                break :blk inverted;
            },
            .csneg => blk: { // -src2
                const negated = ctx.allocRegister(opcode.getOperandType());
                try ctx.emit(Operation.with2(.negate, negated, src2));
                break :blk negated;
            },
        };

        // Emit conditional select with condition, true value, false value
        try ctx.emit(Operation.with4(.conditional_select, dest, cond_result, src1, alt_value));
    }

    /// Translate conditional compare operations (CCMN, CCMP)
    fn translateConditionalCompare(self: *Translator, ctx: *TranslationContext, opcode: OpCode) !void {
        const ccmp = OpCodeConditionalCompare.init(opcode.address, opcode.raw_opcode);
        const src1 = ctx.getRegister(ccmp.rn, opcode.getOperandType());

        // Get second operand (register or immediate)
        const src2 = if (ccmp.is_immediate)
            Operand.constant(u64, @as(u64, ccmp.rm_or_imm))
        else
            ctx.getRegister(ccmp.rm_or_imm, opcode.getOperandType());

        // Evaluate condition
        const cond_result = try self.loadAndEvaluateCondition(ctx, ccmp.cond);

        // Perform comparison (CCMN uses ADD, CCMP uses SUB)
        const cmp_result = ctx.allocRegister(opcode.getOperandType());
        if (ccmp.is_adds) {
            // CCMN: Compare Negative (addition)
            try ctx.emit(Operation.with3(.add, cmp_result, src1, src2));
        } else {
            // CCMP: Compare (subtraction)
            try ctx.emit(Operation.with3(.subtract, cmp_result, src1, src2));
        }

        // If condition is false, set NZCV to the immediate value
        // Otherwise, set NZCV based on the comparison result
        const nzcv_imm = Operand.constant(u32, @as(u32, ccmp.nzcv));
        try ctx.emit(Operation.with4(.conditional_compare, cmp_result, cond_result, cmp_result, nzcv_imm));
    }

    /// Translate memory tagging operations (ADDG, SUBG, SUBP, GMI)
    fn translateTaggedArithmetic(self: *Translator, ctx: *TranslationContext, opcode: OpCode) !void {
        _ = self;
        const tagged = OpCodeTaggedArithmetic.init(opcode.address, opcode.raw_opcode, .addg); // Op will be correct from decoder
        const dest = ctx.getRegister(tagged.rd, opcode.getOperandType());
        const src = ctx.getRegister(tagged.rn, opcode.getOperandType());

        switch (tagged.op) {
            .addg => {
                // ADDG: Add with tag
                // dest = (src + (uimm6 << 4)) with tag = tag(src) + uimm4
                const offset = Operand.constant(u64, @as(u64, tagged.uimm6) << 4);
                const tag_offset = Operand.constant(u32, @as(u32, tagged.uimm4));
                try ctx.emit(Operation.with4(.tag_add, dest, src, offset, tag_offset));
            },
            .subg => {
                // SUBG: Subtract with tag
                // dest = (src - (uimm6 << 4)) with tag = tag(src) - uimm4
                const offset = Operand.constant(u64, @as(u64, tagged.uimm6) << 4);
                const tag_offset = Operand.constant(u32, @as(u32, tagged.uimm4));
                try ctx.emit(Operation.with4(.tag_subtract, dest, src, offset, tag_offset));
            },
            .subp => {
                // SUBP: Subtract pointer (no tag modification)
                const src2 = ctx.getRegister(tagged.rm, opcode.getOperandType());
                try ctx.emit(Operation.with3(.tag_subtract_ptr, dest, src, src2));
            },
            .gmi => {
                // GMI: Tag mask insert
                const src2 = ctx.getRegister(tagged.rm, opcode.getOperandType());
                try ctx.emit(Operation.with3(.tag_mask_insert, dest, src, src2));
            },
        }
    }

    /// Helper: Load PSTATE and evaluate condition code
    fn loadAndEvaluateCondition(self: *Translator, ctx: *TranslationContext, cond: ConditionCode) !Operand {
        // Load PSTATE and extract NZCV flags
        const pstate_reg = ctx.allocRegister(.i64);
        try ctx.emit(Operation.with2(.load_from_context, pstate_reg, Operand.constant(u32, 0)));

        const n_flag = ctx.allocRegister(.i32);
        const z_flag = ctx.allocRegister(.i32);
        const c_flag = ctx.allocRegister(.i32);
        const v_flag = ctx.allocRegister(.i32);

        // Extract individual flags (N=bit31, Z=bit30, C=bit29, V=bit28)
        const n_mask = Operand.constant(u64, 1 << 31);
        const z_mask = Operand.constant(u64, 1 << 30);
        const c_mask = Operand.constant(u64, 1 << 29);
        const v_mask = Operand.constant(u64, 1 << 28);

        const n_temp = ctx.allocRegister(.i64);
        const z_temp = ctx.allocRegister(.i64);
        const c_temp = ctx.allocRegister(.i64);
        const v_temp = ctx.allocRegister(.i64);

        try ctx.emit(Operation.with3(.bitwise_and, n_temp, pstate_reg, n_mask));
        try ctx.emit(Operation.with3(.shift_right_ui, n_flag, n_temp, Operand.constant(u32, 31)));
        try ctx.emit(Operation.with3(.bitwise_and, z_temp, pstate_reg, z_mask));
        try ctx.emit(Operation.with3(.shift_right_ui, z_flag, z_temp, Operand.constant(u32, 30)));
        try ctx.emit(Operation.with3(.bitwise_and, c_temp, pstate_reg, c_mask));
        try ctx.emit(Operation.with3(.shift_right_ui, c_flag, c_temp, Operand.constant(u32, 29)));
        try ctx.emit(Operation.with3(.bitwise_and, v_temp, pstate_reg, v_mask));
        try ctx.emit(Operation.with3(.shift_right_ui, v_flag, v_temp, Operand.constant(u32, 28)));

        // Evaluate condition
        return try self.evaluateCondition(ctx, cond, n_flag, z_flag, c_flag, v_flag);
    }

    /// Translate data processing operations
    fn translateDataProcessing(self: *Translator, ctx: *TranslationContext, opcode: OpCode) !void {
        _ = self;

        const alu = OpCodeAlu.init(opcode.address, opcode.raw_opcode);
        const dest = ctx.getRegister(alu.rd, opcode.getOperandType());
        const src1 = ctx.getRegister(alu.rn, opcode.getOperandType());
        const src2 = ctx.getRegister(alu.rm, opcode.getOperandType());

        // Determine operation based on opcode subfields
        const opcode2 = (opcode.raw_opcode >> 10) & 0x3F;

        const inst: Instruction = switch (opcode2) {
            0x00 => .divide_ui, // UDIV
            0x01 => .divide, // SDIV
            0x02 => .shift_left, // LSLV
            0x03 => .shift_right_si, // ASRV
            0x04 => .shift_right_ui, // LSRV
            0x05 => .rotate_right, // RORV
            else => blk: {
                // Check for single-source operations
                if ((opcode.raw_opcode >> 30) & 1 != 0) {
                    break :blk switch (opcode2) {
                        0x00 => .byte_swap,
                        0x01 => .count_leading_zeros,
                        else => .copy,
                    };
                }
                break :blk .add; // Default
            },
        };

        try ctx.emit(Operation.with3(inst, dest, src1, src2));
    }

    /// Translate SIMD and floating-point operations
    fn translateSIMD(self: *Translator, ctx: *TranslationContext, opcode: OpCode) !void {
        _ = self;

        const op0 = (opcode.raw_opcode >> 28) & 0xF;
        const op1 = (opcode.raw_opcode >> 23) & 0x3;
        const op2 = (opcode.raw_opcode >> 19) & 0xF;

        // Floating-point data processing (1 source)
        if (op0 == 0b0001 and op1 == 0b00 and (op2 & 0b1100) == 0b0000) {
            const rd: u5 = @truncate(opcode.raw_opcode & 0x1F);
            const rn: u5 = @truncate((opcode.raw_opcode >> 5) & 0x1F);
            const fp_type = (opcode.raw_opcode >> 22) & 0x3;
            const operand_type: ir.OperandType = if (fp_type == 0) .fp32 else .fp64;

            const dest = ctx.getRegister(rd, operand_type);
            const src = ctx.getRegister(rn, operand_type);

            const opcode_bits = (opcode.raw_opcode >> 15) & 0x3F;
            switch (opcode_bits) {
                0x00 => try ctx.emit(Operation.with2(.copy, dest, src)), // FMOV
                0x01 => { // FABS
                    const sign_mask = if (fp_type == 0)
                        Operand.constant(u64, 0x7FFFFFFF)
                    else
                        Operand.constant(u64, 0x7FFFFFFFFFFFFFFF);
                    try ctx.emit(Operation.with3(.bitwise_and, dest, src, sign_mask));
                },
                0x02 => { // FNEG
                    const sign_bit = if (fp_type == 0)
                        Operand.constant(u64, 0x80000000)
                    else
                        Operand.constant(u64, 0x8000000000000000);
                    try ctx.emit(Operation.with3(.bitwise_xor, dest, src, sign_bit));
                },
                else => {},
            }
            return;
        }

        // Floating-point data processing (2 source)
        if (op0 == 0b0001 and op1 == 0b00 and (op2 & 0b1100) == 0b0100) {
            const rd: u5 = @truncate(opcode.raw_opcode & 0x1F);
            const rn: u5 = @truncate((opcode.raw_opcode >> 5) & 0x1F);
            const rm: u5 = @truncate((opcode.raw_opcode >> 16) & 0x1F);
            const fp_type = (opcode.raw_opcode >> 22) & 0x3;
            const operand_type: ir.OperandType = if (fp_type == 0) .fp32 else .fp64;

            const dest = ctx.getRegister(rd, operand_type);
            const src1 = ctx.getRegister(rn, operand_type);
            const src2 = ctx.getRegister(rm, operand_type);

            const fp_opcode = (opcode.raw_opcode >> 12) & 0xF;
            const inst: Instruction = switch (fp_opcode) {
                0x0 => .multiply, // FMUL
                0x1 => .divide, // FDIV
                0x2 => .add, // FADD
                0x3 => .subtract, // FSUB
                else => .add,
            };
            try ctx.emit(Operation.with3(inst, dest, src1, src2));
            return;
        }

        // Advanced SIMD load/store
        if ((op0 & 0b1011) == 0b0000) {
            const rt: u5 = @truncate(opcode.raw_opcode & 0x1F);
            const rn: u5 = @truncate((opcode.raw_opcode >> 5) & 0x1F);
            const is_load = ((opcode.raw_opcode >> 22) & 1) != 0;
            const q_bit = (opcode.raw_opcode >> 30) & 1; // 0=64-bit, 1=128-bit
            const size = (opcode.raw_opcode >> 10) & 0x3;

            // Determine vector register type based on Q bit
            const vec_type: ir.OperandType = .v128; // Always use v128, narrow operations work on lower bits

            const reg = ctx.getRegister(rt, vec_type);
            const base = ctx.getRegister(rn, .i64);

            // Check for post-index or offset addressing
            const l_bit = (opcode.raw_opcode >> 23) & 1;
            const rm: u5 = @truncate((opcode.raw_opcode >> 16) & 0x1F);

            // Calculate effective address
            const addr = ctx.allocRegister(.i64);
            try ctx.emit(Operation.with2(.copy, addr, base));

            // Perform load or store based on size
            const element_size = @as(u6, 1) << @as(u3, @truncate(size));
            const total_size = if (q_bit != 0) @as(u8, 16) else @as(u8, 8);

            if (is_load) {
                // Load vector data
                if (element_size == total_size) {
                    try ctx.emit(Operation.with2(.load, reg, addr));
                } else {
                    // Load multiple elements - emit multiple loads
                    var offset: u8 = 0;
                    while (offset < total_size) : (offset += element_size) {
                        const elem_addr = if (offset > 0) blk: {
                            const ea = ctx.allocRegister(.i64);
                            const off = Operand.constant(i64, offset);
                            try ctx.emit(Operation.with3(.add, ea, addr, off));
                            break :blk ea;
                        } else addr;

                        const load_inst: Instruction = switch (element_size) {
                            1 => .load_8,
                            2 => .load_16,
                            4, 8, 16 => .load,
                            else => .load,
                        };
                        try ctx.emit(Operation.with2(load_inst, reg, elem_addr));
                    }
                }
            } else {
                // Store vector data
                if (element_size == total_size) {
                    try ctx.emit(Operation.with2(.store, addr, reg));
                } else {
                    var offset: u8 = 0;
                    while (offset < total_size) : (offset += element_size) {
                        const elem_addr = if (offset > 0) blk: {
                            const ea = ctx.allocRegister(.i64);
                            const off = Operand.constant(i64, offset);
                            try ctx.emit(Operation.with3(.add, ea, addr, off));
                            break :blk ea;
                        } else addr;

                        const store_inst: Instruction = switch (element_size) {
                            1 => .store_8,
                            2 => .store_16,
                            4, 8, 16 => .store,
                            else => .store,
                        };
                        try ctx.emit(Operation.with2(store_inst, elem_addr, reg));
                    }
                }
            }

            // Handle post-index writeback
            if (l_bit != 0 and rm != 31) {
                const offset_reg = if (rm == 31) blk: {
                    const imm_offset = Operand.constant(i64, total_size);
                    break :blk imm_offset;
                } else ctx.getRegister(rm, .i64);

                const new_base = ctx.allocRegister(.i64);
                try ctx.emit(Operation.with3(.add, new_base, base, offset_reg));
                try ctx.emit(Operation.with2(.copy, base, new_base));
            }

            return;
        }

        // Advanced SIMD three same
        if (op0 == 0b0000 and (op2 & 0b1000) == 0) {
            const rd: u5 = @truncate(opcode.raw_opcode & 0x1F);
            const rn: u5 = @truncate((opcode.raw_opcode >> 5) & 0x1F);
            const rm: u5 = @truncate((opcode.raw_opcode >> 16) & 0x1F);

            const dest = ctx.getRegister(rd, .v128);
            const src1 = ctx.getRegister(rn, .v128);
            const src2 = ctx.getRegister(rm, .v128);

            const simd_opcode = (opcode.raw_opcode >> 11) & 0x1F;
            const inst: Instruction = switch (simd_opcode) {
                0x10 => .add, // Vector add
                0x14 => .subtract, // Vector sub (0x14 also used for ORR - context dependent)
                0x13 => .multiply, // Vector multiply
                0x1C => .bitwise_and, // Vector AND
                0x1D => .bitwise_xor, // Vector EOR
                else => .copy,
            };
            try ctx.emit(Operation.with3(inst, dest, src1, src2));
            return;
        }

        // For unimplemented SIMD/FP operations, emit an extended operation
        // This allows the runtime to handle or report unsupported instructions
        const trap_code = Operand.constant(u32, 0xDEAD0000 | @as(u32, opcode.raw_opcode & 0xFFFF));
        try ctx.emit(Operation.with1(.extended, trap_code));
    }

    /// Translate ARM32 instruction
    fn translateArm32(self: *Translator, ctx: *TranslationContext, opcode: OpCode) !void {
        // ARM32 basic instruction decoding
        const cond: u4 = @truncate(opcode.raw_opcode >> 28);
        const op_class = (opcode.raw_opcode >> 25) & 0x7;

        // Evaluate condition code for ARM32 (same encoding as ARM64)
        const should_execute = if (cond != 0xE) blk: {
            const pstate_reg = ctx.allocRegister(.i64);
            try ctx.emit(Operation.with2(.load_from_context, pstate_reg, Operand.constant(u32, 0)));

            // Extract NZCV flags
            const n_flag = ctx.allocRegister(.i32);
            const z_flag = ctx.allocRegister(.i32);
            const c_flag = ctx.allocRegister(.i32);
            const v_flag = ctx.allocRegister(.i32);

            const n_mask = Operand.constant(u64, 1 << 31);
            const z_mask = Operand.constant(u64, 1 << 30);
            const c_mask = Operand.constant(u64, 1 << 29);
            const v_mask = Operand.constant(u64, 1 << 28);
            const shift_31 = Operand.constant(u32, 31);
            const shift_30 = Operand.constant(u32, 30);
            const shift_29 = Operand.constant(u32, 29);
            const shift_28 = Operand.constant(u32, 28);

            const n_temp = ctx.allocRegister(.i64);
            const z_temp = ctx.allocRegister(.i64);
            const c_temp = ctx.allocRegister(.i64);
            const v_temp = ctx.allocRegister(.i64);

            try ctx.emit(Operation.with3(.bitwise_and, n_temp, pstate_reg, n_mask));
            try ctx.emit(Operation.with3(.shift_right_ui, n_flag, n_temp, shift_31));
            try ctx.emit(Operation.with3(.bitwise_and, z_temp, pstate_reg, z_mask));
            try ctx.emit(Operation.with3(.shift_right_ui, z_flag, z_temp, shift_30));
            try ctx.emit(Operation.with3(.bitwise_and, c_temp, pstate_reg, c_mask));
            try ctx.emit(Operation.with3(.shift_right_ui, c_flag, c_temp, shift_29));
            try ctx.emit(Operation.with3(.bitwise_and, v_temp, pstate_reg, v_mask));
            try ctx.emit(Operation.with3(.shift_right_ui, v_flag, v_temp, shift_28));

            const cond_code: ConditionCode = @enumFromInt(cond);
            break :blk try self.evaluateCondition(ctx, cond_code, n_flag, z_flag, c_flag, v_flag);
        } else blk: {
            // Always execute (AL condition)
            const always = ctx.allocRegister(.i32);
            const one = Operand.constant(u32, 1);
            try ctx.emit(Operation.with2(.copy, always, one));
            break :blk always;
        };

        // Store condition result for potential use by backend
        // Backend can use should_execute to implement conditional execution
        const cond_storage = ctx.allocRegister(.i32);
        try ctx.emit(Operation.with2(.copy, cond_storage, should_execute));
        switch (op_class) {
            0b000, 0b001 => {
                // Data processing immediate/register
                const rd: u5 = @truncate((opcode.raw_opcode >> 12) & 0xF);
                const rn: u5 = @truncate((opcode.raw_opcode >> 16) & 0xF);
                const alu_op = (opcode.raw_opcode >> 21) & 0xF;
                const set_flags = ((opcode.raw_opcode >> 20) & 1) != 0;

                const dest = ctx.getRegister(rd, .i32);
                const src1 = ctx.getRegister(rn, .i32);

                // Get second operand (immediate or register)
                const src2 = if (op_class == 0b001) blk: {
                    // Immediate
                    const imm8: u8 = @truncate(opcode.raw_opcode & 0xFF);
                    const rot: u5 = @truncate((opcode.raw_opcode >> 8) & 0xF);
                    const shift_left: u5 = @truncate(rot * 2);
                    const shift_right: u5 = @truncate((32 -% @as(u32, rot) * 2));
                    const imm32 = @as(u32, imm8) << shift_left | @as(u32, imm8) >> shift_right;
                    break :blk Operand.constant(u32, imm32);
                } else blk: {
                    // Register with shift
                    const rm: u5 = @truncate(opcode.raw_opcode & 0xF);
                    break :blk ctx.getRegister(rm, .i32);
                };

                const inst: Instruction = switch (alu_op) {
                    0x0 => .bitwise_and, // AND
                    0x1 => .bitwise_xor, // EOR
                    0x2 => .subtract, // SUB
                    0x3 => .subtract, // RSB (reversed)
                    0x4 => .add, // ADD
                    0x5 => .add, // ADC
                    0x8 => .bitwise_and, // TST (test)
                    0xC => .bitwise_or, // ORR
                    0xD => .copy, // MOV
                    0xE => .bitwise_and, // BIC
                    0xF => .bitwise_not, // MVN
                    else => .copy,
                };

                try ctx.emit(Operation.with3(inst, dest, src1, src2));

                if (set_flags) {
                    const zero = Operand.constant(u32, 0);
                    try ctx.emit(Operation.with3(.compare, dest, dest, zero));
                }
            },
            0b010, 0b011 => {
                // Load/store immediate offset
                const rt: u5 = @truncate((opcode.raw_opcode >> 12) & 0xF);
                const rn: u5 = @truncate((opcode.raw_opcode >> 16) & 0xF);
                const imm12: u16 = @truncate(opcode.raw_opcode & 0xFFF);
                const is_load = ((opcode.raw_opcode >> 20) & 1) != 0;
                const is_byte = ((opcode.raw_opcode >> 22) & 1) != 0;

                const reg = ctx.getRegister(rt, .i32);
                const base = ctx.getRegister(rn, .i32);
                const offset = Operand.constant(i32, @as(i32, imm12));

                const addr = ctx.allocRegister(.i64);
                try ctx.emit(Operation.with3(.add, addr, base, offset));

                if (is_load) {
                    const load_inst: Instruction = if (is_byte) .load_8 else .load;
                    try ctx.emit(Operation.with2(load_inst, reg, addr));
                } else {
                    const store_inst: Instruction = if (is_byte) .store_8 else .store;
                    try ctx.emit(Operation.with2(store_inst, addr, reg));
                }
            },
            0b100 => {
                // Load/store multiple
                const rn: u5 = @truncate((opcode.raw_opcode >> 16) & 0xF);
                const reg_list: u16 = @truncate(opcode.raw_opcode & 0xFFFF);
                const is_load = ((opcode.raw_opcode >> 20) & 1) != 0;
                const base = ctx.getRegister(rn, .i32);
                const addr = ctx.allocRegister(.i64);
                try ctx.emit(Operation.with2(.copy, addr, base));

                // Process each bit in register list
                var i: u5 = 0;
                while (i < 16) : (i += 1) {
                    if ((reg_list & (@as(u16, 1) << @as(u4, @truncate(i)))) != 0) {
                        const reg = ctx.getRegister(@as(u4, @truncate(i)), .i32);
                        if (is_load) {
                            try ctx.emit(Operation.with2(.load, reg, addr));
                        } else {
                            try ctx.emit(Operation.with2(.store, addr, reg));
                        }
                        // Increment address by 4
                        const four = Operand.constant(i64, 4);
                        try ctx.emit(Operation.with3(.add, addr, addr, four));
                    }
                }
            },
            0b101 => {
                // Branch/Branch with link
                const offset24: i32 = @bitCast(opcode.raw_opcode & 0xFFFFFF);
                const offset = (offset24 << 8) >> 6; // Sign extend and scale by 4
                const target_addr = @as(u64, @intCast(@as(i64, @bitCast(opcode.address)) + offset + 8));
                const target = Operand.constant(u64, target_addr);
                const is_link = ((opcode.raw_opcode >> 24) & 1) != 0;

                if (is_link) {
                    const lr = ctx.getRegister(14, .i32); // R14 is LR in ARM32
                    const return_addr = Operand.constant(u32, @as(u32, @truncate(opcode.address + 4)));
                    try ctx.emit(Operation.with2(.copy, lr, return_addr));
                    try ctx.emit(Operation.with1(.call, target));
                } else {
                    try ctx.emit(Operation.with1(.branch_if, target));
                }
            },
            0b110, 0b111 => {
                // Coprocessor instructions (VFP, NEON, or system coprocessor)
                const coproc = (opcode.raw_opcode >> 8) & 0xF;

                if (coproc == 10 or coproc == 11) {
                    // VFP/NEON instructions - emit trap for runtime handling
                    const trap_code = Operand.constant(u32, 0xC0700000 | coproc);
                    try ctx.emit(Operation.with1(.extended, trap_code));
                } else {
                    // System coprocessor - emit system call
                    const sys_code = Operand.constant(u32, opcode.raw_opcode);
                    try ctx.emit(Operation.with1(.extended, sys_code));
                }
            },
            else => {
                // Undefined or unrecognized instruction
                const trap_code = Operand.constant(u32, 0xDEAD0000 | @as(u32, opcode.raw_opcode & 0xFFFF));
                try ctx.emit(Operation.with1(.extended, trap_code));
            },
        }
    }

    /// Translate a block of code starting at the given address
    pub fn translateBlock(
        self: *Translator,
        start_address: u64,
        memory: []const u8,
        max_instructions: usize,
    ) !ControlFlowGraph {
        var ctx = TranslationContext.init(self.allocator);
        errdefer ctx.deinit();

        _ = try ctx.createBlock(start_address);

        const instructions = try self.decoder.decodeBlock(start_address, memory, max_instructions);
        defer instructions.deinit();

        for (instructions.items) |opcode| {
            try self.translateInstruction(&ctx, opcode);
        }

        // Mark last block as exit
        if (ctx.current_block) |block| {
            block.exit = true;
        }

        return ctx.cfg;
    }
};

test "Translator initialization" {
    const allocator = std.testing.allocator;
    const translator = Translator.init(allocator, .aarch64);
    _ = translator;
}

test "TranslationContext register allocation" {
    var ctx = TranslationContext.init(std.testing.allocator);
    defer ctx.deinit();

    const reg1 = ctx.allocRegister(.i64);
    const reg2 = ctx.allocRegister(.i32);

    try std.testing.expect(reg1.isRegister());
    try std.testing.expect(reg2.isRegister());
    try std.testing.expect(reg1.getRegister() != reg2.getRegister());
}

test "Basic translation" {
    const allocator = std.testing.allocator;
    var translator = Translator.init(allocator, .aarch64);

    // Create simple ARM64 code: ADD X0, X1, #0
    const code = [_]u8{
        0x00, 0x00, 0x00, 0x91, // ADD X0, X0, #0
    };

    var cfg = try translator.translateBlock(0x1000, &code, 10);
    defer cfg.deinit();

    try std.testing.expect(cfg.blocks.items.len > 0);
}
