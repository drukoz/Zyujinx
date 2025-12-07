// Shader Intermediate Representation - Instruction Set
// Based on Ryujinx.Graphics.Shader.IntermediateRepresentation

const std = @import("std");

/// IR instruction opcodes
pub const Instruction = enum(u16) {
    // Arithmetic
    Absolute,
    Add,
    AtomicAdd,
    AtomicAnd,
    AtomicCompareAndSwap,
    AtomicMinS32,
    AtomicMinU32,
    AtomicMaxS32,
    AtomicMaxU32,
    AtomicOr,
    AtomicSwap,
    AtomicXor,

    // Ballot and voting
    Ballot,
    Barrier,

    // Bit operations
    BitCount,
    BitfieldExtractS32,
    BitfieldExtractU32,
    BitfieldInsert,
    BitfieldReverse,
    BitwiseAnd,
    BitwiseExclusiveOr,
    BitwiseNot,
    BitwiseOr,

    // Control flow
    Branch,
    BranchIfFalse,
    BranchIfTrue,
    Call,

    // Math operations
    Ceiling,
    Clamp,
    ClampU32,
    Comment,

    // Comparisons
    CompareEqual,
    CompareGreater,
    CompareGreaterOrEqual,
    CompareGreaterOrEqualU32,
    CompareGreaterU32,
    CompareLess,
    CompareLessOrEqual,
    CompareLessOrEqualU32,
    CompareLessU32,
    CompareNotEqual,

    ConditionalSelect,

    // Type conversions
    ConvertFP32ToFP64,
    ConvertFP64ToFP32,
    ConvertFP32ToS32,
    ConvertFP32ToU32,
    ConvertFP64ToS32,
    ConvertFP64ToU32,
    ConvertS32ToFP32,
    ConvertS32ToFP64,
    ConvertU32ToFP32,
    ConvertU32ToFP64,

    Copy,
    Cosine,

    // Derivatives
    Ddx,
    Ddy,

    Discard,
    Divide,

    // Geometry shader
    EmitVertex,
    EndPrimitive,

    ExponentB2,

    // Fragment shader interlock
    FSIBegin,
    FSIEnd,

    // Bit manipulation
    FindLSB,
    FindMSBS32,
    FindMSBU32,

    Floor,
    FusedMultiplyAdd,

    GroupMemoryBarrier,

    // Image operations
    ImageLoad,
    ImageStore,
    ImageAtomic,

    IsNan,

    // Memory operations
    Load,
    Lod,

    LogarithmB2,

    // Logical operations
    LogicalAnd,
    LogicalExclusiveOr,
    LogicalNot,
    LogicalOr,

    // Loop control
    LoopBreak,
    LoopContinue,

    MarkLabel,

    Maximum,
    MaximumU32,
    MemoryBarrier,
    Minimum,
    MinimumU32,
    Modulo,
    Multiply,
    MultiplyHighS32,
    MultiplyHighU32,

    Negate,

    // Packing
    PackDouble2x32,
    PackHalf2x16,

    ReciprocalSquareRoot,
    Return,
    Round,

    // Shifts
    ShiftLeft,
    ShiftRightS32,
    ShiftRightU32,

    // Shuffle operations
    Shuffle,
    ShuffleDown,
    ShuffleUp,
    ShuffleXor,

    Sine,
    SquareRoot,

    Store,
    Subtract,
    SwizzleAdd,

    // Texture operations
    TextureSample,
    TextureQuerySamples,
    TextureQuerySize,

    Truncate,

    // Unpacking
    UnpackDouble2x32,
    UnpackHalf2x16,

    VectorExtract,

    // Voting operations
    VoteAll,
    VoteAllEqual,
    VoteAny,

    _Count,

    pub fn isAtomic(self: Instruction) bool {
        return switch (self) {
            .AtomicAdd, .AtomicAnd, .AtomicCompareAndSwap, .AtomicMaxS32, .AtomicMaxU32, .AtomicMinS32, .AtomicMinU32, .AtomicOr, .AtomicSwap, .AtomicXor => true,
            else => false,
        };
    }

    pub fn isComparison(self: Instruction) bool {
        return switch (self) {
            .CompareEqual, .CompareGreater, .CompareGreaterOrEqual, .CompareGreaterOrEqualU32, .CompareGreaterU32, .CompareLess, .CompareLessOrEqual, .CompareLessOrEqualU32, .CompareLessU32, .CompareNotEqual => true,
            else => false,
        };
    }

    pub fn isTextureQuery(self: Instruction) bool {
        return switch (self) {
            .Lod, .TextureQuerySamples, .TextureQuerySize => true,
            else => false,
        };
    }

    pub fn isImage(self: Instruction) bool {
        return switch (self) {
            .ImageAtomic, .ImageLoad, .ImageStore => true,
            else => false,
        };
    }

    pub fn isImageStore(self: Instruction) bool {
        return switch (self) {
            .ImageAtomic, .ImageStore => true,
            else => false,
        };
    }
};

