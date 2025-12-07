// ir.zig - Intermediate Representation for JIT compilation

const std = @import("std");
const state = @import("state.zig");
const RegisterSize = state.RegisterSize;

/// IR instruction types
pub const Instruction = enum(u16) {
    // Arithmetic
    add,
    subtract,
    multiply,
    divide,
    divide_ui,
    negate,
    multiply_64_high_si,
    multiply_64_high_ui,

    // Bitwise operations
    bitwise_and,
    bitwise_or,
    bitwise_xor,
    bitwise_not,
    shift_left,
    shift_right_si,
    shift_right_ui,
    rotate_right,
    byte_swap,
    count_leading_zeros,

    // Comparison and selection
    compare,
    conditional_select,
    conditional_select_increment,
    conditional_select_invert,
    conditional_select_negate,
    conditional_compare,
    branch_if,
    evaluate_condition,

    // Type conversions
    convert_i64_to_i32,
    convert_to_fp,
    convert_to_fp_ui,
    convert_fp_to_i32,
    convert_fp_to_i64,
    convert_fp_to_ui32,
    convert_fp_to_ui64,
    convert_fp32_to_fp64,
    convert_fp64_to_fp32,
    sign_extend_8,
    sign_extend_16,
    sign_extend_32,
    zero_extend_8,
    zero_extend_16,
    zero_extend_32,

    // Floating-point arithmetic
    fp_add,
    fp_subtract,
    fp_multiply,
    fp_divide,
    fp_sqrt,
    fp_min,
    fp_max,
    fp_abs,
    fp_negate,
    fp_compare,
    fp_add_scalar,
    fp_sub_scalar,
    fp_mul_scalar,
    fp_div_scalar,

    // Memory operations
    load,
    load_8,
    load_16,
    store,
    store_8,
    store_16,
    load_argument,
    memory_barrier,
    compare_and_swap,
    compare_and_swap_8,
    compare_and_swap_16,

    // Memory Tagging Extension (MTE) operations
    tag_add, // ADDG - Add with tag
    tag_subtract, // SUBG - Subtract with tag
    tag_subtract_ptr, // SUBP - Subtract pointer (no tag)
    tag_mask_insert, // GMI - Tag mask insert

    // Control flow
    call,
    tailcall,
    ret,
    copy,

    // SIMD/Vector operations
    vector_create_scalar,
    vector_extract,
    vector_extract_8,
    vector_extract_16,
    vector_insert,
    vector_insert_8,
    vector_insert_16,
    vector_one,
    vector_zero,
    vector_zero_upper_64,
    vector_zero_upper_96,

    // Internal/optimization
    stack_alloc,
    phi,
    clobber,
    fill,
    spill,
    spill_arg,
    load_from_context,
    store_to_context,
    extended,

    pub fn hasDestination(self: Instruction) bool {
        return switch (self) {
            .store, .store_8, .store_16, .ret, .branch_if, .call, .tailcall, .memory_barrier, .conditional_compare, .store_to_context => false,
            else => true,
        };
    }

    pub fn isBranch(self: Instruction) bool {
        return switch (self) {
            .branch_if, .call, .tailcall, .ret => true,
            else => false,
        };
    }

    pub fn isMemoryOp(self: Instruction) bool {
        return switch (self) {
            .load, .load_8, .load_16, .store, .store_8, .store_16, .compare_and_swap, .compare_and_swap_8, .compare_and_swap_16 => true,
            else => false,
        };
    }
};

/// Operand type for IR instructions
pub const OperandType = enum(u8) {
    none,
    i32,
    i64,
    fp32,
    fp64,
    v128,

    pub fn fromRegisterSize(size: RegisterSize) OperandType {
        return switch (size) {
            .int32 => .i32,
            .int64 => .i64,
            .simd64, .simd128 => .v128,
        };
    }

    pub fn getSizeInBytes(self: OperandType) u32 {
        return switch (self) {
            .none => 0,
            .i32, .fp32 => 4,
            .i64, .fp64 => 8,
            .v128 => 16,
        };
    }
};

/// Operand kind
pub const OperandKind = enum(u8) {
    none,
    constant,
    register,
    label,
    memory,
};

/// IR Operand
pub const Operand = struct {
    kind: OperandKind,
    type: OperandType,
    value: u64,

    pub fn none() Operand {
        return .{ .kind = .none, .type = .none, .value = 0 };
    }

    pub fn constant(comptime T: type, val: T) Operand {
        const operand_type: OperandType = switch (T) {
            u32, i32 => .i32,
            u64, i64 => .i64,
            f32 => .fp32,
            f64 => .fp64,
            else => .none,
        };

        const value: u64 = switch (T) {
            u32 => val,
            u64 => val,
            i32 => @bitCast(@as(i64, val)),
            i64 => @bitCast(val),
            f32 => @bitCast(@as(f64, val)),
            f64 => @bitCast(val),
            else => 0,
        };

        return .{
            .kind = .constant,
            .type = operand_type,
            .value = value,
        };
    }

    pub fn register(reg: u32, operand_type: OperandType) Operand {
        return .{
            .kind = .register,
            .type = operand_type,
            .value = reg,
        };
    }

    pub fn label(block_id: u32) Operand {
        return .{
            .kind = .label,
            .type = .none,
            .value = block_id,
        };
    }

    pub fn isConstant(self: Operand) bool {
        return self.kind == .constant;
    }

    pub fn isRegister(self: Operand) bool {
        return self.kind == .register;
    }

    pub fn getRegister(self: Operand) u32 {
        std.debug.assert(self.kind == .register);
        return @truncate(self.value);
    }

    pub fn getConstantI32(self: Operand) i32 {
        std.debug.assert(self.kind == .constant);
        return @truncate(@as(i64, @bitCast(self.value)));
    }

    pub fn getConstantI64(self: Operand) i64 {
        std.debug.assert(self.kind == .constant);
        return @bitCast(self.value);
    }
};

