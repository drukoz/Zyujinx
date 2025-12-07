// Emulator Core - Tier 3 Integration
// Connects CPU execution with GPU rendering pipeline
// Main coordinator for running games end-to-end

const std = @import("std");
const Allocator = std.mem.Allocator;

const cpu = @import("cpu/cpu.zig");
const memory = @import("memory/memory.zig");
const graphics = @import("graphics/graphics.zig");
const hle = @import("hle/hle.zig");
const horizon = @import("horizon/horizon.zig");

/// Main emulator core that orchestrates all subsystems
pub const EmulatorCore = struct {
    const Self = @This();
    
    allocator: Allocator,
    
    // CPU subsystem
    execution_context: *cpu.ExecutionContext,
    interpreter: cpu.Interpreter,
    
    // Memory subsystem
    physical_memory: *memory.PhysicalMemory,
    virtual_memory: *memory.VirtualMemory,
    
    // GPU subsystem
    render_pipeline: *graphics.RenderPipeline,
    gpu_memory: []u8,
    
    // Game state
    loaded_game: ?hle.game_loader.LoadedGame = null,
    
    // Emulation state
    is_running: bool = false,
    frame_count: u64 = 0,
    instruction_count: u64 = 0,
    
    pub fn init(
        allocator: Allocator,
        backend: graphics.GraphicsBackend,
        backend_ctx: *anyopaque,
    ) !*Self {
        const self = try allocator.create(Self);
        errdefer allocator.destroy(self);
        
        // Initialize physical memory (4GB for Switch)
        const phys_mem = try memory.PhysicalMemory.init(allocator, 4 * 1024 * 1024 * 1024);
        errdefer phys_mem.deinit();
        
        // Initialize virtual memory manager
        const virt_mem = try memory.VirtualMemory.init(allocator, phys_mem);
        errdefer virt_mem.deinit();
        
        // Initialize GPU memory (4GB)
        const gpu_mem = try allocator.alloc(u8, 4 * 1024 * 1024 * 1024);
        errdefer allocator.free(gpu_mem);
        @memset(gpu_mem, 0);
        
        // Initialize render pipeline
        const pipeline = try graphics.RenderPipeline.init(
            allocator,
            backend,
            backend_ctx,
            gpu_mem,
        );
        errdefer pipeline.deinit();
        
        // Initialize CPU execution context
        const exec_ctx = try cpu.ExecutionContext.init(allocator);
        errdefer exec_ctx.deinit();
        
        // Initialize interpreter
        var interp = cpu.Interpreter.init(allocator);
        
        // Connect interpreter to memory
        interp.setMemory(.{
            .ptr = virt_mem,
            .readFn = struct {
                fn read(ptr: *anyopaque, address: u64, buffer: []u8) anyerror!usize {
                    const vm: *memory.VirtualMemory = @ptrCast(@alignCast(ptr));
                    return vm.read(address, buffer);
                }
            }.read,
            .writeFn = struct {
                fn write(ptr: *anyopaque, address: u64, buffer: []const u8) anyerror!void {
                    const vm: *memory.VirtualMemory = @ptrCast(@alignCast(ptr));
                    return vm.write(address, buffer);
                }
            }.write,
        });
        
        self.* = .{
            .allocator = allocator,
            .execution_context = exec_ctx,
            .interpreter = interp,
            .physical_memory = phys_mem,
            .virtual_memory = virt_mem,
            .render_pipeline = pipeline,
            .gpu_memory = gpu_mem,
        };
        
        return self;
    }
    
    pub fn deinit(self: *Self) void {
        if (self.loaded_game) |*game| {
            game.deinit();
        }
        self.render_pipeline.deinit();
        self.allocator.free(self.gpu_memory);
        self.virtual_memory.deinit();
        self.physical_memory.deinit();
        self.interpreter.deinit();
        self.execution_context.deinit();
        self.allocator.destroy(self);
    }
    
    /// Load a game (NRO or NSP)
    pub fn loadGame(self: *Self, file_path: []const u8) !void {
        std.debug.print("[Core] Loading game: {s}\n", .{file_path});
        
        var loader = hle.game_loader.GameLoader.init(self.allocator);
        const format = try hle.game_loader.GameLoader.detectFormat(file_path);
        
        const game = switch (format) {
            .NRO => try loader.loadNro(file_path),
            .NSP => return error.NSPNotYetSupported,
            .Unknown => return error.UnknownFormat,
        };
        
        self.loaded_game = game;
        
        std.debug.print("[Core] Game loaded: {s}\n", .{game.name});
        std.debug.print("[Core]   Text: {} bytes\n", .{game.text_section.len});
        std.debug.print("[Core]   RO:   {} bytes\n", .{game.ro_section.len});
        std.debug.print("[Core]   Data: {} bytes\n", .{game.data_section.len});
        std.debug.print("[Core]   BSS:  {} bytes\n", .{game.bss_section.len});
        
        // Map game sections into memory
        try self.mapGameMemory();
    }
    
    /// Map game sections into virtual memory
    fn mapGameMemory(self: *Self) !void {
        const game = self.loaded_game orelse return error.NoGameLoaded;
        
        // Nintendo Switch memory layout for NRO homebrew:
        // 0x7100_0000 - Code base
        const CODE_BASE: u64 = 0x71000000;
        
        std.debug.print("[Core] Mapping game memory...\n", .{});
        
        // Map .text (executable code)
        try self.virtual_memory.mapRegion(
            CODE_BASE,
            game.text_section.len,
            game.text_section.ptr,
            .{ .read = true, .write = false, .execute = true },
        );
        std.debug.print("[Core]   .text @ 0x{X:0>8} ({} bytes, R-X)\n", .{
            CODE_BASE,
            game.text_section.len,
        });
        
        // Map .ro (read-only data)
        const ro_base = CODE_BASE + game.text_section.len;
        try self.virtual_memory.mapRegion(
            ro_base,
            game.ro_section.len,
            game.ro_section.ptr,
            .{ .read = true, .write = false, .execute = false },
        );
        std.debug.print("[Core]   .ro   @ 0x{X:0>8} ({} bytes, R--)\n", .{
            ro_base,
            game.ro_section.len,
        });
        
        // Map .data (read-write data)
        const data_base = ro_base + game.ro_section.len;
        try self.virtual_memory.mapRegion(
            data_base,
            game.data_section.len,
            game.data_section.ptr,
            .{ .read = true, .write = true, .execute = false },
        );
        std.debug.print("[Core]   .data @ 0x{X:0>8} ({} bytes, RW-)\n", .{
            data_base,
            game.data_section.len,
        });
        
        // Map .bss (zero-initialized)
        const bss_base = data_base + game.data_section.len;
        try self.virtual_memory.mapRegion(
            bss_base,
            game.bss_section.len,
            game.bss_section.ptr,
            .{ .read = true, .write = true, .execute = false },
        );
        std.debug.print("[Core]   .bss  @ 0x{X:0>8} ({} bytes, RW-)\n", .{
            bss_base,
            game.bss_section.len,
        });
        
        // Set entry point (standard NRO entry is at code_base + 0x80)
        const entry_point = CODE_BASE + game.entry_point;
        self.execution_context.setPc(entry_point);
        
        std.debug.print("[Core] Entry point: 0x{X:0>8}\n", .{entry_point});
        std.debug.print("[Core] Memory mapping complete!\n", .{});
    }
    
    /// Start emulation
    pub fn start(self: *Self) !void {
        if (self.loaded_game == null) return error.NoGameLoaded;
        
        std.debug.print("\n[Core] Starting emulation...\n", .{});
        self.is_running = true;
        
        // Initialize stack pointer (allocate 1MB stack)
        const STACK_BASE: u64 = 0x80000000;
        const STACK_SIZE: usize = 1024 * 1024;
        const stack_memory = try self.allocator.alloc(u8, STACK_SIZE);
        defer self.allocator.free(stack_memory);
        @memset(stack_memory, 0);
        
        try self.virtual_memory.mapRegion(
            STACK_BASE - STACK_SIZE,
            STACK_SIZE,
            stack_memory.ptr,
            .{ .read = true, .write = true, .execute = false },
        );
        
        // Set SP to top of stack (grows downward)
        self.execution_context.setX(31, STACK_BASE);
        std.debug.print("[Core] Stack: 0x{X:0>8} - 0x{X:0>8}\n", .{
            STACK_BASE - STACK_SIZE,
            STACK_BASE,
        });
    }
    
    /// Stop emulation
    pub fn stop(self: *Self) void {
        std.debug.print("\n[Core] Stopping emulation...\n", .{});
        self.is_running = false;
    }
    
    /// Execute one frame (CPU + GPU)
    pub fn runFrame(self: *Self) !void {
        if (!self.is_running) return;
        
        // Begin GPU frame
        self.render_pipeline.beginFrame();
        
        // Execute CPU instructions for one frame (~16.67ms @ 60 FPS)
        // Nintendo Switch CPU: 1.020 GHz (can run up to 4 cores)
        // Instructions per frame: ~17 million @ 1 GHz / 60 FPS
        const INSTRUCTIONS_PER_FRAME = 100_000; // Start conservative
        
        var i: usize = 0;
        while (i < INSTRUCTIONS_PER_FRAME and self.is_running) : (i += 1) {
            // Execute one instruction
            self.interpreter.step(self.execution_context) catch |err| {
                const pc = self.execution_context.getPc();
                std.debug.print("[Core] Execution error at PC=0x{X:0>8}: {}\n", .{ pc, err });
                
                // Check if it's a syscall/SVC
                if (err == error.SystemCall) {
                    try self.handleSystemCall();
                    continue;
                }
                
                // For now, just stop on errors
                self.stop();
                return err;
            };
            
            self.instruction_count += 1;
            
            // Check for GPU command submission (periodically)
            if (i % 1000 == 0) {
                try self.checkGpuCommands();
            }
        }
        
        // End GPU frame
        self.render_pipeline.endFrame();
        self.frame_count += 1;
        
        // Print stats every 60 frames
        if (self.frame_count % 60 == 0) {
            self.printStats();
        }
    }
    
    /// Handle system call (SVC instruction)
    fn handleSystemCall(self: *Self) !void {
        const svc_id = self.execution_context.getX(8); // X8 holds syscall number
        
        std.debug.print("[Core] SVC #{} at PC=0x{X:0>8}\n", .{
            svc_id,
            self.execution_context.getPc(),
        });
        
        // For now, just return from syscall
        // Real implementation would dispatch to HLE services
        
        // Common syscalls:
        switch (svc_id) {
            0x01 => { // SetHeapSize
                const size = self.execution_context.getX(1);
                std.debug.print("[Core]   SetHeapSize(0x{X})\n", .{size});
                // Return heap base in X0
                self.execution_context.setX(0, 0x8000_0000);
            },
            0x03 => { // SetMemoryAttribute
                std.debug.print("[Core]   SetMemoryAttribute(...)\n", .{});
                self.execution_context.setX(0, 0); // Success
            },
            0x06 => { // QueryMemory
                std.debug.print("[Core]   QueryMemory(...)\n", .{});
                self.execution_context.setX(0, 0); // Success
            },
            0x07 => { // ExitProcess
                std.debug.print("[Core]   ExitProcess()\n", .{});
                self.stop();
            },
            0x1F => { // ConnectToNamedPort
                const port_name_ptr = self.execution_context.getX(1);
                std.debug.print("[Core]   ConnectToNamedPort(0x{X})\n", .{port_name_ptr});
                // Return fake handle in X1
                self.execution_context.setX(0, 0); // Success
                self.execution_context.setX(1, 0x1000); // Fake handle
            },
            0x21 => { // SendSyncRequest
                const handle = self.execution_context.getX(0);
                std.debug.print("[Core]   SendSyncRequest(handle=0x{X})\n", .{handle});
                self.execution_context.setX(0, 0); // Success
            },
            0x27 => { // GetThreadId
                std.debug.print("[Core]   GetThreadId()\n", .{});
                self.execution_context.setX(0, 0); // Success
                self.execution_context.setX(1, 1); // Thread ID
            },
            else => {
                std.debug.print("[Core]   Unknown SVC #{}\n", .{svc_id});
                self.execution_context.setX(0, 0); // Return success anyway
            },
        }
    }
    
    /// Check for GPU command submissions
    fn checkGpuCommands(self: *Self) !void {
        // In real emulation, this would:
        // 1. Check GPU FIFO for submitted commands
        // 2. Process pushbuffers
        // 3. Update GPU state
        
        // For now, this is a stub
        _ = self;
    }
    
    /// Print emulation statistics
    fn printStats(self: *const Self) void {
        const pipeline_stats = self.render_pipeline.getStats();
        
        std.debug.print("\n[Core] === Frame {} Stats ===\n", .{self.frame_count});
        std.debug.print("[CPU]  Instructions: {}\n", .{self.instruction_count});
        std.debug.print("[CPU]  IPS: {d:.2} MIPS\n", .{
            @as(f64, @floatFromInt(self.instruction_count)) / @as(f64, @floatFromInt(self.frame_count)) / 1_000_000.0,
        });
        std.debug.print("[GPU]  Draw Calls: {}\n", .{pipeline_stats.draw_calls});
        std.debug.print("[GPU]  Triangles: {}\n", .{pipeline_stats.triangles_rendered});
        std.debug.print("[GPU]  Texture Cache: {} hits, {} misses\n", .{
            pipeline_stats.texture_cache_hits,
            pipeline_stats.texture_cache_misses,
        });
        std.debug.print("[GPU]  Shaders Compiled: {}\n", .{pipeline_stats.shaders_compiled});
    }
    
    /// Get current state
    pub fn getState(self: *const Self) EmulatorState {
        return .{
            .is_running = self.is_running,
            .frame_count = self.frame_count,
            .instruction_count = self.instruction_count,
            .pc = self.execution_context.getPc(),
            .sp = self.execution_context.getX(31),
        };
    }
};

pub const EmulatorState = struct {
    is_running: bool,
    frame_count: u64,
    instruction_count: u64,
    pc: u64,
    sp: u64,
};
