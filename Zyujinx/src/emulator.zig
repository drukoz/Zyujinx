//! Emulator Core - Main integration layer for all Zyujinx subsystems
//! This module orchestrates initialization, shutdown, and coordination of all emulator components

const std = @import("std");
const common = @import("common");
const memory = @import("memory");
const cpu = @import("cpu");
const graphics = @import("graphics");
const audio = @import("audio");
const input = @import("input");
const hle = @import("hle");
const horizon = @import("horizon");
const crypto = @import("crypto");

/// Main emulator state
pub const Emulator = struct {
    allocator: std.mem.Allocator,
    arena: std.heap.ArenaAllocator,
    logger: *common.Logger,
    config: common.Config,
    state: EmulatorState,

    // Core subsystems
    memory_manager: ?*memory.MemoryManager,
    cpu_context: ?*cpu.CpuContext,
    graphics_context: ?*GraphicsContext,
    display_manager: ?*graphics.DisplayManager,
    audio_manager: ?*audio.AudioManager,
    nvdrv_manager: ?*hle.services.nvdrv.NvDrvManager,
    input_manager: ?*input.InputManager,
    tick_source: hle.TickSource,
    kernel_context: ?*hle.KernelContext,
    service_manager: ?*hle.ServiceManager,
    svc_handler: ?*hle.svc.SvcHandler,
    content_manager: ?*hle.ContentManager,
    keystore: ?*crypto.KeyStore,

    // Emulation state
    is_paused: bool,
    is_running: bool,
    frame_count: u64,
    frames_rendered: u64,

    pub const EmulatorState = enum {
        uninitialized,
        initializing,
        ready,
        running,
        paused,
        stopping,
        stopped,
        error_state,
    };

    /// Graphics context wrapper to manage graphics subsystems
    const GraphicsContext = struct {
        allocator: std.mem.Allocator,
        physical_memory: *graphics.gpu.PhysicalMemory,
        gpu_memory: *graphics.gpu.MemoryManager,
        gpu_context: *graphics.gpu.engine.GpuContext,
        gpu_channel: *graphics.gpu.engine.GpuChannel,
        gpfifo: *graphics.gpu.GPFifoProcessor,

        // Real graphics rendering (when not in headless mode)
        sdl2_backend: ?*graphics.SDL2Backend,
        render_pipeline: ?*graphics.gpu.RenderPipeline,

        pub fn init(allocator: std.mem.Allocator, use_real_graphics: bool) !*GraphicsContext {
            const ctx = try allocator.create(GraphicsContext);
            errdefer allocator.destroy(ctx);

            ctx.allocator = allocator;
            ctx.sdl2_backend = null;
            ctx.render_pipeline = null;

            // Initialize physical memory for GPU
            ctx.physical_memory = try graphics.gpu.PhysicalMemory.init(allocator);
            errdefer ctx.physical_memory.deinit();

            // Initialize GPU virtual memory manager with 4GB address space
            ctx.gpu_memory = try graphics.gpu.MemoryManager.init(
                allocator,
                ctx.physical_memory,
                4 * 1024 * 1024 * 1024,
            );
            errdefer ctx.gpu_memory.deinit();

            // Initialize GPU context and channel
            ctx.gpu_context = try allocator.create(graphics.gpu.engine.GpuContext);
            errdefer allocator.destroy(ctx.gpu_context);
            ctx.gpu_context.* = .{};

            // Create buffer and texture managers for the channel
            const buffer_mgr = try allocator.create(graphics.gpu.engine.GpuChannel.BufferManager);
            errdefer allocator.destroy(buffer_mgr);
            buffer_mgr.* = .{};

            const texture_mgr = try allocator.create(graphics.gpu.engine.GpuChannel.TextureManager);
            errdefer allocator.destroy(texture_mgr);
            texture_mgr.* = .{};

            ctx.gpu_channel = try allocator.create(graphics.gpu.engine.GpuChannel);
            errdefer allocator.destroy(ctx.gpu_channel);
            ctx.gpu_channel.* = .{
                .buffer_manager = buffer_mgr,
                .texture_manager = texture_mgr,
            };

            // Initialize GPFIFO processor
            ctx.gpfifo = try graphics.gpu.engine.GPFifoProcessor.init(
                allocator,
                ctx.gpu_context,
                ctx.gpu_channel,
            );
            errdefer ctx.gpfifo.deinit();

            // Initialize real graphics backend if requested
            if (use_real_graphics) {
                const backend = try graphics.SDL2Backend.init(allocator, "Zyujinx Emulator", 1280, 720);
                errdefer backend.deinit();
                ctx.sdl2_backend = backend;

                // Create render pipeline with SDL2 backend
                const backend_vtable = backend.getBackend();

                // Create a dummy gpu_memory slice (not currently used by render pipeline)
                const dummy_memory = try allocator.alloc(u8, 1024);
                errdefer allocator.free(dummy_memory);

                const pipeline = try graphics.gpu.RenderPipeline.init(
                    allocator,
                    backend_vtable,
                    @ptrCast(backend),
                    dummy_memory,
                );
                errdefer pipeline.deinit();
                ctx.render_pipeline = pipeline;
            }

            return ctx;
        }

        pub fn deinit(self: *GraphicsContext) void {
            if (self.render_pipeline) |pipeline| {
                pipeline.deinit();
            }
            if (self.sdl2_backend) |backend| {
                backend.deinit();
            }
            self.gpfifo.deinit();
            self.allocator.destroy(self.gpu_channel.texture_manager);
            self.allocator.destroy(self.gpu_channel.buffer_manager);
            self.allocator.destroy(self.gpu_channel);
            self.allocator.destroy(self.gpu_context);
            self.gpu_memory.deinit();
            self.allocator.destroy(self.physical_memory);
            self.allocator.destroy(self);
        }

        /// Get render pipeline if available
        pub fn getRenderPipeline(self: *GraphicsContext) ?*graphics.gpu.RenderPipeline {
            return self.render_pipeline;
        }

        /// Get SDL2 backend if available
        pub fn getBackend(self: *GraphicsContext) ?*graphics.SDL2Backend {
            return self.sdl2_backend;
        }
    };

    /// Initialize the emulator with the given configuration
    pub fn init(allocator: std.mem.Allocator) !*Emulator {
        var arena = std.heap.ArenaAllocator.init(allocator);
        errdefer arena.deinit();

        const emu = try allocator.create(Emulator);
        errdefer allocator.destroy(emu);

        // Create default logger for testing
        const logger = try allocator.create(common.Logger);
        errdefer allocator.destroy(logger);
        logger.* = try common.Logger.init(allocator);

        var config = common.Config.default();
        config.graphics_backend = .headless;
        config.audio.enable_audio = false;

        emu.* = .{
            .allocator = allocator,
            .arena = arena,
            .logger = logger,
            .config = config,
            .state = .uninitialized,
            .memory_manager = null,
            .cpu_context = null,
            .graphics_context = null,
            .display_manager = null,
            .audio_manager = null,
            .nvdrv_manager = null,
            .input_manager = null,
            .tick_source = hle.TickSource.init(19_200_000), // 19.2 MHz Switch CPU
            .kernel_context = null,
            .service_manager = null,
            .svc_handler = null,
            .content_manager = null,
            .keystore = null,
            .is_paused = false,
            .is_running = false,
            .frame_count = 0,
            .frames_rendered = 0,
        };

        return emu;
    }

    /// Initialize the emulator with explicit logger and config
    pub fn initWithConfig(allocator: std.mem.Allocator, logger: *common.Logger, config: common.Config) !*Emulator {
        var arena = std.heap.ArenaAllocator.init(allocator);
        errdefer arena.deinit();

        const emu = try allocator.create(Emulator);
        errdefer allocator.destroy(emu);

        emu.* = .{
            .allocator = allocator,
            .arena = arena,
            .logger = logger,
            .config = config,
            .state = .uninitialized,
            .memory_manager = null,
            .cpu_context = null,
            .graphics_context = null,
            .display_manager = null,
            .audio_manager = null,
            .nvdrv_manager = null,
            .input_manager = null,
            .tick_source = hle.TickSource.init(19_200_000), // 19.2 MHz Switch CPU
            .kernel_context = null,
            .service_manager = null,
            .svc_handler = null,
            .content_manager = null,
            .keystore = null,
            .is_paused = false,
            .is_running = false,
            .frame_count = 0,
            .frames_rendered = 0,
        };

        return emu;
    }

    /// Initialize all emulator subsystems
    pub fn initialize(self: *Emulator) !void {
        if (self.state != .uninitialized) {
            return error.AlreadyInitialized;
        }

        self.state = .initializing;
        errdefer self.state = .error_state;

        self.logger.info(.application, "Initializing emulator subsystems...", .{});

        // 1. Initialize memory management
        self.logger.info(.application, "  [1/7] Memory subsystem", .{});
        self.memory_manager = try memory.MemoryManager.init(self.allocator);
        errdefer if (self.memory_manager) |mm| mm.deinit();

        // 2. Initialize CPU emulation
        self.logger.info(.application, "  [2/7] CPU subsystem (JIT: {})", .{self.config.enable_jit});
        self.cpu_context = try cpu.CpuContext.init(self.allocator);
        errdefer if (self.cpu_context) |ctx| ctx.deinit();

        // Connect memory interface to CPU for instruction fetching
        if (self.cpu_context) |cpu_ctx| {
            const mem_interface = createMemoryInterface(self.memory_manager.?);
            cpu_ctx.setMemory(mem_interface);
            self.logger.debug(.application, "    Connected memory interface to CPU context", .{});
            std.debug.print("[DEBUG] Memory interface set: ptr={*}\n", .{mem_interface.ptr});
        }

        // 3. Initialize graphics
        if (self.config.graphics_backend != .headless) {
            self.logger.info(.application, "  [3/7] Graphics subsystem ({})", .{self.config.graphics_backend});
            self.graphics_context = try GraphicsContext.init(self.arena.allocator(), true);
            errdefer if (self.graphics_context) |ctx| ctx.deinit();

            // Initialize display manager for framebuffer presentation
            const display_config = graphics.display_manager.DisplayConfig{
                .width = 1280,
                .height = 720,
                .refresh_rate = 60,
                .use_vsync = true,
            };
            self.display_manager = try graphics.DisplayManager.init(self.allocator, display_config);
            errdefer if (self.display_manager) |dm| dm.deinit();
            self.logger.debug(.application, "    Display manager initialized (1280x720)", .{});
        } else {
            self.logger.info(.application, "  [3/7] Graphics subsystem (headless mode)", .{});
            self.graphics_context = try GraphicsContext.init(self.arena.allocator(), false);
            errdefer if (self.graphics_context) |ctx| ctx.deinit();
        }

        //  4. Initialize audio
        if (self.config.audio.enable_audio) {
            self.logger.info(.application, "  [4/7] Audio subsystem ({})", .{self.config.audio_backend});
            const am = try self.allocator.create(audio.AudioManager);
            am.* = audio.AudioManager.init(self.allocator);
            self.audio_manager = am;
            errdefer self.allocator.destroy(am);
        } else {
            self.logger.info(.application, "  [4/7] Audio subsystem (disabled)", .{});
        }

        // 5. Initialize input
        self.logger.info(.application, "  [5/7] Input subsystem", .{});
        const im = try self.allocator.create(input.InputManager);
        im.* = input.InputManager.init(self.allocator);
        self.input_manager = im;
        errdefer self.allocator.destroy(im);

        // 6. Initialize HLE kernel
        self.logger.info(.application, "  [6/7] HLE kernel subsystem", .{});
        const kc = try self.allocator.create(hle.KernelContext);
        errdefer self.allocator.destroy(kc);
        kc.* = try hle.KernelContext.init(
            self.allocator,
            &self.tick_source,
        );
        self.kernel_context = kc;
        errdefer kc.deinit();

        // 6.5. Initialize keystore for NCA decryption
        const keys_path = try common.getDefaultKeysPath(self.arena.allocator());
        const keystore = try self.allocator.create(crypto.KeyStore);
        keystore.* = crypto.KeyStore.init(self.allocator);
        keystore.loadFromFile(keys_path) catch |err| {
            self.logger.warn(.application, "    Failed to load keys from {s}: {}", .{ keys_path, err });
            self.logger.warn(.application, "    NCA decryption will not be available", .{});
        };
        self.keystore = keystore;

        // 7. Initialize service manager
        self.logger.info(.application, "  [7/7] Service manager", .{});
        const sm = try self.allocator.create(hle.ServiceManager);
        sm.* = hle.ServiceManager.init(self.allocator);
        self.service_manager = sm;
        errdefer self.allocator.destroy(sm);

        sm.setKernelContext(self.kernel_context.?);

        // 7.5 Auto-register all HLE services
        self.logger.info(.application, "  [7.5/9] Auto-registering HLE services", .{});
        try hle.service_init.initializeServices(sm);

        // 8. Initialize SVC handler
        self.logger.info(.application, "  [8/9] SVC handler", .{});
        const svc_handler = try self.allocator.create(hle.svc.SvcHandler);
        svc_handler.* = try hle.svc.SvcHandler.init(self.allocator, self.kernel_context.?, self.memory_manager.?);
        self.svc_handler = svc_handler;
        errdefer self.allocator.destroy(svc_handler);

        // 9. Initialize essential services with defaults
        self.logger.info(.application, "  [9/9] Essential services", .{});
        try self.initializeEssentialServices();

        self.state = .ready;
        self.logger.info(.application, "Emulator initialization complete", .{});
    }

    /// Initialize essential services with default values
    fn initializeEssentialServices(self: *Emulator) !void {
        if (self.service_manager) |sm| {
            // Create and initialize HID manager
            const hid_mgr = try self.allocator.create(hle.HidManager);
            hid_mgr.* = try hle.HidManager.init(self.allocator);
            errdefer {
                hid_mgr.deinit();
                self.allocator.destroy(hid_mgr);
            }

            try hid_mgr.initializeDefaultController();
            sm.setHidManager(hid_mgr);
            self.logger.debug(.application, "    Initialized HID with default controller", .{});

            // Create and initialize Display manager
            const display_mgr = try self.allocator.create(hle.DisplayManager);
            display_mgr.* = hle.DisplayManager.init(self.allocator);
            errdefer {
                display_mgr.deinit();
                self.allocator.destroy(display_mgr);
            }

            try display_mgr.initDefaultDisplays();
            sm.setDisplayManager(display_mgr);
            self.logger.debug(.application, "    Initialized display manager", .{});

            // Initialize ContentManager with firmware path
            const firmware_path = try common.getDefaultFirmwarePath(self.allocator);
            defer self.allocator.free(firmware_path);

            const content_mgr = hle.ContentManager.init(self.allocator, firmware_path, self.keystore) catch |err| {
                self.logger.warn(.application, "    Failed to initialize content manager: {}", .{err});
                self.logger.warn(.application, "    NSP/XCI loading will not be available", .{});
                return; // Non-fatal, continue without content manager
            };

            self.content_manager = content_mgr;
            sm.setContentManager(content_mgr);
            self.logger.debug(.application, "    Initialized content manager (firmware: {s})", .{firmware_path});

            // Initialize nvdrv manager for GPU operations
            const nvdrv_mgr = try self.allocator.create(hle.services.nvdrv.NvDrvManager);
            nvdrv_mgr.* = hle.services.nvdrv.NvDrvManager.init(self.allocator);
            errdefer {
                nvdrv_mgr.deinit();
                self.allocator.destroy(nvdrv_mgr);
            }

            self.nvdrv_manager = nvdrv_mgr;
            sm.setNvDrvManager(nvdrv_mgr);
            self.logger.debug(.application, "    Initialized nvdrv manager", .{});

            // Initialize applet manager for application lifecycle
            const applet_mgr = try self.allocator.create(hle.AppletManager);
            applet_mgr.* = hle.AppletManager.init(self.allocator);
            errdefer {
                applet_mgr.deinit();
                self.allocator.destroy(applet_mgr);
            }

            // Create default application applet in running state with focus
            const applet_id = try applet_mgr.createApplet(.application, 0x0100000000000000);
            if (applet_mgr.getApplet(applet_id)) |applet_ptr| {
                applet_ptr.setState(.running);
                applet_ptr.setFocus(.in_focus);
            }
            applet_mgr.setOperationMode(.docked); // Default to docked mode
            sm.setAppletManager(applet_mgr);
            self.logger.debug(.application, "    Initialized applet manager (running, focused, docked)", .{});

            // Note: HID, Display, and Content managers are now owned by ServiceManager
            // ServiceManager will clean them up on deinit
        }
    }

    /// Load and prepare a game for execution
    pub fn loadGame(self: *Emulator, game_path: []const u8) !void {
        if (self.state != .ready and self.state != .stopped) {
            return error.InvalidState;
        }

        self.logger.info(.application, "Loading game: {s}", .{game_path});

        const extension = std.fs.path.extension(game_path);
        const format_type = if (std.mem.eql(u8, extension, ".nsp"))
            RomFormat.NSP
        else if (std.mem.eql(u8, extension, ".xci"))
            RomFormat.XCI
        else if (std.mem.eql(u8, extension, ".nro"))
            RomFormat.NRO
        else if (std.mem.eql(u8, extension, ".nso"))
            RomFormat.NSO
        else
            return error.UnsupportedFormat;

        self.logger.info(.application, "Detected format: {}", .{format_type});

        const file = try std.fs.cwd().openFile(game_path, .{});
        defer file.close();

        const file_size = try file.getEndPos();
        self.logger.info(.application, "ROM size: {} bytes", .{file_size});

        switch (format_type) {
            .NRO, .NSO => {
                self.logger.info(.application, "Loading homebrew executable", .{});

                const exe_data = try self.arena.allocator().alloc(u8, file_size);
                const bytes_read = try file.readAll(exe_data);
                if (bytes_read != file_size) return error.IncompleteRead;

                if (format_type == .NRO) {
                    const load_result = try self.loadNro(exe_data);
                    self.logger.info(.application, "NRO loaded successfully", .{});
                    self.logger.info(.application, "  Base address: 0x{X}", .{load_result.base_address});
                    self.logger.info(.application, "  Entry point: 0x{X}", .{load_result.entry_point});
                } else {
                    // NSO loading - use simpler approach for now
                    if (self.kernel_context) |kctx| {
                        const process = try kctx.createProcess("game", 0x0100000000000000);
                        self.logger.info(.application, "Created process with PID: {}", .{process.pid});

                        const code_base_addr: u64 = 0x8000000;
                        try self.memory_manager.?.map(
                            code_base_addr,
                            @intFromPtr(exe_data.ptr),
                            file_size,
                            .{ .read = true, .write = false, .execute = true },
                            .{},
                        );

                        const stack_size: u64 = 2 * 1024 * 1024;
                        const stack_block = try self.memory_manager.?.createBlock(stack_size, .{});
                        const stack_addr: u64 = 0x80000000 - stack_size;
                        try self.memory_manager.?.mapBlock(
                            stack_addr,
                            stack_block,
                            0,
                            stack_size,
                            .{ .read = true, .write = true, .execute = false },
                        );

                        const heap_size: u64 = 64 * 1024 * 1024;
                        const heap_block = try self.memory_manager.?.createBlock(heap_size, .{});
                        const heap_addr: u64 = 0x90000000;
                        try self.memory_manager.?.mapBlock(
                            heap_addr,
                            heap_block,
                            0,
                            heap_size,
                            .{ .read = true, .write = true, .execute = false },
                        );

                        if (self.cpu_context) |cpu_ctx| {
                            const exec_ctx = try cpu_ctx.createExecutionContext(.{});
                            exec_ctx.setPc(code_base_addr);
                            exec_ctx.setStackPointer(stack_addr + stack_size);
                            self.logger.info(.application, "Entry point: 0x{X}", .{code_base_addr});
                        }
                    }
                }
            },
            .NSP, .XCI => {
                self.logger.info(.application, "Loading packaged game (NSP/XCI)", .{});

                if (self.service_manager) |sm| {
                    const title_id = try sm.mountContent(game_path);
                    self.logger.info(.application, "Content mounted via service manager", .{});

                    // Now load the actual game code from the mounted content
                    try self.loadMountedContent(title_id);
                } else {
                    return error.ServiceManagerNotInitialized;
                }
            },
        }

        self.logger.info(.application, "Game loaded successfully", .{});
    }

    /// Load game code from mounted NSP/XCI content
    fn loadMountedContent(self: *Emulator, title_id: u64) !void {
        self.logger.info(.application, "Loading game code for title ID: 0x{X:0>16}", .{title_id});

        // Get content manager to find the NCAs
        const content_mgr = self.content_manager orelse return error.ContentManagerNotAvailable;

        // Get the content storage path for this title
        const nca_dir_path = try std.fmt.allocPrint(
            self.arena.allocator(),
            "{s}/{x:0>16}",
            .{ content_mgr.content_storage_path, title_id },
        );

        self.logger.debug(.application, "Looking for NCAs in: {s}", .{nca_dir_path});

        // Find the program NCA (largest NCA file)
        var program_nca_path: ?[]u8 = null;
        var max_size: u64 = 0;

        var dir = std.fs.cwd().openDir(nca_dir_path, .{ .iterate = true }) catch |err| {
            self.logger.err(.application, "Failed to open NCA directory: {}", .{err});
            return error.NcaDirectoryNotFound;
        };
        defer dir.close();

        var iterator = dir.iterate();
        while (try iterator.next()) |entry| {
            if (entry.kind == .file and std.mem.endsWith(u8, entry.name, ".nca")) {
                const stat = try dir.statFile(entry.name);
                if (stat.size > max_size) {
                    max_size = stat.size;
                    program_nca_path = try std.fmt.allocPrint(
                        self.arena.allocator(),
                        "{s}/{s}",
                        .{ nca_dir_path, entry.name },
                    );
                }
            }
        }

        if (program_nca_path == null) {
            self.logger.err(.application, "No NCA files found in directory", .{});
            return error.NoNcaFound;
        }

        self.logger.info(.application, "Loading program NCA: {s}", .{program_nca_path.?});

        // Load and decrypt the NCA to extract ExeFS
        const exefs_data = try self.loadExeFsFromNca(program_nca_path.?);
        defer self.arena.allocator().free(exefs_data);

        // Parse ExeFS
        const ExeFs = hle.filesystem.exefs.ExeFs;
        const exefs = try ExeFs.init(self.arena.allocator(), exefs_data);
        defer exefs.deinit();

        self.logger.info(.application, "ExeFS loaded with {} files", .{exefs.files.items.len});

        // Extract main executable (NSO format)
        const main_executable = try exefs.getMainExecutable();
        self.logger.info(.application, "Main executable size: {} bytes", .{main_executable.len});

        // Load NSO
        const NsoLoader = hle.filesystem.nso.NsoLoader;
        var nso_loader = NsoLoader.init(self.arena.allocator());
        var loaded_nso = try nso_loader.load(main_executable);
        defer loaded_nso.deinit();

        self.logger.info(.application, "NSO loaded: text={} bytes, rodata={} bytes, data={} bytes, bss={} bytes", .{
            loaded_nso.text_segment.len,
            loaded_nso.rodata_segment.len,
            loaded_nso.data_segment.len,
            loaded_nso.bss_size,
        });

        // Create process
        if (self.kernel_context) |kctx| {
            const process = try kctx.createProcess("game", title_id);
            self.logger.info(.application, "Created process with PID: {} for title: 0x{X:0>16}", .{ process.pid, title_id });

            // Set up memory regions for the game
            const code_base_addr: u64 = 0x7100000000; // Standard Switch code base

            // Map text segment (executable)
            const text_size = std.mem.alignForward(usize, loaded_nso.text_segment.len, 0x1000);
            const text_block = try self.memory_manager.?.createBlock(text_size, .{});
            try self.memory_manager.?.mapBlock(
                code_base_addr + loaded_nso.text_offset,
                text_block,
                0,
                text_size,
                .{ .read = true, .write = false, .execute = true },
            );

            // Write text segment to memory
            try self.memory_manager.?.writeBytes(code_base_addr + loaded_nso.text_offset, loaded_nso.text_segment);
            self.logger.debug(.application, "Mapped .text at 0x{X} ({} bytes)", .{ code_base_addr + loaded_nso.text_offset, loaded_nso.text_segment.len });

            // Map rodata segment (read-only)
            const rodata_size = std.mem.alignForward(usize, loaded_nso.rodata_segment.len, 0x1000);
            const rodata_block = try self.memory_manager.?.createBlock(rodata_size, .{});
            try self.memory_manager.?.mapBlock(
                code_base_addr + loaded_nso.rodata_offset,
                rodata_block,
                0,
                rodata_size,
                .{ .read = true, .write = false, .execute = false },
            );

            // Write rodata segment to memory
            try self.memory_manager.?.writeBytes(code_base_addr + loaded_nso.rodata_offset, loaded_nso.rodata_segment);
            self.logger.debug(.application, "Mapped .rodata at 0x{X} ({} bytes)", .{ code_base_addr + loaded_nso.rodata_offset, loaded_nso.rodata_segment.len });

            // Map data segment (read-write)
            const data_size = std.mem.alignForward(usize, loaded_nso.data_segment.len, 0x1000);
            const data_block = try self.memory_manager.?.createBlock(data_size, .{});
            try self.memory_manager.?.mapBlock(
                code_base_addr + loaded_nso.data_offset,
                data_block,
                0,
                data_size,
                .{ .read = true, .write = true, .execute = false },
            );

            // Write data segment to memory
            try self.memory_manager.?.writeBytes(code_base_addr + loaded_nso.data_offset, loaded_nso.data_segment);
            self.logger.debug(.application, "Mapped .data at 0x{X} ({} bytes)", .{ code_base_addr + loaded_nso.data_offset, loaded_nso.data_segment.len });

            // Map BSS segment (zero-initialized)
            if (loaded_nso.bss_size > 0) {
                const bss_size = std.mem.alignForward(usize, loaded_nso.bss_size, 0x1000);
                const bss_block = try self.memory_manager.?.createBlock(bss_size, .{});
                try self.memory_manager.?.mapBlock(
                    code_base_addr + loaded_nso.bss_offset,
                    bss_block,
                    0,
                    bss_size,
                    .{ .read = true, .write = true, .execute = false },
                );

                // Zero-initialize BSS
                const zeros = try self.arena.allocator().alloc(u8, loaded_nso.bss_size);
                defer self.arena.allocator().free(zeros);
                @memset(zeros, 0);
                try self.memory_manager.?.writeBytes(code_base_addr + loaded_nso.bss_offset, zeros);
                self.logger.debug(.application, "Mapped .bss at 0x{X} ({} bytes, zero-init)", .{ code_base_addr + loaded_nso.bss_offset, loaded_nso.bss_size });
            }

            // Set up stack
            const stack_size: u64 = 2 * 1024 * 1024; // 2MB
            const stack_block = try self.memory_manager.?.createBlock(stack_size, .{});
            const stack_addr: u64 = 0x7200000000;
            try self.memory_manager.?.mapBlock(
                stack_addr,
                stack_block,
                0,
                stack_size,
                .{ .read = true, .write = true, .execute = false },
            );

            // Set up heap
            const heap_size: u64 = 128 * 1024 * 1024; // 128MB
            const heap_block = try self.memory_manager.?.createBlock(heap_size, .{});
            const heap_addr: u64 = 0x8000000000;
            try self.memory_manager.?.mapBlock(
                heap_addr,
                heap_block,
                0,
                heap_size,
                .{ .read = true, .write = true, .execute = false },
            );

            // Set up execution context
            const entry_point = code_base_addr + loaded_nso.text_offset;
            if (self.cpu_context) |cpu_ctx| {
                const exec_ctx = try cpu_ctx.createExecutionContext(.{});
                exec_ctx.setPc(entry_point);
                exec_ctx.setStackPointer(stack_addr + stack_size);

                // Create main thread using proper Thread.init
                var main_thread = try hle.Thread.init(
                    self.arena.allocator(),
                    1, // UID
                    process.pid, // Owner process PID
                    entry_point,
                    0, // Initial argument
                    stack_addr + stack_size, // Stack top
                    32, // Default priority
                    0, // Ideal core
                );

                // Attach execution context
                main_thread.execution_context = exec_ctx;
                main_thread.state = .running;

                // Allocate on heap and add to process
                const thread_ptr = try self.arena.allocator().create(hle.Thread);
                thread_ptr.* = main_thread;
                try process.threads.append(thread_ptr);

                self.logger.info(.application, "Set up execution context (PC: 0x{X}, SP: 0x{X})", .{ entry_point, stack_addr + stack_size });
                self.logger.info(.application, "Created main thread (UID: {}, entry: 0x{X})", .{ main_thread.uid, entry_point });
            }

            self.logger.info(.application, "Game code loaded and ready to execute", .{});
        }
    }

    /// Load ExeFS from NCA file using new Nca API
    fn loadExeFsFromNca(self: *Emulator, nca_path: []const u8) ![]u8 {
        const crypto_module = @import("crypto");
        const keystore = self.keystore orelse return error.KeystoreNotAvailable;

        self.logger.info(.application, "Opening NCA with new API: {s}", .{nca_path});

        // Create FileStorage from the NCA file
        const file = try std.fs.cwd().openFile(nca_path, .{});
        var file_storage = try crypto_module.FileStorage.init(file, true);
        const storage = file_storage.asStorage();
        // Note: storage ownership is transferred to Nca.init(), don't defer deinit here

        // Open NCA file with automatic header decryption
        const nca = try crypto_module.Nca.init(self.arena.allocator(), keystore, storage);
        defer nca.deinit(); // This will also clean up the storage

        self.logger.debug(.application, "NCA Title ID: 0x{X:0>16}, Content Type: {}", .{ nca.header.title_id, nca.header.content_type });

        // Open ExeFS (section 0 for program NCAs) with automatic decryption and integrity verification
        self.logger.info(.application, "Opening ExeFS file system (section 0)...", .{});
        var fs = try nca.openFileSystem(0, crypto_module.IntegrityCheckLevel.none);
        defer fs.deinit();

        // ExeFS should be PFS0 format
        const pfs = switch (fs) {
            .pfs0 => |pfs| pfs,
            .romfs => {
                self.logger.err(.application, "Expected PFS0 (ExeFS) but got RomFS", .{});
                return error.InvalidFileSystem;
            },
        };

        self.logger.info(.application, "ExeFS mounted with {} files", .{pfs.header.file_count});

        // Read all PFS0 data (header + string table + file data)
        // We need to return the raw PFS0 data for the existing ExeFs parser
        const pfs0_size = try pfs.storage.getSize();
        const pfs0_data = try self.arena.allocator().alloc(u8, pfs0_size);
        try pfs.storage.read(0, pfs0_data);

        // Debug: Check first 16 bytes of PFS0 data
        if (pfs0_data.len >= 16) {
            self.logger.debug(.application, "First 16 bytes of PFS0: {X:0>2} {X:0>2} {X:0>2} {X:0>2} {X:0>2} {X:0>2} {X:0>2} {X:0>2} {X:0>2} {X:0>2} {X:0>2} {X:0>2} {X:0>2} {X:0>2} {X:0>2} {X:0>2}", .{
                pfs0_data[0],  pfs0_data[1],  pfs0_data[2],  pfs0_data[3],
                pfs0_data[4],  pfs0_data[5],  pfs0_data[6],  pfs0_data[7],
                pfs0_data[8],  pfs0_data[9],  pfs0_data[10], pfs0_data[11],
                pfs0_data[12], pfs0_data[13], pfs0_data[14], pfs0_data[15],
            });
            if (std.ascii.isPrint(pfs0_data[0]) and std.ascii.isPrint(pfs0_data[1]) and
                std.ascii.isPrint(pfs0_data[2]) and std.ascii.isPrint(pfs0_data[3]))
            {
                self.logger.debug(.application, "Magic as ASCII: '{c}{c}{c}{c}'", .{
                    pfs0_data[0], pfs0_data[1], pfs0_data[2], pfs0_data[3],
                });
            }
        }

        return pfs0_data;
    }

    const RomFormat = enum {
        NRO,
        NSO,
        NSP,
        XCI,
    };

    /// NRO file header structure
    /// Reference: https://switchbrew.org/wiki/NRO
    const NroHeader = extern struct {
        _unused1: u32, // Offset 0x00: Unused (MOD0 offset in NRO0)
        mod_offset: u32, // Offset 0x04: Module offset (deprecated)
        _unused2: u64, // Offset 0x08: Unused padding

        // NRO0 header starts at 0x10
        magic: [4]u8, // Offset 0x10: Magic "NRO0"
        version: u32, // Offset 0x14: Format version
        size: u32, // Offset 0x18: Total file size
        flags: u32, // Offset 0x1C: Flags

        // Segment info
        text_offset: u32, // Offset 0x20: .text segment file offset
        text_size: u32, // Offset 0x24: .text segment size
        ro_offset: u32, // Offset 0x28: .rodata segment file offset
        ro_size: u32, // Offset 0x2C: .rodata segment size
        data_offset: u32, // Offset 0x30: .data segment file offset
        data_size: u32, // Offset 0x34: .data segment size
        bss_size: u32, // Offset 0x38: .bss segment size
        _reserved1: u32, // Offset 0x3C: Reserved

        build_id: [32]u8, // Offset 0x40: Build ID (SHA256 hash)
        _reserved2: u32, // Offset 0x60: Reserved

        // Asset/API info (used by newer NRO files)
        api_info_offset: u32, // Offset 0x64: API info offset
        api_info_size: u32, // Offset 0x68: API info size
        dyn_str_offset: u32, // Offset 0x6C: Dynamic string table offset
        dyn_str_size: u32, // Offset 0x70: Dynamic string table size
        dyn_sym_offset: u32, // Offset 0x74: Dynamic symbol table offset
        dyn_sym_size: u32, // Offset 0x78: Dynamic symbol table size
    };

    /// Load result containing entry point and base address
    const LoadResult = struct {
        entry_point: u64,
        base_address: u64,
    };

    /// Load NRO file and map its segments to memory
    fn loadNro(self: *Emulator, data: []const u8) !LoadResult {
        // Verify minimum size for header
        if (data.len < @sizeOf(NroHeader)) {
            return error.InvalidFormat;
        }

        // Parse header (NRO0 starts at offset 0x10)
        const header_ptr: *const NroHeader = @ptrCast(@alignCast(data.ptr));
        const header = header_ptr.*;

        // Validate magic
        if (!std.mem.eql(u8, &header.magic, "NRO0")) {
            self.logger.err(.application, "Invalid NRO magic: expected 'NRO0', got '{s}'", .{header.magic});
            return error.InvalidFormat;
        }

        self.logger.info(.application, "NRO header:", .{});
        self.logger.info(.application, "  Version: {}", .{header.version});
        self.logger.info(.application, "  Size: {} bytes", .{header.size});
        self.logger.info(.application, "  Text: offset=0x{X}, size=0x{X}", .{ header.text_offset, header.text_size });
        self.logger.info(.application, "  RO:   offset=0x{X}, size=0x{X}", .{ header.ro_offset, header.ro_size });
        self.logger.info(.application, "  Data: offset=0x{X}, size=0x{X}", .{ header.data_offset, header.data_size });
        self.logger.info(.application, "  BSS:  size=0x{X}", .{header.bss_size});

        // Validate file size
        if (data.len < header.size) {
            return error.InvalidFormat;
        }

        // Create kernel process
        const kctx = self.kernel_context orelse return error.KernelContextNotInitialized;
        const process = try kctx.createProcess("game", 0x0100000000000000);
        self.logger.info(.application, "Created process with PID: {}", .{process.pid});

        const mm = self.memory_manager orelse return error.MemoryManagerNotInitialized;

        // Base address for NRO
        const base_addr: u64 = 0x8000000;

        // Map .text section (executable code)
        if (header.text_size > 0) {
            const text_data = data[header.text_offset .. header.text_offset + header.text_size];
            const text_block = try mm.createBlock(header.text_size, .{});
            try text_block.writeBytes(0, text_data);

            try mm.mapBlock(
                base_addr + header.text_offset,
                text_block,
                0,
                header.text_size,
                .{ .read = true, .write = false, .execute = true },
            );
            self.logger.debug(.application, "  Mapped .text at 0x{X} (0x{X} bytes, R-X)", .{ base_addr + header.text_offset, header.text_size });
        }

        // Map .rodata section (read-only data)
        if (header.ro_size > 0) {
            const ro_data = data[header.ro_offset .. header.ro_offset + header.ro_size];
            const ro_block = try mm.createBlock(header.ro_size, .{});
            try ro_block.writeBytes(0, ro_data);

            try mm.mapBlock(
                base_addr + header.ro_offset,
                ro_block,
                0,
                header.ro_size,
                .{ .read = true, .write = false, .execute = false },
            );
            self.logger.debug(.application, "  Mapped .rodata at 0x{X} (0x{X} bytes, R--)", .{ base_addr + header.ro_offset, header.ro_size });
        }

        // Map .data section (read-write data)
        if (header.data_size > 0) {
            const data_data = data[header.data_offset .. header.data_offset + header.data_size];
            const data_block = try mm.createBlock(header.data_size, .{});
            try data_block.writeBytes(0, data_data);

            try mm.mapBlock(
                base_addr + header.data_offset,
                data_block,
                0,
                header.data_size,
                .{ .read = true, .write = true, .execute = false },
            );
            self.logger.debug(.application, "  Mapped .data at 0x{X} (0x{X} bytes, RW-)", .{ base_addr + header.data_offset, header.data_size });
        }

        // Allocate and map .bss section (zero-initialized read-write data)
        if (header.bss_size > 0) {
            const bss_block = try mm.createBlock(header.bss_size, .{});
            // BSS is already zeroed by block allocation

            const bss_addr = base_addr + header.data_offset + header.data_size;
            try mm.mapBlock(
                bss_addr,
                bss_block,
                0,
                header.bss_size,
                .{ .read = true, .write = true, .execute = false },
            );
            self.logger.debug(.application, "  Mapped .bss at 0x{X} (0x{X} bytes, RW-)", .{ bss_addr, header.bss_size });
        }

        // Allocate stack
        const stack_size: u64 = 2 * 1024 * 1024; // 2MB stack
        const stack_block = try mm.createBlock(stack_size, .{});
        const stack_addr: u64 = 0x80000000 - stack_size;
        try mm.mapBlock(
            stack_addr,
            stack_block,
            0,
            stack_size,
            .{ .read = true, .write = true, .execute = false },
        );
        self.logger.debug(.application, "  Allocated stack at 0x{X} (0x{X} bytes)", .{ stack_addr, stack_size });

        // Allocate heap
        const heap_size: u64 = 64 * 1024 * 1024; // 64MB heap
        const heap_block = try mm.createBlock(heap_size, .{});
        const heap_addr: u64 = 0x90000000;
        try mm.mapBlock(
            heap_addr,
            heap_block,
            0,
            heap_size,
            .{ .read = true, .write = true, .execute = false },
        );
        self.logger.debug(.application, "  Allocated heap at 0x{X} (0x{X} bytes)", .{ heap_addr, heap_size });

        // Set up CPU execution context with SVC handler callback
        if (self.cpu_context) |cpu_ctx| {
            // Create callbacks that route to our SVC handler
            const callbacks = cpu.ExceptionCallbacks{
                .supervisor_callback = svcCallback,
            };

            const exec_ctx = try cpu_ctx.createExecutionContext(callbacks);

            // Store SVC handler pointer in thread UID for now (hack - should use proper thread local storage)
            if (self.svc_handler) |svc_h| {
                exec_ctx.thread_uid = @intFromPtr(svc_h);
            }

            // Entry point is at the start of .text section
            const entry_point = base_addr + header.text_offset;
            exec_ctx.setPc(entry_point);

            // Stack grows downward, so set SP to top of stack
            exec_ctx.setStackPointer(stack_addr + stack_size);

            self.logger.debug(.application, "  Set PC to 0x{X}, SP to 0x{X}", .{ entry_point, stack_addr + stack_size });

            // Create main thread for the process and link execution context
            const main_thread = try self.allocator.create(hle.Thread);
            main_thread.* = try hle.Thread.init(
                self.allocator,
                1, // thread UID
                process.pid,
                entry_point,
                0, // arg
                stack_addr + stack_size,
                0, // priority
                0, // core
            );
            main_thread.execution_context = exec_ctx;
            main_thread.state = .running;

            try process.threads.append(main_thread);
        }

        return LoadResult{
            .entry_point = base_addr + header.text_offset,
            .base_address = base_addr,
        };
    }

    /// Load NRO from memory (for testing)
    pub fn loadNroFromMemory(self: *Emulator, data: []const u8) !LoadResult {
        return try self.loadNro(data);
    }

    /// Execute a single instruction (for testing/debugging)
    pub fn stepInstruction(self: *Emulator) !void {
        if (self.state != .running) {
            return error.NotRunning;
        }

        if (self.cpu_context) |cpu_ctx| {
            if (self.kernel_context) |kctx| {
                if (kctx.getPrimaryThread()) |thread| {
                    const exec_ctx = thread.execution_context;
                    const pc = exec_ctx.getPc();

                    // Execute one instruction
                    try cpu_ctx.execute(exec_ctx, pc);
                }
            }
        }
    }

    /// Start emulation
    pub fn start(self: *Emulator) !void {
        if (self.state != .ready and self.state != .paused) {
            return error.InvalidState;
        }

        self.logger.info(.application, "Starting emulation", .{});
        self.is_running = true;
        self.is_paused = false;
        self.state = .running;
    }

    /// Pause emulation
    pub fn pause(self: *Emulator) void {
        if (self.state == .running) {
            self.logger.info(.application, "Pausing emulation", .{});
            self.is_paused = true;
            self.state = .paused;
        }
    }

    /// Resume emulation
    pub fn resumeEmulation(self: *Emulator) void {
        if (self.state == .paused) {
            self.logger.info(.application, "Resuming emulation", .{});
            self.is_paused = false;
            self.state = .running;
        }
    }

    /// Stop emulation
    pub fn stop(self: *Emulator) void {
        if (self.state == .running or self.state == .paused) {
            self.logger.info(.application, "Stopping emulation", .{});
            self.state = .stopping;
            self.is_running = false;
            self.is_paused = false;

            if (self.kernel_context) |kctx| {
                kctx.stopAllThreads();
                self.logger.info(.application, "All kernel threads stopped", .{});
            }

            if (self.graphics_context) |gctx| {
                gctx.gpfifo.forceAllDirty() catch |err| {
                    self.logger.warn(.application, "Failed to flush GPU state: {}", .{err});
                };
            }

            if (self.audio_manager) |am| {
                am.stopAllStreams();
                self.logger.info(.application, "Audio streams stopped", .{});
            }

            if (self.input_manager) |im| {
                im.clearState();
            }

            if (self.cpu_context) |cpu_ctx| {
                cpu_ctx.invalidateCacheRegion(0, std.math.maxInt(u64));
            }

            self.state = .stopped;
            self.logger.info(.application, "Emulation stopped", .{});
        }
    }

    /// Run one frame of emulation (for frame-based execution)
    pub fn runFrame(self: *Emulator) !void {
        if (self.state != .running) {
            return error.NotRunning;
        }

        const cycles_per_frame: u64 = 16_670_000;
        const frame_start_time = std.time.nanoTimestamp();

        // Begin rendering frame
        if (self.display_manager) |dm| {
            dm.beginFrame();
        }

        if (self.input_manager) |im| {
            try im.pollEvents();

            if (self.service_manager) |sm| {
                const controller_state = im.getControllerState(0);
                try sm.updateHidState(controller_state);
            }
        }

        if (self.cpu_context) |cpu_ctx| {
            if (self.kernel_context) |kctx| {
                if (kctx.getPrimaryThread()) |thread| {
                    if (thread.execution_context) |exec_ctx| {
                        var cycles_executed: u64 = 0;
                        const start_pc = exec_ctx.getPc();

                        // Log once per 60 frames
                        if (self.frames_rendered % 60 == 0) {
                            self.logger.info(.application, "Frame {}: Starting CPU execution from PC=0x{X}", .{ self.frames_rendered, start_pc });
                        }

                        // Execute in batches - interpreter returns every 50k instructions
                        while (cycles_executed < cycles_per_frame and self.is_running) {
                            const batch_start_pc = exec_ctx.getPc();

                            cpu_ctx.execute(exec_ctx, batch_start_pc) catch |err| {
                                self.logger.err(.application, "CPU execution error at PC=0x{X}: {}", .{ batch_start_pc, err });
                                return err;
                            };

                            cycles_executed += 50_000; // Interpreter batch size

                            // Handle timer interrupts periodically
                            if (cycles_executed % 1_000_000 == 0) {
                                kctx.handleTimerInterrupts();
                            }
                        }

                        const end_pc = exec_ctx.getPc();
                        if (self.frames_rendered % 60 == 0) {
                            self.logger.info(.application, "Frame {}: CPU executed {} cycles (PC: 0x{X} -> 0x{X})", .{ self.frames_rendered, cycles_executed, start_pc, end_pc });
                        }
                    } else {
                        if (self.frames_rendered == 0) {
                            self.logger.warn(.application, "No execution context found for primary thread", .{});
                        }
                    }
                } else {
                    if (self.frames_rendered == 0) {
                        self.logger.warn(.application, "No primary thread found in kernel context", .{});
                    }
                }
            }
        }

        // Process GPU commands and render
        if (self.graphics_context) |gctx| {
            // Begin frame rendering
            if (gctx.getRenderPipeline()) |pipeline| {
                pipeline.beginFrame();
            }

            if (self.kernel_context) |kctx| {
                const gpu_commands = kctx.getGpuCommandQueue();
                for (gpu_commands) |cmd_buffer| {
                    gctx.gpfifo.process(cmd_buffer.gpu_va, cmd_buffer.commands) catch |err| {
                        self.logger.warn(.application, "GPU command processing error: {}", .{err});
                    };
                }
            }

            // Render using SDL2Backend if available
            if (gctx.getBackend()) |backend| {
                // End frame rendering
                if (gctx.getRenderPipeline()) |pipeline| {
                    pipeline.endFrame();
                }

                // Present the rendered frame
                backend.present();
            } else {
                // Fallback to display manager for headless mode
                if (self.display_manager) |dm| {
                    // Clear with dark gray
                    dm.clearFramebuffer(.{ .r = 0.1, .g = 0.1, .b = 0.1, .a = 1.0 });

                    // Draw a simple test pattern - this will be replaced by actual GPU rendering
                    // Top bar (simulating Goldleaf menu bar)
                    dm.drawRect(0, 0, 1280, 80, .{ .r = 0.2, .g = 0.6, .b = 0.8, .a = 1.0 });

                    // Menu items (placeholder - actual rendering will come from GPU)
                    dm.drawRect(50, 120, 300, 60, .{ .r = 0.3, .g = 0.3, .b = 0.3, .a = 1.0 });
                    dm.drawRect(50, 200, 300, 60, .{ .r = 0.3, .g = 0.3, .b = 0.3, .a = 1.0 });
                    dm.drawRect(50, 280, 300, 60, .{ .r = 0.3, .g = 0.3, .b = 0.3, .a = 1.0 });
                }
            }

            if (self.service_manager) |sm| {
                sm.triggerVBlank();
            }
        }

        if (self.audio_manager) |am| {
            const samples_needed = am.getSamplesNeeded();
            if (samples_needed > 0) {
                if (self.service_manager) |sm| {
                    sm.requestAudioSamples(samples_needed);
                }
            }
        }

        // End frame and prepare for presentation
        if (self.display_manager) |dm| {
            dm.endFrame();
        }

        self.frames_rendered += 1;

        const frame_time_ns = std.time.nanoTimestamp() - frame_start_time;
        const target_frame_time_ns = 16_666_667;

        if (frame_time_ns < target_frame_time_ns) {
            const sleep_time = target_frame_time_ns - frame_time_ns;
            std.time.sleep(@intCast(sleep_time));
        } else if (frame_time_ns > target_frame_time_ns * 2) {
            self.logger.warn(.application, "Frame took {d:.2}ms (target: 16.67ms)", .{@as(f64, @floatFromInt(frame_time_ns)) / 1_000_000.0});
        }

        self.frame_count += 1;

        if (self.frame_count % 60 == 0) {
            const avg_frame_time = @as(f64, @floatFromInt(frame_time_ns)) / 1_000_000.0;
            self.logger.debug(.application, "Frame {}: {d:.2}ms", .{ self.frame_count, avg_frame_time });
        }
    }

    /// Shutdown and cleanup all subsystems
    pub fn deinit(self: *Emulator) void {
        self.logger.info(.application, "Shutting down emulator", .{});

        if (self.state == .running or self.state == .paused) {
            self.stop();
        }

        // Shutdown in reverse order of initialization
        if (self.svc_handler) |sh| self.allocator.destroy(sh);
        if (self.content_manager) |cm| {
            cm.deinit();
            self.allocator.destroy(cm);
        }

        // ServiceManager cleanup - it will handle its own internal managers
        if (self.service_manager) |sm| {
            // Clean up HLE managers referenced by ServiceManager before destroying it
            if (sm.hid_manager) |hm| {
                hm.deinit();
                self.allocator.destroy(hm);
            }
            if (sm.display_manager) |dm| {
                dm.deinit();
                self.allocator.destroy(dm);
            }
            // Don't free sm.audio_manager or sm.content_manager here as they're
            // the same pointers as self.audio_manager and self.content_manager

            sm.deinit();
            self.allocator.destroy(sm);
        }

        if (self.kernel_context) |kc| {
            kc.deinit();
            self.allocator.destroy(kc);
        }
        if (self.keystore) |ks| {
            ks.deinit();
            self.allocator.destroy(ks);
        }
        if (self.input_manager) |im| {
            im.deinit();
            self.allocator.destroy(im);
        }
        if (self.audio_manager) |am| {
            am.deinit();
            self.allocator.destroy(am);
        }
        if (self.display_manager) |dm| {
            dm.deinit();
            self.allocator.destroy(dm);
        }
        if (self.graphics_context) |ctx| ctx.deinit();
        if (self.cpu_context) |ctx| ctx.deinit();
        if (self.memory_manager) |mm| mm.deinit();
        self.logger.deinit();
        self.allocator.destroy(self.logger);

        self.arena.deinit();
        self.allocator.destroy(self);
    }

    /// Get the current framebuffer for display (used by UI layer)
    pub fn getPresentFramebuffer(self: *Emulator) ?*graphics.Framebuffer {
        if (self.display_manager) |dm| {
            if (dm.hasFrameReady()) {
                return dm.getPresentFramebuffer();
            }
        }
        return null;
    }

    /// Get display dimensions
    pub fn getDisplaySize(self: *Emulator) struct { width: u32, height: u32 } {
        if (self.display_manager) |dm| {
            return dm.getDisplaySize();
        }
        return .{ .width = 1280, .height = 720 };
    }

    /// Get HLE system (service manager wrapper for tests)
    pub const HleSystem = struct {
        hid_manager: *hle.HidManager,
        display_manager: *hle.DisplayManager,
    };

    pub fn getHleSystem(self: *Emulator) ?HleSystem {
        if (self.service_manager) |sm| {
            if (sm.hid_manager) |hid| {
                if (sm.display_manager) |disp| {
                    return HleSystem{
                        .hid_manager = hid,
                        .display_manager = disp,
                    };
                }
            }
        }
        return null;
    }

    /// Get emulator statistics
    pub fn getStats(self: *Emulator) EmulatorStats {
        return .{
            .state = self.state,
            .is_running = self.is_running,
            .is_paused = self.is_paused,
            .frame_count = self.frame_count,
            .memory_usage = self.getMemoryUsage(),
        };
    }

    /// Get current memory usage across all subsystems
    fn getMemoryUsage(self: *Emulator) usize {
        var total: usize = 0;

        total += self.arena.queryCapacity();

        if (self.memory_manager) |mm| {
            for (mm.backing_blocks.items) |block| {
                total += block.size;
            }
        }

        if (self.cpu_context) |cpu_ctx| {
            total += cpu_ctx.cache.getMemoryUsage();
        }

        if (self.graphics_context) |gctx| {
            var gpu_mem: usize = 0;
            for (gctx.gpu_memory.page_table) |maybe_lvl1| {
                if (maybe_lvl1) |lvl1| {
                    gpu_mem += lvl1.len * @sizeOf(u64);
                    for (lvl1) |pte| {
                        if (pte != graphics.gpu.PTE_UNMAPPED) {
                            gpu_mem += graphics.gpu.PAGE_SIZE;
                        }
                    }
                }
            }
            total += gpu_mem;
        }

        if (self.audio_manager) |am| {
            total += am.getTotalBufferSize();
        }

        if (self.kernel_context) |kctx| {
            total += kctx.getMemoryUsage();
        }

        return total;
    }
};

