// OpenGL Rendering Backend
// Connects GPU engines to actual OpenGL rendering
// Tier 2 Component - Brings GPU emulation to life

const std = @import("std");
const Allocator = std.mem.Allocator;
const graphics = @import("graphics.zig");
const gl = graphics.gl;
const maxwell3d = @import("gpu/engine/maxwell3d.zig");
const FramebufferManager = @import("gpu/framebuffer_manager.zig").FramebufferManager;
const TextureCache = @import("gpu/texture_cache.zig").TextureCache;
const VertexBufferManager = @import("gpu/vertex_buffer_manager.zig").VertexBufferManager;
const IndexBufferManager = @import("gpu/index_buffer_manager.zig").IndexBufferManager;
const TextureDescriptorParser = @import("gpu/texture_descriptor.zig").TextureDescriptorParser;
const GPUShaderCache = @import("gpu/shader_cache.zig").GPUShaderCache;

/// OpenGL state cache to avoid redundant state changes
pub const GLStateCache = struct {
    current_program: gl.GLuint = 0,
    current_fbo: gl.GLuint = 0,
    current_vao: gl.GLuint = 0,
    current_textures: [32]gl.GLuint = [_]gl.GLuint{0} ** 32,
    blend_enabled: bool = false,
    depth_test_enabled: bool = false,
    cull_enabled: bool = false,

    state_changes: u64 = 0,

    pub fn useProgram(self: *GLStateCache, program: gl.GLuint) void {
        if (self.current_program != program) {
            gl.glUseProgram(program);
            self.current_program = program;
            self.state_changes += 1;
        }
    }

    pub fn bindFramebuffer(self: *GLStateCache, fbo: gl.GLuint) void {
        if (self.current_fbo != fbo) {
            gl.glBindFramebuffer(gl.GL_FRAMEBUFFER, fbo);
            self.current_fbo = fbo;
            self.state_changes += 1;
        }
    }

    pub fn bindVertexArray(self: *GLStateCache, vao: gl.GLuint) void {
        if (self.current_vao != vao) {
            gl.glBindVertexArray(vao);
            self.current_vao = vao;
            self.state_changes += 1;
        }
    }

    pub fn bindTexture(self: *GLStateCache, unit: u32, texture: gl.GLuint) void {
        if (unit < 32 and self.current_textures[unit] != texture) {
            gl.glActiveTexture(gl.GL_TEXTURE0 + @as(gl.GLenum, @intCast(unit)));
            gl.glBindTexture(gl.GL_TEXTURE_2D, texture);
            self.current_textures[unit] = texture;
            self.state_changes += 1;
        }
    }

    pub fn setBlendEnabled(self: *GLStateCache, enabled: bool) void {
        if (self.blend_enabled != enabled) {
            if (enabled) {
                gl.glEnable(gl.GL_BLEND);
            } else {
                gl.glDisable(gl.GL_BLEND);
            }
            self.blend_enabled = enabled;
            self.state_changes += 1;
        }
    }

    pub fn setDepthTestEnabled(self: *GLStateCache, enabled: bool) void {
        if (self.depth_test_enabled != enabled) {
            if (enabled) {
                gl.glEnable(gl.GL_DEPTH_TEST);
            } else {
                gl.glDisable(gl.GL_DEPTH_TEST);
            }
            self.depth_test_enabled = enabled;
            self.state_changes += 1;
        }
    }

    pub fn setCullEnabled(self: *GLStateCache, enabled: bool) void {
        if (self.cull_enabled != enabled) {
            if (enabled) {
                gl.glEnable(gl.GL_CULL_FACE);
            } else {
                gl.glDisable(gl.GL_CULL_FACE);
            }
            self.cull_enabled = enabled;
            self.state_changes += 1;
        }
    }
};

