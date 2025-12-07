const std = @import("std");

pub const Instruction = enum(u32) {
    absolute = 1,
    add,
    atomic_add,
    atomic_and,
    atomic_compare_and_swap,
    atomic_min_s32,
    atomic_min_u32,
    atomic_max_s32,
    atomic_max_u32,
    atomic_or,
    atomic_swap,
    atomic_xor,
    ballot,
    barrier,
    bit_count,
    bitfield_extract_s32,
    bitfield_extract_u32,
    bitfield_insert,
    bitfield_reverse,
    bitwise_and,
    bitwise_exclusive_or,
    bitwise_not,
    bitwise_or,
    branch,
    branch_if_false,
    branch_if_true,
    call,
    ceiling,
    clamp,
    clamp_u32,
    comment,
    compare_equal,
    compare_greater,
    compare_greater_or_equal,
    compare_greater_or_equal_u32,
    compare_greater_u32,
    compare_less,
    compare_less_or_equal,
    compare_less_or_equal_u32,
    compare_less_u32,
    compare_not_equal,
    conditional_select,
    convert_fp32_to_fp64,
    convert_fp64_to_fp32,
    convert_fp32_to_s32,
    convert_fp32_to_u32,
    convert_fp64_to_s32,
    convert_fp64_to_u32,
    convert_s32_to_fp32,
    convert_s32_to_fp64,
    convert_u32_to_fp32,
    convert_u32_to_fp64,
    copy,
    cosine,
    ddx,
    ddy,
    discard,
    divide,
    emit_vertex,
    end_primitive,
    exponent_b2,
    fsi_begin,
    fsi_end,
    find_lsb,
    find_msb_s32,
    find_msb_u32,
    floor,
    fused_multiply_add,
    group_memory_barrier,
    image_load,
    image_store,
    image_atomic,
    is_nan,
    load,
    lod,
    logarithm_b2,
    logical_and,
    logical_exclusive_or,
    logical_not,
    logical_or,
    loop_break,
    loop_continue,
    mark_label,
    maximum,
    maximum_u32,
    memory_barrier,
    minimum,
    minimum_u32,
    modulo,
    multiply,
    multiply_high_s32,
    multiply_high_u32,
    negate,
    pack_double_2x32,
    pack_half_2x16,
    reciprocal_square_root,
    return_inst,
    round,
    shift_left,
    shift_right_s32,
    shift_right_u32,
    shuffle,
    shuffle_down,
    shuffle_up,
    shuffle_xor,
    sine,
    square_root,
    store,
    subtract,
    swizzle_add,
    texture_sample,
    texture_query_samples,
    texture_query_size,
    truncate,
    unpack_double_2x32,
    unpack_half_2x16,
    vector_extract,
    vote_all,
    vote_all_equal,
    vote_any,

    count,

    // Flags
    pub const FP32_FLAG: u32 = 1 << 16;
    pub const FP64_FLAG: u32 = 1 << 17;
    pub const MASK: u32 = 0xffff;

    pub fn isAtomic(self: Instruction) bool {
        const masked = @as(u32, @intFromEnum(self)) & MASK;
        return switch (@as(Instruction, @enumFromInt(masked))) {
            .atomic_add, .atomic_and, .atomic_compare_and_swap, .atomic_max_s32, .atomic_max_u32, .atomic_min_s32, .atomic_min_u32, .atomic_or, .atomic_swap, .atomic_xor => true,
            else => false,
        };
    }

    pub fn isComparison(self: Instruction) bool {
        const masked = @as(u32, @intFromEnum(self)) & MASK;
        return switch (@as(Instruction, @enumFromInt(masked))) {
            .compare_equal, .compare_greater, .compare_greater_or_equal, .compare_greater_or_equal_u32, .compare_greater_u32, .compare_less, .compare_less_or_equal, .compare_less_or_equal_u32, .compare_less_u32, .compare_not_equal => true,
            else => false,
        };
    }

    pub fn isTextureQuery(self: Instruction) bool {
        const masked = @as(u32, @intFromEnum(self)) & MASK;
        return switch (@as(Instruction, @enumFromInt(masked))) {
            .lod, .texture_query_samples, .texture_query_size => true,
            else => false,
        };
    }

    pub fn isImage(self: Instruction) bool {
        const masked = @as(u32, @intFromEnum(self)) & MASK;
        return switch (@as(Instruction, @enumFromInt(masked))) {
            .image_atomic, .image_load, .image_store => true,
            else => false,
        };
    }

    pub fn isImageStore(self: Instruction) bool {
        const masked = @as(u32, @intFromEnum(self)) & MASK;
        return switch (@as(Instruction, @enumFromInt(masked))) {
            .image_atomic, .image_store => true,
            else => false,
        };
    }
};

pub const OperandType = enum {
    constant,
    constant_buffer,
    label,
    local_variable,
    register,
    undefined,
};

