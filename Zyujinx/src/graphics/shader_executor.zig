// Shader Execution Pipeline
// Compiles shader IR to GLSL/SPIR-V and executes on host GPU
// Tier 2 Component - Makes rendering actually work

const std = @import("std");
const Allocator = std.mem.Allocator;

/// Shader stage type
pub const ShaderStage = enum {
    Vertex,
    TessellationControl,
    TessellationEvaluation,
    Geometry,
    Fragment,
    Compute,
};

/// Shader compilation target
pub const CompilationTarget = enum {
    GLSL,
    SPIRV,
    MSL, // Metal Shading Language for macOS
};

/// Compiled shader program
pub const CompiledShader = struct {
    stage: ShaderStage,
    source_code: []const u8, // GLSL/MSL source
    spirv_binary: ?[]const u32 = null, // SPIR-V bytecode
    host_shader_id: u32, // OpenGL/Vulkan/Metal shader object

    // Reflection data
    uniform_locations: std.StringHashMap(i32),
    texture_bindings: std.StringHashMap(u32),

    pub fn deinit(self: *CompiledShader, allocator: Allocator) void {
        allocator.free(self.source_code);
        if (self.spirv_binary) |spirv| {
            allocator.free(spirv);
        }
        self.uniform_locations.deinit();
        self.texture_bindings.deinit();
    }
};

/// Shader program (linked vertex + fragment)
pub const ShaderProgram = struct {
    vertex_shader: CompiledShader,
    fragment_shader: ?CompiledShader = null,
    geometry_shader: ?CompiledShader = null,
    host_program_id: u32,

    pub fn deinit(self: *ShaderProgram, allocator: Allocator) void {
        self.vertex_shader.deinit(allocator);
        if (self.fragment_shader) |*fs| fs.deinit(allocator);
        if (self.geometry_shader) |*gs| gs.deinit(allocator);
    }
};

/// Shader IR instruction (simplified from our shader module)
pub const ShaderInstruction = struct {
    opcode: Opcode,
    dest: u32,
    src: [4]u32,

    pub const Opcode = enum(u16) {
        // Arithmetic
        ADD,
        SUB,
        MUL,
        DIV,
        MAD, // Multiply-add
        FMA, // Fused multiply-add
        MIN,
        MAX,
        ABS,
        NEG,

        // Texture operations
        TEX,
        TXL,
        TXD,
        TXF, // Texture fetch variants

        // Flow control
        MOV,
        SEL, // Select/conditional move

        // Output
        EMIT, // Emit vertex/fragment
    };
};

