const std = @import("std");
const ir = @import("ir.zig");
const types = @import("types.zig");

pub const GlslGenerator = struct {
    allocator: std.mem.Allocator,
    output: std.ArrayList(u8),
    stage: types.ShaderStage,
    indent_level: u32,

    pub fn init(allocator: std.mem.Allocator, stage: types.ShaderStage) GlslGenerator {
        return .{
            .allocator = allocator,
            .output = std.ArrayList(u8).init(allocator),
            .stage = stage,
            .indent_level = 0,
        };
    }

    pub fn deinit(self: *GlslGenerator) void {
        self.output.deinit();
    }

    pub fn generate(self: *GlslGenerator, function: *ir.Function) ![]const u8 {
        try self.writeHeader();
        try self.writeFunction(function);
        return try self.allocator.dupe(u8, self.output.items);
    }

    fn writeHeader(self: *GlslGenerator) !void {
        try self.output.writer().writeAll("#version 450 core\n\n");

        switch (self.stage) {
            .compute => {
                try self.output.writer().writeAll("layout(local_size_x = 1, local_size_y = 1, local_size_z = 1) in;\n\n");
            },
            .vertex => {
                try self.output.writer().writeAll("// Vertex shader\n\n");
            },
            .fragment => {
                try self.output.writer().writeAll("// Fragment shader\n\n");
                try self.output.writer().writeAll("layout(location = 0) out vec4 FragColor;\n\n");
            },
            .geometry => {
                try self.output.writer().writeAll("// Geometry shader\n\n");
            },
            .tessellation_control => {
                try self.output.writer().writeAll("// Tessellation control shader\n\n");
            },
            .tessellation_evaluation => {
                try self.output.writer().writeAll("// Tessellation evaluation shader\n\n");
            },
        }
    }

    fn writeFunction(self: *GlslGenerator, function: *ir.Function) !void {
        try self.output.writer().writeAll("void main() {\n");
        self.indent_level += 1;

        for (function.basic_blocks.items) |bb| {
            try self.writeBasicBlock(bb);
        }

        self.indent_level -= 1;
        try self.output.writer().writeAll("}\n");
    }

    fn writeBasicBlock(self: *GlslGenerator, bb: *ir.BasicBlock) !void {
        var it = bb.operations.first;
        while (it) |node| : (it = node.next) {
            try self.writeOperation(&node.data);
        }
    }

    fn writeOperation(self: *GlslGenerator, op: *ir.Operation) !void {
        try self.writeIndent();

        switch (op.inst) {
            .add => try self.writeBinaryOp(op, "+"),
            .subtract => try self.writeBinaryOp(op, "-"),
            .multiply => try self.writeBinaryOp(op, "*"),
            .divide => try self.writeBinaryOp(op, "/"),
            .modulo => try self.writeBinaryOp(op, "%"),
            .bitwise_and => try self.writeBinaryOp(op, "&"),
            .bitwise_or => try self.writeBinaryOp(op, "|"),
            .bitwise_exclusive_or => try self.writeBinaryOp(op, "^"),
            .shift_left => try self.writeBinaryOp(op, "<<"),
            .shift_right_u32, .shift_right_s32 => try self.writeBinaryOp(op, ">>"),
            .compare_equal => try self.writeBinaryOp(op, "=="),
            .compare_not_equal => try self.writeBinaryOp(op, "!="),
            .compare_less => try self.writeBinaryOp(op, "<"),
            .compare_less_or_equal => try self.writeBinaryOp(op, "<="),
            .compare_greater => try self.writeBinaryOp(op, ">"),
            .compare_greater_or_equal => try self.writeBinaryOp(op, ">="),
            .logical_and => try self.writeBinaryOp(op, "&&"),
            .logical_or => try self.writeBinaryOp(op, "||"),
            .copy => try self.writeCopy(op),
            .return_inst => try self.output.writer().writeAll("return;\n"),
            .discard => try self.output.writer().writeAll("discard;\n"),
            .sine => try self.writeUnaryFunc(op, "sin"),
            .cosine => try self.writeUnaryFunc(op, "cos"),
            .square_root => try self.writeUnaryFunc(op, "sqrt"),
            .absolute => try self.writeUnaryFunc(op, "abs"),
            .floor => try self.writeUnaryFunc(op, "floor"),
            .ceiling => try self.writeUnaryFunc(op, "ceil"),
            .round => try self.writeUnaryFunc(op, "round"),
            .truncate => try self.writeUnaryFunc(op, "trunc"),
            .negate => try self.writeUnaryOp(op, "-"),
            .bitwise_not => try self.writeUnaryOp(op, "~"),
            .logical_not => try self.writeUnaryOp(op, "!"),
            else => {
                try self.output.writer().print("// Unimplemented instruction: {s}\n", .{@tagName(op.inst)});
            },
        }
    }

    fn writeBinaryOp(self: *GlslGenerator, op: *ir.Operation, operator: []const u8) !void {
        if (op.getDest(0)) |dest| {
            try self.writeOperand(dest);
            try self.output.writer().writeAll(" = ");
        }

        if (op.getSource(0)) |src0| {
            try self.writeOperand(src0);
        }

        try self.output.writer().print(" {s} ", .{operator});

        if (op.getSource(1)) |src1| {
            try self.writeOperand(src1);
        }

        try self.output.writer().writeAll(";\n");
    }

    fn writeUnaryOp(self: *GlslGenerator, op: *ir.Operation, operator: []const u8) !void {
        if (op.getDest(0)) |dest| {
            try self.writeOperand(dest);
            try self.output.writer().writeAll(" = ");
        }

        try self.output.writer().writeAll(operator);

        if (op.getSource(0)) |src| {
            try self.writeOperand(src);
        }

        try self.output.writer().writeAll(";\n");
    }

    fn writeUnaryFunc(self: *GlslGenerator, op: *ir.Operation, func: []const u8) !void {
        if (op.getDest(0)) |dest| {
            try self.writeOperand(dest);
            try self.output.writer().writeAll(" = ");
        }

        try self.output.writer().print("{s}(", .{func});

        if (op.getSource(0)) |src| {
            try self.writeOperand(src);
        }

        try self.output.writer().writeAll(");\n");
    }

    fn writeCopy(self: *GlslGenerator, op: *ir.Operation) !void {
        if (op.getDest(0)) |dest| {
            try self.writeOperand(dest);
            try self.output.writer().writeAll(" = ");
        }

        if (op.getSource(0)) |src| {
            try self.writeOperand(src);
        }

        try self.output.writer().writeAll(";\n");
    }

    fn writeOperand(self: *GlslGenerator, operand: *ir.Operand) !void {
        switch (operand.type) {
            .constant => {
                try self.output.writer().print("{d}", .{operand.value});
            },
            .local_variable => {
                try self.output.writer().print("temp_{d}", .{operand.value});
            },
            .register => {
                const reg = operand.getRegister();
                switch (reg.type) {
                    .gpr => try self.output.writer().print("r{d}", .{reg.index}),
                    .predicate => try self.output.writer().print("p{d}", .{reg.index}),
                    .attribute => try self.output.writer().print("attr_{d}", .{reg.index}),
                    .flag => try self.output.writer().print("flag_{d}", .{reg.index}),
                }
            },
            .constant_buffer => {
                const slot = operand.getCbufSlot();
                const offset = operand.getCbufOffset();
                try self.output.writer().print("cbuf{d}[{d}]", .{ slot, offset });
            },
            .label => {
                try self.output.writer().print("label_{d}", .{operand.value});
            },
            .undefined => {
                try self.output.writer().writeAll("undefined");
            },
        }
    }

    fn writeIndent(self: *GlslGenerator) !void {
        var i: u32 = 0;
        while (i < self.indent_level) : (i += 1) {
            try self.output.writer().writeAll("    ");
        }
    }
};
