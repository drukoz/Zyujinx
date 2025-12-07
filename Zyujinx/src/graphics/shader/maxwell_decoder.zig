const std = @import("std");
const ir = @import("ir.zig");

/// Maxwell GPU instruction decoder for NVIDIA Tegra X1
/// Decodes shader bytecode into intermediate representation (IR)
pub const MaxwellDecoder = struct {
    allocator: std.mem.Allocator,
    program: []const u8,
    function: *ir.Function,
    current_block: *ir.BasicBlock,
    pc: usize,
    next_local_var: i32,
    next_block_index: i32,
    labels: std.AutoHashMap(u32, *ir.BasicBlock),

    pub fn init(allocator: std.mem.Allocator, program: []const u8) !MaxwellDecoder {
        const function = try allocator.create(ir.Function);
        function.* = ir.Function.init(allocator);

        const entry_block = try allocator.create(ir.BasicBlock);
        entry_block.* = ir.BasicBlock.init(allocator, 0);
        try function.basic_blocks.append(entry_block);

        return .{
            .allocator = allocator,
            .program = program,
            .function = function,
            .current_block = entry_block,
            .pc = 0,
            .next_local_var = 0,
            .next_block_index = 1,
            .labels = std.AutoHashMap(u32, *ir.BasicBlock).init(allocator),
        };
    }

    pub fn deinit(self: *MaxwellDecoder) void {
        self.labels.deinit();
        // Note: function cleanup is caller's responsibility
    }

    pub fn decode(self: *MaxwellDecoder) !*ir.Function {
        while (self.pc < self.program.len) {
            try self.decodeInstruction();
        }

        // Add return at end if not already present
        if (self.current_block.operations.last) |last_op| {
            const is_terminator = switch (last_op.data.inst) {
                .return_inst, .discard, .branch => true,
                else => false,
            };
            if (!is_terminator) {
                try self.emitReturn();
            }
        } else {
            try self.emitReturn();
        }

        return self.function;
    }

    fn decodeInstruction(self: *MaxwellDecoder) !void {
        if (self.pc + 8 > self.program.len) return error.UnexpectedEndOfProgram;

        const instruction = self.readU64();
        const opcode = @as(u16, @truncate(instruction & 0xFFFF));

        // Maxwell instruction format varies by opcode family
        // This is a simplified decoder covering common instructions
        try switch (opcode) {
            // Arithmetic
            0x5C68 => self.decodeFADD(instruction),
            0x5C70 => self.decodeFMUL(instruction),
            0x4C68 => self.decodeFFMA(instruction),
            0x5B70 => self.decodeFSETP(instruction),

            // Integer arithmetic
            0x5C10 => self.decodeIADD3(instruction),
            0x5C58 => self.decodeIMUL(instruction),
            0x5CB8 => self.decodeISETP(instruction),

            // Logical
            0x5C38 => self.decodeLOP3(instruction),
            0x3848 => self.decodeSHL(instruction),
            0x3828 => self.decodeSHR(instruction),

            // Memory
            0xEF90 => self.decodeLDG(instruction), // Global load
            0xEEE0 => self.decodeSTG(instruction), // Global store
            0x4C98 => self.decodeLDS(instruction), // Shared load
            0xEF48 => self.decodeSTS(instruction), // Shared store

            // Texture
            0xDEB8 => self.decodeTEX(instruction),
            0xDED8 => self.decodeTLD(instruction),
            0xDEF8 => self.decodeTXQ(instruction),

            // Control flow
            0xE2A0 => self.decodeBRA(instruction),
            0x50B0 => self.decodeEXIT(instruction),
            0xE2B0 => self.decodeBRX(instruction),
            0xE2C0 => self.decodeSSY(instruction),

            // Special
            0xE3A0 => self.decodeNOP(instruction),
            0xFC00 => self.decodeCS2R(instruction), // Control/Special register read
            0x50D0 => self.decodeBAR(instruction), // Barrier

            else => self.decodeUnknown(opcode, instruction),
        };
    }

    // Floating-point add
    fn decodeFADD(self: *MaxwellDecoder, inst: u64) !void {
        const dest_reg = self.extractBits(inst, 0, 8);
        const src1_reg = self.extractBits(inst, 8, 8);
        const src2_type = self.extractBits(inst, 56, 2);

        var op = ir.Operation.init(self.allocator, .add, self.next_local_var);
        self.next_local_var += 1;

        const dest = ir.Operand.initRegister(self.allocator, .{ .index = dest_reg, .type = .gpr });
        try op.addDest(dest);

        const src1 = ir.Operand.initRegister(self.allocator, .{ .index = src1_reg, .type = .gpr });
        try op.addSource(src1);

        const src2 = switch (src2_type) {
            0 => ir.Operand.initRegister(self.allocator, .{ .index = self.extractBits(inst, 20, 8), .type = .gpr }),
            1 => blk: {
                const cbuf_index = self.extractBits(inst, 34, 5);
                const cbuf_offset = self.extractBits(inst, 20, 14);
                break :blk ir.Operand.initConstantBuffer(self.allocator, cbuf_index, cbuf_offset);
            },
            2 => ir.Operand.initWithValue(self.allocator, .constant, @bitCast(self.extractBits(inst, 20, 19))),
            else => ir.Operand.init(self.allocator, .undefined),
        };
        try op.addSource(src2);

        try self.emitOperation(op);
    }

    // Floating-point multiply
    fn decodeFMUL(self: *MaxwellDecoder, inst: u64) !void {
        const dest_reg = self.extractBits(inst, 0, 8);
        const src1_reg = self.extractBits(inst, 8, 8);
        const src2_type = self.extractBits(inst, 56, 2);

        var op = ir.Operation.init(self.allocator, .multiply, self.next_local_var);
        self.next_local_var += 1;

        const dest = ir.Operand.initRegister(self.allocator, .{ .index = dest_reg, .type = .gpr });
        try op.addDest(dest);

        const src1 = ir.Operand.initRegister(self.allocator, .{ .index = src1_reg, .type = .gpr });
        try op.addSource(src1);

        const src2 = try self.decodeOperand(inst, src2_type);
        try op.addSource(src2);

        try self.emitOperation(op);
    }

    // Fused multiply-add
    fn decodeFFMA(self: *MaxwellDecoder, inst: u64) !void {
        const dest_reg = self.extractBits(inst, 0, 8);
        const src1_reg = self.extractBits(inst, 8, 8);
        const src2_reg = self.extractBits(inst, 20, 8);
        const src3_type = self.extractBits(inst, 56, 2);

        var op = ir.Operation.init(self.allocator, .fused_multiply_add, self.next_local_var);
        self.next_local_var += 1;

        const dest = ir.Operand.initRegister(self.allocator, .{ .index = dest_reg, .type = .gpr });
        try op.addDest(dest);

        const src1 = ir.Operand.initRegister(self.allocator, .{ .index = src1_reg, .type = .gpr });
        try op.addSource(src1);

        const src2 = ir.Operand.initRegister(self.allocator, .{ .index = src2_reg, .type = .gpr });
        try op.addSource(src2);

        const src3 = try self.decodeOperand(inst, src3_type);
        try op.addSource(src3);

        try self.emitOperation(op);
    }

    // Floating-point set predicate
    fn decodeFSETP(self: *MaxwellDecoder, inst: u64) !void {
        const pred_reg = self.extractBits(inst, 0, 3);
        const src1_reg = self.extractBits(inst, 8, 8);
        const src2_type = self.extractBits(inst, 56, 2);
        const cmp_op = self.extractBits(inst, 49, 4);

        const ir_cmp = switch (cmp_op) {
            1 => ir.Instruction.compare_less,
            2 => ir.Instruction.compare_equal,
            3 => ir.Instruction.compare_less_or_equal,
            4 => ir.Instruction.compare_greater,
            5 => ir.Instruction.compare_not_equal,
            6 => ir.Instruction.compare_greater_or_equal,
            else => ir.Instruction.compare_equal,
        };

        var op = ir.Operation.init(self.allocator, ir_cmp, self.next_local_var);
        self.next_local_var += 1;

        const dest = ir.Operand.initRegister(self.allocator, .{ .index = pred_reg, .type = .predicate });
        try op.addDest(dest);

        const src1 = ir.Operand.initRegister(self.allocator, .{ .index = src1_reg, .type = .gpr });
        try op.addSource(src1);

        const src2 = try self.decodeOperand(inst, src2_type);
        try op.addSource(src2);

        try self.emitOperation(op);
    }

    // Integer add (3-operand)
    fn decodeIADD3(self: *MaxwellDecoder, inst: u64) !void {
        const dest_reg = self.extractBits(inst, 0, 8);
        const src1_reg = self.extractBits(inst, 8, 8);
        const src2_type = self.extractBits(inst, 56, 2);
        const src3_type = self.extractBits(inst, 46, 2);

        // First add src1 + src2
        var op1 = ir.Operation.init(self.allocator, .add, self.next_local_var);
        const temp1 = self.next_local_var;
        self.next_local_var += 1;

        const temp1_dest = ir.Operand.initWithValue(self.allocator, .local_variable, temp1);
        try op1.addDest(temp1_dest);

        const src1 = ir.Operand.initRegister(self.allocator, .{ .index = src1_reg, .type = .gpr });
        try op1.addSource(src1);

        const src2 = try self.decodeOperand(inst, src2_type);
        try op1.addSource(src2);

        try self.emitOperation(op1);

        // Then add result + src3
        var op2 = ir.Operation.init(self.allocator, .add, self.next_local_var);
        self.next_local_var += 1;

        const dest = ir.Operand.initRegister(self.allocator, .{ .index = dest_reg, .type = .gpr });
        try op2.addDest(dest);

        const temp1_src = ir.Operand.initWithValue(self.allocator, .local_variable, temp1);
        try op2.addSource(temp1_src);

        const src3 = try self.decodeOperand(inst, src3_type);
        try op2.addSource(src3);

        try self.emitOperation(op2);
    }

    // Integer multiply
    fn decodeIMUL(self: *MaxwellDecoder, inst: u64) !void {
        const dest_reg = self.extractBits(inst, 0, 8);
        const src1_reg = self.extractBits(inst, 8, 8);
        const src2_type = self.extractBits(inst, 56, 2);

        var op = ir.Operation.init(self.allocator, .multiply, self.next_local_var);
        self.next_local_var += 1;

        const dest = ir.Operand.initRegister(self.allocator, .{ .index = dest_reg, .type = .gpr });
        try op.addDest(dest);

        const src1 = ir.Operand.initRegister(self.allocator, .{ .index = src1_reg, .type = .gpr });
        try op.addSource(src1);

        const src2 = try self.decodeOperand(inst, src2_type);
        try op.addSource(src2);

        try self.emitOperation(op);
    }

    // Integer set predicate
    fn decodeISETP(self: *MaxwellDecoder, inst: u64) !void {
        const pred_reg = self.extractBits(inst, 0, 3);
        const src1_reg = self.extractBits(inst, 8, 8);
        const src2_type = self.extractBits(inst, 56, 2);
        const cmp_op = self.extractBits(inst, 49, 4);

        const ir_cmp = switch (cmp_op) {
            1 => ir.Instruction.compare_less,
            2 => ir.Instruction.compare_equal,
            3 => ir.Instruction.compare_less_or_equal,
            4 => ir.Instruction.compare_greater,
            5 => ir.Instruction.compare_not_equal,
            6 => ir.Instruction.compare_greater_or_equal,
            else => ir.Instruction.compare_equal,
        };

        var op = ir.Operation.init(self.allocator, ir_cmp, self.next_local_var);
        self.next_local_var += 1;

        const dest = ir.Operand.initRegister(self.allocator, .{ .index = pred_reg, .type = .predicate });
        try op.addDest(dest);

        const src1 = ir.Operand.initRegister(self.allocator, .{ .index = src1_reg, .type = .gpr });
        try op.addSource(src1);

        const src2 = try self.decodeOperand(inst, src2_type);
        try op.addSource(src2);

        try self.emitOperation(op);
    }

    // 3-input lookup table logical operation
    fn decodeLOP3(self: *MaxwellDecoder, inst: u64) !void {
        const dest_reg = self.extractBits(inst, 0, 8);
        const src1_reg = self.extractBits(inst, 8, 8);
        const src2_type = self.extractBits(inst, 56, 2);
        const lut = self.extractBits(inst, 48, 8);

        // LOP3 implements any 3-input boolean function via lookup table
        // For simplicity, decode common patterns (AND, OR, XOR)
        const ir_inst = switch (lut) {
            0x80 => ir.Instruction.bitwise_and,
            0xFE => ir.Instruction.bitwise_or,
            0x96 => ir.Instruction.bitwise_exclusive_or,
            else => ir.Instruction.bitwise_or, // Fallback
        };

        var op = ir.Operation.init(self.allocator, ir_inst, self.next_local_var);
        self.next_local_var += 1;

        const dest = ir.Operand.initRegister(self.allocator, .{ .index = dest_reg, .type = .gpr });
        try op.addDest(dest);

        const src1 = ir.Operand.initRegister(self.allocator, .{ .index = src1_reg, .type = .gpr });
        try op.addSource(src1);

        const src2 = try self.decodeOperand(inst, src2_type);
        try op.addSource(src2);

        try self.emitOperation(op);
    }

    // Shift left
    fn decodeSHL(self: *MaxwellDecoder, inst: u64) !void {
        const dest_reg = self.extractBits(inst, 0, 8);
        const src1_reg = self.extractBits(inst, 8, 8);
        const src2_type = self.extractBits(inst, 56, 2);

        var op = ir.Operation.init(self.allocator, .shift_left, self.next_local_var);
        self.next_local_var += 1;

        const dest = ir.Operand.initRegister(self.allocator, .{ .index = dest_reg, .type = .gpr });
        try op.addDest(dest);

        const src1 = ir.Operand.initRegister(self.allocator, .{ .index = src1_reg, .type = .gpr });
        try op.addSource(src1);

        const src2 = try self.decodeOperand(inst, src2_type);
        try op.addSource(src2);

        try self.emitOperation(op);
    }

    // Shift right
    fn decodeSHR(self: *MaxwellDecoder, inst: u64) !void {
        const dest_reg = self.extractBits(inst, 0, 8);
        const src1_reg = self.extractBits(inst, 8, 8);
        const src2_type = self.extractBits(inst, 56, 2);
        const is_signed = self.extractBits(inst, 48, 1) == 1;

        const shift_inst = if (is_signed) ir.Instruction.shift_right_s32 else ir.Instruction.shift_right_u32;
        var op = ir.Operation.init(self.allocator, shift_inst, self.next_local_var);
        self.next_local_var += 1;

        const dest = ir.Operand.initRegister(self.allocator, .{ .index = dest_reg, .type = .gpr });
        try op.addDest(dest);

        const src1 = ir.Operand.initRegister(self.allocator, .{ .index = src1_reg, .type = .gpr });
        try op.addSource(src1);

        const src2 = try self.decodeOperand(inst, src2_type);
        try op.addSource(src2);

        try self.emitOperation(op);
    }

    // Load from global memory
    fn decodeLDG(self: *MaxwellDecoder, inst: u64) !void {
        const dest_reg = self.extractBits(inst, 0, 8);
        const addr_reg = self.extractBits(inst, 8, 8);

        var op = ir.Operation.init(self.allocator, .load, self.next_local_var);
        self.next_local_var += 1;

        const dest = ir.Operand.initRegister(self.allocator, .{ .index = dest_reg, .type = .gpr });
        try op.addDest(dest);

        const addr = ir.Operand.initRegister(self.allocator, .{ .index = addr_reg, .type = .gpr });
        try op.addSource(addr);

        try self.emitOperation(op);
    }

    // Store to global memory
    fn decodeSTG(self: *MaxwellDecoder, inst: u64) !void {
        const addr_reg = self.extractBits(inst, 0, 8);
        const src_reg = self.extractBits(inst, 8, 8);

        var op = ir.Operation.init(self.allocator, .store, self.next_local_var);
        self.next_local_var += 1;

        const addr = ir.Operand.initRegister(self.allocator, .{ .index = addr_reg, .type = .gpr });
        try op.addSource(addr);

        const src = ir.Operand.initRegister(self.allocator, .{ .index = src_reg, .type = .gpr });
        try op.addSource(src);

        try self.emitOperation(op);
    }

    // Load from shared memory
    fn decodeLDS(self: *MaxwellDecoder, inst: u64) !void {
        const dest_reg = self.extractBits(inst, 0, 8);
        const addr_reg = self.extractBits(inst, 8, 8);

        var op = ir.Operation.initWithStorage(self.allocator, .load, .shared_memory, self.next_local_var);
        self.next_local_var += 1;

        const dest = ir.Operand.initRegister(self.allocator, .{ .index = dest_reg, .type = .gpr });
        try op.addDest(dest);

        const addr = ir.Operand.initRegister(self.allocator, .{ .index = addr_reg, .type = .gpr });
        try op.addSource(addr);

        try self.emitOperation(op);
    }

    // Store to shared memory
    fn decodeSTS(self: *MaxwellDecoder, inst: u64) !void {
        const addr_reg = self.extractBits(inst, 0, 8);
        const src_reg = self.extractBits(inst, 8, 8);

        var op = ir.Operation.initWithStorage(self.allocator, .store, .shared_memory, self.next_local_var);
        self.next_local_var += 1;

        const addr = ir.Operand.initRegister(self.allocator, .{ .index = addr_reg, .type = .gpr });
        try op.addSource(addr);

        const src = ir.Operand.initRegister(self.allocator, .{ .index = src_reg, .type = .gpr });
        try op.addSource(src);

        try self.emitOperation(op);
    }

    // Texture sample
    fn decodeTEX(self: *MaxwellDecoder, inst: u64) !void {
        const dest_reg = self.extractBits(inst, 0, 8);
        const coord_reg = self.extractBits(inst, 8, 8);
        const sampler = self.extractBits(inst, 36, 13);

        var op = ir.Operation.init(self.allocator, .texture_sample, self.next_local_var);
        self.next_local_var += 1;

        const dest = ir.Operand.initRegister(self.allocator, .{ .index = dest_reg, .type = .gpr });
        try op.addDest(dest);

        const coord = ir.Operand.initRegister(self.allocator, .{ .index = coord_reg, .type = .gpr });
        try op.addSource(coord);

        const sampler_op = ir.Operand.initWithValue(self.allocator, .constant, @intCast(sampler));
        try op.addSource(sampler_op);

        try self.emitOperation(op);
    }

    // Texture load
    fn decodeTLD(self: *MaxwellDecoder, inst: u64) !void {
        const dest_reg = self.extractBits(inst, 0, 8);
        const coord_reg = self.extractBits(inst, 8, 8);
        const texture = self.extractBits(inst, 36, 13);

        var op = ir.Operation.init(self.allocator, .image_load, self.next_local_var);
        self.next_local_var += 1;

        const dest = ir.Operand.initRegister(self.allocator, .{ .index = dest_reg, .type = .gpr });
        try op.addDest(dest);

        const coord = ir.Operand.initRegister(self.allocator, .{ .index = coord_reg, .type = .gpr });
        try op.addSource(coord);

        const tex_op = ir.Operand.initWithValue(self.allocator, .constant, @intCast(texture));
        try op.addSource(tex_op);

        try self.emitOperation(op);
    }

    // Texture query
    fn decodeTXQ(self: *MaxwellDecoder, inst: u64) !void {
        const dest_reg = self.extractBits(inst, 0, 8);
        const texture = self.extractBits(inst, 36, 13);

        var op = ir.Operation.init(self.allocator, .texture_query_size, self.next_local_var);
        self.next_local_var += 1;

        const dest = ir.Operand.initRegister(self.allocator, .{ .index = dest_reg, .type = .gpr });
        try op.addDest(dest);

        const tex_op = ir.Operand.initWithValue(self.allocator, .constant, @intCast(texture));
        try op.addSource(tex_op);

        try self.emitOperation(op);
    }

    // Branch
    fn decodeBRA(self: *MaxwellDecoder, inst: u64) !void {
        const offset = self.extractSignedBits(inst, 20, 24);
        const target_pc = @as(i64, @intCast(self.pc)) + offset * 8;

        if (target_pc < 0 or target_pc >= self.program.len) {
            return error.InvalidBranchTarget;
        }

        const target_block = try self.getOrCreateBlock(@intCast(target_pc));

        var op = ir.Operation.init(self.allocator, .branch, self.next_local_var);
        self.next_local_var += 1;

        const target_label = ir.Operand.initWithValue(self.allocator, .label, target_block.index);
        try op.addSource(target_label);

        try self.emitOperation(op);
        try self.current_block.setBranch(target_block);
    }

    // Exit (return from shader)
    fn decodeEXIT(self: *MaxwellDecoder, _: u64) !void {
        const op = ir.Operation.init(self.allocator, .return_inst, self.next_local_var);
        self.next_local_var += 1;
        try self.emitOperation(op);
    }

    // Indirect branch
    fn decodeBRX(self: *MaxwellDecoder, inst: u64) !void {
        const addr_reg = self.extractBits(inst, 8, 8);

        var op = ir.Operation.init(self.allocator, .branch, self.next_local_var);
        self.next_local_var += 1;

        const addr = ir.Operand.initRegister(self.allocator, .{ .index = addr_reg, .type = .gpr });
        try op.addSource(addr);

        try self.emitOperation(op);
    }

    // Synchronization stack push
    fn decodeSSY(self: *MaxwellDecoder, inst: u64) !void {
        const offset = self.extractSignedBits(inst, 20, 24);
        _ = offset;
        // SSY is used for divergence reconvergence - simplified to barrier
        const op = ir.Operation.init(self.allocator, .barrier, self.next_local_var);
        self.next_local_var += 1;
        try self.emitOperation(op);
    }

    // No operation
    fn decodeNOP(_: *MaxwellDecoder, _: u64) !void {
        // Skip NOP
    }

    // Control/special register read
    fn decodeCS2R(self: *MaxwellDecoder, inst: u64) !void {
        const dest_reg = self.extractBits(inst, 0, 8);
        const sr_index = self.extractBits(inst, 20, 8);

        var op = ir.Operation.init(self.allocator, .copy, self.next_local_var);
        self.next_local_var += 1;

        const dest = ir.Operand.initRegister(self.allocator, .{ .index = dest_reg, .type = .gpr });
        try op.addDest(dest);

        // Special register mapping (simplified)
        const src = ir.Operand.initWithValue(self.allocator, .constant, @intCast(sr_index));
        try op.addSource(src);

        try self.emitOperation(op);
    }

    // Barrier
    fn decodeBAR(self: *MaxwellDecoder, _: u64) !void {
        const op = ir.Operation.init(self.allocator, .barrier, self.next_local_var);
        self.next_local_var += 1;
        try self.emitOperation(op);
    }

    fn decodeUnknown(self: *MaxwellDecoder, opcode: u16, _: u64) !void {
        std.debug.print("Unknown Maxwell opcode: 0x{X:0>4}\n", .{opcode});
        // Emit comment for unknown instruction
        const op = ir.Operation.init(self.allocator, .comment, self.next_local_var);
        self.next_local_var += 1;
        try self.emitOperation(op);
    }

    // Helper functions
    fn decodeOperand(self: *MaxwellDecoder, inst: u64, op_type: u32) !ir.Operand {
        return switch (op_type) {
            0 => ir.Operand.initRegister(self.allocator, .{ .index = self.extractBits(inst, 20, 8), .type = .gpr }),
            1 => blk: {
                const cbuf_index = self.extractBits(inst, 34, 5);
                const cbuf_offset = self.extractBits(inst, 20, 14);
                break :blk ir.Operand.initConstantBuffer(self.allocator, cbuf_index, cbuf_offset);
            },
            2 => ir.Operand.initWithValue(self.allocator, .constant, @bitCast(self.extractBits(inst, 20, 19))),
            else => ir.Operand.init(self.allocator, .undefined),
        };
    }

    fn emitOperation(self: *MaxwellDecoder, op: ir.Operation) !void {
        const node = try self.allocator.create(std.DoublyLinkedList(ir.Operation).Node);
        node.* = .{ .data = op };
        self.current_block.operations.append(node);
    }

    fn emitReturn(self: *MaxwellDecoder) !void {
        const op = ir.Operation.init(self.allocator, .return_inst, self.next_local_var);
        self.next_local_var += 1;
        try self.emitOperation(op);
    }

    fn getOrCreateBlock(self: *MaxwellDecoder, pc: u32) !*ir.BasicBlock {
        if (self.labels.get(pc)) |block| {
            return block;
        }

        const new_block = try self.allocator.create(ir.BasicBlock);
        new_block.* = ir.BasicBlock.init(self.allocator, self.next_block_index);
        self.next_block_index += 1;

        try self.function.basic_blocks.append(new_block);
        try self.labels.put(pc, new_block);

        return new_block;
    }

    fn readU64(self: *MaxwellDecoder) u64 {
        const value = std.mem.readInt(u64, self.program[self.pc..][0..8], .little);
        self.pc += 8;
        return value;
    }

    fn extractBits(self: *MaxwellDecoder, value: u64, start: u6, count: u6) u32 {
        _ = self;
        const mask = (@as(u64, 1) << count) - 1;
        return @truncate((value >> start) & mask);
    }

    fn extractSignedBits(self: *MaxwellDecoder, value: u64, start: u6, count: u6) i32 {
        _ = self;
        const mask = (@as(u64, 1) << count) - 1;
        const unsigned_val = (value >> start) & mask;

        // Sign extend
        const sign_bit = @as(u64, 1) << (count - 1);
        if ((unsigned_val & sign_bit) != 0) {
            const extended = unsigned_val | (~mask);
            return @bitCast(@as(u32, @truncate(extended)));
        } else {
            return @intCast(unsigned_val);
        }
    }
};