/// Create a memory interface wrapper for MemoryManager
fn createMemoryInterface(mm: *memory.MemoryManager) cpu.MemoryInterface {
    return .{
        .ptr = @ptrCast(mm),
        .readFn = memoryReadAdapter,
        .writeFn = memoryWriteAdapter,
    };
}

/// Adapter function to bridge MemoryManager.readBytes to MemoryInterface.read
fn memoryReadAdapter(ptr: *anyopaque, address: u64, buffer: []u8) !usize {
    const mm: *memory.MemoryManager = @ptrCast(@alignCast(ptr));

    // Check if the address range is mapped
    if (!mm.isRangeMapped(address, buffer.len)) {
        std.debug.print("[ERROR] Memory read at 0x{X} size={} - NOT MAPPED\n", .{ address, buffer.len });
        std.debug.print("[ERROR] Checking if each page is mapped:\n", .{});
        const page_size = mm.page_size;
        const start = std.mem.alignBackward(u64, address, page_size);
        const end = std.mem.alignForward(u64, address + buffer.len, page_size);
        var current = start;
        while (current < end) : (current += page_size) {
            const mapped = mm.isMapped(current);
            std.debug.print("[ERROR]   Page 0x{X}: {}\n", .{ current, mapped });
        }
        return error.InvalidAddress;
    }

    // Read from virtual memory
    mm.readBytes(address, buffer) catch |err| {
        std.debug.print("[ERROR] Memory read at 0x{X} size={} - readBytes failed: {}\n", .{ address, buffer.len, err });
        return err;
    };
    return buffer.len;
}

