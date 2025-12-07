// GPU Shader Cache - Integrates shader translation pipeline with GPU engines
// Handles shader compilation, caching, and binding for Maxwell 3D and Kepler Compute

const std = @import("std");
const Allocator = std.mem.Allocator;
const graphics = @import("../graphics.zig");
const translator = @import("../shader/translator.zig");
const types = @import("../shader/types.zig");
const gl = graphics.gl;

/// GPU shader program with compiled OpenGL shaders
pub const GPUShaderProgram = struct {
    vertex_shader: ?c.GLuint = null,
    fragment_shader: ?c.GLuint = null,
    geometry_shader: ?c.GLuint = null,
    compute_shader: ?c.GLuint = null,
    program: c.GLuint = 0,
    linked: bool = false,

    pub fn init() GPUShaderProgram {
        return .{};
    }

    pub fn deinit(self: *GPUShaderProgram) void {
        if (self.vertex_shader) |vs| c.glDeleteShader(vs);
        if (self.fragment_shader) |fs| c.glDeleteShader(fs);
        if (self.geometry_shader) |gs| c.glDeleteShader(gs);
        if (self.compute_shader) |cs| c.glDeleteShader(cs);
        if (self.program != 0) c.glDeleteProgram(self.program);
    }

    pub fn isValid(self: *const GPUShaderProgram) bool {
        return self.program != 0 and self.linked;
    }
};