// Tests
test "Maxwell decoder - basic initialization" {
    const allocator = std.testing.allocator;

    const program = [_]u8{0} ** 16;
    var decoder = try MaxwellDecoder.init(allocator, &program);
    defer decoder.deinit();
    defer {
        decoder.function.deinit(allocator);
        allocator.destroy(decoder.function);
    }

    try std.testing.expect(decoder.function.basic_blocks.items.len == 1);
    try std.testing.expect(decoder.pc == 0);
}

test "Maxwell decoder - FADD instruction" {
    const allocator = std.testing.allocator;

    // FADD R0, R1, R2 (simplified encoding)
    var program = [_]u8{ 0x68, 0x5C, 0x01, 0x00, 0x02, 0x00, 0x00, 0x00 };
    var decoder = try MaxwellDecoder.init(allocator, &program);
    defer decoder.deinit();
    defer {
        decoder.function.deinit(allocator);
        allocator.destroy(decoder.function);
    }

    const func = try decoder.decode();
    try std.testing.expect(func.basic_blocks.items.len >= 1);
}

test "Maxwell decoder - branch handling" {
    const allocator = std.testing.allocator;

    // BRA +0 (branch to self, offset=0)
    // This creates a simple infinite loop
    var program = [_]u8{ 0xA0, 0xE2, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00 } ++ [_]u8{0} ** 16;
    var decoder = try MaxwellDecoder.init(allocator, &program);
    defer decoder.deinit();
    defer {
        decoder.function.deinit(allocator);
        allocator.destroy(decoder.function);
    }

    const func = try decoder.decode();
    try std.testing.expect(func.basic_blocks.items.len >= 1);
}
