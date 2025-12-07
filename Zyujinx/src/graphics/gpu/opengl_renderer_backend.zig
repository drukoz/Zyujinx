// OpenGL Renderer Backend
// Implements IRenderer interface for OpenGL
// Connects GPU context to actual OpenGL rendering

const std = @import("std");
const Allocator = std.mem.Allocator;
const graphics = @import("../graphics.zig");
const gl = graphics.gl;
const renderer = @import("renderer.zig");
const IRenderer = renderer.IRenderer;
const BufferHandle = renderer.BufferHandle;
const TextureHandle = renderer.TextureHandle;
const ProgramHandle = renderer.ProgramHandle;
const FramebufferHandle = renderer.FramebufferHandle;
const VertexArrayHandle = renderer.VertexArrayHandle;
const BufferAccess = renderer.BufferAccess;
const TextureFormat = renderer.TextureFormat;
const TextureCreateInfo = renderer.TextureCreateInfo;
const PrimitiveTopology = renderer.PrimitiveTopology;
const IndexType = renderer.IndexType;
const BlendFactor = renderer.BlendFactor;
const CompareFunction = renderer.CompareFunction;

// OpenGL 3.0+ functions
extern fn glCreateShader(shaderType: gl.GLenum) gl.GLuint;
extern fn glShaderSource(shader: gl.GLuint, count: gl.GLsizei, string: [*c]const [*c]const gl.GLchar, length: [*c]const gl.GLint) void;
extern fn glCompileShader(shader: gl.GLuint) void;
extern fn glGetShaderiv(shader: gl.GLuint, pname: gl.GLenum, params: [*c]gl.GLint) void;
extern fn glGetShaderInfoLog(shader: gl.GLuint, maxLength: gl.GLsizei, length: [*c]gl.GLsizei, infoLog: [*c]gl.GLchar) void;
extern fn glCreateProgram() gl.GLuint;
extern fn glAttachShader(program: gl.GLuint, shader: gl.GLuint) void;
extern fn glLinkProgram(program: gl.GLuint) void;
extern fn glGetProgramiv(program: gl.GLuint, pname: gl.GLenum, params: [*c]gl.GLint) void;
extern fn glUseProgram(program: gl.GLuint) void;
extern fn glDeleteShader(shader: gl.GLuint) void;
extern fn glDeleteProgram(program: gl.GLuint) void;
extern fn glGenFramebuffers(n: gl.GLsizei, framebuffers: [*c]gl.GLuint) void;
extern fn glBindFramebuffer(target: gl.GLenum, framebuffer: gl.GLuint) void;
extern fn glDeleteFramebuffers(n: gl.GLsizei, framebuffers: [*c]const gl.GLuint) void;
extern fn glGenBuffers(n: gl.GLsizei, buffers: [*c]gl.GLuint) void;
extern fn glBindBuffer(target: gl.GLenum, buffer: gl.GLuint) void;
extern fn glBufferData(target: gl.GLenum, size: gl.GLsizeiptr, data: ?*const anyopaque, usage: gl.GLenum) void;
extern fn glBufferSubData(target: gl.GLenum, offset: gl.GLintptr, size: gl.GLsizeiptr, data: ?*const anyopaque) void;
extern fn glGetBufferSubData(target: gl.GLenum, offset: gl.GLintptr, size: gl.GLsizeiptr, data: ?*anyopaque) void;
extern fn glDeleteBuffers(n: gl.GLsizei, buffers: [*c]const gl.GLuint) void;
extern fn glGenVertexArrays(n: gl.GLsizei, arrays: [*c]gl.GLuint) void;
extern fn glBindVertexArray(array: gl.GLuint) void;
extern fn glDeleteVertexArrays(n: gl.GLsizei, arrays: [*c]const gl.GLuint) void;
extern fn glVertexAttribPointer(index: gl.GLuint, size: gl.GLint, type_: gl.GLenum, normalized: gl.GLboolean, stride: gl.GLsizei, pointer: ?*const anyopaque) void;
extern fn glEnableVertexAttribArray(index: gl.GLuint) void;

