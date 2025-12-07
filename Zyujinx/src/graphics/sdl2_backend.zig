// SDL2 OpenGL Backend - Real graphics implementation
// Uses SDL2 for window creation and OpenGL 3.3+ for rendering
// Replaces the stub backend with actual GPU calls

const std = @import("std");
const ui = @import("ui");
const c = ui.sdl2.c;
const gl = ui.opengl.gl;

const GraphicsBackend = @import("gpu/render_pipeline.zig").GraphicsBackend;
const ShaderStage = @import("shader_executor.zig").ShaderStage;

// OpenGL constants from translated bindings
const GL_VERTEX_SHADER = gl.GL_VERTEX_SHADER;
const GL_FRAGMENT_SHADER = gl.GL_FRAGMENT_SHADER;
const GL_COMPILE_STATUS = gl.GL_COMPILE_STATUS;
const GL_LINK_STATUS = gl.GL_LINK_STATUS;
const GL_TEXTURE_2D = gl.GL_TEXTURE_2D;
const GL_TEXTURE0 = gl.GL_TEXTURE0;
const GL_TEXTURE_MIN_FILTER = gl.GL_TEXTURE_MIN_FILTER;
const GL_TEXTURE_MAG_FILTER = gl.GL_TEXTURE_MAG_FILTER;
const GL_TEXTURE_WRAP_S = gl.GL_TEXTURE_WRAP_S;
const GL_TEXTURE_WRAP_T = gl.GL_TEXTURE_WRAP_T;
const GL_LINEAR = gl.GL_LINEAR;
const GL_REPEAT = gl.GL_REPEAT;
const GL_RGBA = gl.GL_RGBA;
const GL_RGB = gl.GL_RGB;
const GL_UNSIGNED_BYTE = gl.GL_UNSIGNED_BYTE;
const GL_FRAMEBUFFER = gl.GL_FRAMEBUFFER;
const GL_COLOR_BUFFER_BIT = gl.GL_COLOR_BUFFER_BIT;
const GL_DEPTH_BUFFER_BIT = gl.GL_DEPTH_BUFFER_BIT;
const GL_TRIANGLES = gl.GL_TRIANGLES;
const GL_ARRAY_BUFFER = gl.GL_ARRAY_BUFFER;
const GL_STATIC_DRAW = gl.GL_STATIC_DRAW;
const GL_FLOAT = gl.GL_FLOAT;
const GL_FALSE = gl.GL_FALSE;
const GL_DEPTH_TEST = gl.GL_DEPTH_TEST;
const GL_BLEND = gl.GL_BLEND;
const GL_SRC_ALPHA = gl.GL_SRC_ALPHA;
const GL_ONE_MINUS_SRC_ALPHA = gl.GL_ONE_MINUS_SRC_ALPHA;
const GL_VERSION = gl.GL_VERSION;
const GL_SHADING_LANGUAGE_VERSION = gl.GL_SHADING_LANGUAGE_VERSION;

// OpenGL 1.x/2.x functions from translated bindings
const glEnable = gl.glEnable;
const glBlendFunc = gl.glBlendFunc;
const glGetString = gl.glGetString;
const glClearColor = gl.glClearColor;
const glClear = gl.glClear;
const glViewport = gl.glViewport;
const glDrawArrays = gl.glDrawArrays;
const glDrawElements = gl.glDrawElements;
const glTexImage2D = gl.glTexImage2D;
const glTexParameteri = gl.glTexParameteri;
const glBindTexture = gl.glBindTexture;
const glActiveTexture = gl.glActiveTexture;
const glGenTextures = gl.glGenTextures;