/// OpenGL renderer - connects Maxwell GPU emulation to OpenGL
pub const OpenGLRenderer = struct {
    const Self = @This();

    allocator: Allocator,
    state_cache: GLStateCache,
    framebuffer_manager: *FramebufferManager,
    texture_cache: *TextureCache,
    vertex_buffer_manager: VertexBufferManager,
    index_buffer_manager: IndexBufferManager,
    shader_cache: *GPUShaderCache,

    // Guest memory for reading texture descriptors
    guest_memory: []const u8 = &[_]u8{},

    // Default resources
    default_vao: gl.GLuint = 0,
    default_program: gl.GLuint = 0,

    // Statistics
    frames_rendered: u64 = 0,
    draw_calls: u64 = 0,

    pub fn init(allocator: Allocator) !*Self {
        const self = try allocator.create(Self);
        errdefer allocator.destroy(self);

        const framebuffer_manager = try FramebufferManager.init(allocator);
        errdefer framebuffer_manager.deinit();

        const texture_cache = try TextureCache.init(allocator);
        errdefer texture_cache.deinit();

        const vertex_buffer_manager = try VertexBufferManager.init(allocator);
        errdefer vertex_buffer_manager.deinit();

        const index_buffer_manager = try IndexBufferManager.init(allocator);
        errdefer index_buffer_manager.deinit();

        const shader_cache = try allocator.create(GPUShaderCache);
        errdefer allocator.destroy(shader_cache);
        shader_cache.* = GPUShaderCache.init(allocator);

        self.* = .{
            .allocator = allocator,
            .state_cache = GLStateCache{},
            .framebuffer_manager = framebuffer_manager,
            .texture_cache = texture_cache,
            .vertex_buffer_manager = vertex_buffer_manager,
            .index_buffer_manager = index_buffer_manager,
            .shader_cache = shader_cache,
        };

        try self.initDefaultResources();

        return self;
    }

    pub fn setGuestMemory(self: *Self, memory: []const u8) void {
        self.guest_memory = memory;
    }

    pub fn deinit(self: *Self) void {
        if (self.default_vao != 0) {
            gl.glDeleteVertexArrays(1, &self.default_vao);
        }
        if (self.default_program != 0) {
            gl.glDeleteProgram(self.default_program);
        }

        self.shader_cache.deinit();
        self.index_buffer_manager.deinit();
        self.vertex_buffer_manager.deinit();
        self.texture_cache.deinit();
        self.framebuffer_manager.deinit();
        self.allocator.destroy(self.shader_cache);
        self.allocator.destroy(self);
    }

    fn initDefaultResources(self: *Self) !void {
        // Create default VAO
        gl.glGenVertexArrays(1, &self.default_vao);

        // Create default shader program (passthrough)
        const vertex_src =
            \\#version 330 core
            \\layout(location = 0) in vec3 position;
            \\layout(location = 1) in vec2 texCoord;
            \\out vec2 vTexCoord;
            \\void main() {
            \\    gl_Position = vec4(position, 1.0);
            \\    vTexCoord = texCoord;
            \\}
        ;

        const fragment_src =
            \\#version 330 core
            \\in vec2 vTexCoord;
            \\out vec4 fragColor;
            \\uniform sampler2D tex;
            \\void main() {
            \\    fragColor = texture(tex, vTexCoord);
            \\}
        ;

        const vertex_shader = try self.compileShader(gl.GL_VERTEX_SHADER, vertex_src);
        defer gl.glDeleteShader(vertex_shader);

        const fragment_shader = try self.compileShader(gl.GL_FRAGMENT_SHADER, fragment_src);
        defer gl.glDeleteShader(fragment_shader);

        self.default_program = gl.glCreateProgram();
        gl.glAttachShader(self.default_program, vertex_shader);
        gl.glAttachShader(self.default_program, fragment_shader);
        gl.glLinkProgram(self.default_program);

        var success: gl.GLint = 0;
        gl.glGetProgramiv(self.default_program, gl.GL_LINK_STATUS, &success);
        if (success == 0) {
            return error.ShaderLinkFailed;
        }
    }

    fn compileShader(self: *Self, shader_type: gl.GLenum, source: []const u8) !gl.GLuint {
        _ = self;
        const shader = gl.glCreateShader(shader_type);

        const source_ptr: [*c]const u8 = source.ptr;
        const source_len: gl.GLint = @intCast(source.len);
        gl.glShaderSource(shader, 1, @ptrCast(&source_ptr), &source_len);
        gl.glCompileShader(shader);

        var success: gl.GLint = 0;
        gl.glGetShaderiv(shader, gl.GL_COMPILE_STATUS, &success);
        if (success == 0) {
            gl.glDeleteShader(shader);
            return error.ShaderCompileFailed;
        }

        return shader;
    }

    /// Execute a draw command from Maxwell 3D engine
    pub fn executeDraw(
        self: *Self,
        state: *const maxwell3d.Maxwell3DState,
        topology: maxwell3d.PrimitiveTopology,
        first_vertex: u32,
        vertex_count: u32,
    ) !void {
        // Apply GPU state to OpenGL
        try self.applyState(state);

        // Perform the draw call
        const gl_topology = convertTopology(topology);
        gl.glDrawArrays(gl_topology, @intCast(first_vertex), @intCast(vertex_count));

        self.draw_calls += 1;
    }

    /// Execute an indexed draw command from Maxwell 3D engine
    pub fn executeDrawElements(
        self: *Self,
        state: *const maxwell3d.Maxwell3DState,
        topology: maxwell3d.PrimitiveTopology,
        index_count: u32,
        first_index: u32,
    ) !void {
        // Apply GPU state to OpenGL (including index buffer)
        try self.applyState(state);

        // Setup index buffer
        if (state.index_buffer_address != 0) {
            try self.setupIndexBuffer(state, index_count);
        }

        // Perform the indexed draw call
        const gl_topology = convertTopology(topology);
        const index_format: IndexBufferManager.IndexFormat = @enumFromInt(state.index_buffer_format);
        const gl_type = index_format.toGLType();
        const index_size = index_format.getSize();
        const offset = first_index * index_size;

        gl.glDrawElements(
            gl_topology,
            @intCast(index_count),
            gl_type,
            @ptrFromInt(offset),
        );

        self.draw_calls += 1;
    }

    /// Apply Maxwell GPU state to OpenGL
    fn applyState(self: *Self, state: *const maxwell3d.Maxwell3DState) !void {
        // Setup render targets and framebuffer
        try self.setupRenderTargets(state);

        // Compile and bind shaders
        try self.bindShaders(state);

        // Setup vertex buffers and attributes
        try self.setupVertexBuffers(state);

        // Blend state
        self.setupBlendState(state);

        // Depth and stencil testing
        self.setupDepthStencil(state);

        // Rasterizer state
        const cull_mode = state.rasterizer.cull_mode;
        self.state_cache.setCullEnabled(@intFromEnum(cull_mode) != 0);
        if (@intFromEnum(cull_mode) != 0) {
            const gl_cull = convertCullMode(cull_mode);
            gl.glCullFace(gl_cull);
        }

        const front_face: gl.GLenum = if (state.rasterizer.front_face_ccw) gl.GL_CCW else gl.GL_CW;
        gl.glFrontFace(front_face);

        // Polygon mode and line width
        self.setupPolygonMode(state);

        // Viewport and scissor
        self.setupViewport(state);
        self.setupScissor(state);

        // Primitive restart (for indexed rendering)
        self.setupPrimitiveRestart(state);

        // Bind textures
        try self.bindTextures(state);
    }

    /// Setup render targets from Maxwell state
    fn setupRenderTargets(self: *Self, state: *const maxwell3d.Maxwell3DState) !void {
        // Check if any render targets are configured
        var has_render_target = false;
        for (state.render_targets) |rt| {
            if (rt.enabled and rt.address != 0) {
                has_render_target = true;
                break;
            }
        }

        // Use default framebuffer if no render targets configured
        if (!has_render_target) {
            self.state_cache.bindFramebuffer(0);
            return;
        }

        // Build framebuffer configuration from Maxwell state
        const RenderTargetDescriptor = FramebufferManager.RenderTargetDescriptor;
        const DepthStencilDescriptor = FramebufferManager.DepthStencilDescriptor;

        // Set dimensions from first active render target
        self.framebuffer_manager.setDimensions(
            state.render_targets[0].width,
            state.render_targets[0].height,
        );
        self.framebuffer_manager.setSampleCount(1); // TODO: Read MSAA from state

        // Setup color targets (up to 8 MRT)
        for (state.render_targets, 0..) |rt, i| {
            if (!rt.enabled or rt.address == 0) {
                self.framebuffer_manager.setColorTarget(@intCast(i), null);
                continue;
            }

            const descriptor = RenderTargetDescriptor{
                .address = rt.address,
                .width = rt.width,
                .height = rt.height,
                .format = @enumFromInt(rt.format),
                .is_block_linear = (rt.array_mode != 0), // Simplified
                .gob_blocks_in_y = 1, // Default
                .layer_stride = rt.layer_stride,
                .array_mode = @enumFromInt(rt.array_mode),
            };
            self.framebuffer_manager.setColorTarget(@intCast(i), descriptor);
        }

        // Setup depth/stencil target
        if (state.depth_buffer.enabled and state.depth_buffer.address != 0) {
            const ds_descriptor = DepthStencilDescriptor{
                .address = state.depth_buffer.address,
                .width = state.render_targets[0].width,
                .height = state.render_targets[0].height,
                .format = @enumFromInt(state.depth_buffer.format),
                .is_block_linear = false,
                .gob_blocks_in_y = 1,
            };
            self.framebuffer_manager.setDepthStencil(ds_descriptor);
        } else {
            self.framebuffer_manager.setDepthStencil(null);
        }

        // Get or create framebuffer
        const fbo = try self.framebuffer_manager.getFramebuffer(&createFramebuffer);

        // Bind framebuffer
        self.state_cache.bindFramebuffer(fbo);
    }

    /// Setup viewport state from Maxwell registers
    /// Maxwell supports up to 16 viewports; we currently use viewport 0
    fn setupViewport(self: *Self, state: *const maxwell3d.Maxwell3DState) void {
        _ = self;

        // Set viewport rectangle
        gl.glViewport(
            @intFromFloat(state.viewport.x),
            @intFromFloat(state.viewport.y),
            @intFromFloat(state.viewport.width),
            @intFromFloat(state.viewport.height),
        );

        // Set depth range (near and far planes for depth mapping)
        gl.glDepthRangef(state.viewport.min_depth, state.viewport.max_depth);
    }

    /// Setup scissor test state from Maxwell registers
    /// Maxwell supports up to 16 scissor rectangles; we currently use scissor 0
    fn setupScissor(self: *Self, state: *const maxwell3d.Maxwell3DState) void {
        _ = self;

        if (state.scissor.enabled) {
            gl.glEnable(gl.GL_SCISSOR_TEST);

            // Set scissor rectangle (clipping region)
            gl.glScissor(
                state.scissor.x,
                state.scissor.y,
                @intCast(state.scissor.width),
                @intCast(state.scissor.height),
            );
        } else {
            gl.glDisable(gl.GL_SCISSOR_TEST);
        }
    }

    /// Setup polygon rendering mode and line width from Maxwell state
    /// Polygon mode determines how primitives are rasterized (filled, wireframe, points)
    fn setupPolygonMode(self: *Self, state: *const maxwell3d.Maxwell3DState) void {
        _ = self;

        // Convert Maxwell polygon mode to OpenGL
        // Maxwell uses OpenGL constants: 0x1B00=POINT, 0x1B01=LINE, 0x1B02=FILL
        const mode: gl.GLenum = switch (state.rasterizer.polygon_mode) {
            0x1B00 => gl.GL_POINT, // Draw vertices as points
            0x1B01 => gl.GL_LINE, // Draw edges as lines (wireframe)
            0x1B02 => gl.GL_FILL, // Draw filled polygons (default)
            else => gl.GL_FILL, // Default to filled
        };

        // Set polygon mode for front and back faces
        // Note: OpenGL 3.3+ requires setting GL_FRONT_AND_BACK together
        gl.glPolygonMode(gl.GL_FRONT_AND_BACK, mode);

        // Set line width for wireframe rendering
        // Valid range is typically [1.0, implementation-dependent max]
        gl.glLineWidth(state.rasterizer.line_width);
    }

    /// Setup depth and stencil testing from Maxwell state
    fn setupDepthStencil(self: *Self, state: *const maxwell3d.Maxwell3DState) void {
        // Depth testing
        if (state.depth_stencil.depth_test_enable) {
            gl.glEnable(gl.GL_DEPTH_TEST);
            const depth_func = convertCompareFunc(state.depth_stencil.depth_func);
            gl.glDepthFunc(depth_func);
        } else {
            gl.glDisable(gl.GL_DEPTH_TEST);
        }

        // Depth writes
        gl.glDepthMask(if (state.depth_stencil.depth_write_enable) gl.GL_TRUE else gl.GL_FALSE);

        // Stencil testing
        if (state.depth_stencil.stencil_test_enable) {
            gl.glEnable(gl.GL_STENCIL_TEST);

            // Stencil function (comparison) for front faces
            const stencil_func = convertCompareFunc(state.depth_stencil.stencil_front_func);
            gl.glStencilFunc(
                stencil_func,
                @intCast(state.depth_stencil.stencil_front_ref),
                state.depth_stencil.stencil_front_mask,
            );

            // Stencil operations (fail, zfail, zpass) - using defaults for now
            // TODO: Read stencil ops from Maxwell state registers
            gl.glStencilOp(gl.GL_KEEP, gl.GL_KEEP, gl.GL_KEEP);

            // Stencil write mask
            gl.glStencilMask(0xFF); // TODO: Read from Maxwell state
        } else {
            gl.glDisable(gl.GL_STENCIL_TEST);
        }

        // Update state cache
        self.state_cache.depth_test_enabled = state.depth_stencil.depth_test_enable;
    }

    /// Setup blend state from Maxwell registers
    fn setupBlendState(self: *Self, state: *const maxwell3d.Maxwell3DState) void {
        if (state.blend.enabled) {
            gl.glEnable(gl.GL_BLEND);

            // Set blend factors (how source and destination colors are combined)
            const src_rgb = convertBlendFactor(state.blend.func_src_rgb);
            const dst_rgb = convertBlendFactor(state.blend.func_dst_rgb);
            const src_alpha = convertBlendFactor(state.blend.func_src_alpha);
            const dst_alpha = convertBlendFactor(state.blend.func_dst_alpha);

            gl.glBlendFuncSeparate(src_rgb, dst_rgb, src_alpha, dst_alpha);

            // Set blend equations (how blended colors are calculated)
            const eq_rgb = convertBlendEquation(state.blend.equation_rgb);
            const eq_alpha = convertBlendEquation(state.blend.equation_alpha);
            gl.glBlendEquationSeparate(eq_rgb, eq_alpha);

            // Set blend color constants (used by CONSTANT_COLOR blend factors)
            gl.glBlendColor(
                state.blend.color[0],
                state.blend.color[1],
                state.blend.color[2],
                state.blend.color[3],
            );
        } else {
            gl.glDisable(gl.GL_BLEND);
        }

        // Color write masks (per-channel control)
        gl.glColorMask(
            if (state.blend.color_mask_r) gl.GL_TRUE else gl.GL_FALSE,
            if (state.blend.color_mask_g) gl.GL_TRUE else gl.GL_FALSE,
            if (state.blend.color_mask_b) gl.GL_TRUE else gl.GL_FALSE,
            if (state.blend.color_mask_a) gl.GL_TRUE else gl.GL_FALSE,
        );

        // Logic operations (for special effects and 2D operations)
        // Note: Logic ops and blending are mutually exclusive in OpenGL
        if (state.blend.logic_op_enable) {
            gl.glEnable(gl.GL_COLOR_LOGIC_OP);
            gl.glLogicOp(@intFromEnum(state.blend.logic_op));
        } else {
            gl.glDisable(gl.GL_COLOR_LOGIC_OP);
        }

        // Update state cache
        self.state_cache.blend_enabled = state.blend.enabled;
    }

    /// Setup primitive restart for indexed rendering
    /// Allows strip/fan topologies to be broken by a special index value
    fn setupPrimitiveRestart(self: *Self, state: *const maxwell3d.Maxwell3DState) void {
        _ = self;

        if (state.primitive_restart_enable) {
            gl.glEnable(gl.GL_PRIMITIVE_RESTART);
            gl.glPrimitiveRestartIndex(state.primitive_restart_index);
        } else {
            gl.glDisable(gl.GL_PRIMITIVE_RESTART);
        }
    }

    /// Callback to create OpenGL framebuffer
    fn createFramebuffer(config: *const FramebufferManager.FramebufferConfig) u32 {
        var fbo: gl.GLuint = 0;
        gl.glGenFramebuffers(1, &fbo);
        gl.glBindFramebuffer(gl.GL_FRAMEBUFFER, fbo);

        // Create and attach color textures
        for (config.color_targets, 0..) |maybe_rt, i| {
            if (maybe_rt) |rt| {
                var color_tex: gl.GLuint = 0;
                gl.glGenTextures(1, &color_tex);
                gl.glBindTexture(gl.GL_TEXTURE_2D, color_tex);

                // Convert Maxwell format to OpenGL format
                const gl_format = convertPixelFormat(rt.format);
                gl.glTexImage2D(
                    gl.GL_TEXTURE_2D,
                    0,
                    @intCast(gl_format.internal_format),
                    @intCast(rt.width),
                    @intCast(rt.height),
                    0,
                    gl_format.format,
                    gl_format.type,
                    null,
                );

                // Set texture parameters
                gl.glTexParameteri(gl.GL_TEXTURE_2D, gl.GL_TEXTURE_MIN_FILTER, gl.GL_LINEAR);
                gl.glTexParameteri(gl.GL_TEXTURE_2D, gl.GL_TEXTURE_MAG_FILTER, gl.GL_LINEAR);

                // Attach to framebuffer
                gl.glFramebufferTexture2D(
                    gl.GL_FRAMEBUFFER,
                    gl.GL_COLOR_ATTACHMENT0 + @as(gl.GLenum, @intCast(i)),
                    gl.GL_TEXTURE_2D,
                    color_tex,
                    0,
                );
            }
        }

        // Create and attach depth/stencil texture
        if (config.depth_stencil) |ds| {
            var depth_tex: gl.GLuint = 0;
            gl.glGenTextures(1, &depth_tex);
            gl.glBindTexture(gl.GL_TEXTURE_2D, depth_tex);

            const gl_format = convertDepthFormat(ds.format);
            gl.glTexImage2D(
                gl.GL_TEXTURE_2D,
                0,
                @intCast(gl_format.internal_format),
                @intCast(ds.width),
                @intCast(ds.height),
                0,
                gl_format.format,
                gl_format.type,
                null,
            );

            // Attach to framebuffer
            gl.glFramebufferTexture2D(
                gl.GL_FRAMEBUFFER,
                gl_format.attachment,
                gl.GL_TEXTURE_2D,
                depth_tex,
                0,
            );
        }

        // Check framebuffer completeness
        const status = gl.glCheckFramebufferStatus(gl.GL_FRAMEBUFFER);
        if (status != gl.GL_FRAMEBUFFER_COMPLETE) {
            std.log.warn("Framebuffer incomplete: 0x{X}", .{status});
        }

        return fbo;
    }

    /// Convert Maxwell pixel format to OpenGL format
    fn convertPixelFormat(format: FramebufferManager.PixelFormat) struct {
        internal_format: gl.GLenum,
        format: gl.GLenum,
        type: gl.GLenum,
    } {
        return switch (format) {
            .R8_UNORM => .{ .internal_format = gl.GL_R8, .format = gl.GL_RED, .type = gl.GL_UNSIGNED_BYTE },
            .R8G8_UNORM => .{ .internal_format = gl.GL_RG8, .format = gl.GL_RG, .type = gl.GL_UNSIGNED_BYTE },
            .R8G8B8A8_UNORM => .{ .internal_format = gl.GL_RGBA8, .format = gl.GL_RGBA, .type = gl.GL_UNSIGNED_BYTE },
            .R8G8B8X8_UNORM => .{ .internal_format = gl.GL_RGBA8, .format = gl.GL_RGBA, .type = gl.GL_UNSIGNED_BYTE },
            .B8G8R8A8_UNORM => .{ .internal_format = gl.GL_RGBA8, .format = gl.GL_BGRA, .type = gl.GL_UNSIGNED_BYTE },
            .B8G8R8X8_UNORM => .{ .internal_format = gl.GL_RGBA8, .format = gl.GL_BGRA, .type = gl.GL_UNSIGNED_BYTE },
            .R16G16B16A16_FLOAT => .{ .internal_format = gl.GL_RGBA16F, .format = gl.GL_RGBA, .type = gl.GL_HALF_FLOAT },
            .R32G32B32A32_FLOAT => .{ .internal_format = gl.GL_RGBA32F, .format = gl.GL_RGBA, .type = gl.GL_FLOAT },
            else => .{ .internal_format = gl.GL_RGBA8, .format = gl.GL_RGBA, .type = gl.GL_UNSIGNED_BYTE },
        };
    }

    /// Convert depth/stencil format to OpenGL format
    fn convertDepthFormat(format: FramebufferManager.DepthStencilFormat) struct {
        internal_format: gl.GLenum,
        format: gl.GLenum,
        type: gl.GLenum,
        attachment: gl.GLenum,
    } {
        return switch (format) {
            .D16_UNORM => .{
                .internal_format = gl.GL_DEPTH_COMPONENT16,
                .format = gl.GL_DEPTH_COMPONENT,
                .type = gl.GL_UNSIGNED_SHORT,
                .attachment = gl.GL_DEPTH_ATTACHMENT,
            },
            .D24_UNORM_S8_UINT => .{
                .internal_format = gl.GL_DEPTH24_STENCIL8,
                .format = gl.GL_DEPTH_STENCIL,
                .type = gl.GL_UNSIGNED_INT_24_8,
                .attachment = gl.GL_DEPTH_STENCIL_ATTACHMENT,
            },
            .D32_FLOAT => .{
                .internal_format = gl.GL_DEPTH_COMPONENT32F,
                .format = gl.GL_DEPTH_COMPONENT,
                .type = gl.GL_FLOAT,
                .attachment = gl.GL_DEPTH_ATTACHMENT,
            },
            .D32_FLOAT_S8_UINT => .{
                .internal_format = gl.GL_DEPTH32F_STENCIL8,
                .format = gl.GL_DEPTH_STENCIL,
                .type = gl.GL_FLOAT_32_UNSIGNED_INT_24_8_REV,
                .attachment = gl.GL_DEPTH_STENCIL_ATTACHMENT,
            },
            .S8_UINT => .{
                .internal_format = gl.GL_STENCIL_INDEX8,
                .format = gl.GL_STENCIL_INDEX,
                .type = gl.GL_UNSIGNED_BYTE,
                .attachment = gl.GL_STENCIL_ATTACHMENT,
            },
        };
    }

    /// Find shader size by scanning for EXIT instruction (0x50B0)
    fn findShaderSize(self: *Self, shader_addr: u64, max_size: usize) ?usize {
        const instruction_size = 8;
        var offset: usize = 0;
        const search_limit = @min(max_size, self.guest_memory.len - shader_addr);

        while (offset + instruction_size <= search_limit) : (offset += instruction_size) {
            // Read 64-bit instruction (little-endian)
            const base = shader_addr + offset;
            if (base + 8 > self.guest_memory.len) break;

            const instruction = std.mem.readInt(u64, self.guest_memory[base..][0..8], .little);
            const opcode = @as(u16, @truncate(instruction & 0xFFFF));

            // Check for EXIT instruction (0x50B0)
            if (opcode == 0x50B0) {
                return offset + instruction_size; // Include EXIT instruction
            }
        }

        return null; // No EXIT found within search limit
    }

    /// Compile and bind shaders from Maxwell state
    fn bindShaders(self: *Self, state: *const maxwell3d.Maxwell3DState) !void {
        // Skip if no guest memory or no shaders
        if (self.guest_memory.len == 0) return;
        if (state.vertex_shader_address == 0 or state.fragment_shader_address == 0) {
            // Use default program if no shaders specified
            self.state_cache.useProgram(self.default_program);
            return;
        }

        // Read vertex shader bytecode from guest memory
        const vs_addr = state.vertex_shader_address;
        const fs_addr = state.fragment_shader_address;

        // Validate addresses are within guest memory
        if (vs_addr >= self.guest_memory.len or fs_addr >= self.guest_memory.len) {
            std.log.warn("Shader address out of bounds: VS=0x{X}, FS=0x{X}", .{ vs_addr, fs_addr });
            self.state_cache.useProgram(self.default_program);
            return;
        }

        // Determine shader sizes by scanning for EXIT instruction (0x50B0)
        // Maxwell instructions are 8 bytes each
        const max_shader_size = 1024 * 1024; // 1MB max per shader
        const instruction_size = 8;

        // Find vertex shader size
        const vs_size = self.findShaderSize(vs_addr, max_shader_size) orelse {
            std.log.warn("Could not find vertex shader end marker at 0x{X}", .{vs_addr});
            self.state_cache.useProgram(self.default_program);
            return;
        };
        const vertex_bytecode = self.guest_memory[vs_addr..][0..vs_size];

        // Find fragment shader size
        const fs_size = self.findShaderSize(fs_addr, max_shader_size) orelse {
            std.log.warn("Could not find fragment shader end marker at 0x{X}", .{fs_addr});
            self.state_cache.useProgram(self.default_program);
            return;
        };
        const fragment_bytecode = self.guest_memory[fs_addr..][0..fs_size];

        // Compile and link shaders via cache
        const program = self.shader_cache.getOrLinkProgram(
            vertex_bytecode,
            fragment_bytecode,
        ) catch |err| {
            std.log.warn("Shader compilation failed: {}", .{err});
            self.state_cache.useProgram(self.default_program);
            return;
        };

        // Bind the compiled program
        self.state_cache.useProgram(program);
    }

    /// Bind textures from Maxwell state
    fn bindTextures(self: *Self, state: *const maxwell3d.Maxwell3DState) !void {
        // Skip if no guest memory available
        if (self.guest_memory.len == 0) return;

        // Bind textures for each active slot
        for (0..32) |slot| {
            const tic_index = state.texture_bindings[slot];
            const tsc_index = state.sampler_bindings[slot];

            // Skip unbound slots
            if (tic_index == 0 and tsc_index == 0) continue;

            // Calculate TIC address
            const tic_offset = state.tic_pool_address + (tic_index * 32); // TIC is 32 bytes
            if (tic_offset >= self.guest_memory.len) continue;

            // Parse TIC descriptor
            const tic = TextureDescriptorParser.parseTICFromMemory(
                self.guest_memory,
                @intCast(tic_offset),
            ) catch |err| {
                std.log.warn("Failed to parse TIC at offset 0x{X}: {}", .{ tic_offset, err });
                continue;
            };

            // Convert to generic descriptor
            const descriptor = TextureDescriptorParser.ticToDescriptor(tic);

            // Read texture data from guest memory and upload to OpenGL
            const texture_id = self.uploadTextureData(descriptor) catch |err| {
                std.log.warn("Failed to upload texture {}: {}", .{ slot, err });
                self.state_cache.bindTexture(@intCast(slot), 0);
                continue;
            };

            // Bind uploaded texture
            self.state_cache.bindTexture(@intCast(slot), texture_id);
        }
    }

    /// Upload texture data from guest memory to OpenGL
    fn uploadTextureData(self: *Self, descriptor: TextureDescriptor) !u32 {
        // Skip if texture address is invalid
        if (descriptor.address == 0 or descriptor.address >= self.guest_memory.len) {
            return error.InvalidTextureAddress;
        }

        // Calculate texture data size (simplified, no mipmap support yet)
        const pixel_format = descriptor.format;
        const bpp = getBytesPerPixel(pixel_format);
        const texture_size = descriptor.width * descriptor.height * descriptor.depth * bpp;

        // Ensure texture data is within guest memory bounds
        if (descriptor.address + texture_size > self.guest_memory.len) {
            return error.TextureDataOutOfBounds;
        }

        // Get texture data from guest memory
        const texture_data = self.guest_memory[descriptor.address..][0..texture_size];

        // Check if texture is already cached
        const cache_result = try self.texture_cache.getOrCreateTexture(descriptor);
        if (cache_result.is_cached) {
            return cache_result.texture_id;
        }

        // Upload new texture to OpenGL
        const texture_id = cache_result.texture_id;
        gl.glBindTexture(gl.GL_TEXTURE_2D, texture_id);

        // Convert Maxwell format to OpenGL format
        const gl_format = convertPixelFormatToGL(pixel_format);

        // Upload texture data
        if (descriptor.is_block_linear) {
            // Block-linear textures need deswizzling
            // For now, skip block-linear textures (would need swizzle.zig)
            std.log.warn("Block-linear texture deswizzling not yet implemented", .{});
            return texture_id;
        } else {
            // Pitch-linear (linear) textures can be uploaded directly
            gl.glTexImage2D(
                gl.GL_TEXTURE_2D,
                0, // mipmap level
                @intCast(gl_format.internal_format),
                @intCast(descriptor.width),
                @intCast(descriptor.height),
                0, // border
                gl_format.format,
                gl_format.type,
                texture_data.ptr,
            );
        }

        // Set texture parameters
        gl.glTexParameteri(gl.GL_TEXTURE_2D, gl.GL_TEXTURE_MIN_FILTER, gl.GL_LINEAR);
        gl.glTexParameteri(gl.GL_TEXTURE_2D, gl.GL_TEXTURE_MAG_FILTER, gl.GL_LINEAR);
        gl.glTexParameteri(gl.GL_TEXTURE_2D, gl.GL_TEXTURE_WRAP_S, gl.GL_REPEAT);
        gl.glTexParameteri(gl.GL_TEXTURE_2D, gl.GL_TEXTURE_WRAP_T, gl.GL_REPEAT);

        return texture_id;
    }

    /// Get bytes per pixel for a format
    fn getBytesPerPixel(pixel_format: format.PixelFormat) u32 {
        return switch (pixel_format) {
            .R8_UNORM, .R8_SNORM, .R8_UINT, .R8_SINT => 1,
            .R16_UNORM, .R16_SNORM, .R16_UINT, .R16_SINT, .R16_FLOAT => 2,
            .R8G8_UNORM, .R8G8_SNORM, .R8G8_UINT, .R8G8_SINT => 2,
            .R32_UINT, .R32_SINT, .R32_FLOAT => 4,
            .R16G16_UNORM, .R16G16_SNORM, .R16G16_UINT, .R16G16_SINT, .R16G16_FLOAT => 4,
            .R8G8B8A8_UNORM, .R8G8B8A8_SNORM, .R8G8B8A8_UINT, .R8G8B8A8_SINT, .R8G8B8A8_SRGB => 4,
            .B8G8R8A8_UNORM, .B8G8R8A8_SRGB => 4,
            .R16G16B16A16_UNORM, .R16G16B16A16_SNORM, .R16G16B16A16_UINT, .R16G16B16A16_SINT, .R16G16B16A16_FLOAT => 8,
            .R32G32_UINT, .R32G32_SINT, .R32G32_FLOAT => 8,
            .R32G32B32A32_UINT, .R32G32B32A32_SINT, .R32G32B32A32_FLOAT => 16,
            else => 4, // Default to 4 bytes for unknown formats
        };
    }

    /// Convert pixel format to OpenGL format
    fn convertPixelFormatToGL(pixel_format: format.PixelFormat) struct { internal_format: u32, format: u32, type: u32 } {
        return switch (pixel_format) {
            .R8_UNORM => .{ .internal_format = gl.GL_R8, .format = gl.GL_RED, .type = gl.GL_UNSIGNED_BYTE },
            .R8G8_UNORM => .{ .internal_format = gl.GL_RG8, .format = gl.GL_RG, .type = gl.GL_UNSIGNED_BYTE },
            .R8G8B8A8_UNORM => .{ .internal_format = gl.GL_RGBA8, .format = gl.GL_RGBA, .type = gl.GL_UNSIGNED_BYTE },
            .R8G8B8A8_SRGB => .{ .internal_format = gl.GL_SRGB8_ALPHA8, .format = gl.GL_RGBA, .type = gl.GL_UNSIGNED_BYTE },
            .B8G8R8A8_UNORM => .{ .internal_format = gl.GL_RGBA8, .format = gl.GL_BGRA, .type = gl.GL_UNSIGNED_BYTE },
            .B8G8R8A8_SRGB => .{ .internal_format = gl.GL_SRGB8_ALPHA8, .format = gl.GL_BGRA, .type = gl.GL_UNSIGNED_BYTE },
            .R16_FLOAT => .{ .internal_format = gl.GL_R16F, .format = gl.GL_RED, .type = gl.GL_HALF_FLOAT },
            .R16G16_FLOAT => .{ .internal_format = gl.GL_RG16F, .format = gl.GL_RG, .type = gl.GL_HALF_FLOAT },
            .R16G16B16A16_FLOAT => .{ .internal_format = gl.GL_RGBA16F, .format = gl.GL_RGBA, .type = gl.GL_HALF_FLOAT },
            .R32_FLOAT => .{ .internal_format = gl.GL_R32F, .format = gl.GL_RED, .type = gl.GL_FLOAT },
            .R32G32_FLOAT => .{ .internal_format = gl.GL_RG32F, .format = gl.GL_RG, .type = gl.GL_FLOAT },
            .R32G32B32A32_FLOAT => .{ .internal_format = gl.GL_RGBA32F, .format = gl.GL_RGBA, .type = gl.GL_FLOAT },
            else => .{ .internal_format = gl.GL_RGBA8, .format = gl.GL_RGBA, .type = gl.GL_UNSIGNED_BYTE },
        };
    }

    /// Setup vertex buffers from Maxwell state (OLD - WILL BE REPLACED)
    fn setupVertexBuffers(self: *Self, state: *const maxwell3d.Maxwell3DState) !void {
        // Skip if no guest memory available
        if (self.guest_memory.len == 0) return;

        // Setup each active vertex buffer
        for (state.vertex_buffers, 0..) |vb, slot| {
            if (vb.start_address == 0 or vb.stride == 0) continue;

            // Calculate buffer size (conservative estimate)
            const buffer_size = if (vb.end_address > vb.start_address)
                @as(u32, @intCast(vb.end_address - vb.start_address))
            else
                64 * 1024; // Default 64KB if no end address

            // Create descriptor
            const descriptor = VertexBufferManager.VertexBufferDescriptor{
                .guest_address = vb.start_address,
                .size = buffer_size,
                .stride = vb.stride,
                .divisor = vb.divisor,
            };

            // Upload vertex buffer
            const vbo_id = self.vertex_buffer_manager.uploadVertexBuffer(
                descriptor,
                self.guest_memory,
            ) catch |err| {
                std.log.warn("Failed to upload vertex buffer {}: {}", .{ slot, err });
                continue;
            };

            // Bind vertex buffer
            gl.glBindBuffer(gl.GL_ARRAY_BUFFER, vbo_id);

            // Setup vertex attributes for this buffer
            try self.setupVertexAttributes(state, @intCast(slot));
        }
    }

    /// Setup vertex attributes from Maxwell state
    fn setupVertexAttributes(self: *Self, state: *const maxwell3d.Maxwell3DState, buffer_index: u32) !void {
        _ = self;

        // Configure each vertex attribute that uses this buffer
        for (state.vertex_attribs, 0..) |attrib, attr_index| {
            if (attrib.buffer_index != buffer_index) continue;
            if (attrib.is_constant == 1) continue; // Skip constant attributes

            // Determine OpenGL type and size
            const gl_type = switch (attrib.type) {
                0 => gl.GL_FLOAT,
                1 => gl.GL_INT,
                2 => gl.GL_UNSIGNED_INT,
                3 => gl.GL_SHORT,
                4 => gl.GL_UNSIGNED_SHORT,
                5 => gl.GL_BYTE,
                6 => gl.GL_UNSIGNED_BYTE,
                else => gl.GL_FLOAT,
            };

            const component_count = @min(@as(i32, @intCast(attrib.size)), 4);
            if (component_count == 0) continue;

            // Enable vertex attribute
            gl.glEnableVertexAttribArray(@intCast(attr_index));

            // Set attribute pointer
            gl.glVertexAttribPointer(
                @intCast(attr_index),
                component_count,
                gl_type,
                gl.GL_FALSE,
                @intCast(state.vertex_buffers[buffer_index].stride),
                @ptrFromInt(attrib.offset),
            );

            // Set divisor for instanced rendering
            if (state.vertex_buffers[buffer_index].divisor > 0) {
                gl.glVertexAttribDivisor(
                    @intCast(attr_index),
                    state.vertex_buffers[buffer_index].divisor,
                );
            }
        }
    }

    /// Setup index buffer from Maxwell state
    fn setupIndexBuffer(self: *Self, state: *const maxwell3d.Maxwell3DState, index_count: u32) !void {
        // Skip if no guest memory or no index buffer
        if (self.guest_memory.len == 0) return;
        if (state.index_buffer_address == 0) return;

        // Create descriptor
        const index_format: IndexBufferManager.IndexFormat = @enumFromInt(state.index_buffer_format);
        const descriptor = IndexBufferManager.IndexBufferDescriptor{
            .guest_address = state.index_buffer_address,
            .count = index_count,
            .format = index_format,
        };

        // Upload index buffer
        const ebo_id = self.index_buffer_manager.uploadIndexBuffer(
            descriptor,
            self.guest_memory,
        ) catch |err| {
            std.log.warn("Failed to upload index buffer: {}", .{err});
            return;
        };

        // Bind index buffer
        self.index_buffer_manager.bindIndexBuffer(ebo_id);
    }

    /// Clear color buffer
    pub fn clearColor(self: *Self, color: [4]f32) void {
        _ = self;
        gl.glClearColor(color[0], color[1], color[2], color[3]);
        gl.glClear(gl.GL_COLOR_BUFFER_BIT);
    }

    /// Clear depth/stencil buffer
    pub fn clearDepthStencil(self: *Self, depth: f32, stencil: u8) void {
        _ = self;
        gl.glClearDepth(depth);
        gl.glClearStencil(@intCast(stencil));
        gl.glClear(gl.GL_DEPTH_BUFFER_BIT | gl.GL_STENCIL_BUFFER_BIT);
    }

    /// Present frame
    pub fn present(self: *Self) void {
        self.frames_rendered += 1;
        self.framebuffer_manager.nextFrame();
        self.texture_cache.nextFrame();
        self.vertex_buffer_manager.advanceFrame();
        self.index_buffer_manager.advanceFrame();
    }

    /// Get statistics
    pub fn getStats(self: *const Self) struct {
        frames_rendered: u64,
        draw_calls: u64,
        state_changes: u64,
        fbo_cache_hits: u64,
        texture_cache_hits: u64,
    } {
        const fb_stats = self.framebuffer_manager.getStats();
        const tex_stats = self.texture_cache.getStats();

        return .{
            .frames_rendered = self.frames_rendered,
            .draw_calls = self.draw_calls,
            .state_changes = self.state_cache.state_changes,
            .fbo_cache_hits = fb_stats.cache_hits,
            .texture_cache_hits = tex_stats.cache_hits,
        };
    }
};