pub const RegisterType = enum {
    gpr,
    predicate,
    attribute,
    flag,
};

pub const StorageKind = enum {
    none,
    input,
    output,
    constant_buffer,
    storage_buffer,
    local_memory,
    shared_memory,
};

pub const Register = struct {
    index: u32,
    type: RegisterType,
};

pub const Operand = struct {
    type: OperandType,
    value: i32,
    asg_op: ?*Operation,
    use_ops: std.ArrayList(*Operation),

    const CBUF_SLOT_BITS = 5;
    const CBUF_SLOT_LSB = 32 - CBUF_SLOT_BITS;
    const CBUF_SLOT_MASK = (1 << CBUF_SLOT_BITS) - 1;

    pub fn init(allocator: std.mem.Allocator, op_type: OperandType) Operand {
        return .{
            .type = op_type,
            .value = 0,
            .asg_op = null,
            .use_ops = std.ArrayList(*Operation).init(allocator),
        };
    }

    pub fn initWithValue(allocator: std.mem.Allocator, op_type: OperandType, val: i32) Operand {
        return .{
            .type = op_type,
            .value = val,
            .asg_op = null,
            .use_ops = std.ArrayList(*Operation).init(allocator),
        };
    }

    pub fn initRegister(allocator: std.mem.Allocator, reg: Register) Operand {
        return .{
            .type = .register,
            .value = packRegInfo(reg.index, reg.type),
            .asg_op = null,
            .use_ops = std.ArrayList(*Operation).init(allocator),
        };
    }

    pub fn initConstantBuffer(allocator: std.mem.Allocator, slot: u32, offset: u32) Operand {
        return .{
            .type = .constant_buffer,
            .value = packCbufInfo(slot, offset),
            .asg_op = null,
            .use_ops = std.ArrayList(*Operation).init(allocator),
        };
    }

    pub fn deinit(self: *Operand) void {
        self.use_ops.deinit();
    }

    fn packCbufInfo(slot: u32, offset: u32) i32 {
        return @intCast((slot << CBUF_SLOT_LSB) | offset);
    }

    fn packRegInfo(index: u32, reg_type: RegisterType) i32 {
        return @intCast((@as(u32, @intFromEnum(reg_type)) << 24) | index);
    }

    pub fn getCbufSlot(self: Operand) u32 {
        const uval: u32 = @bitCast(self.value);
        return (uval >> CBUF_SLOT_LSB) & CBUF_SLOT_MASK;
    }

    pub fn getCbufOffset(self: Operand) u32 {
        const uval: u32 = @bitCast(self.value);
        return uval & ~@as(u32, CBUF_SLOT_MASK << CBUF_SLOT_LSB);
    }

    pub fn getRegister(self: Operand) Register {
        const uval: u32 = @bitCast(self.value);
        return .{
            .index = uval & 0xffffff,
            .type = @enumFromInt(uval >> 24),
        };
    }

    pub fn asFloat(self: Operand) f32 {
        return @bitCast(self.value);
    }
};

pub const Operation = struct {
    inst: Instruction,
    storage_kind: StorageKind,
    force_precise: bool,
    dests: std.ArrayList(Operand),
    sources: std.ArrayList(Operand),
    index: i32,

    pub fn init(
        allocator: std.mem.Allocator,
        instruction: Instruction,
        idx: i32,
    ) Operation {
        return .{
            .inst = instruction,
            .storage_kind = .none,
            .force_precise = false,
            .dests = std.ArrayList(Operand).init(allocator),
            .sources = std.ArrayList(Operand).init(allocator),
            .index = idx,
        };
    }

    pub fn initWithStorage(
        allocator: std.mem.Allocator,
        instruction: Instruction,
        storage: StorageKind,
        idx: i32,
    ) Operation {
        return .{
            .inst = instruction,
            .storage_kind = storage,
            .force_precise = false,
            .dests = std.ArrayList(Operand).init(allocator),
            .sources = std.ArrayList(Operand).init(allocator),
            .index = idx,
        };
    }

    pub fn deinit(self: *Operation) void {
        for (self.dests.items) |*dest| {
            dest.deinit();
        }
        for (self.sources.items) |*src| {
            src.deinit();
        }
        self.dests.deinit();
        self.sources.deinit();
    }

    pub fn getDest(self: *Operation, idx: usize) ?*Operand {
        if (idx >= self.dests.items.len) return null;
        return &self.dests.items[idx];
    }

    pub fn getSource(self: *Operation, idx: usize) ?*Operand {
        if (idx >= self.sources.items.len) return null;
        return &self.sources.items[idx];
    }

    pub fn addDest(self: *Operation, dest: Operand) !void {
        try self.dests.append(dest);
        if (dest.type == .local_variable) {
            self.dests.items[self.dests.items.len - 1].asg_op = self;
        }
    }

    pub fn addSource(self: *Operation, source: Operand) !void {
        try self.sources.append(source);
        if (source.type == .local_variable) {
            try self.sources.items[self.sources.items.len - 1].use_ops.append(self);
        }
    }

    pub fn setDest(self: *Operation, idx: usize, dest: Operand) void {
        if (idx >= self.dests.items.len) return;

        if (self.dests.items[idx].type == .local_variable) {
            self.dests.items[idx].asg_op = null;
        }

        self.dests.items[idx] = dest;

        if (dest.type == .local_variable) {
            self.dests.items[idx].asg_op = self;
        }
    }

    pub fn setSource(self: *Operation, idx: usize, source: Operand) !void {
        if (idx >= self.sources.items.len) return;

        if (self.sources.items[idx].type == .local_variable) {
            const old_src = &self.sources.items[idx];
            for (old_src.use_ops.items, 0..) |use_op, i| {
                if (use_op == self) {
                    _ = old_src.use_ops.orderedRemove(i);
                    break;
                }
            }
        }

        self.sources.items[idx] = source;

        if (source.type == .local_variable) {
            try self.sources.items[idx].use_ops.append(self);
        }
    }

    pub fn turnIntoCopy(self: *Operation, source: Operand) !void {
        try self.turnInto(.copy, source);
    }

    pub fn turnInto(self: *Operation, new_inst: Instruction, source: Operand) !void {
        self.inst = new_inst;

        for (self.sources.items) |*old_src| {
            if (old_src.type == .local_variable) {
                for (old_src.use_ops.items, 0..) |use_op, i| {
                    if (use_op == self) {
                        _ = old_src.use_ops.orderedRemove(i);
                        break;
                    }
                }
            }
        }

        self.sources.clearRetainingCapacity();
        try self.sources.append(source);

        if (source.type == .local_variable) {
            try self.sources.items[0].use_ops.append(self);
        }
    }
};