/// Adapter function to bridge MemoryManager.writeBytes to MemoryInterface.write
fn memoryWriteAdapter(ptr: *anyopaque, address: u64, buffer: []const u8) !void {
    const mm: *memory.MemoryManager = @ptrCast(@alignCast(ptr));

    // Check if the address range is mapped
    if (!mm.isRangeMapped(address, buffer.len)) {
        return error.InvalidAddress;
    }

    // Write to virtual memory
    try mm.writeBytes(address, buffer);
}

/// SVC callback function - called when guest code executes SVC instruction
fn svcCallback(ctx: *cpu.ExecutionContext, address: u64, imm: i32) void {
    // Retrieve SVC handler from thread_uid (hacky but works for now)
    const svc_handler: *hle.svc.SvcHandler = @ptrFromInt(ctx.thread_uid);

    // SVC ID is in the immediate value
    const svc_id: u32 = @intCast(imm);

    // Handle the SVC
    svc_handler.handleSvc(ctx, svc_id) catch |err| {
        std.debug.print("Error handling SVC 0x{X} at PC=0x{X}: {}\n", .{ svc_id, address, err });
        // On error, set X0 to error code
        ctx.setX(0, 0xFFFFFFFF);
    };
}

pub const EmulatorStats = struct {
    state: Emulator.EmulatorState,
    is_running: bool,
    is_paused: bool,
    frame_count: u64,
    memory_usage: usize,
};