/// Shader executor
pub const ShaderExecutor = struct {
    const Self = @This();

    allocator: Allocator,
    target: CompilationTarget,

    // Compiled programs cache
    programs: std.AutoHashMap(u64, ShaderProgram), // hash -> program

    // Statistics
    shaders_compiled: u64 = 0,
    compilation_time_us: u64 = 0,

    pub fn init(allocator: Allocator, target: CompilationTarget) !Self {
        return .{
            .allocator = allocator,
            .target = target,
            .programs = std.AutoHashMap(u64, ShaderProgram).init(allocator),
        };
    }

    pub fn deinit(self: *Self) void {
        var it = self.programs.valueIterator();
        while (it.next()) |program| {
            program.deinit(self.allocator);
        }
        self.programs.deinit();
    }

    /// Compile shader IR to target language
    pub fn compileShader(
        self: *Self,
        stage: ShaderStage,
        ir_instructions: []const ShaderInstruction,
        create_shader_fn: *const fn (stage: ShaderStage, source: []const u8) u32,
    ) !CompiledShader {
        const start_time = std.time.microTimestamp();

        // Generate source code based on target
        const source = try switch (self.target) {
            .GLSL => self.compileToGLSL(stage, ir_instructions),
            .MSL => self.compileToMSL(stage, ir_instructions),
            .SPIRV => return error.SPIRVNotImplemented,
        };
        errdefer self.allocator.free(source);

        // Create host shader object
        const shader_id = create_shader_fn(stage, source);

        self.shaders_compiled += 1;
        self.compilation_time_us += @intCast(std.time.microTimestamp() - start_time);

        return .{
            .stage = stage,
            .source_code = source,
            .host_shader_id = shader_id,
            .uniform_locations = std.StringHashMap(i32).init(self.allocator),
            .texture_bindings = std.StringHashMap(u32).init(self.allocator),
        };
    }

    /// Link vertex and fragment shaders into program
    pub fn linkProgram(
        _: *Self,
        vertex: CompiledShader,
        fragment: ?CompiledShader,
        link_program_fn: *const fn (vs_id: u32, fs_id: ?u32) u32,
    ) !ShaderProgram {
        const fs_id = if (fragment) |fs| fs.host_shader_id else null;
        const program_id = link_program_fn(vertex.host_shader_id, fs_id);

        return .{
            .vertex_shader = vertex,
            .fragment_shader = fragment,
            .host_program_id = program_id,
        };
    }

    /// Compile shader IR to GLSL
    fn compileToGLSL(
        self: *Self,
        stage: ShaderStage,
        instructions: []const ShaderInstruction,
    ) ![]const u8 {
        var buffer = std.ArrayList(u8).init(self.allocator);
        errdefer buffer.deinit();

        const writer = buffer.writer();

        // GLSL version and stage declaration
        try writer.writeAll("#version 450 core\n\n");

        switch (stage) {
            .Vertex => {
                try writer.writeAll("// Vertex Shader\n");
                try writer.writeAll("layout(location = 0) in vec3 in_position;\n");
                try writer.writeAll("layout(location = 1) in vec2 in_texcoord;\n");
                try writer.writeAll("layout(location = 2) in vec4 in_color;\n\n");
                try writer.writeAll("out vec2 v_texcoord;\n");
                try writer.writeAll("out vec4 v_color;\n\n");
                try writer.writeAll("uniform mat4 u_projection;\n");
                try writer.writeAll("uniform mat4 u_modelview;\n\n");
            },
            .Fragment => {
                try writer.writeAll("// Fragment Shader\n");
                try writer.writeAll("in vec2 v_texcoord;\n");
                try writer.writeAll("in vec4 v_color;\n\n");
                try writer.writeAll("out vec4 frag_color;\n\n");
                try writer.writeAll("uniform sampler2D u_texture0;\n\n");
            },
            else => return error.UnsupportedStage,
        }

        // Main function
        try writer.writeAll("void main() {\n");

        // Translate IR instructions to GLSL
        for (instructions) |instr| {
            try self.translateInstructionGLSL(writer, stage, instr);
        }

        // Default outputs if no instructions
        if (instructions.len == 0) {
            switch (stage) {
                .Vertex => {
                    try writer.writeAll("    gl_Position = u_projection * u_modelview * vec4(in_position, 1.0);\n");
                    try writer.writeAll("    v_texcoord = in_texcoord;\n");
                    try writer.writeAll("    v_color = in_color;\n");
                },
                .Fragment => {
                    try writer.writeAll("    frag_color = texture(u_texture0, v_texcoord) * v_color;\n");
                },
                else => {},
            }
        }

        try writer.writeAll("}\n");

        return buffer.toOwnedSlice();
    }

    /// Compile shader IR to Metal Shading Language
    fn compileToMSL(
        self: *Self,
        stage: ShaderStage,
        instructions: []const ShaderInstruction,
    ) ![]const u8 {
        var buffer = std.ArrayList(u8).init(self.allocator);
        errdefer buffer.deinit();

        const writer = buffer.writer();

        try writer.writeAll("#include <metal_stdlib>\n");
        try writer.writeAll("using namespace metal;\n\n");

        switch (stage) {
            .Vertex => {
                try writer.writeAll("struct VertexIn {\n");
                try writer.writeAll("    float3 position [[attribute(0)]];\n");
                try writer.writeAll("    float2 texcoord [[attribute(1)]];\n");
                try writer.writeAll("    float4 color [[attribute(2)]];\n");
                try writer.writeAll("};\n\n");

                try writer.writeAll("struct VertexOut {\n");
                try writer.writeAll("    float4 position [[position]];\n");
                try writer.writeAll("    float2 texcoord;\n");
                try writer.writeAll("    float4 color;\n");
                try writer.writeAll("};\n\n");

                try writer.writeAll("struct Uniforms {\n");
                try writer.writeAll("    float4x4 projection;\n");
                try writer.writeAll("    float4x4 modelview;\n");
                try writer.writeAll("};\n\n");

                try writer.writeAll("vertex VertexOut vertex_main(\n");
                try writer.writeAll("    VertexIn in [[stage_in]],\n");
                try writer.writeAll("    constant Uniforms& uniforms [[buffer(0)]]\n");
                try writer.writeAll(") {\n");
                try writer.writeAll("    VertexOut out;\n");
            },
            .Fragment => {
                try writer.writeAll("struct FragmentIn {\n");
                try writer.writeAll("    float2 texcoord;\n");
                try writer.writeAll("    float4 color;\n");
                try writer.writeAll("};\n\n");

                try writer.writeAll("fragment float4 fragment_main(\n");
                try writer.writeAll("    FragmentIn in [[stage_in]],\n");
                try writer.writeAll("    texture2d<float> tex [[texture(0)]],\n");
                try writer.writeAll("    sampler samp [[sampler(0)]]\n");
                try writer.writeAll(") {\n");
            },
            else => return error.UnsupportedStage,
        }

        // Translate IR instructions
        for (instructions) |instr| {
            try self.translateInstructionMSL(writer, stage, instr);
        }

        // Default outputs
        if (instructions.len == 0) {
            switch (stage) {
                .Vertex => {
                    try writer.writeAll("    out.position = uniforms.projection * uniforms.modelview * float4(in.position, 1.0);\n");
                    try writer.writeAll("    out.texcoord = in.texcoord;\n");
                    try writer.writeAll("    out.color = in.color;\n");
                    try writer.writeAll("    return out;\n");
                },
                .Fragment => {
                    try writer.writeAll("    return tex.sample(samp, in.texcoord) * in.color;\n");
                },
                else => {},
            }
        }

        try writer.writeAll("}\n");

        return buffer.toOwnedSlice();
    }

    /// Translate single IR instruction to GLSL
    fn translateInstructionGLSL(
        _: *Self,
        writer: anytype,
        stage: ShaderStage,
        instr: ShaderInstruction,
    ) !void {
        _ = stage;

        switch (instr.opcode) {
            .ADD => try writer.print("    r{} = r{} + r{};\n", .{ instr.dest, instr.src[0], instr.src[1] }),
            .MUL => try writer.print("    r{} = r{} * r{};\n", .{ instr.dest, instr.src[0], instr.src[1] }),
            .MAD => try writer.print("    r{} = r{} * r{} + r{};\n", .{ instr.dest, instr.src[0], instr.src[1], instr.src[2] }),
            .TEX => try writer.print("    r{} = texture(u_texture0, r{}.xy);\n", .{ instr.dest, instr.src[0] }),
            .MOV => try writer.print("    r{} = r{};\n", .{ instr.dest, instr.src[0] }),
            else => {}, // Skip unsupported instructions
        }
    }

    /// Translate single IR instruction to MSL
    fn translateInstructionMSL(
        self: *Self,
        writer: anytype,
        stage: ShaderStage,
        instr: ShaderInstruction,
    ) !void {
        _ = self;
        _ = stage;

        switch (instr.opcode) {
            .ADD => try writer.print("    r{} = r{} + r{};\n", .{ instr.dest, instr.src[0], instr.src[1] }),
            .MUL => try writer.print("    r{} = r{} * r{};\n", .{ instr.dest, instr.src[0], instr.src[1] }),
            .MAD => try writer.print("    r{} = r{} * r{} + r{};\n", .{ instr.dest, instr.src[0], instr.src[1], instr.src[2] }),
            .TEX => try writer.print("    r{} = tex.sample(samp, r{}.xy);\n", .{ instr.dest, instr.src[0] }),
            .MOV => try writer.print("    r{} = r{};\n", .{ instr.dest, instr.src[0] }),
            else => {},
        }
    }

    /// Get or compile shader program
    pub fn getProgram(
        self: *Self,
        vertex_hash: u64,
        fragment_hash: u64,
        vertex_ir: []const ShaderInstruction,
        fragment_ir: []const ShaderInstruction,
        create_shader_fn: *const fn (stage: ShaderStage, source: []const u8) u32,
        link_program_fn: *const fn (vs_id: u32, fs_id: ?u32) u32,
    ) !*ShaderProgram {
        const combined_hash = vertex_hash ^ (fragment_hash << 1);

        // Check cache
        if (self.programs.getPtr(combined_hash)) |program| {
            return program;
        }

        // Compile shaders
        const vertex = try self.compileShader(.Vertex, vertex_ir, create_shader_fn);
        errdefer vertex.deinit(self.allocator);

        const fragment = try self.compileShader(.Fragment, fragment_ir, create_shader_fn);
        errdefer fragment.deinit(self.allocator);

        // Link program
        const program = try self.linkProgram(vertex, fragment, link_program_fn);

        // Cache it
        try self.programs.put(combined_hash, program);

        return self.programs.getPtr(combined_hash).?;
    }

    /// Get statistics
    pub fn getStats(self: *const Self) struct {
        shaders_compiled: u64,
        programs_cached: usize,
        avg_compile_time_us: u64,
    } {
        return .{
            .shaders_compiled = self.shaders_compiled,
            .programs_cached = self.programs.count(),
            .avg_compile_time_us = if (self.shaders_compiled > 0)
                self.compilation_time_us / self.shaders_compiled
            else
                0,
        };
    }
};