/// GPU shader cache manager
pub const GPUShaderCache = struct {
    allocator: Allocator,
    shader_cache: translator.ShaderCache,
    compiled_programs: std.AutoHashMap(u64, GPUShaderProgram),

    pub fn init(allocator: Allocator) GPUShaderCache {
        return .{
            .allocator = allocator,
            .shader_cache = translator.ShaderCache.init(allocator),
            .compiled_programs = std.AutoHashMap(u64, GPUShaderProgram).init(allocator),
        };
    }

    pub fn deinit(self: *GPUShaderCache) void {
        // Delete all OpenGL shader programs
        var it = self.compiled_programs.valueIterator();
        while (it.next()) |program| {
            var mutable_program = program.*;
            mutable_program.deinit();
        }
        self.compiled_programs.deinit();
        self.shader_cache.deinit();
    }

    /// Get or compile shader from bytecode
    pub fn getOrCompileShader(
        self: *GPUShaderCache,
        bytecode: []const u8,
        stage: types.ShaderStage,
    ) !c.GLuint {
        // Get or translate shader to GLSL
        const cached = try self.shader_cache.getOrTranslate(bytecode, stage);

        // If already compiled to OpenGL, return it
        if (cached.compiled) {
            return cached.gl_program_id;
        }

        // Compile GLSL to OpenGL shader
        const gl_shader = try self.compileGLSLShader(cached.glsl_source, stage);

        // Mark as compiled
        try self.shader_cache.markCompiled(cached.bytecode_hash, gl_shader);

        return gl_shader;
    }

    /// Get or link complete shader program (vertex + fragment)
    pub fn getOrLinkProgram(
        self: *GPUShaderCache,
        vertex_bytecode: []const u8,
        fragment_bytecode: []const u8,
    ) !c.GLuint {
        // Create combined hash for program
        const hash = self.hashProgram(vertex_bytecode, fragment_bytecode);

        // Check if already compiled and linked
        if (self.compiled_programs.getPtr(hash)) |program| {
            if (program.isValid()) {
                return program.program;
            }
        }

        // Compile vertex shader
        const vertex_shader = try self.getOrCompileShader(vertex_bytecode, .vertex);

        // Compile fragment shader
        const fragment_shader = try self.getOrCompileShader(fragment_bytecode, .fragment);

        // Create and link program
        const program = c.glCreateProgram();
        c.glAttachShader(program, vertex_shader);
        c.glAttachShader(program, fragment_shader);
        c.glLinkProgram(program);

        // Check link status
        var link_status: c.GLint = 0;
        c.glGetProgramiv(program, c.GL_LINK_STATUS, &link_status);
        if (link_status == 0) {
            var log_length: c.GLint = 0;
            c.glGetProgramiv(program, c.GL_INFO_LOG_LENGTH, &log_length);

            if (log_length > 0) {
                const log = try self.allocator.alloc(u8, @intCast(log_length));
                defer self.allocator.free(log);
                c.glGetProgramInfoLog(program, log_length, null, log.ptr);
                std.debug.print("Program link failed: {s}\n", .{log});
            }

            c.glDeleteProgram(program);
            return error.ProgramLinkFailed;
        }

        // Store compiled program
        const gpu_program = GPUShaderProgram{
            .vertex_shader = vertex_shader,
            .fragment_shader = fragment_shader,
            .program = program,
            .linked = true,
        };
        try self.compiled_programs.put(hash, gpu_program);

        return program;
    }

    /// Get or compile compute shader
    pub fn getOrCompileComputeProgram(
        self: *GPUShaderCache,
        compute_bytecode: []const u8,
    ) !c.GLuint {
        const hash = self.hashBytecode(compute_bytecode);

        // Check if already compiled
        if (self.compiled_programs.getPtr(hash)) |program| {
            if (program.isValid()) {
                return program.program;
            }
        }

        // Compile compute shader
        const compute_shader = try self.getOrCompileShader(compute_bytecode, .compute);

        // Create and link compute program
        const program = c.glCreateProgram();
        c.glAttachShader(program, compute_shader);
        c.glLinkProgram(program);

        // Check link status
        var link_status: c.GLint = 0;
        c.glGetProgramiv(program, c.GL_LINK_STATUS, &link_status);
        if (link_status == 0) {
            c.glDeleteProgram(program);
            return error.ComputeProgramLinkFailed;
        }

        // Store compiled program
        const gpu_program = GPUShaderProgram{
            .compute_shader = compute_shader,
            .program = program,
            .linked = true,
        };
        try self.compiled_programs.put(hash, gpu_program);

        return program;
    }

    /// Compile GLSL source to OpenGL shader
    fn compileGLSLShader(self: *GPUShaderCache, glsl_source: []const u8, stage: types.ShaderStage) !c.GLuint {
        const shader_type = switch (stage) {
            .vertex => c.GL_VERTEX_SHADER,
            .fragment => c.GL_FRAGMENT_SHADER,
            .geometry => c.GL_GEOMETRY_SHADER,
            .compute => c.GL_COMPUTE_SHADER,
            .tessellation_control => c.GL_TESS_CONTROL_SHADER,
            .tessellation_evaluation => c.GL_TESS_EVALUATION_SHADER,
        };

        const shader = c.glCreateShader(shader_type);
        const source_ptr: [*c]const u8 = glsl_source.ptr;
        const source_len: c.GLint = @intCast(glsl_source.len);
        c.glShaderSource(shader, 1, &source_ptr, &source_len);
        c.glCompileShader(shader);

        // Check compilation status
        var compile_status: c.GLint = 0;
        c.glGetShaderiv(shader, c.GL_COMPILE_STATUS, &compile_status);
        if (compile_status == 0) {
            var log_length: c.GLint = 0;
            c.glGetShaderiv(shader, c.GL_INFO_LOG_LENGTH, &log_length);

            if (log_length > 0) {
                const log = try self.allocator.alloc(u8, @intCast(log_length));
                defer self.allocator.free(log);
                c.glGetShaderInfoLog(shader, log_length, null, log.ptr);
                std.debug.print("Shader compilation failed ({s}):\n{s}\n", .{ @tagName(stage), log });
                std.debug.print("Source:\n{s}\n", .{glsl_source});
            }

            c.glDeleteShader(shader);
            return error.ShaderCompilationFailed;
        }

        return shader;
    }

    /// Hash bytecode for cache lookup
    fn hashBytecode(_: *GPUShaderCache, bytecode: []const u8) u64 {
        var hasher = std.hash.Wyhash.init(0);
        hasher.update(bytecode);
        return hasher.final();
    }

    /// Hash program bytecode combination
    fn hashProgram(_: *GPUShaderCache, vertex: []const u8, fragment: []const u8) u64 {
        var hasher = std.hash.Wyhash.init(0);
        hasher.update(vertex);
        hasher.update(fragment);
        return hasher.final();
    }

    /// Get cache statistics
    pub fn getStats(self: *const GPUShaderCache) CacheStats {
        const shader_stats = self.shader_cache.getStats();
        return .{
            .total_shaders = shader_stats.total_shaders,
            .compiled_shaders = shader_stats.compiled_shaders,
            .linked_programs = @intCast(self.compiled_programs.count()),
            .cache_size_bytes = shader_stats.cache_size_bytes,
        };
    }

    /// Clear all caches
    pub fn clear(self: *GPUShaderCache) void {
        var it = self.compiled_programs.valueIterator();
        while (it.next()) |program| {
            var mutable_program = program.*;
            mutable_program.deinit();
        }
        self.compiled_programs.clearRetainingCapacity();
        self.shader_cache.clear();
    }
};

pub const CacheStats = struct {
    total_shaders: u32,
    compiled_shaders: u32,
    linked_programs: u32,
    cache_size_bytes: usize,
};

// Tests
test "GPU shader cache - initialization" {
    const allocator = std.testing.allocator;

    var cache = GPUShaderCache.init(allocator);
    defer cache.deinit();

    const stats = cache.getStats();
    try std.testing.expect(stats.total_shaders == 0);
    try std.testing.expect(stats.linked_programs == 0);
}

test "GPU shader cache - clear" {
    const allocator = std.testing.allocator;

    var cache = GPUShaderCache.init(allocator);
    defer cache.deinit();

    cache.clear();
    const stats = cache.getStats();
    try std.testing.expect(stats.total_shaders == 0);
}