// OpenGL 3.0+ functions (not in translated bindings - need extern)
extern fn glCreateShader(shaderType: gl.GLenum) gl.GLuint;
extern fn glShaderSource(shader: gl.GLuint, count: gl.GLsizei, string: [*c]const [*c]const gl.GLchar, length: [*c]const gl.GLint) void;
extern fn glCompileShader(shader: gl.GLuint) void;
extern fn glGetShaderiv(shader: gl.GLuint, pname: gl.GLenum, params: [*c]gl.GLint) void;
extern fn glGetShaderInfoLog(shader: gl.GLuint, maxLength: gl.GLsizei, length: [*c]gl.GLsizei, infoLog: [*c]gl.GLchar) void;
extern fn glCreateProgram() gl.GLuint;
extern fn glAttachShader(program: gl.GLuint, shader: gl.GLuint) void;
extern fn glLinkProgram(program: gl.GLuint) void;
extern fn glGetProgramiv(program: gl.GLuint, pname: gl.GLenum, params: [*c]gl.GLint) void;
extern fn glGetProgramInfoLog(program: gl.GLuint, maxLength: gl.GLsizei, length: [*c]gl.GLsizei, infoLog: [*c]gl.GLchar) void;
extern fn glUseProgram(program: gl.GLuint) void;
extern fn glGenFramebuffers(n: gl.GLsizei, framebuffers: [*c]gl.GLuint) void;
extern fn glBindFramebuffer(target: gl.GLenum, framebuffer: gl.GLuint) void;
extern fn glGenBuffers(n: gl.GLsizei, buffers: [*c]gl.GLuint) void;
extern fn glBindBuffer(target: gl.GLenum, buffer: gl.GLuint) void;
extern fn glBufferData(target: gl.GLenum, size: gl.GLsizeiptr, data: ?*const anyopaque, usage: gl.GLenum) void;
extern fn glGenVertexArrays(n: gl.GLsizei, arrays: [*c]gl.GLuint) void;
extern fn glBindVertexArray(array: gl.GLuint) void;
extern fn glVertexAttribPointer(index: gl.GLuint, size: gl.GLint, type_: gl.GLenum, normalized: gl.GLboolean, stride: gl.GLsizei, pointer: ?*const anyopaque) void;
extern fn glEnableVertexAttribArray(index: gl.GLuint) void;

// Export for demo use
pub const bindVertexArray = glBindVertexArray;