/// IR Operation (instruction + operands)
pub const Operation = struct {
    instruction: Instruction,
    destination: Operand,
    source1: Operand,
    source2: Operand,
    source3: Operand,

    pub fn init(inst: Instruction) Operation {
        return .{
            .instruction = inst,
            .destination = Operand.none(),
            .source1 = Operand.none(),
            .source2 = Operand.none(),
            .source3 = Operand.none(),
        };
    }

    pub fn with1(inst: Instruction, src1: Operand) Operation {
        var op = init(inst);
        op.source1 = src1;
        return op;
    }

    pub fn with2(inst: Instruction, dest: Operand, src1: Operand) Operation {
        var op = init(inst);
        op.destination = dest;
        op.source1 = src1;
        return op;
    }

    pub fn with3(inst: Instruction, dest: Operand, src1: Operand, src2: Operand) Operation {
        var op = init(inst);
        op.destination = dest;
        op.source1 = src1;
        op.source2 = src2;
        return op;
    }

    pub fn with4(inst: Instruction, dest: Operand, src1: Operand, src2: Operand, src3: Operand) Operation {
        var op = init(inst);
        op.destination = dest;
        op.source1 = src1;
        op.source2 = src2;
        op.source3 = src3;
        return op;
    }
};

/// Basic block for control flow
pub const BasicBlock = struct {
    id: u32,
    address: u64,
    operations: std.ArrayList(Operation),
    successors: std.ArrayList(u32),
    predecessors: std.ArrayList(u32),
    exit: bool,

    pub fn init(allocator: std.mem.Allocator, id: u32, address: u64) !*BasicBlock {
        const block = try allocator.create(BasicBlock);
        block.* = .{
            .id = id,
            .address = address,
            .operations = std.ArrayList(Operation).init(allocator),
            .successors = std.ArrayList(u32).init(allocator),
            .predecessors = std.ArrayList(u32).init(allocator),
            .exit = false,
        };
        return block;
    }

    pub fn deinit(self: *BasicBlock, allocator: std.mem.Allocator) void {
        self.operations.deinit();
        self.successors.deinit();
        self.predecessors.deinit();
        allocator.destroy(self);
    }

    pub fn append(self: *BasicBlock, operation: Operation) !void {
        try self.operations.append(operation);
    }

    pub fn addSuccessor(self: *BasicBlock, successor_id: u32) !void {
        try self.successors.append(successor_id);
    }

    pub fn addPredecessor(self: *BasicBlock, predecessor_id: u32) !void {
        try self.predecessors.append(predecessor_id);
    }
};

/// Control flow graph
pub const ControlFlowGraph = struct {
    allocator: std.mem.Allocator,
    blocks: std.ArrayList(*BasicBlock),
    entry_block: ?*BasicBlock,

    pub fn init(allocator: std.mem.Allocator) ControlFlowGraph {
        return .{
            .allocator = allocator,
            .blocks = std.ArrayList(*BasicBlock).init(allocator),
            .entry_block = null,
        };
    }

    pub fn deinit(self: *ControlFlowGraph) void {
        for (self.blocks.items) |block| {
            block.deinit(self.allocator);
        }
        self.blocks.deinit();
    }

    pub fn createBlock(self: *ControlFlowGraph, address: u64) !*BasicBlock {
        const id: u32 = @intCast(self.blocks.items.len);
        const block = try BasicBlock.init(self.allocator, id, address);
        try self.blocks.append(block);

        if (self.entry_block == null) {
            self.entry_block = block;
        }

        return block;
    }

    pub fn getBlock(self: *ControlFlowGraph, id: u32) ?*BasicBlock {
        if (id >= self.blocks.items.len) return null;
        return self.blocks.items[id];
    }
};

test "Operand creation" {
    const op1 = Operand.constant(i32, 42);
    try std.testing.expect(op1.isConstant());
    try std.testing.expectEqual(@as(i32, 42), op1.getConstantI32());

    const op2 = Operand.register(5, .i64);
    try std.testing.expect(op2.isRegister());
    try std.testing.expectEqual(@as(u32, 5), op2.getRegister());
}

test "Operation creation" {
    const dest = Operand.register(0, .i64);
    const src1 = Operand.register(1, .i64);
    const src2 = Operand.constant(i32, 10);

    const op = Operation.with3(.add, dest, src1, src2);
    try std.testing.expectEqual(Instruction.add, op.instruction);
}

test "BasicBlock operations" {
    const allocator = std.testing.allocator;
    const block = try BasicBlock.init(allocator, 0, 0x1000);
    defer block.deinit(allocator);

    const op = Operation.init(.add);
    try block.append(op);

    try std.testing.expectEqual(@as(usize, 1), block.operations.items.len);
}

test "ControlFlowGraph" {
    const allocator = std.testing.allocator;
    var cfg = ControlFlowGraph.init(allocator);
    defer cfg.deinit();

    const block1 = try cfg.createBlock(0x1000);
    const block2 = try cfg.createBlock(0x2000);

    try block1.addSuccessor(block2.id);
    try block2.addPredecessor(block1.id);

    try std.testing.expectEqual(@as(usize, 2), cfg.blocks.items.len);
}