/// Convert Maxwell primitive topology to OpenGL
fn convertTopology(topology: maxwell3d.PrimitiveTopology) gl.GLenum {
    return switch (topology) {
        .Points => gl.GL_POINTS,
        .Lines => gl.GL_LINES,
        .LineLoop => gl.GL_LINE_LOOP,
        .LineStrip => gl.GL_LINE_STRIP,
        .Triangles => gl.GL_TRIANGLES,
        .TriangleStrip => gl.GL_TRIANGLE_STRIP,
        .TriangleFan => gl.GL_TRIANGLE_FAN,
        .Quads => gl.GL_QUADS,
        .QuadStrip => gl.GL_QUAD_STRIP,
        .Polygon => gl.GL_POLYGON,
        .LinesAdjacency => gl.GL_LINES_ADJACENCY,
        .LineStripAdjacency => gl.GL_LINE_STRIP_ADJACENCY,
        .TrianglesAdjacency => gl.GL_TRIANGLES_ADJACENCY,
        .TriangleStripAdjacency => gl.GL_TRIANGLE_STRIP_ADJACENCY,
        .Patches => gl.GL_PATCHES,
    };
}

/// Convert Maxwell blend equation to OpenGL
fn convertBlendEquation(eq: maxwell3d.BlendEquation) gl.GLenum {
    return switch (eq) {
        .Add => gl.GL_FUNC_ADD,
        .Subtract => gl.GL_FUNC_SUBTRACT,
        .ReverseSubtract => gl.GL_FUNC_REVERSE_SUBTRACT,
        .Min => gl.GL_MIN,
        .Max => gl.GL_MAX,
    };
}