pub const BasicBlock = struct {
    index: i32,
    operations: std.DoublyLinkedList(Operation),
    next: ?*BasicBlock,
    branch: ?*BasicBlock,
    predecessors: std.ArrayList(*BasicBlock),
    dominance_frontiers: std.AutoHashMap(*BasicBlock, void),
    immediate_dominator: ?*BasicBlock,

    pub fn init(allocator: std.mem.Allocator, idx: i32) BasicBlock {
        return .{
            .index = idx,
            .operations = .{},
            .next = null,
            .branch = null,
            .predecessors = std.ArrayList(*BasicBlock).init(allocator),
            .dominance_frontiers = std.AutoHashMap(*BasicBlock, void).init(allocator),
            .immediate_dominator = null,
        };
    }

    pub fn deinit(self: *BasicBlock, allocator: std.mem.Allocator) void {
        var it = self.operations.first;
        while (it) |node| {
            const next = node.next;
            node.data.deinit();
            allocator.destroy(node);
            it = next;
        }
        self.predecessors.deinit();
        self.dominance_frontiers.deinit();
    }

    pub fn hasBranch(self: *const BasicBlock) bool {
        return self.branch != null;
    }

    pub fn isReachable(self: *const BasicBlock) bool {
        return self.index == 0 or self.predecessors.items.len > 0;
    }

    pub fn setNext(self: *BasicBlock, new_next: ?*BasicBlock) !void {
        if (self.next) |old_next| {
            for (old_next.predecessors.items, 0..) |pred, i| {
                if (pred == self) {
                    _ = old_next.predecessors.orderedRemove(i);
                    break;
                }
            }
        }

        self.next = new_next;

        if (new_next) |nn| {
            try nn.predecessors.append(self);
        }
    }

    pub fn setBranch(self: *BasicBlock, new_branch: ?*BasicBlock) !void {
        if (self.branch) |old_branch| {
            for (old_branch.predecessors.items, 0..) |pred, i| {
                if (pred == self) {
                    _ = old_branch.predecessors.orderedRemove(i);
                    break;
                }
            }
        }

        self.branch = new_branch;

        if (new_branch) |nb| {
            try nb.predecessors.append(self);
        }
    }

    fn isControlFlowInst(inst: Instruction) bool {
        return switch (inst) {
            .branch, .branch_if_false, .branch_if_true, .discard, .return_inst => true,
            else => false,
        };
    }
};

pub const Function = struct {
    basic_blocks: std.ArrayList(*BasicBlock),
    local_vars: std.ArrayList(Operand),

    pub fn init(allocator: std.mem.Allocator) Function {
        return .{
            .basic_blocks = std.ArrayList(*BasicBlock).init(allocator),
            .local_vars = std.ArrayList(Operand).init(allocator),
        };
    }

    pub fn deinit(self: *Function, allocator: std.mem.Allocator) void {
        for (self.basic_blocks.items) |bb| {
            bb.deinit(allocator);
            allocator.destroy(bb);
        }
        self.basic_blocks.deinit();

        for (self.local_vars.items) |*lv| {
            lv.deinit();
        }
        self.local_vars.deinit();
    }
};