/// Operand type
pub const OperandType = enum(u8) {
    Argument,
    Attribute,
    AttributePerPatch,
    Constant,
    ConstantBuffer,
    Label,
    LocalVariable,
    Register,
    Undefined,
};

/// Operand value
pub const Operand = struct {
    type: OperandType,
    value: u32,

    pub fn init(op_type: OperandType, val: u32) Operand {
        return .{ .type = op_type, .value = val };
    }

    pub fn initUndef() Operand {
        return .{ .type = .Undefined, .value = 0 };
    }

    pub fn initConstant(val: u32) Operand {
        return .{ .type = .Constant, .value = val };
    }

    pub fn initRegister(index: u32) Operand {
        return .{ .type = .Register, .value = index };
    }

    pub fn initLabel(block: u32) Operand {
        return .{ .type = .Label, .value = block };
    }
};

/// IR Operation node
pub const Operation = struct {
    const MAX_SOURCES = 4;

    inst: Instruction,
    dest: Operand,
    sources: [MAX_SOURCES]Operand,
    source_count: u8,

    pub fn init(inst: Instruction) Operation {
        return .{
            .inst = inst,
            .dest = Operand.initUndef(),
            .sources = [_]Operand{Operand.initUndef()} ** MAX_SOURCES,
            .source_count = 0,
        };
    }

    pub fn initWithDest(inst: Instruction, dest: Operand) Operation {
        var op = init(inst);
        op.dest = dest;
        return op;
    }

    pub fn setSource(self: *Operation, index: u8, source: Operand) void {
        std.debug.assert(index < MAX_SOURCES);
        self.sources[index] = source;
        if (index >= self.source_count) {
            self.source_count = index + 1;
        }
    }

    pub fn getSource(self: Operation, index: u8) Operand {
        std.debug.assert(index < self.source_count);
        return self.sources[index];
    }
};

/// Basic block in SSA form
pub const BasicBlock = struct {
    const Self = @This();

    allocator: std.mem.Allocator,
    index: u32,
    operations: std.ArrayList(Operation),
    successors: std.ArrayList(u32),
    predecessors: std.ArrayList(u32),

    pub fn init(allocator: std.mem.Allocator, index: u32) !*Self {
        var self = try allocator.create(Self);
        self.allocator = allocator;
        self.index = index;
        self.operations = std.ArrayList(Operation).init(allocator);
        self.successors = std.ArrayList(u32).init(allocator);
        self.predecessors = std.ArrayList(u32).init(allocator);
        return self;
    }

    pub fn deinit(self: *Self) void {
        self.operations.deinit();
        self.successors.deinit();
        self.predecessors.deinit();
        self.allocator.destroy(self);
    }

    pub fn addOperation(self: *Self, op: Operation) !void {
        try self.operations.append(op);
    }

    pub fn addSuccessor(self: *Self, successor: u32) !void {
        try self.successors.append(successor);
    }

    pub fn addPredecessor(self: *Self, predecessor: u32) !void {
        try self.predecessors.append(predecessor);
    }
};

