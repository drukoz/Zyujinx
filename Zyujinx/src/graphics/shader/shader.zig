// Shader Module - Main Export
// Shader translation and intermediate representation

pub const ir = @import("ir/instruction.zig");

// Re-export commonly used types
pub const Instruction = ir.Instruction;
pub const Operand = ir.Operand;
pub const OperandType = ir.OperandType;
pub const Operation = ir.Operation;
pub const BasicBlock = ir.BasicBlock;
pub const Function = ir.Function;
pub const ShaderStage = ir.ShaderStage;
pub const IoVariable = ir.IoVariable;