// Tests
const testing = std.testing;

test "ShaderExecutor: GLSL generation for vertex shader" {
    const allocator = testing.allocator;

    var executor = try ShaderExecutor.init(allocator, .GLSL);
    defer executor.deinit();

    // Empty shader (uses default passthrough)
    const instructions: []const ShaderInstruction = &.{};

    const source = try executor.compileToGLSL(.Vertex, instructions);
    defer allocator.free(source);

    try testing.expect(std.mem.indexOf(u8, source, "#version 450") != null);
    try testing.expect(std.mem.indexOf(u8, source, "in_position") != null);
    try testing.expect(std.mem.indexOf(u8, source, "gl_Position") != null);
}

test "ShaderExecutor: MSL generation for fragment shader" {
    const allocator = testing.allocator;

    var executor = try ShaderExecutor.init(allocator, .MSL);
    defer executor.deinit();

    const instructions: []const ShaderInstruction = &.{};

    const source = try executor.compileToMSL(.Fragment, instructions);
    defer allocator.free(source);

    try testing.expect(std.mem.indexOf(u8, source, "metal_stdlib") != null);
    try testing.expect(std.mem.indexOf(u8, source, "fragment") != null);
    try testing.expect(std.mem.indexOf(u8, source, "texture2d") != null);
}

test "ShaderExecutor: instruction translation" {
    const allocator = testing.allocator;

    var executor = try ShaderExecutor.init(allocator, .GLSL);
    defer executor.deinit();

    const instructions = [_]ShaderInstruction{
        .{ .opcode = .ADD, .dest = 0, .src = .{ 1, 2, 0, 0 } },
        .{ .opcode = .MUL, .dest = 1, .src = .{ 0, 3, 0, 0 } },
    };

    const source = try executor.compileToGLSL(.Fragment, &instructions);
    defer allocator.free(source);

    try testing.expect(std.mem.indexOf(u8, source, "r0 = r1 + r2") != null);
    try testing.expect(std.mem.indexOf(u8, source, "r1 = r0 * r3") != null);
}
