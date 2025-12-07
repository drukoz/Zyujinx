//! CPU emulation module (ARMeilleure equivalent)
//! Contains ARM64/ARM32 JIT compiler and interpreter for CPU state management

const std = @import("std");

// Interpreter (used on ARM64 hosts)
pub const interpreter = @import("interpreter.zig");
pub const Interpreter = interpreter.Interpreter;

// Core instruction decoding
pub const decoder = @import("jit/decoder.zig");
pub const OpCode = decoder.OpCode;
pub const Decoder = decoder.Decoder;

// Intermediate representation
pub const ir = @import("jit/ir.zig");
pub const Instruction = ir.Instruction;
pub const BasicBlock = ir.BasicBlock;
pub const Operand = ir.Operand;

// Translation infrastructure
pub const translator = @import("jit/translator.zig");
pub const Translator = translator.Translator;

// Code generation (backend)
pub const codegen = @import("jit/codegen.zig");
pub const CodeGenerator = codegen.CodeGenerator;
pub const TranslationCache = codegen.TranslationCache;

// CPU state and registers
pub const state = @import("jit/state.zig");
pub const CpuState = state.CpuContext;
pub const ExecutionMode = state.ExecutionMode;
pub const RegisterSize = state.RegisterSize;
pub const ConditionCode = state.ConditionCode;

// Execution context and exception handling
pub const execution_context = @import("execution_context.zig");
pub const ExecutionContext = execution_context.ExecutionContext;
pub const ExceptionCallbacks = execution_context.ExceptionCallbacks;
pub const ExceptionCallback = execution_context.ExceptionCallback;
pub const ExceptionCallbackNoArgs = execution_context.ExceptionCallbackNoArgs;

// CPU context interface
pub const cpu_context = @import("cpu_context.zig");
pub const CpuContext = cpu_context.CpuContext;
pub const DiskCacheLoadState = cpu_context.DiskCacheLoadState;
pub const MemoryInterface = cpu_context.MemoryInterface;

// Tick source and timers
pub const tick_source = @import("tick_source.zig");
pub const TickSource = tick_source.TickSource;
pub const CpuTimer = tick_source.CpuTimer;
pub const Counter = tick_source.Counter;

// Thread management
pub const thread_manager = @import("thread_manager.zig");
pub const ThreadManager = thread_manager.ThreadManager;
pub const CpuThread = thread_manager.CpuThread;
pub const ThreadState = thread_manager.ThreadState;

// Profiling
pub const profiler = @import("profiler.zig");
pub const CpuProfiler = profiler.CpuProfiler;
pub const PerformanceCounter = profiler.PerformanceCounter;
pub const CounterType = profiler.CounterType;
pub const BlockProfile = profiler.BlockProfile;

// Debugging
pub const debugger = @import("debugger.zig");
pub const CpuDebugger = debugger.CpuDebugger;
pub const Breakpoint = debugger.Breakpoint;
pub const Watchpoint = debugger.Watchpoint;
pub const BreakpointType = debugger.BreakpointType;
pub const BreakpointCondition = debugger.BreakpointCondition;

test "cpu module" {
    _ = @import("interpreter.zig");
    _ = @import("jit/decoder.zig");
    _ = @import("jit/ir.zig");
    _ = @import("jit/state.zig");
    _ = @import("jit/translator.zig");
    _ = @import("jit/codegen.zig");
    _ = @import("execution_context.zig");
    _ = @import("cpu_context.zig");
    _ = @import("tick_source.zig");
    _ = @import("thread_manager.zig");
    _ = @import("profiler.zig");
    _ = @import("debugger.zig");
}
