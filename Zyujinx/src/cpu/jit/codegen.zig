// codegen.zig - Code generation module exports

pub const x86_assembler = @import("codegen/x86_assembler.zig");
pub const register_allocator = @import("codegen/register_allocator.zig");
pub const code_generator = @import("codegen/code_generator.zig");
pub const translation_cache = @import("codegen/translation_cache.zig");

// Re-export commonly used types
pub const X86Assembler = x86_assembler.X86Assembler;
pub const Register = x86_assembler.Register;
pub const XmmRegister = x86_assembler.XmmRegister;
pub const RegisterAllocator = register_allocator.RegisterAllocator;
pub const CodeGenerator = code_generator.CodeGenerator;
pub const CompiledFunction = code_generator.CompiledFunction;
pub const TranslationCache = translation_cache.TranslationCache;
pub const ExecutableFunction = translation_cache.ExecutableFunction;

test {
    @import("std").testing.refAllDecls(@This());
}