test "emulator initialization" {
    const testing = std.testing;
    const allocator = testing.allocator;

    var logger = try common.Logger.init(allocator);
    defer logger.deinit();

    const config = common.Config.default();

    const emu = try Emulator.initWithConfig(allocator, &logger, config);
    defer emu.deinit();

    try testing.expectEqual(Emulator.EmulatorState.uninitialized, emu.state);
}

test "emulator state transitions" {
    const testing = std.testing;
    const allocator = testing.allocator;

    var logger = try common.Logger.init(allocator);
    defer logger.deinit();

    var config = common.Config.default();
    config.graphics_backend = .headless;
    config.audio.enable_audio = false;

    const emu = try Emulator.initWithConfig(allocator, &logger, config);
    defer emu.deinit();

    // Test initialization
    try emu.initialize();
    try testing.expectEqual(Emulator.EmulatorState.ready, emu.state);

    // Test start
    try emu.start();
    try testing.expectEqual(Emulator.EmulatorState.running, emu.state);
    try testing.expect(emu.is_running);

    // Test pause
    emu.pause();
    try testing.expectEqual(Emulator.EmulatorState.paused, emu.state);
    try testing.expect(emu.is_paused);

    // Test resume
    emu.resumeEmulation();
    try testing.expectEqual(Emulator.EmulatorState.running, emu.state);
    try testing.expect(!emu.is_paused);

    // Test stop
    emu.stop();
    try testing.expectEqual(Emulator.EmulatorState.stopped, emu.state);
    try testing.expect(!emu.is_running);
}