/// Convert Maxwell blend factor to OpenGL
fn convertBlendFactor(factor: maxwell3d.BlendFactor) gl.GLenum {
    return switch (factor) {
        .Zero => gl.GL_ZERO,
        .One => gl.GL_ONE,
        .SrcColor => gl.GL_SRC_COLOR,
        .OneMinusSrcColor => gl.GL_ONE_MINUS_SRC_COLOR,
        .SrcAlpha => gl.GL_SRC_ALPHA,
        .OneMinusSrcAlpha => gl.GL_ONE_MINUS_SRC_ALPHA,
        .DstAlpha => gl.GL_DST_ALPHA,
        .OneMinusDstAlpha => gl.GL_ONE_MINUS_DST_ALPHA,
        .DstColor => gl.GL_DST_COLOR,
        .OneMinusDstColor => gl.GL_ONE_MINUS_DST_COLOR,
        .ConstantColor => gl.GL_CONSTANT_COLOR,
        .OneMinusConstantColor => gl.GL_ONE_MINUS_CONSTANT_COLOR,
        .ConstantAlpha => gl.GL_CONSTANT_ALPHA,
        .OneMinusConstantAlpha => gl.GL_ONE_MINUS_CONSTANT_ALPHA,
    };
}

/// Convert Maxwell compare function to OpenGL
fn convertCompareFunc(func: maxwell3d.CompareFunc) gl.GLenum {
    return switch (func) {
        .Never => gl.GL_NEVER,
        .Less => gl.GL_LESS,
        .Equal => gl.GL_EQUAL,
        .Lequal => gl.GL_LEQUAL,
        .Greater => gl.GL_GREATER,
        .NotEqual => gl.GL_NOTEQUAL,
        .Gequal => gl.GL_GEQUAL,
        .Always => gl.GL_ALWAYS,
    };
}

/// Convert Maxwell cull mode to OpenGL
fn convertCullMode(mode: maxwell3d.CullMode) gl.GLenum {
    return switch (mode) {
        .None => gl.GL_FRONT_AND_BACK, // Won't be used since culling is disabled
        .Front => gl.GL_FRONT,
        .Back => gl.GL_BACK,
        .FrontAndBack => gl.GL_FRONT_AND_BACK,
    };
}
