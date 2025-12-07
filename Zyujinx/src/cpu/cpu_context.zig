//! CPU context interface for managing execution contexts and code cache
//! Equivalent to ICpuContext in Ryujinx.Cpu

const std = @import("std");
const builtin = @import("builtin");
const ExecutionContext = @import("execution_context.zig").ExecutionContext;
const ExceptionCallbacks = @import("execution_context.zig").ExceptionCallbacks;
const Translator = @import("jit/translator.zig").Translator;
const TranslationCache = @import("jit/codegen/translation_cache.zig").TranslationCache;
const CompiledFunction = @import("jit/codegen/code_generator.zig").CompiledFunction;
const Interpreter = @import("interpreter.zig").Interpreter;

/// Disk cache load state for tracking PPTC (Profiled Persistent Translation Cache)
pub const DiskCacheLoadState = struct {
    enabled: bool,
    title_id: []const u8,
    version: []const u8,
    cache_selector: []const u8,
    loaded: bool = false,

    pub fn init(title_id: []const u8, version: []const u8, enabled: bool, cache_selector: []const u8) DiskCacheLoadState {
        return .{
            .enabled = enabled,
            .title_id = title_id,
            .version = version,
            .cache_selector = cache_selector,
        };
    }
};

/// Minimal memory interface for instruction fetching and data access
pub const MemoryInterface = struct {
    ptr: *anyopaque,
    readFn: *const fn (ptr: *anyopaque, address: u64, buffer: []u8) anyerror!usize,
    writeFn: *const fn (ptr: *anyopaque, address: u64, buffer: []const u8) anyerror!void,

    pub fn read(self: MemoryInterface, address: u64, buffer: []u8) !usize {
        return self.readFn(self.ptr, address, buffer);
    }

    pub fn write(self: MemoryInterface, address: u64, buffer: []const u8) !void {
        return self.writeFn(self.ptr, address, buffer);
    }
};