/// SDL2 + OpenGL backend
pub const SDL2Backend = struct {
    const Self = @This();

    allocator: std.mem.Allocator,
    window: *c.SDL_Window,
    gl_context: c.SDL_GLContext,

    // OpenGL state
    current_program: gl.GLuint = 0,
    current_vao: gl.GLuint = 0,

    // Statistics
    draw_calls: u64 = 0,
    state_changes: u64 = 0,

    pub fn init(allocator: std.mem.Allocator, title: [*:0]const u8, width: i32, height: i32) !*Self {
        // Initialize SDL
        if (c.SDL_Init(c.SDL_INIT_VIDEO) < 0) {
            std.debug.print("SDL_Init failed: {s}\n", .{c.SDL_GetError()});
            return error.SDLInitFailed;
        }

        // Set OpenGL attributes
        _ = c.SDL_GL_SetAttribute(c.SDL_GL_CONTEXT_MAJOR_VERSION, 3);
        _ = c.SDL_GL_SetAttribute(c.SDL_GL_CONTEXT_MINOR_VERSION, 3);
        _ = c.SDL_GL_SetAttribute(c.SDL_GL_CONTEXT_PROFILE_MASK, c.SDL_GL_CONTEXT_PROFILE_CORE);
        _ = c.SDL_GL_SetAttribute(c.SDL_GL_DOUBLEBUFFER, 1);
        _ = c.SDL_GL_SetAttribute(c.SDL_GL_DEPTH_SIZE, 24);

        // Create window
        const window = c.SDL_CreateWindow(
            title,
            c.SDL_WINDOWPOS_CENTERED,
            c.SDL_WINDOWPOS_CENTERED,
            width,
            height,
            c.SDL_WINDOW_OPENGL | c.SDL_WINDOW_SHOWN,
        ) orelse {
            std.debug.print("SDL_CreateWindow failed: {s}\n", .{c.SDL_GetError()});
            c.SDL_Quit();
            return error.WindowCreationFailed;
        };

        // Create OpenGL context
        const gl_context = c.SDL_GL_CreateContext(window) orelse {
            std.debug.print("SDL_GL_CreateContext failed: {s}\n", .{c.SDL_GetError()});
            c.SDL_DestroyWindow(window);
            c.SDL_Quit();
            return error.ContextCreationFailed;
        };

        // Enable VSync
        _ = c.SDL_GL_SetSwapInterval(1);

        const self = try allocator.create(Self);
        self.* = .{
            .allocator = allocator,
            .window = window,
            .gl_context = gl_context,
        };

        // Initialize OpenGL state
        glEnable(GL_DEPTH_TEST);
        glEnable(GL_BLEND);
        glBlendFunc(GL_SRC_ALPHA, GL_ONE_MINUS_SRC_ALPHA);

        std.debug.print("[SDL2] Initialized: {s}\n", .{title});
        std.debug.print("[SDL2] OpenGL Version: {s}\n", .{glGetString(GL_VERSION)});
        std.debug.print("[SDL2] GLSL Version: {s}\n", .{glGetString(GL_SHADING_LANGUAGE_VERSION)});

        return self;
    }

    pub fn deinit(self: *Self) void {
        c.SDL_GL_DeleteContext(self.gl_context);
        c.SDL_DestroyWindow(self.window);
        c.SDL_Quit();
        self.allocator.destroy(self);
    }

    /// Get GraphicsBackend interface
    pub fn getBackend(_: *Self) GraphicsBackend {
        return .{
            .vtable = &vtable,
        };
    }

    /// Swap buffers and present frame
    pub fn present(self: *Self) void {
        c.SDL_GL_SwapWindow(self.window);
    }

    /// Poll events (returns false if should quit)
    pub fn pollEvents(self: *Self) bool {
        _ = self;
        var event: c.SDL_Event = undefined;
        while (c.SDL_PollEvent(&event) != 0) {
            if (event.type == c.SDL_QUIT) {
                return false;
            }
            if (event.type == c.SDL_KEYDOWN and event.key.keysym.sym == c.SDLK_ESCAPE) {
                return false;
            }
        }
        return true;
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

        const shader_type: c_uint = switch (stage) {
            .Vertex => GL_VERTEX_SHADER,
            .Fragment => GL_FRAGMENT_SHADER,
            else => return 0,
        };

        const shader = glCreateShader(shader_type);

        // Compile shader
        const source_ptr: [*c]const u8 = source.ptr;
        const source_len: c_int = @intCast(source.len);
        glShaderSource(shader, 1, @ptrCast(&source_ptr), &source_len);
        glCompileShader(shader);

        // Check compilation status
        var success: c_int = 0;
        glGetShaderiv(shader, GL_COMPILE_STATUS, &success);
        if (success == 0) {
            var log: [512]u8 = undefined;
            glGetShaderInfoLog(shader, 512, null, &log);
            std.debug.print("[OpenGL] Shader compilation failed:\n{s}\n", .{log});
            return 0;
        }

        return shader;
    }

    fn linkProgram(ctx: *anyopaque, vs_id: u32, fs_id: ?u32) u32 {
        _ = ctx;

        const program = glCreateProgram();
        glAttachShader(program, vs_id);
        if (fs_id) |fs| {
            glAttachShader(program, fs);
        }
        glLinkProgram(program);

        // Check link status
        var success: c_int = 0;
        glGetProgramiv(program, GL_LINK_STATUS, &success);
        if (success == 0) {
            var log: [512]u8 = undefined;
            glGetProgramInfoLog(program, 512, null, &log);
            std.debug.print("[OpenGL] Program linking failed:\n{s}\n", .{log});
            return 0;
        }

        return program;
    }

    fn useProgram(ctx: *anyopaque, program_id: u32) void {
        const self: *Self = @ptrCast(@alignCast(ctx));
        if (self.current_program != program_id) {
            glUseProgram(program_id);
            self.current_program = program_id;
            self.state_changes += 1;
        }
    }

    fn uploadTexture(ctx: *anyopaque, width: u32, height: u32, format: u32, data: []const u8) u32 {
        _ = ctx;

        var texture: c_uint = 0;
        glGenTextures(1, &texture);
        glBindTexture(GL_TEXTURE_2D, texture);

        // Determine OpenGL format
        const gl_format: c_uint = switch (format) {
            0x01 => GL_RGBA,
            0x02 => GL_RGB,
            else => GL_RGBA,
        };

        glTexImage2D(
            GL_TEXTURE_2D,
            0,
            @intCast(gl_format),
            @intCast(width),
            @intCast(height),
            0,
            gl_format,
            GL_UNSIGNED_BYTE,
            data.ptr,
        );

        // Set texture parameters
        glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MIN_FILTER, GL_LINEAR);
        glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MAG_FILTER, GL_LINEAR);
        glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_WRAP_S, GL_REPEAT);
        glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_WRAP_T, GL_REPEAT);

        return texture;
    }

    fn bindTexture(ctx: *anyopaque, slot: u32, tex_id: u32) void {
        _ = ctx;
        glActiveTexture(@intCast(GL_TEXTURE0 + @as(c_int, @intCast(slot))));
        glBindTexture(GL_TEXTURE_2D, tex_id);
    }

    fn createFramebuffer(ctx: *anyopaque) u32 {
        _ = ctx;
        var fbo: c_uint = 0;
        glGenFramebuffers(1, &fbo);
        return fbo;
    }

    fn bindFramebuffer(ctx: *anyopaque, fb_id: u32) void {
        _ = ctx;
        glBindFramebuffer(GL_FRAMEBUFFER, fb_id);
    }

    fn setViewport(ctx: *anyopaque, x: i32, y: i32, width: u32, height: u32) void {
        _ = ctx;
        glViewport(x, y, @intCast(width), @intCast(height));
    }

    fn clearColor(ctx: *anyopaque, r: f32, g: f32, b: f32, a: f32) void {
        _ = ctx;
        glClearColor(r, g, b, a);
        glClear(GL_COLOR_BUFFER_BIT | GL_DEPTH_BUFFER_BIT);
    }

    fn drawArrays(ctx: *anyopaque, mode: u32, first: i32, count: i32) void {
        const self: *Self = @ptrCast(@alignCast(ctx));
        glDrawArrays(mode, first, count);
        self.draw_calls += 1;
    }

    fn drawElements(ctx: *anyopaque, mode: u32, count: i32, type_: u32, offset: u64) void {
        const self: *Self = @ptrCast(@alignCast(ctx));
        glDrawElements(mode, count, type_, @ptrFromInt(offset));
        self.draw_calls += 1;
    }
};

