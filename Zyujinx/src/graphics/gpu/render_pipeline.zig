// GPU Render Pipeline - Coordinates all Tier 2 GPU components
// Processes commands, manages textures/framebuffers, executes shaders
// This is the main entry point for rendering a frame

const std = @import("std");
const Allocator = std.mem.Allocator;

const CommandProcessor = @import("command_processor.zig").CommandProcessor;
const TextureCache = @import("texture_cache.zig").TextureCache;
const FramebufferManager = @import("framebuffer_manager.zig").FramebufferManager;
const ShaderExecutor = @import("../shader_executor.zig").ShaderExecutor;
const ShaderStage = @import("../shader_executor.zig").ShaderStage;
const ShaderInstruction = @import("../shader_executor.zig").ShaderInstruction;
const Opcode = @import("../shader_executor.zig").Opcode;

/// Graphics backend interface for host GPU operations
pub const GraphicsBackend = struct {
    const Self = @This();

    vtable: *const VTable,

    pub const VTable = struct {
        createShader: *const fn (ctx: *anyopaque, stage: ShaderStage, source: []const u8) u32,
        linkProgram: *const fn (ctx: *anyopaque, vs_id: u32, fs_id: ?u32) u32,
        useProgram: *const fn (ctx: *anyopaque, program_id: u32) void,

        uploadTexture: *const fn (ctx: *anyopaque, width: u32, height: u32, format: u32, data: []const u8) u32,
        bindTexture: *const fn (ctx: *anyopaque, slot: u32, tex_id: u32) void,

        createFramebuffer: *const fn (ctx: *anyopaque) u32,
        bindFramebuffer: *const fn (ctx: *anyopaque, fb_id: u32) void,

        setViewport: *const fn (ctx: *anyopaque, x: i32, y: i32, width: u32, height: u32) void,
        clearColor: *const fn (ctx: *anyopaque, r: f32, g: f32, b: f32, a: f32) void,

        drawArrays: *const fn (ctx: *anyopaque, mode: u32, first: i32, count: i32) void,
        drawElements: *const fn (ctx: *anyopaque, mode: u32, count: i32, type: u32, offset: u64) void,
    };

    pub fn createShader(self: Self, ctx: *anyopaque, stage: ShaderStage, source: []const u8) u32 {
        return self.vtable.createShader(ctx, stage, source);
    }

    pub fn linkProgram(self: Self, ctx: *anyopaque, vs_id: u32, fs_id: ?u32) u32 {
        return self.vtable.linkProgram(ctx, vs_id, fs_id);
    }

    pub fn useProgram(self: Self, ctx: *anyopaque, program_id: u32) void {
        self.vtable.useProgram(ctx, program_id);
    }

    pub fn uploadTexture(self: Self, ctx: *anyopaque, width: u32, height: u32, format: u32, data: []const u8) u32 {
        return self.vtable.uploadTexture(ctx, width, height, format, data);
    }

    pub fn bindTexture(self: Self, ctx: *anyopaque, slot: u32, tex_id: u32) void {
        self.vtable.bindTexture(ctx, slot, tex_id);
    }

    pub fn createFramebuffer(self: Self, ctx: *anyopaque) u32 {
        return self.vtable.createFramebuffer(ctx);
    }

    pub fn bindFramebuffer(self: Self, ctx: *anyopaque, fb_id: u32) void {
        self.vtable.bindFramebuffer(ctx, fb_id);
    }

    pub fn setViewport(self: Self, ctx: *anyopaque, x: i32, y: i32, width: u32, height: u32) void {
        self.vtable.setViewport(ctx, x, y, width, height);
    }

    pub fn clearColor(self: Self, ctx: *anyopaque, r: f32, g: f32, b: f32, a: f32) void {
        self.vtable.clearColor(ctx, r, g, b, a);
    }

    pub fn drawArrays(self: Self, ctx: *anyopaque, mode: u32, first: i32, count: i32) void {
        self.vtable.drawArrays(ctx, mode, first, count);
    }

    pub fn drawElements(self: Self, ctx: *anyopaque, mode: u32, count: i32, type_: u32, offset: u64) void {
        self.vtable.drawElements(ctx, mode, count, type_, offset);
    }
};