/// IR Function
pub const Function = struct {
    const Self = @This();

    allocator: std.mem.Allocator,
    blocks: std.ArrayList(*BasicBlock),
    next_register: u32,

    pub fn init(allocator: std.mem.Allocator) !*Self {
        var self = try allocator.create(Self);
        self.allocator = allocator;
        self.blocks = std.ArrayList(*BasicBlock).init(allocator);
        self.next_register = 0;
        return self;
    }

    pub fn deinit(self: *Self) void {
        for (self.blocks.items) |block| {
            block.deinit();
        }
        self.blocks.deinit();
        self.allocator.destroy(self);
    }

    pub fn createBlock(self: *Self) !*BasicBlock {
        const index = @as(u32, @intCast(self.blocks.items.len));
        const block = try BasicBlock.init(self.allocator, index);
        try self.blocks.append(block);
        return block;
    }

    pub fn allocateRegister(self: *Self) u32 {
        const reg = self.next_register;
        self.next_register += 1;
        return reg;
    }
};

/// Shader stage
pub const ShaderStage = enum(u8) {
    Vertex,
    TessellationControl,
    TessellationEvaluation,
    Geometry,
    Fragment,
    Compute,
};

/// Input/Output attribute
pub const IoVariable = enum(u16) {
    Position,
    PointSize,
    ClipDistance,
    CullDistance,
    VertexId,
    InstanceId,
    FrontFacing,
    FragCoord,
    PointCoord,
    TessCoordX,
    TessCoordY,
    InstanceIndex,
    VertexIndex,
    FragDepth,
    SampleId,
    SampleMask,
    GlobalInvocationId,
    LocalInvocationId,
    LocalInvocationIndex,
    WorkgroupId,

    // User attributes
    UserAttr0,
    UserAttr1,
    UserAttr2,
    UserAttr3,
    UserAttr4,
    UserAttr5,
    UserAttr6,
    UserAttr7,
    UserAttr8,
    UserAttr9,
    UserAttr10,
    UserAttr11,
    UserAttr12,
    UserAttr13,
    UserAttr14,
    UserAttr15,
};

// Tests
test "Instruction classification" {
    const testing = std.testing;

    try testing.expect(Instruction.AtomicAdd.isAtomic());
    try testing.expect(!Instruction.Add.isAtomic());

    try testing.expect(Instruction.CompareEqual.isComparison());
    try testing.expect(!Instruction.Add.isComparison());

    try testing.expect(Instruction.TextureQuerySize.isTextureQuery());
    try testing.expect(!Instruction.TextureSample.isTextureQuery());

    try testing.expect(Instruction.ImageLoad.isImage());
    try testing.expect(!Instruction.Load.isImage());
}

test "Operation creation" {
    const op = Operation.init(.Add);
    var mutable_op = op;
    mutable_op.dest = Operand.initRegister(0);
    mutable_op.setSource(0, Operand.initRegister(1));
    mutable_op.setSource(1, Operand.initRegister(2));

    const testing = std.testing;
    try testing.expectEqual(@as(u8, 2), mutable_op.source_count);
    try testing.expectEqual(Instruction.Add, mutable_op.inst);
}

test "BasicBlock management" {
    const testing = std.testing;
    const allocator = testing.allocator;

    var block = try BasicBlock.init(allocator, 0);
    defer block.deinit();

    const op = Operation.init(.Add);
    try block.addOperation(op);

    try block.addSuccessor(1);
    try block.addPredecessor(2);

    try testing.expectEqual(@as(usize, 1), block.operations.items.len);
    try testing.expectEqual(@as(usize, 1), block.successors.items.len);
    try testing.expectEqual(@as(usize, 1), block.predecessors.items.len);
}

test "Function with blocks" {
    const testing = std.testing;
    const allocator = testing.allocator;

    var func = try Function.init(allocator);
    defer func.deinit();

    const block1 = try func.createBlock();
    const block2 = try func.createBlock();

    try testing.expectEqual(@as(usize, 2), func.blocks.items.len);
    try testing.expectEqual(@as(u32, 0), block1.index);
    try testing.expectEqual(@as(u32, 1), block2.index);

    const reg0 = func.allocateRegister();
    const reg1 = func.allocateRegister();

    try testing.expectEqual(@as(u32, 0), reg0);
    try testing.expectEqual(@as(u32, 1), reg1);
}