/// Create default vertex for testing
pub fn createTestVertexBuffer() !gl.GLuint {
    // Simple triangle vertices (position + color)
    const vertices = [_]f32{
        // X, Y, Z, R, G, B, A
        0.0, 0.5, 0.0, 1.0, 0.0, 0.0, 1.0, // Top (red)
        -0.5, -0.5, 0.0, 0.0, 1.0, 0.0, 1.0, // Bottom-left (green)
        0.5, -0.5, 0.0, 0.0, 0.0, 1.0, 1.0, // Bottom-right (blue)
    };

    var vbo: gl.GLuint = 0;
    glGenBuffers(1, &vbo);
    glBindBuffer(GL_ARRAY_BUFFER, vbo);
    glBufferData(
        GL_ARRAY_BUFFER,
        @intCast(vertices.len * @sizeOf(f32)),
        &vertices,
        GL_STATIC_DRAW,
    );

    return vbo;
}

/// Create and setup VAO for testing
pub fn createTestVAO(vbo: gl.GLuint) !gl.GLuint {
    var vao: gl.GLuint = 0;
    glGenVertexArrays(1, &vao);
    glBindVertexArray(vao);

    glBindBuffer(GL_ARRAY_BUFFER, vbo);

    // Position attribute (location 0)
    glVertexAttribPointer(0, 3, GL_FLOAT, GL_FALSE, @intCast(7 * @sizeOf(f32)), null);
    glEnableVertexAttribArray(0);

    // Color attribute (location 1)
    glVertexAttribPointer(
        1,
        4,
        GL_FLOAT,
        GL_FALSE,
        @intCast(7 * @sizeOf(f32)),
        @ptrFromInt(3 * @sizeOf(f32)),
    );
    glEnableVertexAttribArray(1);

    return vao;
}

/// Default vertex shader source
pub const default_vertex_shader =
    \\#version 330 core
    \\layout(location = 0) in vec3 aPos;
    \\layout(location = 1) in vec4 aColor;
    \\out vec4 vColor;
    \\void main() {
    \\    gl_Position = vec4(aPos, 1.0);
    \\    vColor = aColor;
    \\}
;

/// Default fragment shader source
pub const default_fragment_shader =
    \\#version 330 core
    \\in vec4 vColor;
    \\out vec4 FragColor;
    \\void main() {
    \\    FragColor = vColor;
    \\}
;