/// CPU context manages execution contexts and JIT translation
pub const CpuContext = struct {
    allocator: std.mem.Allocator,

    /// JIT translator (only used on x86-64)
    translator: ?*Translator,

    /// Translation cache (only used on x86-64)
    cache: ?*TranslationCache,

    /// Interpreter (used on ARM64 hosts or when JIT disabled)
    interpreter: ?*Interpreter,

    /// Memory interface for instruction fetching
    memory: ?MemoryInterface,

    /// Whether to use JIT (only available on x86-64)
    use_jit: bool,

    const Self = @This();

    /// Initialize CPU context
    pub fn init(allocator: std.mem.Allocator) !*Self {
        const ctx = try allocator.create(Self);
        errdefer allocator.destroy(ctx);

        // Determine if we can use JIT (only on x86-64 hosts)
        const use_jit = builtin.cpu.arch == .x86_64;

        if (use_jit) {
            std.debug.print("[CPU] Using JIT compiler (x86-64)\n", .{});

            const translator = try allocator.create(Translator);
            translator.* = Translator.init(allocator, .aarch64);
            errdefer allocator.destroy(translator);

            const cache = try allocator.create(TranslationCache);
            cache.* = TranslationCache.init(allocator);
            errdefer {
                allocator.destroy(cache);
                allocator.destroy(translator);
            }

            ctx.* = .{
                .allocator = allocator,
                .translator = translator,
                .cache = cache,
                .interpreter = null,
                .memory = null,
                .use_jit = true,
            };
        } else {
            std.debug.print("[CPU] Using interpreter mode (ARM64 host - JIT not available)\n", .{});

            const interpreter = try allocator.create(Interpreter);
            interpreter.* = Interpreter.init(allocator);
            errdefer allocator.destroy(interpreter);

            ctx.* = .{
                .allocator = allocator,
                .translator = null,
                .cache = null,
                .interpreter = interpreter,
                .memory = null,
                .use_jit = false,
            };
        }

        return ctx;
    }

    /// Set memory interface for instruction fetching
    pub fn setMemory(self: *Self, memory: MemoryInterface) void {
        self.memory = memory;
        if (self.interpreter) |interp| {
            interp.setMemory(.{
                .ptr = memory.ptr,
                .readFn = memory.readFn,
                .writeFn = memory.writeFn,
            });
        }
    }

    /// Cleanup CPU context
    pub fn deinit(self: *Self) void {
        if (self.cache) |cache| {
            cache.deinit();
            self.allocator.destroy(cache);
        }
        if (self.translator) |translator| {
            self.allocator.destroy(translator);
        }
        if (self.interpreter) |interpreter| {
            interpreter.deinit();
            self.allocator.destroy(interpreter);
        }
        self.allocator.destroy(self);
    }

    /// Create a new execution context for a thread
    pub fn createExecutionContext(self: *Self, callbacks: ExceptionCallbacks) !*ExecutionContext {
        return try ExecutionContext.init(self.allocator, callbacks);
    }

    /// Execute code starting at the specified address
    pub fn execute(self: *Self, context: *ExecutionContext, address: u64) !void {
        context.beginExecution();
        context.setPc(address);

        // Use interpreter on ARM64, JIT on x86-64
        if (self.use_jit) {
            try self.executeJit(context);
        } else {
            try self.executeInterpreter(context);
        }
    }

    /// Execute using interpreter (used on ARM64 hosts)
    fn executeInterpreter(self: *Self, context: *ExecutionContext) !void {
        const interpreter = self.interpreter orelse return error.NoInterpreter;

        // Execute a reasonable batch of instructions per call (50k)
        // This allows runFrame() to make progress without hanging
        const instructions_per_batch: usize = 50_000;
        var step_count: usize = 0;
        var pc_history: [4]u64 = .{0} ** 4;
        var pc_history_idx: usize = 0;

        const start_pc = context.getPc();

        // Log first execution
        if (start_pc != 0) {
            std.log.info("[CPU] Starting interpreter batch at PC=0x{X}", .{start_pc});
        }

        while (context.isRunning() and step_count < instructions_per_batch) {
            const current_pc = context.getPc();

            // Detect short loops (PC cycles through 2-4 addresses repeatedly)
            pc_history[pc_history_idx] = current_pc;
            pc_history_idx = (pc_history_idx + 1) % 4;

            // Check for interrupts periodically
            if (step_count % 100 == 0 and context.isInterruptRequested()) {
                context.handleInterrupt();
                if (context.isDebugStepRequested()) {
                    context.handleStep();
                }
                if (!context.isRunning()) break;
            }

            // Log periodic progress
            if (step_count % 10000 == 0 and step_count > 0) {
                std.log.debug("[CPU] Executed {} instructions, current PC=0x{X}", .{ step_count, current_pc });
            }

            // Execute one instruction
            try interpreter.step(context);
            step_count += 1;
        }

        if (step_count > 0) {
            const end_pc = context.getPc();
            std.log.info("[CPU] Completed batch: {} instructions (0x{X} -> 0x{X})", .{ step_count, start_pc, end_pc });
        }
    }

    /// Execute using JIT (only on x86-64)
    fn executeJit(self: *Self, context: *ExecutionContext) !void {
        const cache = self.cache orelse return error.NoJitCache;

        // Main execution loop
        while (context.isRunning()) {
            const pc = context.getPc();

            std.debug.print("[CPU] PC=0x{X}\n", .{pc});

            // Check for interrupts
            if (context.isInterruptRequested()) {
                context.handleInterrupt();
                if (context.isDebugStepRequested()) {
                    context.handleStep();
                }
                if (!context.isRunning()) break;
            }

            // Look up or translate code block
            const block_fn = cache.lookup(pc) orelse blk: {
                // Translate new block - needs memory access
                const new_block = try self.translateBlock(pc);
                try cache.insert(pc, new_block);
                break :blk cache.lookup(pc) orelse return error.CacheInsertFailed;
            };

            // Execute translated block
            // The block function receives the CPU state pointer
            const cpu_state_ptr: *anyopaque = @ptrCast(&context.cpu_state);
            block_fn(cpu_state_ptr);

            // Check if PC was updated by the block (e.g., by a branch instruction)
            const new_pc = context.getPc();
            if (new_pc == pc) {
                // PC wasn't updated by the compiled code - this is a fall-through case
                // Advance PC by one instruction (4 bytes for ARM64)
                // The compiled block may contain multiple instructions, but we advance
                // one at a time to allow for proper interrupt handling between instructions
                context.setPc(pc + 4);
            }
            // If PC was updated (new_pc != pc), the compiled code handled it (branch/jump)
            // and we continue from the new PC in the next iteration
        }
    }

    /// Translate a block of code at the given address (JIT only)
    fn translateBlock(self: *Self, address: u64) !CompiledFunction {
        const translator = self.translator orelse return error.NoTranslator;

        // Read instructions from memory
        const max_block_size = 256; // Maximum number of instructions per block
        const max_bytes = max_block_size * 4; // ARM instructions are 4 bytes

        var instruction_buffer = try self.allocator.alloc(u8, max_bytes);
        defer self.allocator.free(instruction_buffer);

        // Fetch instructions from memory
        const bytes_read = if (self.memory) |mem|
            try mem.read(address, instruction_buffer)
        else
            return error.NoMemoryInterface;

        if (bytes_read == 0) {
            return error.InvalidAddress;
        }

        // Translate the block using the translator
        var cfg = try translator.translateBlock(
            address,
            instruction_buffer[0..bytes_read],
            max_block_size,
        );
        defer cfg.deinit();

        // Generate native code from IR
        var codegen = @import("jit/codegen/code_generator.zig").CodeGenerator.init(self.allocator);
        defer codegen.deinit();

        const compiled = try codegen.generate(&cfg);
        return compiled;
    }

    /// Invalidate instruction cache for a memory region
    pub fn invalidateCacheRegion(self: *Self, address: u64, size: u64) void {
        if (self.cache) |cache| {
            cache.invalidateRange(address, address + size);
        }
    }

    /// Load cached code from disk (PPTC)
    pub fn loadDiskCache(
        self: *Self,
        title_id: []const u8,
        version: []const u8,
        enabled: bool,
        cache_selector: []const u8,
    ) DiskCacheLoadState {
        var state = DiskCacheLoadState.init(title_id, version, enabled, cache_selector);

        if (!enabled) {
            return state;
        }

        // Construct cache file path: <cache_dir>/<title_id>_<version>_<cache_selector>.pptc
        const cache_dir = "cache/pptc";
        const cache_filename = std.fmt.allocPrint(
            self.allocator,
            "{s}/{s}_{s}_{s}.pptc",
            .{ cache_dir, title_id, version, cache_selector },
        ) catch |err| {
            std.debug.print("Failed to construct cache filename: {}", .{err});
            return state;
        };
        defer self.allocator.free(cache_filename);

        // Try to open cache file
        const cache_file = std.fs.cwd().openFile(cache_filename, .{}) catch |err| {
            // Cache file doesn't exist or can't be opened - this is normal for first run
            if (err != error.FileNotFound) {
                std.debug.print("Failed to open cache file: {}", .{err});
            }
            return state;
        };
        defer cache_file.close();

        // Read and validate cache header
        const magic = cache_file.reader().readInt(u32, .little) catch |err| {
            std.debug.print("Failed to read cache magic: {}", .{err});
            return state;
        };

        const expected_magic = 0x43545050; // 'PPTC' in little-endian
        if (magic != expected_magic) {
            std.debug.print("Invalid cache magic: 0x{X}, expected 0x{X}", .{ magic, expected_magic });
            return state;
        }

        // Read version
        const cache_version = cache_file.reader().readInt(u32, .little) catch |err| {
            std.debug.print("Failed to read cache version: {}", .{err});
            return state;
        };

        // Check version compatibility (current version is 1)
        if (cache_version != 1) {
            std.debug.print("Incompatible cache version: {}, expected 1", .{cache_version});
            return state;
        }

        // Read number of cached entries
        const entry_count = cache_file.reader().readInt(u64, .little) catch |err| {
            std.debug.print("Failed to read entry count: {}", .{err});
            return state;
        };

        // Load cached translations into the cache
        var loaded_count: u64 = 0;
        var i: u64 = 0;
        while (i < entry_count) : (i += 1) {
            // Read entry address
            const address = cache_file.reader().readInt(u64, .little) catch |err| {
                std.debug.print("Failed to read entry address: {}", .{err});
                break;
            };

            // Read entry size
            const size = cache_file.reader().readInt(u64, .little) catch |err| {
                std.debug.print("Failed to read entry size: {}", .{err});
                break;
            };

            // Read compiled code
            const code_buffer = self.allocator.alloc(u8, size) catch |err| {
                std.debug.print("Failed to allocate code buffer: {}", .{err});
                break;
            };

            const bytes_read = cache_file.reader().readAll(code_buffer) catch |err| {
                self.allocator.free(code_buffer);
                std.debug.print("Failed to read code buffer: {}", .{err});
                break;
            };

            if (bytes_read != size) {
                self.allocator.free(code_buffer);
                std.debug.print("Incomplete read: {} bytes, expected {}", .{ bytes_read, size });
                break;
            }

            // Convert loaded code buffer into a CompiledFunction and insert into cache
            // This requires wrapping the raw machine code in a CompiledFunction structure
            const compiled_fn = CompiledFunction{
                .code = code_buffer,
                .entry_point = 0, // Entry point is at the start of the buffer
                .stack_size = 256, // Default stack size for cached functions
                .guest_size = 4, // Default to single instruction (4 bytes)
            };

            // Insert into cache (the cache will take ownership of the code buffer)
            const cache = self.cache orelse {
                self.allocator.free(code_buffer);
                std.debug.print("No cache available", .{});
                continue;
            };

            cache.insert(address, compiled_fn) catch |err| {
                self.allocator.free(code_buffer);
                std.debug.print("Failed to insert cached translation at 0x{X}: {}", .{ address, err });
                continue;
            };

            loaded_count += 1;
        }

        state.loaded = loaded_count > 0;
        std.debug.print("Loaded {} cached translations from disk", .{loaded_count});
        return state;
    }

    /// Prepare code range for execution
    /// This hints to the JIT that code in this range may be executed
    pub fn prepareCodeRange(self: *Self, address: u64, size: u64) void {
        const cache = self.cache orelse return;

        // Calculate the range of code blocks to prepare
        const block_size = 0x1000; // 4KB blocks (typical instruction cache line size)
        const start_block = address & ~(block_size - 1); // Align to block boundary
        const end_address = address + size;
        const end_block = (end_address + block_size - 1) & ~(block_size - 1);

        // Iterate through blocks in the range
        var current_block = start_block;
        while (current_block < end_block) : (current_block += block_size) {
            // Check if this block is already translated
            if (cache.lookup(current_block)) |_| {
                // Already cached, skip
                continue;
            }

            // Pre-translate the block at this address
            // This is a hint, so we don't fail if translation fails
            const block_fn = self.translateBlock(current_block) catch |err| {
                // Translation failed - this is okay, it might not be valid code yet
                // or memory might not be mapped yet
                if (err != error.InvalidAddress and err != error.InvalidInstruction and err != error.NoMemoryInterface) {
                    std.debug.print("Failed to pre-translate block at 0x{X}: {}", .{ current_block, err });
                }
                continue;
            };

            // Insert the pre-translated block into the cache
            cache.insert(current_block, block_fn) catch |err| {
                std.debug.print("Failed to cache pre-translated block at 0x{X}: {}", .{ current_block, err });
                continue;
            };
        }

        // Optionally, set memory protection to trap on write
        // This would help invalidate the cache when code is modified
        // For now, we just pre-translate the blocks
    }

    /// Save cached code to disk (PPTC)
    pub fn saveDiskCache(
        self: *Self,
        title_id: []const u8,
        version: []const u8,
        enabled: bool,
        cache_selector: []const u8,
    ) !void {
        if (!enabled) {
            return;
        }

        // Construct cache file path
        const cache_dir = "cache/pptc";

        // Ensure cache directory exists
        std.fs.cwd().makePath(cache_dir) catch |err| {
            if (err != error.PathAlreadyExists) {
                std.debug.print("Failed to create cache directory: {}", .{err});
                return err;
            }
        };

        const cache_filename = try std.fmt.allocPrint(
            self.allocator,
            "{s}/{s}_{s}_{s}.pptc",
            .{ cache_dir, title_id, version, cache_selector },
        );
        defer self.allocator.free(cache_filename);

        // Create cache file
        const cache_file = try std.fs.cwd().createFile(cache_filename, .{});
        defer cache_file.close();

        const writer = cache_file.writer();

        // Write magic number 'PPTC'
        const magic: u32 = 0x43545050; // 'PPTC' in little-endian
        try writer.writeInt(u32, magic, .little);

        // Write version
        const cache_version: u32 = 1;
        try writer.writeInt(u32, cache_version, .little);

        // Get cache statistics to determine entry count
        const cache = self.cache orelse return error.NoCacheAvailable;
        const stats = cache.getStats();
        try writer.writeInt(u64, @as(u64, stats.entries), .little);

        // Write each cache entry using iterator
        const WriteContext = struct {
            writer: @TypeOf(writer),
            written_count: *u64,
        };

        var written_count: u64 = 0;
        var write_ctx = WriteContext{
            .writer = writer,
            .written_count = &written_count,
        };

        const writeEntry = struct {
            fn call(address: u64, compiled: *const CompiledFunction, user_data: ?*anyopaque) !void {
                const ctx = @as(*WriteContext, @ptrCast(@alignCast(user_data.?)));

                // Write entry address
                try ctx.writer.writeInt(u64, address, .little);

                // Write code size
                try ctx.writer.writeInt(u64, @as(u64, compiled.code.len), .little);

                // Write compiled code
                try ctx.writer.writeAll(compiled.code);

                ctx.written_count.* += 1;
            }
        }.call;

        try cache.iterate(writeEntry, &write_ctx);

        std.debug.print("Saved {} cached translations to disk", .{written_count});
    }
};

test "CpuContext creation" {
    const allocator = std.testing.allocator;

    const ctx = try CpuContext.init(allocator);
    defer ctx.deinit();

    // Context should be created successfully - just verify it doesn't crash
}

test "CpuContext execution context creation" {
    const allocator = std.testing.allocator;

    const cpu_ctx = try CpuContext.init(allocator);
    defer cpu_ctx.deinit();

    const callbacks = ExceptionCallbacks{};
    const exec_ctx = try cpu_ctx.createExecutionContext(callbacks);
    defer exec_ctx.deinit();

    try std.testing.expectEqual(@as(u64, 0), exec_ctx.getPc());
}

test "CpuContext cache invalidation" {
    const allocator = std.testing.allocator;

    const ctx = try CpuContext.init(allocator);
    defer ctx.deinit();

    // Should not crash
    ctx.invalidateCacheRegion(0x80000000, 0x1000);
}