/// Maxwell GPU register addresses (simplified subset for rendering)
pub const MaxwellRegs = struct {
    // Viewport
    pub const VIEWPORT_X = 0x200;
    pub const VIEWPORT_Y = 0x204;
    pub const VIEWPORT_WIDTH = 0x208;
    pub const VIEWPORT_HEIGHT = 0x20C;

    // Clear color
    pub const CLEAR_COLOR_R = 0x360;
    pub const CLEAR_COLOR_G = 0x364;
    pub const CLEAR_COLOR_B = 0x368;
    pub const CLEAR_COLOR_A = 0x36C;

    // Render targets
    pub const RT0_ADDRESS_HIGH = 0x800;
    pub const RT0_ADDRESS_LOW = 0x804;
    pub const RT0_WIDTH = 0x808;
    pub const RT0_HEIGHT = 0x80C;
    pub const RT0_FORMAT = 0x810;

    // Depth/stencil
    pub const DEPTH_ADDRESS_HIGH = 0x900;
    pub const DEPTH_ADDRESS_LOW = 0x904;
    pub const DEPTH_FORMAT = 0x908;

    // Shader addresses
    pub const VERTEX_SHADER_ADDRESS_HIGH = 0xA00;
    pub const VERTEX_SHADER_ADDRESS_LOW = 0xA04;
    pub const FRAGMENT_SHADER_ADDRESS_HIGH = 0xA08;
    pub const FRAGMENT_SHADER_ADDRESS_LOW = 0xA0C;

    // Texture samplers
    pub const TEXTURE0_ADDRESS_HIGH = 0xB00;
    pub const TEXTURE0_ADDRESS_LOW = 0xB04;
    pub const TEXTURE0_WIDTH = 0xB08;
    pub const TEXTURE0_HEIGHT = 0xB0C;
    pub const TEXTURE0_FORMAT = 0xB10;

    // Draw commands
    pub const VERTEX_COUNT = 0xC00;
    pub const INDEX_COUNT = 0xC04;
    pub const DRAW_MODE = 0xC08;
    pub const DRAW_COMMAND = 0xC0C;
};

