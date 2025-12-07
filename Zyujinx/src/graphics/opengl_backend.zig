// OpenGL Graphics Backend Implementation
// Provides GPU operations using OpenGL 3.3+ Core Profile
// Works on macOS, Linux, Windows

const std = @import("std");
const GraphicsBackend = @import("gpu/render_pipeline.zig").GraphicsBackend;
const ShaderStage = @import("shader_executor.zig").ShaderStage;
const ui = @import("ui");
const gl = ui.opengl.gl;

/// OpenGL backend context
pub const OpenGLBackend = struct {
    const Self = @This();

    // We'll use function pointers loaded at runtime
    // For now, these are stubs - real implementation would use SDL or GLFW

    pub fn init() Self {
        return .{};
    }

    pub fn deinit(self: *Self) void {
        _ = self;
    }

    /// Get GraphicsBackend interface
    pub fn getBackend(_: *Self) GraphicsBackend {
        return .{
            .vtable = &vtable,
        };
    }

    const vtable = GraphicsBackend.VTable{
        .createShader = createShader,
        .linkProgram = linkProgram,
        .useProgram = useProgram,
        .uploadTexture = uploadTexture,
        .bindTexture = bindTexture,
        .createFramebuffer = createFramebuffer,
        .bindFramebuffer = bindFramebuffer,
        .setViewport = setViewport,
        .clearColor = clearColor,
        .drawArrays = drawArrays,
        .drawElements = drawElements,
    };

    fn createShader(ctx: *anyopaque, stage: ShaderStage, source: []const u8) u32 {
        _ = ctx;

        std.debug.print("[OpenGL] Creating {} shader ({} bytes)\n", .{ stage, source.len });

        // Determine shader type
        const shader_type: u32 = switch (stage) {
            .Vertex => gl.GL_VERTEX_SHADER,
            .Fragment => gl.GL_FRAGMENT_SHADER,
            .Geometry => gl.GL_GEOMETRY_SHADER,
            .Compute => gl.GL_COMPUTE_SHADER,
        };

        // Create shader
        const shader_id = gl.glCreateShader(shader_type);
        if (shader_id == 0) {
            std.debug.print("[OpenGL] Failed to create shader\n", .{});
            return 0;
        }

        // Upload source code
        const source_ptr: [*:0]const u8 = @ptrCast(source.ptr);
        const source_array = [_][*:0]const u8{source_ptr};
        const length = [_]i32{@intCast(source.len)};
        gl.glShaderSource(shader_id, 1, &source_array, &length);

        // Compile shader
        gl.glCompileShader(shader_id);

        // Check compilation status
        var success: i32 = 0;
        gl.glGetShaderiv(shader_id, gl.GL_COMPILE_STATUS, @ptrCast(&success));
        if (success == 0) {
            var info_log: [512]u8 = undefined;
            gl.glGetShaderInfoLog(shader_id, 512, null, &info_log);
            std.debug.print("[OpenGL] Shader compilation failed: {s}\n", .{info_log});
            gl.glDeleteShader(shader_id);
            return 0;
        }

        return shader_id;
    }

    fn linkProgram(ctx: *anyopaque, vs_id: u32, fs_id: ?u32) u32 {
        _ = ctx;

        std.debug.print("[OpenGL] Linking program: VS={} FS={?}\n", .{ vs_id, fs_id });

        // Create program
        const program_id = gl.glCreateProgram();
        if (program_id == 0) {
            std.debug.print("[OpenGL] Failed to create program\n", .{});
            return 0;
        }

        // Attach shaders
        gl.glAttachShader(program_id, vs_id);
        if (fs_id) |fs| {
            gl.glAttachShader(program_id, fs);
        }

        // Link program
        gl.glLinkProgram(program_id);

        // Check link status
        var success: i32 = 0;
        gl.glGetProgramiv(program_id, gl.GL_LINK_STATUS, @ptrCast(&success));
        if (success == 0) {
            var info_log: [512]u8 = undefined;
            gl.glGetProgramInfoLog(program_id, 512, null, &info_log);
            std.debug.print("[OpenGL] Program linking failed: {s}\n", .{info_log});
            gl.glDeleteProgram(program_id);
            return 0;
        }

        // Detach shaders after linking (they're no longer needed)
        gl.glDetachShader(program_id, vs_id);
        if (fs_id) |fs| {
            gl.glDetachShader(program_id, fs);
        }

        return program_id;
    }

    fn useProgram(ctx: *anyopaque, program_id: u32) void {
        _ = ctx;
        std.debug.print("[OpenGL] Using program {}\n", .{program_id});
        gl.glUseProgram(program_id);
    }

    fn uploadTexture(ctx: *anyopaque, width: u32, height: u32, format: u32, data: []const u8) u32 {
        _ = ctx;

        std.debug.print("[OpenGL] Uploading texture {}x{} format=0x{X} ({} bytes)\n", .{
            width,
            height,
            format,
            data.len,
        });

        // Generate texture
        var texture_id: u32 = 0;
        gl.glGenTextures(1, @ptrCast(&texture_id));
        if (texture_id == 0) {
            std.debug.print("[OpenGL] Failed to generate texture\n", .{});
            return 0;
        }

        // Bind texture
        gl.glBindTexture(gl.GL_TEXTURE_2D, texture_id);

        // Upload texture data (assuming RGBA8 format for now)
        gl.glTexImage2D(
            gl.GL_TEXTURE_2D,
            0, // level
            @intCast(format), // internal format
            @intCast(width),
            @intCast(height),
            0, // border
            gl.GL_RGBA, // format
            gl.GL_UNSIGNED_BYTE, // type
            data.ptr,
        );

        // Set texture parameters
        gl.glTexParameteri(gl.GL_TEXTURE_2D, gl.GL_TEXTURE_MIN_FILTER, @intCast(gl.GL_LINEAR));
        gl.glTexParameteri(gl.GL_TEXTURE_2D, gl.GL_TEXTURE_MAG_FILTER, @intCast(gl.GL_LINEAR));
        gl.glTexParameteri(gl.GL_TEXTURE_2D, gl.GL_TEXTURE_WRAP_S, @intCast(gl.GL_CLAMP_TO_EDGE));
        gl.glTexParameteri(gl.GL_TEXTURE_2D, gl.GL_TEXTURE_WRAP_T, @intCast(gl.GL_CLAMP_TO_EDGE));

        return texture_id;
    }

    fn bindTexture(ctx: *anyopaque, slot: u32, tex_id: u32) void {
        _ = ctx;
        std.debug.print("[OpenGL] Binding texture {} to slot {}\n", .{ tex_id, slot });
        gl.glActiveTexture(gl.GL_TEXTURE0 + slot);
        gl.glBindTexture(gl.GL_TEXTURE_2D, tex_id);
    }

    fn createFramebuffer(ctx: *anyopaque) u32 {
        _ = ctx;
        std.debug.print("[OpenGL] Creating framebuffer\n", .{});
        var framebuffer_id: u32 = 0;
        gl.glGenFramebuffers(1, @ptrCast(&framebuffer_id));
        return framebuffer_id;
    }

    fn bindFramebuffer(ctx: *anyopaque, fb_id: u32) void {
        _ = ctx;
        std.debug.print("[OpenGL] Binding framebuffer {}\n", .{fb_id});
        gl.glBindFramebuffer(gl.GL_FRAMEBUFFER, fb_id);
    }

    fn setViewport(ctx: *anyopaque, x: i32, y: i32, width: u32, height: u32) void {
        _ = ctx;
        std.debug.print("[OpenGL] Viewport: ({}, {}) {}x{}\n", .{ x, y, width, height });
        gl.glViewport(x, y, @intCast(width), @intCast(height));
    }

    fn clearColor(ctx: *anyopaque, r: f32, g: f32, b: f32, a: f32) void {
        _ = ctx;
        std.debug.print("[OpenGL] Clear color: ({d:.2}, {d:.2}, {d:.2}, {d:.2})\n", .{ r, g, b, a });
        gl.glClearColor(r, g, b, a);
        gl.glClear(gl.GL_COLOR_BUFFER_BIT | gl.GL_DEPTH_BUFFER_BIT);
    }

    fn drawArrays(ctx: *anyopaque, mode: u32, first: i32, count: i32) void {
        _ = ctx;
        std.debug.print("[OpenGL] DrawArrays: mode=0x{X} first={} count={}\n", .{ mode, first, count });
        gl.glDrawArrays(mode, first, count);
    }

    fn drawElements(ctx: *anyopaque, mode: u32, count: i32, type_: u32, offset: u64) void {
        _ = ctx;
        std.debug.print("[OpenGL] DrawElements: mode=0x{X} count={} type=0x{X} offset={}\n", .{
            mode,
            count,
            type_,
            offset,
        });
        gl.glDrawElements(mode, count, type_, @ptrFromInt(offset));
    }
};