pub const OpenGLRendererBackend = struct {
    const Self = @This();

    allocator: Allocator,
    next_buffer_id: u32 = 1,
    next_texture_id: u32 = 1,
    next_program_id: u32 = 1,
    next_framebuffer_id: u32 = 1,
    next_vao_id: u32 = 1,

    // Handle to OpenGL object mapping
    buffers: std.AutoHashMap(u32, gl.GLuint),
    textures: std.AutoHashMap(u32, gl.GLuint),
    programs: std.AutoHashMap(u32, gl.GLuint),
    framebuffers: std.AutoHashMap(u32, gl.GLuint),
    vertex_arrays: std.AutoHashMap(u32, gl.GLuint),

    pub fn init(allocator: Allocator) !*Self {
        const self = try allocator.create(Self);
        errdefer allocator.destroy(self);

        self.* = .{
            .allocator = allocator,
            .buffers = std.AutoHashMap(u32, gl.GLuint).init(allocator),
            .textures = std.AutoHashMap(u32, gl.GLuint).init(allocator),
            .programs = std.AutoHashMap(u32, gl.GLuint).init(allocator),
            .framebuffers = std.AutoHashMap(u32, gl.GLuint).init(allocator),
            .vertex_arrays = std.AutoHashMap(u32, gl.GLuint).init(allocator),
        };

        return self;
    }

    pub fn asRenderer(self: *Self) IRenderer {
        return IRenderer{
            .ptr = self,
            .vtable = &.{
                .deinit = deinitImpl,
                .createBuffer = createBufferImpl,
                .deleteBuffer = deleteBufferImpl,
                .setBufferData = setBufferDataImpl,
                .getBufferData = getBufferDataImpl,
                .createTexture = createTextureImpl,
                .deleteTexture = deleteTextureImpl,
                .setTextureData = setTextureDataImpl,
                .bindTexture = bindTextureImpl,
                .createProgram = createProgramImpl,
                .deleteProgram = deleteProgramImpl,
                .useProgram = useProgramImpl,
                .createFramebuffer = createFramebufferImpl,
                .deleteFramebuffer = deleteFramebufferImpl,
                .bindFramebuffer = bindFramebufferImpl,
                .createVertexArray = createVertexArrayImpl,
                .deleteVertexArray = deleteVertexArrayImpl,
                .bindVertexArray = bindVertexArrayImpl,
                .clear = clearImpl,
                .drawArrays = drawArraysImpl,
                .drawElements = drawElementsImpl,
                .setViewport = setViewportImpl,
                .setBlendEnabled = setBlendEnabledImpl,
                .setBlendFunc = setBlendFuncImpl,
                .setDepthTestEnabled = setDepthTestEnabledImpl,
                .setDepthFunc = setDepthFuncImpl,
                .setCullEnabled = setCullEnabledImpl,
                .present = presentImpl,
            },
        };
    }

    fn getSelf(ptr: *anyopaque) *Self {
        return @ptrCast(@alignCast(ptr));
    }

    // Implementation functions
    fn deinitImpl(ptr: *anyopaque) void {
        const self = getSelf(ptr);

        // Clean up all OpenGL objects
        var buffer_it = self.buffers.valueIterator();
        while (buffer_it.next()) |gl_id| {
            glDeleteBuffers(1, gl_id);
        }
        self.buffers.deinit();

        var texture_it = self.textures.valueIterator();
        while (texture_it.next()) |gl_id| {
            gl.glDeleteTextures(1, gl_id);
        }
        self.textures.deinit();

        var program_it = self.programs.valueIterator();
        while (program_it.next()) |gl_id| {
            glDeleteProgram(gl_id.*);
        }
        self.programs.deinit();

        var fb_it = self.framebuffers.valueIterator();
        while (fb_it.next()) |gl_id| {
            glDeleteFramebuffers(1, gl_id);
        }
        self.framebuffers.deinit();

        var vao_it = self.vertex_arrays.valueIterator();
        while (vao_it.next()) |gl_id| {
            glDeleteVertexArrays(1, gl_id);
        }
        self.vertex_arrays.deinit();

        self.allocator.destroy(self);
    }

    fn createBufferImpl(ptr: *anyopaque, size: usize, access: BufferAccess) !BufferHandle {
        const self = getSelf(ptr);

        var gl_id: gl.GLuint = undefined;
        glGenBuffers(1, &gl_id);

        const usage: gl.GLenum = switch (access) {
            .Default => gl.GL_STATIC_DRAW,
            .Stream => gl.GL_STREAM_DRAW,
            .Dynamic => gl.GL_DYNAMIC_DRAW,
        };

        glBindBuffer(gl.GL_ARRAY_BUFFER, gl_id);
        glBufferData(gl.GL_ARRAY_BUFFER, @intCast(size), null, usage);

        const handle_id = self.next_buffer_id;
        self.next_buffer_id += 1;
        try self.buffers.put(handle_id, gl_id);

        return BufferHandle{ .id = handle_id };
    }

    fn deleteBufferImpl(ptr: *anyopaque, handle: BufferHandle) void {
        const self = getSelf(ptr);
        if (self.buffers.get(handle.id)) |gl_id| {
            glDeleteBuffers(1, &gl_id);
            _ = self.buffers.remove(handle.id);
        }
    }

    fn setBufferDataImpl(ptr: *anyopaque, handle: BufferHandle, offset: usize, data: []const u8) !void {
        const self = getSelf(ptr);
        const gl_id = self.buffers.get(handle.id) orelse return error.InvalidHandle;

        glBindBuffer(gl.GL_ARRAY_BUFFER, gl_id);
        glBufferSubData(gl.GL_ARRAY_BUFFER, @intCast(offset), @intCast(data.len), data.ptr);
    }

    fn getBufferDataImpl(ptr: *anyopaque, handle: BufferHandle, offset: usize, size: usize) ![]u8 {
        const self = getSelf(ptr);
        const gl_id = self.buffers.get(handle.id) orelse return error.InvalidHandle;

        const data = try self.allocator.alloc(u8, size);
        glBindBuffer(gl.GL_ARRAY_BUFFER, gl_id);
        glGetBufferSubData(gl.GL_ARRAY_BUFFER, @intCast(offset), @intCast(size), data.ptr);

        return data;
    }

    fn createTextureImpl(ptr: *anyopaque, info: TextureCreateInfo) !TextureHandle {
        const self = getSelf(ptr);

        var gl_id: gl.GLuint = undefined;
        gl.glGenTextures(1, &gl_id);

        gl.glBindTexture(gl.GL_TEXTURE_2D, gl_id);
        gl.glTexParameteri(gl.GL_TEXTURE_2D, gl.GL_TEXTURE_MIN_FILTER, @intCast(gl.GL_LINEAR));
        gl.glTexParameteri(gl.GL_TEXTURE_2D, gl.GL_TEXTURE_MAG_FILTER, @intCast(gl.GL_LINEAR));

        // Allocate texture storage
        const gl_format: gl.GLenum = switch (info.format) {
            .R8Unorm => gl.GL_RED,
            .R8G8Unorm => gl.GL_RG,
            .R8G8B8A8Unorm => gl.GL_RGBA,
            else => gl.GL_RGBA,
        };

        gl.glTexImage2D(
            gl.GL_TEXTURE_2D,
            0,
            @intCast(gl_format),
            @intCast(info.width),
            @intCast(info.height),
            0,
            gl_format,
            gl.GL_UNSIGNED_BYTE,
            null,
        );

        const handle_id = self.next_texture_id;
        self.next_texture_id += 1;
        try self.textures.put(handle_id, gl_id);

        return TextureHandle{ .id = handle_id };
    }

    fn deleteTextureImpl(ptr: *anyopaque, handle: TextureHandle) void {
        const self = getSelf(ptr);
        if (self.textures.get(handle.id)) |gl_id| {
            gl.glDeleteTextures(1, &gl_id);
            _ = self.textures.remove(handle.id);
        }
    }

    fn setTextureDataImpl(ptr: *anyopaque, handle: TextureHandle, level: u32, data: []const u8) !void {
        const self = getSelf(ptr);
        const gl_id = self.textures.get(handle.id) orelse return error.InvalidHandle;

        gl.glBindTexture(gl.GL_TEXTURE_2D, gl_id);
        // TODO: Get actual format and dimensions from texture
        _ = level;
        _ = data;
    }

    fn bindTextureImpl(ptr: *anyopaque, unit: u32, handle: TextureHandle) void {
        const self = getSelf(ptr);
        if (self.textures.get(handle.id)) |gl_id| {
            const tex_unit: c_int = @intCast(gl.GL_TEXTURE0);
            const unit_offset: c_int = @intCast(unit);
            gl.glActiveTexture(@intCast(tex_unit + unit_offset));
            gl.glBindTexture(gl.GL_TEXTURE_2D, gl_id);
        }
    }

    fn createProgramImpl(ptr: *anyopaque, vertex_src: []const u8, fragment_src: []const u8) !ProgramHandle {
        const self = getSelf(ptr);

        // Compile vertex shader
        const vs = glCreateShader(gl.GL_VERTEX_SHADER);
        const vs_ptr: [*c]const gl.GLchar = @ptrCast(vertex_src.ptr);
        const vs_len: gl.GLint = @intCast(vertex_src.len);
        glShaderSource(vs, 1, &vs_ptr, &vs_len);
        glCompileShader(vs);

        var vs_status: gl.GLint = 0;
        glGetShaderiv(vs, gl.GL_COMPILE_STATUS, &vs_status);
        if (vs_status == 0) {
            glDeleteShader(vs);
            return error.VertexShaderCompileFailed;
        }

        // Compile fragment shader
        const fs = glCreateShader(gl.GL_FRAGMENT_SHADER);
        const fs_ptr: [*c]const gl.GLchar = @ptrCast(fragment_src.ptr);
        const fs_len: gl.GLint = @intCast(fragment_src.len);
        glShaderSource(fs, 1, &fs_ptr, &fs_len);
        glCompileShader(fs);

        var fs_status: gl.GLint = 0;
        glGetShaderiv(fs, gl.GL_COMPILE_STATUS, &fs_status);
        if (fs_status == 0) {
            glDeleteShader(vs);
            glDeleteShader(fs);
            return error.FragmentShaderCompileFailed;
        }

        // Link program
        const program = glCreateProgram();
        glAttachShader(program, vs);
        glAttachShader(program, fs);
        glLinkProgram(program);

        glDeleteShader(vs);
        glDeleteShader(fs);

        var link_status: gl.GLint = 0;
        glGetProgramiv(program, gl.GL_LINK_STATUS, &link_status);
        if (link_status == 0) {
            glDeleteProgram(program);
            return error.ProgramLinkFailed;
        }

        const handle_id = self.next_program_id;
        self.next_program_id += 1;
        try self.programs.put(handle_id, program);

        return ProgramHandle{ .id = handle_id };
    }

    fn deleteProgramImpl(ptr: *anyopaque, handle: ProgramHandle) void {
        const self = getSelf(ptr);
        if (self.programs.get(handle.id)) |gl_id| {
            glDeleteProgram(gl_id);
            _ = self.programs.remove(handle.id);
        }
    }

    fn useProgramImpl(ptr: *anyopaque, handle: ProgramHandle) void {
        const self = getSelf(ptr);
        if (self.programs.get(handle.id)) |gl_id| {
            glUseProgram(gl_id);
        }
    }

    fn createFramebufferImpl(ptr: *anyopaque) !FramebufferHandle {
        const self = getSelf(ptr);

        var gl_id: gl.GLuint = undefined;
        glGenFramebuffers(1, &gl_id);

        const handle_id = self.next_framebuffer_id;
        self.next_framebuffer_id += 1;
        try self.framebuffers.put(handle_id, gl_id);

        return FramebufferHandle{ .id = handle_id };
    }

    fn deleteFramebufferImpl(ptr: *anyopaque, handle: FramebufferHandle) void {
        const self = getSelf(ptr);
        if (self.framebuffers.get(handle.id)) |gl_id| {
            glDeleteFramebuffers(1, &gl_id);
            _ = self.framebuffers.remove(handle.id);
        }
    }

    fn bindFramebufferImpl(ptr: *anyopaque, handle: FramebufferHandle) void {
        const self = getSelf(ptr);
        if (self.framebuffers.get(handle.id)) |gl_id| {
            glBindFramebuffer(gl.GL_FRAMEBUFFER, gl_id);
        }
    }

    fn createVertexArrayImpl(ptr: *anyopaque) !VertexArrayHandle {
        const self = getSelf(ptr);

        var gl_id: gl.GLuint = undefined;
        glGenVertexArrays(1, &gl_id);

        const handle_id = self.next_vao_id;
        self.next_vao_id += 1;
        try self.vertex_arrays.put(handle_id, gl_id);

        return VertexArrayHandle{ .id = handle_id };
    }

    fn deleteVertexArrayImpl(ptr: *anyopaque, handle: VertexArrayHandle) void {
        const self = getSelf(ptr);
        if (self.vertex_arrays.get(handle.id)) |gl_id| {
            glDeleteVertexArrays(1, &gl_id);
            _ = self.vertex_arrays.remove(handle.id);
        }
    }

    fn bindVertexArrayImpl(ptr: *anyopaque, handle: VertexArrayHandle) void {
        const self = getSelf(ptr);
        if (self.vertex_arrays.get(handle.id)) |gl_id| {
            glBindVertexArray(gl_id);
        }
    }

    fn clearImpl(ptr: *anyopaque, r: f32, g: f32, b: f32, a: f32) void {
        _ = ptr;
        gl.glClearColor(r, g, b, a);
        gl.glClear(gl.GL_COLOR_BUFFER_BIT | gl.GL_DEPTH_BUFFER_BIT);
    }

    fn drawArraysImpl(ptr: *anyopaque, topology: PrimitiveTopology, first: u32, count: u32) void {
        _ = ptr;
        const mode: gl.GLenum = switch (topology) {
            .Points => gl.GL_POINTS,
            .Lines => gl.GL_LINES,
            .LineStrip => gl.GL_LINE_STRIP,
            .Triangles => gl.GL_TRIANGLES,
            .TriangleStrip => gl.GL_TRIANGLE_STRIP,
            .TriangleFan => gl.GL_TRIANGLE_FAN,
        };
        gl.glDrawArrays(mode, @intCast(first), @intCast(count));
    }

    fn drawElementsImpl(ptr: *anyopaque, topology: PrimitiveTopology, count: u32, index_type: IndexType, offset: usize) void {
        _ = ptr;
        const mode: gl.GLenum = switch (topology) {
            .Points => gl.GL_POINTS,
            .Lines => gl.GL_LINES,
            .LineStrip => gl.GL_LINE_STRIP,
            .Triangles => gl.GL_TRIANGLES,
            .TriangleStrip => gl.GL_TRIANGLE_STRIP,
            .TriangleFan => gl.GL_TRIANGLE_FAN,
        };
        const type_: gl.GLenum = switch (index_type) {
            .UInt8 => gl.GL_UNSIGNED_BYTE,
            .UInt16 => gl.GL_UNSIGNED_SHORT,
            .UInt32 => gl.GL_UNSIGNED_INT,
        };
        gl.glDrawElements(mode, @intCast(count), type_, @ptrFromInt(offset));
    }

    fn setViewportImpl(ptr: *anyopaque, x: i32, y: i32, width: u32, height: u32) void {
        _ = ptr;
        gl.glViewport(x, y, @intCast(width), @intCast(height));
    }

    fn setBlendEnabledImpl(ptr: *anyopaque, enabled: bool) void {
        _ = ptr;
        if (enabled) {
            gl.glEnable(gl.GL_BLEND);
        } else {
            gl.glDisable(gl.GL_BLEND);
        }
    }

    fn setBlendFuncImpl(ptr: *anyopaque, src: BlendFactor, dst: BlendFactor) void {
        _ = ptr;
        const gl_src = blendFactorToGL(src);
        const gl_dst = blendFactorToGL(dst);
        gl.glBlendFunc(gl_src, gl_dst);
    }

    fn setDepthTestEnabledImpl(ptr: *anyopaque, enabled: bool) void {
        _ = ptr;
        if (enabled) {
            gl.glEnable(gl.GL_DEPTH_TEST);
        } else {
            gl.glDisable(gl.GL_DEPTH_TEST);
        }
    }

    fn setDepthFuncImpl(ptr: *anyopaque, func: CompareFunction) void {
        _ = ptr;
        const gl_func = compareFuncToGL(func);
        gl.glDepthFunc(gl_func);
    }

    fn setCullEnabledImpl(ptr: *anyopaque, enabled: bool) void {
        _ = ptr;
        if (enabled) {
            gl.glEnable(gl.GL_CULL_FACE);
        } else {
            gl.glDisable(gl.GL_CULL_FACE);
        }
    }

    fn presentImpl(ptr: *anyopaque) void {
        _ = ptr;
        // Present is handled by the window/SDL layer
    }

    fn blendFactorToGL(factor: BlendFactor) gl.GLenum {
        return switch (factor) {
            .Zero => gl.GL_ZERO,
            .One => gl.GL_ONE,
            .SrcColor => gl.GL_SRC_COLOR,
            .OneMinusSrcColor => gl.GL_ONE_MINUS_SRC_COLOR,
            .DstColor => gl.GL_DST_COLOR,
            .OneMinusDstColor => gl.GL_ONE_MINUS_DST_COLOR,
            .SrcAlpha => gl.GL_SRC_ALPHA,
            .OneMinusSrcAlpha => gl.GL_ONE_MINUS_SRC_ALPHA,
            .DstAlpha => gl.GL_DST_ALPHA,
            .OneMinusDstAlpha => gl.GL_ONE_MINUS_DST_ALPHA,
        };
    }

    fn compareFuncToGL(func: CompareFunction) gl.GLenum {
        return switch (func) {
            .Never => gl.GL_NEVER,
            .Less => gl.GL_LESS,
            .Equal => gl.GL_EQUAL,
            .LessOrEqual => gl.GL_LEQUAL,
            .Greater => gl.GL_GREATER,
            .NotEqual => gl.GL_NOTEQUAL,
            .GreaterOrEqual => gl.GL_GEQUAL,
            .Always => gl.GL_ALWAYS,
        };
    }
};