/// Render pipeline state
pub const RenderPipeline = struct {
    const Self = @This();

    allocator: Allocator,
    backend: GraphicsBackend,
    backend_ctx: *anyopaque,

    command_processor: CommandProcessor,
    texture_cache: TextureCache,
    framebuffer_manager: FramebufferManager,
    shader_executor: ShaderExecutor,

    // Current GPU state
    viewport: Viewport = .{ .x = 0, .y = 0, .width = 1280, .height = 720 },
    clear_color: [4]f32 = .{ 0.0, 0.0, 0.0, 1.0 },

    current_program: ?u32 = null,
    bound_textures: [8]?u32 = .{null} ** 8,

    // Statistics
    frames_rendered: u64 = 0,
    draw_calls: u64 = 0,
    triangles_rendered: u64 = 0,

    pub const Viewport = struct {
        x: i32,
        y: i32,
        width: u32,
        height: u32,
    };

    pub fn init(
        allocator: Allocator,
        backend: GraphicsBackend,
        backend_ctx: *anyopaque,
        gpu_memory: []u8,
    ) !*Self {
        _ = gpu_memory; // Not currently used by sub-components
        const self = try allocator.create(Self);
        errdefer allocator.destroy(self);

        self.* = .{
            .allocator = allocator,
            .backend = backend,
            .backend_ctx = backend_ctx,
            .command_processor = CommandProcessor.init(allocator),
            .texture_cache = try TextureCache.init(allocator),
            .framebuffer_manager = try FramebufferManager.init(allocator),
            .shader_executor = try ShaderExecutor.init(allocator, .GLSL),
        };

        return self;
    }

    pub fn deinit(self: *Self) void {
        self.command_processor.deinit();
        self.texture_cache.deinit();
        self.framebuffer_manager.deinit();
        self.shader_executor.deinit();
        self.allocator.destroy(self);
    }

    /// Process GPU commands from pushbuffer
    pub fn processPushBuffer(self: *Self, gpu_addr: u64, size: u32) !void {
        std.debug.print("[Pipeline] Processing pushbuffer at 0x{X} ({} bytes)\n", .{ gpu_addr, size });

        // Process commands through command processor
        try self.command_processor.processPushBuffer(gpu_addr, size);

        // Commands have updated GPU registers - now execute the actual rendering
        try self.executeRenderCommands();
    }

    /// Execute rendering based on current GPU state
    fn executeRenderCommands(self: *Self) !void {
        // Read GPU registers to determine what to render
        // This is simplified - real implementation would track register writes

        // Check if we have a draw command
        const draw_command = self.readRegister(MaxwellRegs.DRAW_COMMAND);
        if (draw_command == 0) return; // No draw pending

        // Setup viewport
        const vp_x = @as(i32, @intCast(self.readRegister(MaxwellRegs.VIEWPORT_X)));
        const vp_y = @as(i32, @intCast(self.readRegister(MaxwellRegs.VIEWPORT_Y)));
        const vp_w = self.readRegister(MaxwellRegs.VIEWPORT_WIDTH);
        const vp_h = self.readRegister(MaxwellRegs.VIEWPORT_HEIGHT);

        self.backend.setViewport(self.backend_ctx, vp_x, vp_y, vp_w, vp_h);

        // Setup render targets
        try self.setupRenderTargets();

        // Setup shaders
        try self.setupShaders();

        // Setup textures
        try self.setupTextures();

        // Execute draw call
        const draw_mode = self.readRegister(MaxwellRegs.DRAW_MODE);
        const vertex_count = @as(i32, @intCast(self.readRegister(MaxwellRegs.VERTEX_COUNT)));
        const index_count = @as(i32, @intCast(self.readRegister(MaxwellRegs.INDEX_COUNT)));

        if (index_count > 0) {
            // Indexed draw
            self.backend.drawElements(self.backend_ctx, draw_mode, index_count, 0x1403, 0); // GL_UNSIGNED_INT
            self.triangles_rendered += @intCast(index_count / 3);
        } else if (vertex_count > 0) {
            // Non-indexed draw
            self.backend.drawArrays(self.backend_ctx, draw_mode, 0, vertex_count);
            self.triangles_rendered += @intCast(vertex_count / 3);
        }

        self.draw_calls += 1;
    }

    /// Setup render targets from GPU state
    fn setupRenderTargets(self: *Self) !void {
        // Read RT0 configuration
        const rt0_addr_high = self.readRegister(MaxwellRegs.RT0_ADDRESS_HIGH);
        const rt0_addr_low = self.readRegister(MaxwellRegs.RT0_ADDRESS_LOW);
        const rt0_width = self.readRegister(MaxwellRegs.RT0_WIDTH);
        const rt0_height = self.readRegister(MaxwellRegs.RT0_HEIGHT);
        const rt0_format = self.readRegister(MaxwellRegs.RT0_FORMAT);

        if (rt0_addr_high == 0 and rt0_addr_low == 0) return; // No RT configured

        const rt0_addr = (@as(u64, rt0_addr_high) << 32) | rt0_addr_low;

        // Create/get framebuffer
        const fb = try self.framebuffer_manager.getFramebuffer(.{
            .width = rt0_width,
            .height = rt0_height,
            .color_targets = [_]?FramebufferManager.RenderTargetDescriptor{
                .{
                    .gpu_address = rt0_addr,
                    .width = rt0_width,
                    .height = rt0_height,
                    .format = rt0_format,
                    .samples = 1,
                },
                null,
                null,
                null,
                null,
                null,
                null,
                null,
            },
            .depth_stencil = null,
        });

        // Bind to host GPU
        self.backend.bindFramebuffer(self.backend_ctx, fb.host_fb_id);
    }

    /// Setup shaders from GPU state
    fn setupShaders(self: *Self) !void {
        // Read shader addresses
        const vs_addr_high = self.readRegister(MaxwellRegs.VERTEX_SHADER_ADDRESS_HIGH);
        const vs_addr_low = self.readRegister(MaxwellRegs.VERTEX_SHADER_ADDRESS_LOW);
        const fs_addr_high = self.readRegister(MaxwellRegs.FRAGMENT_SHADER_ADDRESS_HIGH);
        const fs_addr_low = self.readRegister(MaxwellRegs.FRAGMENT_SHADER_ADDRESS_LOW);

        if (vs_addr_high == 0 and vs_addr_low == 0) {
            // No shaders configured - use default passthrough
            try self.useDefaultShaders();
            return;
        }

        const vs_addr = (@as(u64, vs_addr_high) << 32) | vs_addr_low;
        const fs_addr = (@as(u64, fs_addr_high) << 32) | fs_addr_low;

        // Load and compile shaders
        // For now, use default shaders (real implementation would decode shader binary)
        _ = vs_addr;
        _ = fs_addr;
        try self.useDefaultShaders();
    }

    /// Use default passthrough shaders
    fn useDefaultShaders(self: *Self) !void {
        // Create simple passthrough vertex shader
        const vs_ir = [_]ShaderInstruction{
            .{ .opcode = .MOV, .dst = 0, .src1 = 1, .src2 = 0 }, // out_pos = in_pos
        };

        // Create simple texture sampling fragment shader
        const fs_ir = [_]ShaderInstruction{
            .{ .opcode = .TEX, .dst = 0, .src1 = 0, .src2 = 1 }, // out_color = texture(tex, uv)
        };

        // Compile shaders
        const vs = try self.shader_executor.compileShader(
            .Vertex,
            &vs_ir,
            struct {
                fn create(stage: ShaderStage, source: []const u8) u32 {
                    _ = stage;
                    _ = source;
                    return 1; // Placeholder
                }
            }.create,
        );

        const fs = try self.shader_executor.compileShader(
            .Fragment,
            &fs_ir,
            struct {
                fn create(stage: ShaderStage, source: []const u8) u32 {
                    _ = stage;
                    _ = source;
                    return 2; // Placeholder
                }
            }.create,
        );

        // Link program
        const program = try self.shader_executor.linkProgram(
            vs,
            fs,
            struct {
                fn link(vs_id: u32, fs_id: ?u32) u32 {
                    _ = vs_id;
                    _ = fs_id;
                    return 3; // Placeholder
                }
            }.link,
        );

        self.current_program = program.host_program_id;
        self.backend.useProgram(self.backend_ctx, program.host_program_id);
    }

    /// Setup textures from GPU state
    fn setupTextures(self: *Self) !void {
        // Read texture 0 configuration
        const tex0_addr_high = self.readRegister(MaxwellRegs.TEXTURE0_ADDRESS_HIGH);
        const tex0_addr_low = self.readRegister(MaxwellRegs.TEXTURE0_ADDRESS_LOW);
        const tex0_width = self.readRegister(MaxwellRegs.TEXTURE0_WIDTH);
        const tex0_height = self.readRegister(MaxwellRegs.TEXTURE0_HEIGHT);
        const tex0_format = self.readRegister(MaxwellRegs.TEXTURE0_FORMAT);

        if (tex0_addr_high == 0 and tex0_addr_low == 0) return; // No texture

        const tex0_addr = (@as(u64, tex0_addr_high) << 32) | tex0_addr_low;

        // Upload texture through cache
        const cached_tex = try self.texture_cache.uploadTexture(
            tex0_addr,
            tex0_width,
            tex0_height,
            tex0_format,
            false, // is_swizzled
            struct {
                fn upload(width: u32, height: u32, format: u32, data: []const u8) u32 {
                    _ = width;
                    _ = height;
                    _ = format;
                    _ = data;
                    return 100; // Placeholder
                }
            }.upload,
        );

        // Bind to texture unit 0
        self.backend.bindTexture(self.backend_ctx, 0, cached_tex.host_texture_id);
        self.bound_textures[0] = cached_tex.host_texture_id;
    }

    /// Read GPU register (stub - would access real GPU state)
    fn readRegister(self: *Self, offset: u32) u32 {
        _ = self;
        _ = offset;
        return 0; // Placeholder
    }

    /// Begin new frame
    pub fn beginFrame(self: *Self) void {
        // Clear default framebuffer
        self.backend.clearColor(
            self.backend_ctx,
            self.clear_color[0],
            self.clear_color[1],
            self.clear_color[2],
            self.clear_color[3],
        );

        self.frames_rendered += 1;
    }

    /// End current frame
    pub fn endFrame(self: *Self) void {
        // Swap buffers, present, etc. (handled by backend)

        // Print statistics periodically
        if (self.frames_rendered % 60 == 0) {
            std.debug.print(
                "[Pipeline] Frame {}, Draw Calls: {}, Triangles: {}\n",
                .{ self.frames_rendered, self.draw_calls, self.triangles_rendered },
            );
        }
    }

    /// Get rendering statistics
    pub fn getStats(self: *const Self) Stats {
        return .{
            .frames_rendered = self.frames_rendered,
            .draw_calls = self.draw_calls,
            .triangles_rendered = self.triangles_rendered,
            .texture_cache_hits = self.texture_cache.stats.cache_hits,
            .texture_cache_misses = self.texture_cache.stats.cache_misses,
            .shaders_compiled = self.shader_executor.shaders_compiled,
        };
    }

    /// Track a draw call (for external rendering that bypasses pipeline)
    pub fn trackDrawCall(self: *Self, triangle_count: u64) void {
        self.draw_calls += 1;
        self.triangles_rendered += triangle_count;
    }

    pub const Stats = struct {
        frames_rendered: u64,
        draw_calls: u64,
        triangles_rendered: u64,
        texture_cache_hits: u64,
        texture_cache_misses: u64,
        shaders_compiled: u64,
    };
};
