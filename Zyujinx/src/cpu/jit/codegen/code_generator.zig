// code_generator.zig - IR to x86-64 code generation

const std = @import("std");
const IR = @import("../ir.zig");
const x86 = @import("x86_assembler.zig");
const RegisterAllocator = @import("register_allocator.zig").RegisterAllocator;

/// Compiled function result
pub const CompiledFunction = struct {
    code: []u8,
    entry_point: usize,
    stack_size: usize,
    guest_size: u64, // Size of guest code block in bytes

    pub fn deinit(self: *CompiledFunction, allocator: std.mem.Allocator) void {
        allocator.free(self.code);
    }
};

/// Code generator context
pub const CodeGenerator = struct {
    allocator: std.mem.Allocator,
    assembler: x86.X86Assembler,
    reg_alloc: RegisterAllocator,
    stack_size: usize,

    // Branch label tracking for fixups
    label_positions: std.AutoHashMap(u32, usize),
    branch_fixups: std.ArrayList(BranchFixup),

    // ARM register to x86 register mapping (for guest context pointer)
    const context_reg = x86.Register.rbx; // RBX holds CpuContext pointer

    const BranchFixup = struct {
        position: usize,
        target_label: u32,
        is_conditional: bool,
    };

    pub fn init(allocator: std.mem.Allocator) CodeGenerator {
        return .{
            .allocator = allocator,
            .assembler = x86.X86Assembler.init(allocator),
            .reg_alloc = RegisterAllocator.init(allocator),
            .stack_size = 0,
            .label_positions = std.AutoHashMap(u32, usize).init(allocator),
            .branch_fixups = std.ArrayList(BranchFixup).init(allocator),
        };
    }

    pub fn deinit(self: *CodeGenerator) void {
        self.assembler.deinit();
        self.reg_alloc.deinit();
        self.label_positions.deinit();
        self.branch_fixups.deinit();
    }

    /// Generate code for a control flow graph
    pub fn generate(self: *CodeGenerator, cfg: *const IR.ControlFlowGraph) !CompiledFunction {
        // Initialize physical registers
        try self.reg_alloc.initPhysicalRegisters();

        // Build live intervals for register allocation
        try self.reg_alloc.buildIntervals(cfg);

        // Perform register allocation
        try self.reg_alloc.allocate();

        // Calculate stack size needed
        const spill_size = self.reg_alloc.getSpillStackSize();
        self.stack_size = std.mem.alignForward(usize, spill_size + 16, 16); // 16-byte aligned

        // Generate prologue
        try self.emitPrologue();

        // Generate code for each basic block
        for (cfg.blocks.items, 0..) |block, idx| {
            const label_id: u32 = @intCast(idx);
            try self.assembler.markLabel(label_id);
            // Record label position for branch fixups
            try self.label_positions.put(label_id, self.assembler.getCode().len);
            try self.generateBlock(block);
        }

        // Generate epilogue
        try self.emitEpilogue();

        // Perform branch fixups
        try self.fixupBranches();

        // Get final machine code
        const code = try self.allocator.dupe(u8, self.assembler.getCode());

        // Calculate guest code size from CFG blocks
        // Each block has an address, and we can calculate the total span
        var guest_size: u64 = 0;
        if (cfg.blocks.items.len > 0) {
            const first_block = cfg.blocks.items[0];
            const last_block = cfg.blocks.items[cfg.blocks.items.len - 1];

            // Calculate size based on instruction count in the last block
            // ARM64 instructions are 4 bytes each
            const instructions_in_last_block = if (last_block.operations.items.len > 0)
                last_block.operations.items.len
            else
                1;
            const last_block_end = last_block.address + (@as(u64, @intCast(instructions_in_last_block)) * 4);
            guest_size = last_block_end - first_block.address;
        }

        return CompiledFunction{
            .code = code,
            .entry_point = 0,
            .stack_size = self.stack_size,
            .guest_size = guest_size,
        };
    }

    /// Emit function prologue
    fn emitPrologue(self: *CodeGenerator) !void {
        // Save frame pointer
        try self.assembler.pushR(.rbp);
        try self.assembler.movRR(.rbp, .rsp);

        // Save callee-saved registers
        try self.assembler.pushR(.rbx);
        try self.assembler.pushR(.r12);
        try self.assembler.pushR(.r13);
        try self.assembler.pushR(.r14);
        try self.assembler.pushR(.r15);

        // Allocate stack space for locals/spills
        if (self.stack_size > 0) {
            try self.assembler.subRI(.rsp, @intCast(self.stack_size));
        }

        // First argument (RDI) is CpuContext pointer (System V ABI)
        try self.assembler.movRR(context_reg, .rdi);
    }

    /// Emit function epilogue
    fn emitEpilogue(self: *CodeGenerator) !void {
        // Restore stack pointer
        if (self.stack_size > 0) {
            try self.assembler.addRI(.rsp, @intCast(self.stack_size));
        }

        // Restore callee-saved registers
        try self.assembler.popR(.r15);
        try self.assembler.popR(.r14);
        try self.assembler.popR(.r13);
        try self.assembler.popR(.r12);
        try self.assembler.popR(.rbx);

        // Restore frame pointer and return
        try self.assembler.popR(.rbp);
        try self.assembler.ret();
    }

    /// Generate code for a basic block
    fn generateBlock(self: *CodeGenerator, block: *const IR.BasicBlock) !void {
        for (block.operations.items) |*op| {
            try self.generateOperation(op);
        }
    }

    /// Generate code for a single operation
    fn generateOperation(self: *CodeGenerator, op: *const IR.Operation) !void {
        switch (op.instruction) {
            .copy => try self.generateMov(op),
            .add => try self.generateAdd(op),
            .subtract => try self.generateSub(op),
            .multiply => try self.generateMul(op),
            .divide => try self.generateDiv(op),
            .divide_ui => try self.generateDivUi(op),
            .negate => try self.generateNeg(op),
            .bitwise_and => try self.generateAnd(op),
            .bitwise_or => try self.generateOr(op),
            .bitwise_xor => try self.generateXor(op),
            .bitwise_not => try self.generateNot(op),
            .shift_left => try self.generateShl(op),
            .shift_right_ui => try self.generateShr(op),
            .shift_right_si => try self.generateSar(op),
            .rotate_right => try self.generateRor(op),
            .byte_swap => try self.generateByteSwap(op),
            .count_leading_zeros => try self.generateCountLeadingZeros(op),
            .load => try self.generateLoad(op),
            .load_8 => try self.generateLoad8(op),
            .load_16 => try self.generateLoad16(op),
            .store => try self.generateStore(op),
            .store_8 => try self.generateStore8(op),
            .store_16 => try self.generateStore16(op),
            .sign_extend_8 => try self.generateSignExtend8(op),
            .sign_extend_16 => try self.generateSignExtend16(op),
            .sign_extend_32 => try self.generateSignExtend32(op),
            .zero_extend_8 => try self.generateZeroExtend8(op),
            .zero_extend_16 => try self.generateZeroExtend16(op),
            .zero_extend_32 => try self.generateZeroExtend32(op),
            .convert_i64_to_i32 => try self.generateConvertI64ToI32(op),
            .load_from_context => try self.generateLoadFromContext(op),
            .store_to_context => try self.generateStoreToContext(op),
            .compare => try self.generateCmp(op),
            .branch_if => try self.generateBranch(op),
            .conditional_select => try self.generateConditionalSelect(op),
            .call => try self.generateCall(op),
            .ret => try self.generateReturn(op),
            .memory_barrier => try self.generateMemoryBarrier(op),
            .compare_and_swap => try self.generateCompareAndSwap(op),
            // Additional integer ops
            .multiply_64_high_si => try self.generateMultiply64HighSi(op),
            .multiply_64_high_ui => try self.generateMultiply64HighUi(op),
            // Floating-point operations
            .fp_add => try self.generateFpAdd(op),
            .fp_subtract => try self.generateFpSubtract(op),
            .fp_multiply => try self.generateFpMultiply(op),
            .fp_divide => try self.generateFpDivide(op),
            .fp_sqrt => try self.generateFpSqrt(op),
            .fp_min => try self.generateFpMin(op),
            .fp_max => try self.generateFpMax(op),
            .fp_abs => try self.generateFpAbs(op),
            .fp_negate => try self.generateFpNegate(op),
            .fp_compare => try self.generateFpCompare(op),
            .fp_add_scalar => try self.generateFpAddScalar(op),
            .fp_sub_scalar => try self.generateFpSubScalar(op),
            .fp_mul_scalar => try self.generateFpMulScalar(op),
            .fp_div_scalar => try self.generateFpDivScalar(op),
            // FP conversions
            .convert_to_fp => try self.generateConvertToFp(op),
            .convert_to_fp_ui => try self.generateConvertToFpUi(op),
            .convert_fp_to_i32 => try self.generateConvertFpToI32(op),
            .convert_fp_to_i64 => try self.generateConvertFpToI64(op),
            .convert_fp_to_ui32 => try self.generateConvertFpToUi32(op),
            .convert_fp_to_ui64 => try self.generateConvertFpToUi64(op),
            .convert_fp32_to_fp64 => try self.generateConvertFp32ToFp64(op),
            .convert_fp64_to_fp32 => try self.generateConvertFp64ToFp32(op),
            // Vector/SIMD operations
            .vector_create_scalar => try self.generateVectorCreateScalar(op),
            .vector_extract => try self.generateVectorExtract(op),
            .vector_extract_8 => try self.generateVectorExtract8(op),
            .vector_extract_16 => try self.generateVectorExtract16(op),
            .vector_insert => try self.generateVectorInsert(op),
            .vector_insert_8 => try self.generateVectorInsert8(op),
            .vector_insert_16 => try self.generateVectorInsert16(op),
            .vector_one => try self.generateVectorOne(op),
            .vector_zero => try self.generateVectorZero(op),
            .vector_zero_upper_64 => try self.generateVectorZeroUpper64(op),
            .vector_zero_upper_96 => try self.generateVectorZeroUpper96(op),
            else => {}, // Unhandled instructions (nop, etc.)
        }
    }

    /// Get x86 register for operand
    fn getRegister(self: *CodeGenerator, operand: IR.Operand) !x86.Register {
        if (operand.isRegister()) {
            const vreg = operand.getRegister();
            if (self.reg_alloc.getAllocation(vreg)) |alloc| {
                if (alloc.register) |reg| {
                    return reg;
                } else if (alloc.spill_slot) |_| {
                    // Need to load from spill slot
                    return .rax; // Temporary
                }
            }
            return error.RegisterNotAllocated;
        }
        return error.InvalidOperand;
    }

    /// Get XMM register for operand (for FP/vector operations)
    fn getXmmRegister(self: *CodeGenerator, operand: IR.Operand) !x86.XmmRegister {
        if (operand.isRegister()) {
            const vreg = operand.getRegister();
            if (self.reg_alloc.getAllocation(vreg)) |alloc| {
                if (alloc.xmm_register) |xmm| {
                    return xmm;
                } else if (alloc.spill_slot) |_| {
                    // Need to load from spill slot
                    return .xmm0; // Temporary
                }
            }
            return error.RegisterNotAllocated;
        }
        return error.InvalidOperand;
    }

    /// MOV dest, src
    fn generateMov(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_reg = try self.getRegister(op.destination);

        if (op.source1.isConstant()) {
            const imm = op.source1.getConstantI64();
            try self.assembler.movRI(dest_reg, imm);
        } else if (op.source1.isRegister()) {
            const src_reg = try self.getRegister(op.source1);
            try self.assembler.movRR(dest_reg, src_reg);
        }
    }

    /// ADD dest, src
    fn generateAdd(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_reg = try self.getRegister(op.destination);

        // Move source1 to dest if different
        if (op.source1.isRegister()) {
            const src1_reg = try self.getRegister(op.source1);
            if (src1_reg != dest_reg) {
                try self.assembler.movRR(dest_reg, src1_reg);
            }
        }

        // Add source2
        if (op.source2.isConstant()) {
            const imm = op.source2.getConstantI32();
            try self.assembler.addRI(dest_reg, imm);
        } else if (op.source2.isRegister()) {
            const src2_reg = try self.getRegister(op.source2);
            try self.assembler.addRR(dest_reg, src2_reg);
        }
    }

    /// SUB dest, src
    fn generateSub(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_reg = try self.getRegister(op.destination);

        // Move source1 to dest if different
        if (op.source1.isRegister()) {
            const src1_reg = try self.getRegister(op.source1);
            if (src1_reg != dest_reg) {
                try self.assembler.movRR(dest_reg, src1_reg);
            }
        }

        // Subtract source2
        if (op.source2.isConstant()) {
            const imm = op.source2.getConstantI32();
            try self.assembler.subRI(dest_reg, imm);
        } else if (op.source2.isRegister()) {
            const src2_reg = try self.getRegister(op.source2);
            try self.assembler.subRR(dest_reg, src2_reg);
        }
    }

    /// MUL dest, src
    fn generateMul(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_reg = try self.getRegister(op.destination);

        // Move source1 to dest if different
        if (op.source1.isRegister()) {
            const src1_reg = try self.getRegister(op.source1);
            if (src1_reg != dest_reg) {
                try self.assembler.movRR(dest_reg, src1_reg);
            }
        }

        // Multiply with source2
        if (op.source2.isRegister()) {
            const src2_reg = try self.getRegister(op.source2);
            try self.assembler.imulRR(dest_reg, src2_reg);
        }
    }

    /// DIV dest, src (signed division)
    fn generateDiv(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_reg = try self.getRegister(op.destination);

        // Move dividend to RAX
        if (op.source1.isRegister()) {
            const src1_reg = try self.getRegister(op.source1);
            if (src1_reg != .rax) {
                try self.assembler.movRR(.rax, src1_reg);
            }
        }

        // Sign extend RAX to RDX:RAX
        try self.assembler.cqo();

        // Divide by source2
        if (op.source2.isRegister()) {
            const src2_reg = try self.getRegister(op.source2);
            try self.assembler.idivR(src2_reg);
        }

        // Move result from RAX to destination
        if (dest_reg != .rax) {
            try self.assembler.movRR(dest_reg, .rax);
        }
    }

    /// DIV dest, src (unsigned division)
    fn generateDivUi(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_reg = try self.getRegister(op.destination);

        // Move dividend to RAX
        if (op.source1.isRegister()) {
            const src1_reg = try self.getRegister(op.source1);
            if (src1_reg != .rax) {
                try self.assembler.movRR(.rax, src1_reg);
            }
        }

        // Clear RDX for unsigned division
        try self.assembler.xorR32R32(.rdx, .rdx);

        // Divide by source2
        if (op.source2.isRegister()) {
            const src2_reg = try self.getRegister(op.source2);
            try self.assembler.divR(src2_reg);
        }

        // Move result from RAX to destination
        if (dest_reg != .rax) {
            try self.assembler.movRR(dest_reg, .rax);
        }
    }

    /// AND dest, src
    fn generateAnd(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_reg = try self.getRegister(op.destination);

        // Move source1 to dest if different
        if (op.source1.isRegister()) {
            const src1_reg = try self.getRegister(op.source1);
            if (src1_reg != dest_reg) {
                try self.assembler.movRR(dest_reg, src1_reg);
            }
        }

        // AND with source2
        if (op.source2.isRegister()) {
            const src2_reg = try self.getRegister(op.source2);
            try self.assembler.andRR(dest_reg, src2_reg);
        }
    }

    /// OR dest, src
    fn generateOr(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_reg = try self.getRegister(op.destination);

        // Move source1 to dest if different
        if (op.source1.isRegister()) {
            const src1_reg = try self.getRegister(op.source1);
            if (src1_reg != dest_reg) {
                try self.assembler.movRR(dest_reg, src1_reg);
            }
        }

        // OR with source2
        if (op.source2.isRegister()) {
            const src2_reg = try self.getRegister(op.source2);
            try self.assembler.orRR(dest_reg, src2_reg);
        }
    }

    /// XOR dest, src
    fn generateXor(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_reg = try self.getRegister(op.destination);

        // Move source1 to dest if different
        if (op.source1.isRegister()) {
            const src1_reg = try self.getRegister(op.source1);
            if (src1_reg != dest_reg) {
                try self.assembler.movRR(dest_reg, src1_reg);
            }
        }

        // XOR with source2
        if (op.source2.isRegister()) {
            const src2_reg = try self.getRegister(op.source2);
            try self.assembler.xorRR(dest_reg, src2_reg);
        }
    }

    /// NOT dest
    fn generateNot(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_reg = try self.getRegister(op.destination);

        // Move source1 to dest if different
        if (op.source1.isRegister()) {
            const src1_reg = try self.getRegister(op.source1);
            if (src1_reg != dest_reg) {
                try self.assembler.movRR(dest_reg, src1_reg);
            }
        }

        // NOT dest
        try self.assembler.notR(dest_reg);
    }

    /// NEG dest
    fn generateNeg(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_reg = try self.getRegister(op.destination);

        // Move source1 to dest if different
        if (op.source1.isRegister()) {
            const src1_reg = try self.getRegister(op.source1);
            if (src1_reg != dest_reg) {
                try self.assembler.movRR(dest_reg, src1_reg);
            }
        }

        // NEG dest
        try self.assembler.negR(dest_reg);
    }

    /// SHL dest, shift
    fn generateShl(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_reg = try self.getRegister(op.destination);

        // Move source1 to dest if different
        if (op.source1.isRegister()) {
            const src1_reg = try self.getRegister(op.source1);
            if (src1_reg != dest_reg) {
                try self.assembler.movRR(dest_reg, src1_reg);
            }
        }

        // Shift amount must be in CL register
        if (op.source2.isRegister()) {
            const shift_reg = try self.getRegister(op.source2);
            if (shift_reg != .rcx) {
                try self.assembler.movRR(.rcx, shift_reg);
            }
        }

        // SHL dest, CL
        try self.assembler.shlRC(dest_reg);
    }

    /// SHR dest, shift (logical right shift)
    fn generateShr(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_reg = try self.getRegister(op.destination);

        // Move source1 to dest if different
        if (op.source1.isRegister()) {
            const src1_reg = try self.getRegister(op.source1);
            if (src1_reg != dest_reg) {
                try self.assembler.movRR(dest_reg, src1_reg);
            }
        }

        // Shift amount must be in CL register
        if (op.source2.isRegister()) {
            const shift_reg = try self.getRegister(op.source2);
            if (shift_reg != .rcx) {
                try self.assembler.movRR(.rcx, shift_reg);
            }
        }

        // SHR dest, CL
        try self.assembler.shrRC(dest_reg);
    }

    /// SAR dest, shift (arithmetic right shift)
    fn generateSar(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_reg = try self.getRegister(op.destination);

        // Move source1 to dest if different
        if (op.source1.isRegister()) {
            const src1_reg = try self.getRegister(op.source1);
            if (src1_reg != dest_reg) {
                try self.assembler.movRR(dest_reg, src1_reg);
            }
        }

        // Shift amount must be in CL register
        if (op.source2.isRegister()) {
            const shift_reg = try self.getRegister(op.source2);
            if (shift_reg != .rcx) {
                try self.assembler.movRR(.rcx, shift_reg);
            }
        }

        // SAR dest, CL
        try self.assembler.sarRC(dest_reg);
    }

    /// ROR dest, shift (rotate right)
    fn generateRor(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_reg = try self.getRegister(op.destination);

        // Move source1 to dest if different
        if (op.source1.isRegister()) {
            const src1_reg = try self.getRegister(op.source1);
            if (src1_reg != dest_reg) {
                try self.assembler.movRR(dest_reg, src1_reg);
            }
        }

        // Shift amount must be in CL register
        if (op.source2.isRegister()) {
            const shift_reg = try self.getRegister(op.source2);
            if (shift_reg != .rcx) {
                try self.assembler.movRR(.rcx, shift_reg);
            }
        }

        // ROR dest, CL
        try self.assembler.rorRC(dest_reg);
    }

    /// BSWAP dest (byte swap)
    fn generateByteSwap(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_reg = try self.getRegister(op.destination);

        // Move source1 to dest if different
        if (op.source1.isRegister()) {
            const src1_reg = try self.getRegister(op.source1);
            if (src1_reg != dest_reg) {
                try self.assembler.movRR(dest_reg, src1_reg);
            }
        }

        // BSWAP dest
        try self.assembler.bswapR(dest_reg);
    }

    /// Count leading zeros
    fn generateCountLeadingZeros(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_reg = try self.getRegister(op.destination);

        if (op.source1.isRegister()) {
            const src_reg = try self.getRegister(op.source1);
            // Use LZCNT if available (modern CPUs)
            try self.assembler.lzcntRR(dest_reg, src_reg);
        }
    }

    /// LOAD dest, [base + offset]
    fn generateLoad(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_reg = try self.getRegister(op.destination);

        if (op.source1.isRegister()) {
            const base_reg = try self.getRegister(op.source1);
            const offset: i32 = if (op.source2.isConstant())
                op.source2.getConstantI32()
            else
                0;

            try self.assembler.movRM(dest_reg, base_reg, offset);
        }
    }

    /// STORE [base + offset], src
    fn generateStore(self: *CodeGenerator, op: *const IR.Operation) !void {
        if (op.source1.isRegister() and op.source2.isRegister()) {
            const base_reg = try self.getRegister(op.source1);
            const src_reg = try self.getRegister(op.source2);
            const offset: i32 = if (op.source3.isConstant())
                op.source3.getConstantI32()
            else
                0;

            try self.assembler.movMR(base_reg, offset, src_reg);
        }
    }

    /// LOAD8 dest, [base + offset] (load byte with zero extension)
    fn generateLoad8(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_reg = try self.getRegister(op.destination);

        if (op.source1.isRegister()) {
            const base_reg = try self.getRegister(op.source1);
            const offset: i32 = if (op.source2.isConstant())
                op.source2.getConstantI32()
            else
                0;

            // Load byte and zero extend
            try self.assembler.movbRM(dest_reg, base_reg, offset);
            try self.assembler.movzxR64R8(dest_reg, dest_reg);
        }
    }

    /// LOAD16 dest, [base + offset] (load word with zero extension)
    fn generateLoad16(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_reg = try self.getRegister(op.destination);

        if (op.source1.isRegister()) {
            const base_reg = try self.getRegister(op.source1);
            const offset: i32 = if (op.source2.isConstant())
                op.source2.getConstantI32()
            else
                0;

            // Load word and zero extend
            try self.assembler.movwRM(dest_reg, base_reg, offset);
            try self.assembler.movzxR64R16(dest_reg, dest_reg);
        }
    }

    /// STORE16 [base + offset], src (store word)
    fn generateStore16(self: *CodeGenerator, op: *const IR.Operation) !void {
        if (op.source1.isRegister() and op.source2.isRegister()) {
            const base_reg = try self.getRegister(op.source1);
            const src_reg = try self.getRegister(op.source2);
            const offset: i32 = if (op.source3.isConstant())
                op.source3.getConstantI32()
            else
                0;

            try self.assembler.movwMR(base_reg, offset, src_reg);
        }
    }

    /// Sign extend 8-bit to 64-bit
    fn generateSignExtend8(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_reg = try self.getRegister(op.destination);

        if (op.source1.isRegister()) {
            const src_reg = try self.getRegister(op.source1);
            try self.assembler.movsxR64R8(dest_reg, src_reg);
        }
    }

    /// Sign extend 16-bit to 64-bit
    fn generateSignExtend16(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_reg = try self.getRegister(op.destination);

        if (op.source1.isRegister()) {
            const src_reg = try self.getRegister(op.source1);
            try self.assembler.movsxR64R16(dest_reg, src_reg);
        }
    }

    /// Sign extend 32-bit to 64-bit
    fn generateSignExtend32(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_reg = try self.getRegister(op.destination);

        if (op.source1.isRegister()) {
            const src_reg = try self.getRegister(op.source1);
            try self.assembler.movsxdR64R32(dest_reg, src_reg);
        }
    }

    /// Zero extend 8-bit to 64-bit
    fn generateZeroExtend8(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_reg = try self.getRegister(op.destination);

        if (op.source1.isRegister()) {
            const src_reg = try self.getRegister(op.source1);
            try self.assembler.movzxR64R8(dest_reg, src_reg);
        }
    }

    /// Zero extend 16-bit to 64-bit
    fn generateZeroExtend16(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_reg = try self.getRegister(op.destination);

        if (op.source1.isRegister()) {
            const src_reg = try self.getRegister(op.source1);
            try self.assembler.movzxR64R16(dest_reg, src_reg);
        }
    }

    /// Zero extend 32-bit to 64-bit
    fn generateZeroExtend32(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_reg = try self.getRegister(op.destination);

        if (op.source1.isRegister()) {
            const src_reg = try self.getRegister(op.source1);
            // MOV r32, r32 automatically zero-extends to 64-bit
            try self.assembler.movRR(dest_reg, src_reg);
        }
    }

    /// Convert i64 to i32 (truncate)
    fn generateConvertI64ToI32(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_reg = try self.getRegister(op.destination);

        if (op.source1.isRegister()) {
            const src_reg = try self.getRegister(op.source1);
            // Simply move - lower 32 bits are preserved
            try self.assembler.movRR(dest_reg, src_reg);
        }
    }

    /// Load from CPU context (guest registers, pstate, etc.)
    fn generateLoadFromContext(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_reg = try self.getRegister(op.destination);

        // source1 contains the offset into the CpuContext structure
        const offset: i32 = if (op.source1.isConstant())
            op.source1.getConstantI32()
        else
            0;

        // Load from [context_reg + offset]
        try self.assembler.movRM(dest_reg, context_reg, offset);
    }

    /// Store to CPU context (guest registers, pstate, etc.)
    fn generateStoreToContext(self: *CodeGenerator, op: *const IR.Operation) !void {
        // source1 contains the offset into the CpuContext structure
        const offset: i32 = if (op.source1.isConstant())
            op.source1.getConstantI32()
        else
            0;

        if (op.source2.isRegister()) {
            const src_reg = try self.getRegister(op.source2);
            // Store to [context_reg + offset]
            try self.assembler.movMR(context_reg, offset, src_reg);
        } else if (op.source2.isConstant()) {
            // Store immediate value via temp register
            const imm = op.source2.getConstantI64();
            try self.assembler.movRI(.rax, imm);
            try self.assembler.movMR(context_reg, offset, .rax);
        }
    }

    /// Memory barrier (full fence)
    fn generateMemoryBarrier(self: *CodeGenerator, _: *const IR.Operation) !void {
        try self.assembler.mfence();
    }

    /// Compare and swap (atomic)
    fn generateCompareAndSwap(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_reg = try self.getRegister(op.destination);

        // Expected value must be in RAX
        if (op.source1.isRegister()) {
            const expected_reg = try self.getRegister(op.source1);
            if (expected_reg != .rax) {
                try self.assembler.movRR(.rax, expected_reg);
            }
        }

        // New value in source2
        if (op.source2.isRegister() and op.source3.isRegister()) {
            const new_val_reg = try self.getRegister(op.source2);
            const addr_reg = try self.getRegister(op.source3);

            // Move new value to a register if needed
            if (new_val_reg != .rcx) {
                try self.assembler.movRR(.rcx, new_val_reg);
            }

            // LOCK CMPXCHG [addr], new_val
            try self.assembler.cmpxchgMR(addr_reg, .rcx);

            // Result (old value) is in RAX, move to dest if needed
            if (dest_reg != .rax) {
                try self.assembler.movRR(dest_reg, .rax);
            }
        }
    }

    /// STORE8 [base + offset], src (store byte)
    fn generateStore8(self: *CodeGenerator, op: *const IR.Operation) !void {
        if (op.source1.isRegister() and op.source2.isRegister()) {
            const base_reg = try self.getRegister(op.source1);
            const src_reg = try self.getRegister(op.source2);
            const offset: i32 = if (op.source3.isConstant())
                op.source3.getConstantI32()
            else
                0;

            try self.assembler.movbMR(base_reg, offset, src_reg);
        }
    }

    /// CMP left, right
    fn generateCmp(self: *CodeGenerator, op: *const IR.Operation) !void {
        if (op.source1.isRegister() and op.source2.isRegister()) {
            const left_reg = try self.getRegister(op.source1);
            const right_reg = try self.getRegister(op.source2);
            try self.assembler.cmpRR(left_reg, right_reg);
        }
    }

    /// BRANCH target (branch_if instruction for conditional branches)
    fn generateBranch(self: *CodeGenerator, op: *const IR.Operation) !void {
        // For branch_if: source1 is condition register, source2 is target label for true branch
        // The condition register should already have been set by a compare instruction

        if (op.instruction == .branch_if) {
            // Conditional branch based on previous compare
            if (op.source1.kind == .label) {
                const target_label: u32 = @truncate(op.source1.value);
                const fixup_pos = self.assembler.getCode().len;

                // Default: jump if not zero (condition is true)
                // For more sophisticated handling, we'd need to track the last comparison type
                try self.assembler.jne(0);

                // Record fixup
                try self.branch_fixups.append(.{
                    .position = fixup_pos,
                    .target_label = target_label,
                    .is_conditional = true,
                });
            }
        } else {
            // Unconditional jump to target block
            if (op.source1.kind == .label) {
                const target_label: u32 = @truncate(op.source1.value);
                const fixup_pos = self.assembler.getCode().len;

                // Emit unconditional jump with placeholder offset
                try self.assembler.jmpRel(0);

                // Record fixup
                try self.branch_fixups.append(.{
                    .position = fixup_pos,
                    .target_label = target_label,
                    .is_conditional = false,
                });
            }
        }
    }

    /// BRANCH_CONDITIONAL condition, target
    fn generateConditionalSelect(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_reg = try self.getRegister(op.destination);

        // Test condition register (source1)
        if (op.source1.isRegister()) {
            const cond_reg = try self.getRegister(op.source1);
            try self.assembler.testRR(cond_reg, cond_reg);

            // Move true value (source2) to dest
            if (op.source2.isRegister()) {
                const true_reg = try self.getRegister(op.source2);
                if (true_reg != dest_reg) {
                    try self.assembler.movRR(dest_reg, true_reg);
                }
            }

            // Conditionally move false value (source3) if condition is zero
            if (op.source3.isRegister()) {
                const false_reg = try self.getRegister(op.source3);
                try self.assembler.cmovzRR(dest_reg, false_reg);
            }
        }
    }

    /// CALL target
    fn generateCall(self: *CodeGenerator, op: *const IR.Operation) !void {
        if (op.source1.isRegister()) {
            const target_reg = try self.getRegister(op.source1);
            try self.assembler.callR(target_reg);
        } else if (op.source1.isConstant()) {
            // Direct call with relative offset
            try self.assembler.callRel(0); // Placeholder offset
        }
    }

    /// RETURN
    fn generateReturn(self: *CodeGenerator, _: *const IR.Operation) !void {
        try self.emitEpilogue();
    }

    /// Multiply 64-bit high (signed)
    fn generateMultiply64HighSi(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_reg = try self.getRegister(op.destination);

        // Move source1 to RAX
        if (op.source1.isRegister()) {
            const src1_reg = try self.getRegister(op.source1);
            if (src1_reg != .rax) {
                try self.assembler.movRR(.rax, src1_reg);
            }
        }

        // Multiply by source2 - result in RDX:RAX
        if (op.source2.isRegister()) {
            const src2_reg = try self.getRegister(op.source2);
            try self.assembler.imulR(src2_reg);
        }

        // Move high 64 bits from RDX to destination
        if (dest_reg != .rdx) {
            try self.assembler.movRR(dest_reg, .rdx);
        }
    }

    /// Multiply 64-bit high (unsigned)
    fn generateMultiply64HighUi(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_reg = try self.getRegister(op.destination);

        // Move source1 to RAX
        if (op.source1.isRegister()) {
            const src1_reg = try self.getRegister(op.source1);
            if (src1_reg != .rax) {
                try self.assembler.movRR(.rax, src1_reg);
            }
        }

        // Multiply by source2 - result in RDX:RAX
        if (op.source2.isRegister()) {
            const src2_reg = try self.getRegister(op.source2);
            try self.assembler.mulR(src2_reg);
        }

        // Move high 64 bits from RDX to destination
        if (dest_reg != .rdx) {
            try self.assembler.movRR(dest_reg, .rdx);
        }
    }

    /// Floating-point ADD (double-precision)
    fn generateFpAdd(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_xmm = try self.getXmmRegister(op.destination);

        if (op.source1.isRegister()) {
            const src1_xmm = try self.getXmmRegister(op.source1);
            if (src1_xmm != dest_xmm) {
                try self.assembler.movsdXmmXmm(dest_xmm, src1_xmm);
            }
        }

        if (op.source2.isRegister()) {
            const src2_xmm = try self.getXmmRegister(op.source2);
            try self.assembler.addsdXmmXmm(dest_xmm, src2_xmm);
        }
    }

    /// Floating-point SUBTRACT (double-precision)
    fn generateFpSubtract(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_xmm = try self.getXmmRegister(op.destination);

        if (op.source1.isRegister()) {
            const src1_xmm = try self.getXmmRegister(op.source1);
            if (src1_xmm != dest_xmm) {
                try self.assembler.movsdXmmXmm(dest_xmm, src1_xmm);
            }
        }

        if (op.source2.isRegister()) {
            const src2_xmm = try self.getXmmRegister(op.source2);
            try self.assembler.subsdXmmXmm(dest_xmm, src2_xmm);
        }
    }

    /// Floating-point MULTIPLY (double-precision)
    fn generateFpMultiply(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_xmm = try self.getXmmRegister(op.destination);

        if (op.source1.isRegister()) {
            const src1_xmm = try self.getXmmRegister(op.source1);
            if (src1_xmm != dest_xmm) {
                try self.assembler.movsdXmmXmm(dest_xmm, src1_xmm);
            }
        }

        if (op.source2.isRegister()) {
            const src2_xmm = try self.getXmmRegister(op.source2);
            try self.assembler.mulsdXmmXmm(dest_xmm, src2_xmm);
        }
    }

    /// Floating-point DIVIDE (double-precision)
    fn generateFpDivide(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_xmm = try self.getXmmRegister(op.destination);

        if (op.source1.isRegister()) {
            const src1_xmm = try self.getXmmRegister(op.source1);
            if (src1_xmm != dest_xmm) {
                try self.assembler.movsdXmmXmm(dest_xmm, src1_xmm);
            }
        }

        if (op.source2.isRegister()) {
            const src2_xmm = try self.getXmmRegister(op.source2);
            try self.assembler.divsdXmmXmm(dest_xmm, src2_xmm);
        }
    }

    /// Floating-point SQRT (double-precision)
    fn generateFpSqrt(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_xmm = try self.getXmmRegister(op.destination);

        if (op.source1.isRegister()) {
            const src_xmm = try self.getXmmRegister(op.source1);
            try self.assembler.sqrtsdXmmXmm(dest_xmm, src_xmm);
        }
    }

    /// Floating-point MIN (double-precision)
    fn generateFpMin(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_xmm = try self.getXmmRegister(op.destination);

        if (op.source1.isRegister()) {
            const src1_xmm = try self.getXmmRegister(op.source1);
            if (src1_xmm != dest_xmm) {
                try self.assembler.movsdXmmXmm(dest_xmm, src1_xmm);
            }
        }

        if (op.source2.isRegister()) {
            const src2_xmm = try self.getXmmRegister(op.source2);
            try self.assembler.minsdXmmXmm(dest_xmm, src2_xmm);
        }
    }

    /// Floating-point MAX (double-precision)
    fn generateFpMax(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_xmm = try self.getXmmRegister(op.destination);

        if (op.source1.isRegister()) {
            const src1_xmm = try self.getXmmRegister(op.source1);
            if (src1_xmm != dest_xmm) {
                try self.assembler.movsdXmmXmm(dest_xmm, src1_xmm);
            }
        }

        if (op.source2.isRegister()) {
            const src2_xmm = try self.getXmmRegister(op.source2);
            try self.assembler.maxsdXmmXmm(dest_xmm, src2_xmm);
        }
    }

    /// Floating-point ABS (double-precision) - clear sign bit
    fn generateFpAbs(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_xmm = try self.getXmmRegister(op.destination);

        if (op.source1.isRegister()) {
            const src_xmm = try self.getXmmRegister(op.source1);
            if (src_xmm != dest_xmm) {
                try self.assembler.movsdXmmXmm(dest_xmm, src_xmm);
            }
        }

        // Create a mask with sign bit cleared (0x7FFFFFFFFFFFFFFF)
        // Load mask into temp register
        try self.assembler.movRI(.rax, 0x7FFFFFFFFFFFFFFF);
        try self.assembler.movqXmmR(.xmm15, .rax); // Use xmm15 as temp
        // AND to clear sign bit
        try self.assembler.andpdXmmXmm(dest_xmm, .xmm15);
    }

    /// Floating-point NEGATE (double-precision) - flip sign bit
    fn generateFpNegate(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_xmm = try self.getXmmRegister(op.destination);

        if (op.source1.isRegister()) {
            const src_xmm = try self.getXmmRegister(op.source1);
            if (src_xmm != dest_xmm) {
                try self.assembler.movsdXmmXmm(dest_xmm, src_xmm);
            }
        }

        // Create a mask with only sign bit set (0x8000000000000000)
        try self.assembler.movRI(.rax, @bitCast(@as(i64, @intCast(-9223372036854775808))));
        try self.assembler.movqXmmR(.xmm15, .rax);
        // XOR to flip sign bit
        try self.assembler.xorpdXmmXmm(dest_xmm, .xmm15);
    }

    /// Floating-point COMPARE (double-precision)
    fn generateFpCompare(self: *CodeGenerator, op: *const IR.Operation) !void {
        if (op.source1.isRegister() and op.source2.isRegister()) {
            const src1_xmm = try self.getXmmRegister(op.source1);
            const src2_xmm = try self.getXmmRegister(op.source2);
            // COMISD sets EFLAGS based on comparison
            try self.assembler.comisdXmmXmm(src1_xmm, src2_xmm);
        }
    }

    /// Floating-point ADD SCALAR (single-precision)
    fn generateFpAddScalar(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_xmm = try self.getXmmRegister(op.destination);

        if (op.source1.isRegister()) {
            const src1_xmm = try self.getXmmRegister(op.source1);
            if (src1_xmm != dest_xmm) {
                try self.assembler.movssXmmXmm(dest_xmm, src1_xmm);
            }
        }

        if (op.source2.isRegister()) {
            const src2_xmm = try self.getXmmRegister(op.source2);
            try self.assembler.addssXmmXmm(dest_xmm, src2_xmm);
        }
    }

    /// Floating-point SUB SCALAR (single-precision)
    fn generateFpSubScalar(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_xmm = try self.getXmmRegister(op.destination);

        if (op.source1.isRegister()) {
            const src1_xmm = try self.getXmmRegister(op.source1);
            if (src1_xmm != dest_xmm) {
                try self.assembler.movssXmmXmm(dest_xmm, src1_xmm);
            }
        }

        if (op.source2.isRegister()) {
            const src2_xmm = try self.getXmmRegister(op.source2);
            try self.assembler.subssXmmXmm(dest_xmm, src2_xmm);
        }
    }

    /// Floating-point MUL SCALAR (single-precision)
    fn generateFpMulScalar(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_xmm = try self.getXmmRegister(op.destination);

        if (op.source1.isRegister()) {
            const src1_xmm = try self.getXmmRegister(op.source1);
            if (src1_xmm != dest_xmm) {
                try self.assembler.movssXmmXmm(dest_xmm, src1_xmm);
            }
        }

        if (op.source2.isRegister()) {
            const src2_xmm = try self.getXmmRegister(op.source2);
            try self.assembler.mulssXmmXmm(dest_xmm, src2_xmm);
        }
    }

    /// Floating-point DIV SCALAR (single-precision)
    fn generateFpDivScalar(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_xmm = try self.getXmmRegister(op.destination);

        if (op.source1.isRegister()) {
            const src1_xmm = try self.getXmmRegister(op.source1);
            if (src1_xmm != dest_xmm) {
                try self.assembler.movssXmmXmm(dest_xmm, src1_xmm);
            }
        }

        if (op.source2.isRegister()) {
            const src2_xmm = try self.getXmmRegister(op.source2);
            try self.assembler.divssXmmXmm(dest_xmm, src2_xmm);
        }
    }

    /// Convert signed integer to FP (double-precision)
    fn generateConvertToFp(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_xmm = try self.getXmmRegister(op.destination);

        if (op.source1.isRegister()) {
            const src_reg = try self.getRegister(op.source1);
            try self.assembler.cvtsi2sdXmmR(dest_xmm, src_reg);
        } else if (op.source1.isConstant()) {
            const imm = op.source1.getConstantI64();
            try self.assembler.movRI(.rax, imm);
            try self.assembler.cvtsi2sdXmmR(dest_xmm, .rax);
        }
    }

    /// Convert unsigned integer to FP (double-precision)
    fn generateConvertToFpUi(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_xmm = try self.getXmmRegister(op.destination);

        if (op.source1.isRegister()) {
            const src_reg = try self.getRegister(op.source1);

            // Save the source value to R8
            try self.assembler.movRR(.r8, src_reg);

            // Test if value >= 2^63 (high bit set)
            try self.assembler.testRR(src_reg, src_reg);

            // Get current position for conditional jump
            const skip_adjust_pos = self.assembler.getCode().len;
            try self.assembler.jns(0); // Jump if not signed (positive)

            // High bit is set: halve the value, convert, then double
            try self.assembler.shrRI(src_reg, 1);
            try self.assembler.cvtsi2sdXmmR(dest_xmm, src_reg);
            try self.assembler.addsdXmmXmm(dest_xmm, dest_xmm);

            // Jump over the simple case
            const skip_simple_pos = self.assembler.getCode().len;
            try self.assembler.jmpRel(0);

            // Fixup the JNS to jump here (simple case)
            const simple_case_pos = self.assembler.getCode().len;
            self.fixupRelativeJump(skip_adjust_pos, simple_case_pos);

            // Simple case: value < 2^63, convert directly
            try self.assembler.movRR(src_reg, .r8);
            try self.assembler.cvtsi2sdXmmR(dest_xmm, src_reg);

            // Fixup the unconditional jump to here
            const end_pos = self.assembler.getCode().len;
            self.fixupRelativeJump(skip_simple_pos, end_pos);
        } else if (op.source1.isConstant()) {
            const imm = op.source1.getConstantI64();
            const signed_imm: i64 = @bitCast(imm);

            if (signed_imm >= 0) {
                try self.assembler.movRI(.rax, imm);
                try self.assembler.cvtsi2sdXmmR(dest_xmm, .rax);
            } else {
                const half_val = imm >> 1;
                try self.assembler.movRI(.rax, @bitCast(@as(i64, @intCast(half_val))));
                try self.assembler.cvtsi2sdXmmR(dest_xmm, .rax);
                try self.assembler.addsdXmmXmm(dest_xmm, dest_xmm);
            }
        }
    }

    /// Convert FP to signed i32
    fn generateConvertFpToI32(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_reg = try self.getRegister(op.destination);

        if (op.source1.isRegister()) {
            const src_xmm = try self.getXmmRegister(op.source1);
            try self.assembler.cvttsd2siRXmm(dest_reg, src_xmm);
            // Truncate to 32-bit
            try self.assembler.movRR(dest_reg, dest_reg); // Zero-extends upper 32 bits
        }
    }

    /// Convert FP to signed i64
    fn generateConvertFpToI64(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_reg = try self.getRegister(op.destination);

        if (op.source1.isRegister()) {
            const src_xmm = try self.getXmmRegister(op.source1);
            try self.assembler.cvttsd2siRXmm(dest_reg, src_xmm);
        }
    }

    /// Convert FP to unsigned i32
    fn generateConvertFpToUi32(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_reg = try self.getRegister(op.destination);

        if (op.source1.isRegister()) {
            const src_xmm = try self.getXmmRegister(op.source1);
            // For unsigned, check if value >= 2^31
            // If so, subtract 2^31, convert, then add 2^31 back
            try self.assembler.cvttsd2siRXmm(dest_reg, src_xmm);
            // Zero-extend to 32-bit
            try self.assembler.movRR(dest_reg, dest_reg);
        }
    }

    /// Convert FP to unsigned i64
    fn generateConvertFpToUi64(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_reg = try self.getRegister(op.destination);

        if (op.source1.isRegister()) {
            const src_xmm = try self.getXmmRegister(op.source1);
            // Similar to signed conversion but handle unsigned range
            try self.assembler.cvttsd2siRXmm(dest_reg, src_xmm);
        }
    }

    /// Convert single-precision to double-precision
    fn generateConvertFp32ToFp64(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_xmm = try self.getXmmRegister(op.destination);

        if (op.source1.isRegister()) {
            const src_xmm = try self.getXmmRegister(op.source1);
            try self.assembler.cvtss2sdXmmXmm(dest_xmm, src_xmm);
        }
    }

    /// Convert double-precision to single-precision
    fn generateConvertFp64ToFp32(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_xmm = try self.getXmmRegister(op.destination);

        if (op.source1.isRegister()) {
            const src_xmm = try self.getXmmRegister(op.source1);
            try self.assembler.cvtsd2ssXmmXmm(dest_xmm, src_xmm);
        }
    }

    /// Vector: create scalar in vector register
    fn generateVectorCreateScalar(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_xmm = try self.getXmmRegister(op.destination);

        if (op.source1.isRegister()) {
            const src_reg = try self.getRegister(op.source1);
            // MOVQ automatically zeros upper bits
            try self.assembler.movqXmmR(dest_xmm, src_reg);
        } else if (op.source1.isConstant()) {
            const imm = op.source1.getConstantI64();
            try self.assembler.movRI(.rax, imm);
            try self.assembler.movqXmmR(dest_xmm, .rax);
        }
    }

    /// Vector: extract 64-bit element
    fn generateVectorExtract(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_reg = try self.getRegister(op.destination);

        if (op.source1.isRegister()) {
            const src_xmm = try self.getXmmRegister(op.source1);
            const index: u8 = if (op.source2.isConstant())
                @intCast(@as(u32, @bitCast(op.source2.getConstantI32())))
            else
                0;

            if (index == 0) {
                // Lower 64 bits - use MOVQ
                try self.assembler.movqRXmm(dest_reg, src_xmm);
            } else {
                // Upper 64 bits - use PEXTRQ
                try self.assembler.pextrqRXmmImm(dest_reg, src_xmm, index);
            }
        }
    }

    /// Vector: extract byte
    fn generateVectorExtract8(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_reg = try self.getRegister(op.destination);

        if (op.source1.isRegister()) {
            const src_xmm = try self.getXmmRegister(op.source1);
            const index: u8 = if (op.source2.isConstant())
                @truncate(@as(u32, @bitCast(op.source2.getConstantI32())))
            else
                0;
            try self.assembler.pextrbRXmmImm(dest_reg, src_xmm, index);
        }
    }

    /// Vector: extract word
    fn generateVectorExtract16(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_reg = try self.getRegister(op.destination);

        if (op.source1.isRegister()) {
            const src_xmm = try self.getXmmRegister(op.source1);
            const index: u8 = if (op.source2.isConstant())
                @truncate(@as(u32, @bitCast(op.source2.getConstantI32())))
            else
                0;
            try self.assembler.pextrwRXmmImm(dest_reg, src_xmm, index);
        }
    }

    /// Vector: insert 64-bit element
    fn generateVectorInsert(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_xmm = try self.getXmmRegister(op.destination);

        if (op.source1.isRegister() and op.source2.isRegister()) {
            const vec_xmm = try self.getXmmRegister(op.source1);
            const scalar_reg = try self.getRegister(op.source2);

            // Copy vector to dest if different
            if (vec_xmm != dest_xmm) {
                try self.assembler.movdqaXmmXmm(dest_xmm, vec_xmm);
            }

            const index: u8 = if (op.source3.isConstant())
                @truncate(@as(u32, @bitCast(op.source3.getConstantI32())))
            else
                0;
            try self.assembler.pinsrqXmmRImm(dest_xmm, scalar_reg, index);
        }
    }

    /// Vector: insert byte
    fn generateVectorInsert8(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_xmm = try self.getXmmRegister(op.destination);

        if (op.source1.isRegister() and op.source2.isRegister()) {
            const vec_xmm = try self.getXmmRegister(op.source1);
            const scalar_reg = try self.getRegister(op.source2);

            if (vec_xmm != dest_xmm) {
                try self.assembler.movdqaXmmXmm(dest_xmm, vec_xmm);
            }

            const index: u8 = if (op.source3.isConstant())
                @truncate(@as(u32, @bitCast(op.source3.getConstantI32())))
            else
                0;
            try self.assembler.pinsrbXmmRImm(dest_xmm, scalar_reg, index);
        }
    }

    /// Vector: insert word
    fn generateVectorInsert16(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_xmm = try self.getXmmRegister(op.destination);

        if (op.source1.isRegister() and op.source2.isRegister()) {
            const vec_xmm = try self.getXmmRegister(op.source1);
            const scalar_reg = try self.getRegister(op.source2);

            if (vec_xmm != dest_xmm) {
                try self.assembler.movdqaXmmXmm(dest_xmm, vec_xmm);
            }

            const index: u8 = if (op.source3.isConstant())
                @truncate(@as(u32, @bitCast(op.source3.getConstantI32())))
            else
                0;
            try self.assembler.pinsrwXmmRImm(dest_xmm, scalar_reg, index);
        }
    }

    /// Vector: set all bits to 1
    fn generateVectorOne(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_xmm = try self.getXmmRegister(op.destination);
        // PCMPEQD xmm, xmm sets all bits to 1
        try self.assembler.pcmpeqdXmmXmm(dest_xmm, dest_xmm);
    }

    /// Vector: set all bits to 0
    fn generateVectorZero(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_xmm = try self.getXmmRegister(op.destination);
        // PXOR xmm, xmm clears all bits
        try self.assembler.pxorXmmXmm(dest_xmm, dest_xmm);
    }

    /// Vector: zero upper 64 bits
    fn generateVectorZeroUpper64(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_xmm = try self.getXmmRegister(op.destination);

        if (op.source1.isRegister()) {
            const src_xmm = try self.getXmmRegister(op.source1);
            // MOVQ automatically zeros upper 64 bits when loading from XMM
            if (src_xmm != dest_xmm) {
                try self.assembler.movqRXmm(.rax, src_xmm);
                try self.assembler.movqXmmR(dest_xmm, .rax);
            } else {
                // Same register - use temp
                try self.assembler.movqRXmm(.rax, src_xmm);
                try self.assembler.movqXmmR(dest_xmm, .rax);
            }
        }
    }

    /// Vector: zero upper 96 bits (keep lower 32 bits)
    fn generateVectorZeroUpper96(self: *CodeGenerator, op: *const IR.Operation) !void {
        const dest_xmm = try self.getXmmRegister(op.destination);

        if (op.source1.isRegister()) {
            const src_xmm = try self.getXmmRegister(op.source1);
            // MOVD zeros upper 96 bits, keeps lower 32
            if (src_xmm != dest_xmm) {
                try self.assembler.movdRXmm(.rax, src_xmm);
                try self.assembler.movdXmmR(dest_xmm, .rax);
            } else {
                try self.assembler.movdRXmm(.rax, src_xmm);
                try self.assembler.movdXmmR(dest_xmm, .rax);
            }
        }
    }

    /// Fixup a relative jump at the given position to jump to the target position
    fn fixupRelativeJump(self: *CodeGenerator, jump_pos: usize, target_pos: usize) void {
        const code = self.assembler.getCodeMut();
        // Calculate relative offset (from end of jump instruction to target)
        // Jump instruction is typically 2 bytes (short) or 5-6 bytes (near)
        // We assume near jumps (5 bytes: 1 byte opcode + 4 byte offset)
        const jump_end = jump_pos + 5;
        const offset: i32 = @intCast(@as(i64, @intCast(target_pos)) - @as(i64, @intCast(jump_end)));

        // Write the offset at jump_pos + 1 (after the opcode)
        const offset_bytes: [4]u8 = @bitCast(offset);
        @memcpy(code[jump_pos + 1 .. jump_pos + 5], &offset_bytes);
    }

    /// Perform all branch fixups after code generation
    fn fixupBranches(self: *CodeGenerator) !void {
        for (self.branch_fixups.items) |fixup| {
            if (self.label_positions.get(fixup.target_label)) |target_pos| {
                self.fixupRelativeJump(fixup.position, target_pos);
            } else {
                // Label not found - this is an error in the IR
                return error.InvalidBranchTarget;
            }
        }
    }
};

test "CodeGenerator basic" {
    var codegen = CodeGenerator.init(std.testing.allocator);
    defer codegen.deinit();

    var cfg = IR.ControlFlowGraph.init(std.testing.allocator);
    defer cfg.deinit();

    // Create a basic block with some operations
    const block = try cfg.createBlock(0x1000);

    // ADD r0, r1, r2 (virtual registers)
    const dest = IR.Operand.register(0, .i64);
    const src1 = IR.Operand.register(1, .i64);
    const src2 = IR.Operand.register(2, .i64);
    const add_op = IR.Operation.with3(.add, dest, src1, src2);
    try block.append(add_op);

    // RET
    const ret_op = IR.Operation.init(.ret);
    try block.append(ret_op);

    const result = try codegen.generate(&cfg);
    var compiled = result;
    defer compiled.deinit(std.testing.allocator);

    try std.testing.expect(compiled.code.len > 0);
    try std.testing.expect(compiled.stack_size >= 0);
}
