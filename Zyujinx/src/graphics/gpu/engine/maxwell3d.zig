// Maxwell 3D Engine (Class 0xB197)
// Core 3D rendering engine - handles draw commands, state management, geometry pipeline
// This is the heart of the GPU emulation

const std = @import("std");
const Allocator = std.mem.Allocator;

/// Maxwell 3D class ID
pub const CLASS_ID: u16 = 0xB197;

/// Maxwell 3D method register offsets (divided by 4)
pub const Method = struct {
    // Semaphore operations
    pub const SEMAPHORE_ADDRESS_HIGH = 0x01;
    pub const SEMAPHORE_ADDRESS_LOW = 0x02;
    pub const SEMAPHORE_SEQUENCE = 0x03;
    pub const SEMAPHORE_TRIGGER = 0x04;

    // Shader program control
    pub const SHADER_STAGE_PROGRAM = 0x10;
    pub const SHADER_BIND_TEXTURE = 0x11;
    pub const SHADER_BIND_SAMPLER = 0x12;
    pub const SHADER_BIND_CONSTANT_BUFFER = 0x13;

    // Shader address registers
    pub const VERTEX_SHADER_ADDRESS_HIGH = 0x14;
    pub const VERTEX_SHADER_ADDRESS_LOW = 0x15;
    pub const FRAGMENT_SHADER_ADDRESS_HIGH = 0x16;
    pub const FRAGMENT_SHADER_ADDRESS_LOW = 0x17;
    pub const GEOMETRY_SHADER_ADDRESS_HIGH = 0x18;
    pub const GEOMETRY_SHADER_ADDRESS_LOW = 0x19;
    pub const COMPUTE_SHADER_ADDRESS_HIGH = 0x1A;
    pub const COMPUTE_SHADER_ADDRESS_LOW = 0x1B;

    // Vertex attribute configuration
    pub const VERTEX_ATTRIB_FORMAT_START = 0x80;
    pub const VERTEX_ATTRIB_FORMAT_END = 0x9F; // 32 attributes

    // Vertex buffer configuration
    pub const VERTEX_BUFFER_START_HIGH = 0xC0;
    pub const VERTEX_BUFFER_START_LOW = 0xC1;
    pub const VERTEX_BUFFER_END_HIGH = 0xC2;
    pub const VERTEX_BUFFER_END_LOW = 0xC3;
    pub const VERTEX_BUFFER_DIVISOR = 0xC4;

    // Index buffer
    pub const INDEX_BUFFER_START_HIGH = 0xD0;
    pub const INDEX_BUFFER_START_LOW = 0xD1;
    pub const INDEX_BUFFER_FORMAT = 0xD2;

    // Draw commands
    pub const VERTEX_BEGIN_GL = 0x100;
    pub const VERTEX_END_GL = 0x101;
    pub const DRAW_ARRAYS = 0x102;
    pub const DRAW_ELEMENTS = 0x103;
    pub const DRAW_ARRAYS_INDIRECT = 0x104;
    pub const DRAW_ELEMENTS_INDIRECT = 0x105;

    // Blend state
    pub const BLEND_ENABLE = 0x200;
    pub const BLEND_EQUATION_RGB = 0x201;
    pub const BLEND_EQUATION_ALPHA = 0x202;
    pub const BLEND_FUNC_SRC_RGB = 0x203;
    pub const BLEND_FUNC_DST_RGB = 0x204;
    pub const BLEND_FUNC_SRC_ALPHA = 0x205;
    pub const BLEND_FUNC_DST_ALPHA = 0x206;
    pub const BLEND_COLOR = 0x207;

    // Depth/stencil state
    pub const DEPTH_TEST_ENABLE = 0x300;
    pub const DEPTH_WRITE_ENABLE = 0x301;
    pub const DEPTH_FUNC = 0x302;
    pub const STENCIL_TEST_ENABLE = 0x310;
    pub const STENCIL_FRONT_FUNC = 0x311;
    pub const STENCIL_FRONT_OP_FAIL = 0x312;
    pub const STENCIL_FRONT_OP_ZFAIL = 0x313;
    pub const STENCIL_FRONT_OP_ZPASS = 0x314;

    // Rasterizer state
    pub const CULL_MODE = 0x400;
    pub const FRONT_FACE = 0x401;
    pub const POLYGON_MODE_FRONT = 0x402;
    pub const POLYGON_MODE_BACK = 0x403;
    pub const VIEWPORT_TRANSFORM_START = 0x410;
    pub const SCISSOR_TEST_START = 0x420;

    // Framebuffer configuration
    pub const RT_ADDRESS_HIGH = 0x800;
    pub const RT_ADDRESS_LOW = 0x801;
    pub const RT_WIDTH = 0x802;
    pub const RT_HEIGHT = 0x803;
    pub const RT_FORMAT = 0x804;
    pub const RT_LAYER_STRIDE = 0x805;
    pub const RT_ARRAY_MODE = 0x806;

    pub const DEPTH_BUFFER_ADDRESS_HIGH = 0x810;
    pub const DEPTH_BUFFER_ADDRESS_LOW = 0x811;
    pub const DEPTH_BUFFER_FORMAT = 0x812;

    // Clear operations
    pub const CLEAR_COLOR_R = 0x900;
    pub const CLEAR_COLOR_G = 0x901;
    pub const CLEAR_COLOR_B = 0x902;
    pub const CLEAR_COLOR_A = 0x903;
    pub const CLEAR_DEPTH = 0x904;
    pub const CLEAR_STENCIL = 0x905;
    pub const CLEAR_BUFFERS = 0x906;

    // Texture descriptors
    pub const TEXTURE_CONSTANT_BUFFER_INDEX = 0xA00;
    pub const TEXTURE_CONSTANT_BUFFER_OFFSET = 0xA01;
    pub const TIC_POOL_ADDRESS_HIGH = 0xA02;
    pub const TIC_POOL_ADDRESS_LOW = 0xA03;
    pub const TSC_POOL_ADDRESS_HIGH = 0xA04;
    pub const TSC_POOL_ADDRESS_LOW = 0xA05;
};

/// Primitive topology
pub const PrimitiveTopology = enum(u32) {
    Points = 0,
    Lines = 1,
    LineLoop = 2,
    LineStrip = 3,
    Triangles = 4,
    TriangleStrip = 5,
    TriangleFan = 6,
    Quads = 7,
    QuadStrip = 8,
    Polygon = 9,
    LinesAdjacency = 10,
    LineStripAdjacency = 11,
    TrianglesAdjacency = 12,
    TriangleStripAdjacency = 13,
    Patches = 14,
};

/// Blend equation
pub const BlendEquation = enum(u32) {
    Add = 0x8006,
    Subtract = 0x800A,
    ReverseSubtract = 0x800B,
    Min = 0x8007,
    Max = 0x8008,
};

/// Blend factor
pub const BlendFactor = enum(u32) {
    Zero = 0,
    One = 1,
    SrcColor = 0x0300,
    OneMinusSrcColor = 0x0301,
    SrcAlpha = 0x0302,
    OneMinusSrcAlpha = 0x0303,
    DstAlpha = 0x0304,
    OneMinusDstAlpha = 0x0305,
    DstColor = 0x0306,
    OneMinusDstColor = 0x0307,
    ConstantColor = 0x8001,
    OneMinusConstantColor = 0x8002,
    ConstantAlpha = 0x8003,
    OneMinusConstantAlpha = 0x8004,

    _,
};

/// Logic operation for framebuffer blending
pub const LogicOp = enum(u32) {
    Clear = 0x1500,
    And = 0x1501,
    AndReverse = 0x1502,
    Copy = 0x1503,
    AndInverted = 0x1504,
    NoOp = 0x1505,
    Xor = 0x1506,
    Or = 0x1507,
    Nor = 0x1508,
    Equiv = 0x1509,
    Invert = 0x150A,
    OrReverse = 0x150B,
    CopyInverted = 0x150C,
    OrInverted = 0x150D,
    Nand = 0x150E,
    Set = 0x150F,

    _,
};

/// Depth comparison function
pub const CompareFunc = enum(u32) {
    Never = 0x0200,
    Less = 0x0201,
    Equal = 0x0202,
    Lequal = 0x0203,
    Greater = 0x0204,
    NotEqual = 0x0205,
    Gequal = 0x0206,
    Always = 0x0207,
};

/// Cull mode
pub const CullMode = enum(u32) {
    None = 0,
    Front = 0x0404,
    Back = 0x0405,
    FrontAndBack = 0x0408,
};

/// Vertex attribute format
pub const VertexAttribFormat = packed struct(u32) {
    size: u5, // Number of components (1-4)
    type: u5, // Data type
    offset: u12, // Offset in bytes
    buffer_index: u5, // Which vertex buffer
    is_constant: u1, // Use constant value instead
    _reserved: u4,
};

/// Render target configuration
pub const RenderTarget = struct {
    address: u64,
    width: u32,
    height: u32,
    format: u32,
    layer_stride: u32,
    array_mode: u32,
    enabled: bool,
};

/// Depth buffer configuration
pub const DepthBuffer = struct {
    address: u64,
    format: u32,
    enabled: bool,
};

/// Viewport state
pub const Viewport = struct {
    x: f32,
    y: f32,
    width: f32,
    height: f32,
    depth_near: f32,
    depth_far: f32,
};

/// Scissor rectangle
pub const ScissorRect = struct {
    x: i32,
    y: i32,
    width: u32,
    height: u32,
    enabled: bool,
};

/// Blend state
pub const BlendState = struct {
    enabled: bool,
    equation_rgb: BlendEquation,
    equation_alpha: BlendEquation,
    func_src_rgb: BlendFactor,
    func_dst_rgb: BlendFactor,
    func_src_alpha: BlendFactor,
    func_dst_alpha: BlendFactor,
    color: [4]f32,
    // Color write masks (per-channel enable)
    color_mask_r: bool,
    color_mask_g: bool,
    color_mask_b: bool,
    color_mask_a: bool,
    // Logic operations
    logic_op_enable: bool,
    logic_op: LogicOp,
};

/// Depth/stencil state
pub const DepthStencilState = struct {
    depth_test_enable: bool,
    depth_write_enable: bool,
    depth_func: CompareFunc,
    stencil_test_enable: bool,
    stencil_front_func: CompareFunc,
    stencil_front_ref: u8,
    stencil_front_mask: u8,
};

/// Rasterizer state
pub const RasterizerState = struct {
    cull_mode: CullMode,
    front_face_ccw: bool, // Counter-clockwise = front face
    polygon_mode: u32,
    line_width: f32,
};

/// Vertex buffer binding
pub const VertexBuffer = struct {
    start_address: u64 = 0,
    end_address: u64 = 0,
    stride: u32 = 0,
    divisor: u32 = 0,
};

/// Maxwell 3D Engine State
pub const Maxwell3DState = struct {
    // Render targets
    render_targets: [8]RenderTarget,
    depth_buffer: DepthBuffer,

    // Pipeline state
    viewport: Viewport,
    scissor: ScissorRect,
    blend: BlendState,
    depth_stencil: DepthStencilState,
    rasterizer: RasterizerState,

    // Vertex configuration
    vertex_attribs: [32]VertexAttribFormat,
    vertex_buffers: [16]VertexBuffer,

    // Index buffer
    index_buffer_address: u64,
    index_buffer_format: u32, // 0=U8, 1=U16, 2=U32
    primitive_restart_enable: bool,
    primitive_restart_index: u32,

    // Shader bindings
    current_program: u32,
    vertex_shader_address: u64,
    fragment_shader_address: u64,
    geometry_shader_address: u64,
    compute_shader_address: u64,
    texture_bindings: [32]u32,
    sampler_bindings: [32]u32,
    constant_buffer_bindings: [16]u64,

    // Texture/sampler descriptor pools
    tic_pool_address: u64,
    tsc_pool_address: u64,

    // Draw state
    current_primitive: PrimitiveTopology,
    is_drawing: bool,

    // Synchronization
    semaphore_address: u64,
    semaphore_sequence: u32,

    // Statistics
    draw_calls: u64,
    triangles_drawn: u64,
    state_changes: u64,
};

/// Maxwell 3D Engine
pub const Maxwell3D = struct {
    const Self = @This();

    allocator: Allocator,
    state: Maxwell3DState,

    // Callback for executing actual rendering
    execute_draw_fn: ?*const fn (
        state: *const Maxwell3DState,
        topology: PrimitiveTopology,
        first_vertex: u32,
        vertex_count: u32,
    ) anyerror!void = null,

    pub fn init(allocator: Allocator) !*Self {
        const self = try allocator.create(Self);
        self.* = .{
            .allocator = allocator,
            .state = initState(),
        };
        return self;
    }

    pub fn deinit(self: *Self) void {
        self.allocator.destroy(self);
    }

    fn initState() Maxwell3DState {
        var state: Maxwell3DState = undefined;

        // Zero out arrays
        state.render_targets = [_]RenderTarget{.{
            .address = 0,
            .width = 0,
            .height = 0,
            .format = 0,
            .layer_stride = 0,
            .array_mode = 0,
            .enabled = false,
        }} ** 8;

        state.depth_buffer = DepthBuffer{
            .address = 0,
            .format = 0,
            .enabled = false,
        };

        state.vertex_attribs = [_]VertexAttribFormat{@bitCast(@as(u32, 0))} ** 32;
        state.vertex_buffers = [_]VertexBuffer{.{}} ** 16;

        state.index_buffer_address = 0;
        state.index_buffer_format = 0;
        state.primitive_restart_enable = false;
        state.primitive_restart_index = 0xFFFFFFFF;

        state.current_program = 0;
        state.vertex_shader_address = 0;
        state.fragment_shader_address = 0;
        state.geometry_shader_address = 0;
        state.compute_shader_address = 0;
        state.texture_bindings = [_]u32{0} ** 32;
        state.sampler_bindings = [_]u32{0} ** 32;
        state.constant_buffer_bindings = [_]u64{0} ** 16;

        state.tic_pool_address = 0;
        state.tsc_pool_address = 0;

        state.semaphore_address = 0;
        state.semaphore_sequence = 0;

        state.draw_calls = 0;
        state.triangles_drawn = 0;
        state.state_changes = 0;

        // Initialize with sensible defaults
        state.viewport = Viewport{
            .x = 0,
            .y = 0,
            .width = 1280,
            .height = 720,
            .depth_near = 0.0,
            .depth_far = 1.0,
        };

        state.scissor = ScissorRect{
            .x = 0,
            .y = 0,
            .width = 1280,
            .height = 720,
            .enabled = false,
        };

        state.blend = BlendState{
            .enabled = false,
            .equation_rgb = .Add,
            .equation_alpha = .Add,
            .func_src_rgb = .One,
            .func_dst_rgb = @enumFromInt(0), // Zero
            .func_src_alpha = .One,
            .func_dst_alpha = @enumFromInt(0), // Zero
            .color = .{ 0, 0, 0, 0 },
            .color_mask_r = true,
            .color_mask_g = true,
            .color_mask_b = true,
            .color_mask_a = true,
            .logic_op_enable = false,
            .logic_op = .Copy,
        };

        state.depth_stencil = DepthStencilState{
            .depth_test_enable = false,
            .depth_write_enable = true,
            .depth_func = .Less,
            .stencil_test_enable = false,
            .stencil_front_func = .Always,
            .stencil_front_ref = 0,
            .stencil_front_mask = 0xFF,
        };

        state.rasterizer = RasterizerState{
            .cull_mode = @enumFromInt(0), // None
            .front_face_ccw = true,
            .polygon_mode = 0x1B02, // GL_FILL
            .line_width = 1.0,
        };

        state.current_primitive = .Triangles;
        state.is_drawing = false;

        return state;
    }

    /// Call a method (write to register)
    pub fn callMethod(self: *Self, method: u32, argument: u32, is_last: bool) !void {
        _ = is_last;

        switch (method) {
            // Semaphore operations
            Method.SEMAPHORE_ADDRESS_HIGH => {
                self.state.semaphore_address = (@as(u64, argument) << 32) | (self.state.semaphore_address & 0xFFFFFFFF);
            },
            Method.SEMAPHORE_ADDRESS_LOW => {
                self.state.semaphore_address = (self.state.semaphore_address & 0xFFFFFFFF00000000) | argument;
            },
            Method.SEMAPHORE_SEQUENCE => {
                self.state.semaphore_sequence = argument;
            },
            Method.SEMAPHORE_TRIGGER => {
                // TODO: Write semaphore to memory
            },

            // Shader program
            Method.SHADER_STAGE_PROGRAM => {
                self.state.current_program = argument;
                self.state.state_changes += 1;
            },

            // Shader addresses
            Method.VERTEX_SHADER_ADDRESS_HIGH => {
                self.state.vertex_shader_address = (@as(u64, argument) << 32) | (self.state.vertex_shader_address & 0xFFFFFFFF);
                self.state.state_changes += 1;
            },
            Method.VERTEX_SHADER_ADDRESS_LOW => {
                self.state.vertex_shader_address = (self.state.vertex_shader_address & 0xFFFFFFFF00000000) | argument;
                self.state.state_changes += 1;
            },
            Method.FRAGMENT_SHADER_ADDRESS_HIGH => {
                self.state.fragment_shader_address = (@as(u64, argument) << 32) | (self.state.fragment_shader_address & 0xFFFFFFFF);
                self.state.state_changes += 1;
            },
            Method.FRAGMENT_SHADER_ADDRESS_LOW => {
                self.state.fragment_shader_address = (self.state.fragment_shader_address & 0xFFFFFFFF00000000) | argument;
                self.state.state_changes += 1;
            },
            Method.GEOMETRY_SHADER_ADDRESS_HIGH => {
                self.state.geometry_shader_address = (@as(u64, argument) << 32) | (self.state.geometry_shader_address & 0xFFFFFFFF);
                self.state.state_changes += 1;
            },
            Method.GEOMETRY_SHADER_ADDRESS_LOW => {
                self.state.geometry_shader_address = (self.state.geometry_shader_address & 0xFFFFFFFF00000000) | argument;
                self.state.state_changes += 1;
            },
            Method.COMPUTE_SHADER_ADDRESS_HIGH => {
                self.state.compute_shader_address = (@as(u64, argument) << 32) | (self.state.compute_shader_address & 0xFFFFFFFF);
                self.state.state_changes += 1;
            },
            Method.COMPUTE_SHADER_ADDRESS_LOW => {
                self.state.compute_shader_address = (self.state.compute_shader_address & 0xFFFFFFFF00000000) | argument;
                self.state.state_changes += 1;
            },

            // Vertex attributes
            Method.VERTEX_ATTRIB_FORMAT_START...Method.VERTEX_ATTRIB_FORMAT_END => {
                const attrib_index = method - Method.VERTEX_ATTRIB_FORMAT_START;
                self.state.vertex_attribs[attrib_index] = @bitCast(argument);
            },

            // Vertex buffers
            Method.VERTEX_BUFFER_START_HIGH => {
                const idx = 0; // TODO: Track which buffer
                self.state.vertex_buffers[idx].start_address =
                    (@as(u64, argument) << 32) | (self.state.vertex_buffers[idx].start_address & 0xFFFFFFFF);
            },
            Method.VERTEX_BUFFER_START_LOW => {
                const idx = 0;
                self.state.vertex_buffers[idx].start_address =
                    (self.state.vertex_buffers[idx].start_address & 0xFFFFFFFF00000000) | argument;
            },

            // Index buffer
            Method.INDEX_BUFFER_START_HIGH => {
                self.state.index_buffer_address = (@as(u64, argument) << 32) | (self.state.index_buffer_address & 0xFFFFFFFF);
            },
            Method.INDEX_BUFFER_START_LOW => {
                self.state.index_buffer_address = (self.state.index_buffer_address & 0xFFFFFFFF00000000) | argument;
            },
            Method.INDEX_BUFFER_FORMAT => {
                self.state.index_buffer_format = argument;
            },

            // Draw commands
            Method.VERTEX_BEGIN_GL => {
                self.state.current_primitive = @enumFromInt(argument);
                self.state.is_drawing = true;
            },
            Method.VERTEX_END_GL => {
                self.state.is_drawing = false;
            },
            Method.DRAW_ARRAYS => {
                try self.drawArrays(argument);
            },
            Method.DRAW_ELEMENTS => {
                try self.drawElements(argument);
            },

            // Blend state
            Method.BLEND_ENABLE => {
                self.state.blend.enabled = (argument != 0);
                self.state.state_changes += 1;
            },
            Method.BLEND_EQUATION_RGB => {
                self.state.blend.equation_rgb = @enumFromInt(argument);
                self.state.state_changes += 1;
            },
            Method.BLEND_EQUATION_ALPHA => {
                self.state.blend.equation_alpha = @enumFromInt(argument);
                self.state.state_changes += 1;
            },
            Method.BLEND_FUNC_SRC_RGB => {
                self.state.blend.func_src_rgb = @enumFromInt(argument);
                self.state.state_changes += 1;
            },
            Method.BLEND_FUNC_DST_RGB => {
                self.state.blend.func_dst_rgb = @enumFromInt(argument);
                self.state.state_changes += 1;
            },

            // Depth/stencil
            Method.DEPTH_TEST_ENABLE => {
                self.state.depth_stencil.depth_test_enable = (argument != 0);
                self.state.state_changes += 1;
            },
            Method.DEPTH_WRITE_ENABLE => {
                self.state.depth_stencil.depth_write_enable = (argument != 0);
                self.state.state_changes += 1;
            },
            Method.DEPTH_FUNC => {
                self.state.depth_stencil.depth_func = @enumFromInt(argument);
                self.state.state_changes += 1;
            },

            // Rasterizer
            Method.CULL_MODE => {
                self.state.rasterizer.cull_mode = @enumFromInt(argument);
                self.state.state_changes += 1;
            },
            Method.FRONT_FACE => {
                self.state.rasterizer.front_face_ccw = (argument == 0x0901); // GL_CCW
                self.state.state_changes += 1;
            },

            // Render targets
            Method.RT_ADDRESS_HIGH => {
                self.state.render_targets[0].address = (@as(u64, argument) << 32) |
                    (self.state.render_targets[0].address & 0xFFFFFFFF);
            },
            Method.RT_ADDRESS_LOW => {
                self.state.render_targets[0].address = (self.state.render_targets[0].address & 0xFFFFFFFF00000000) | argument;
            },
            Method.RT_WIDTH => {
                self.state.render_targets[0].width = argument;
            },
            Method.RT_HEIGHT => {
                self.state.render_targets[0].height = argument;
            },
            Method.RT_FORMAT => {
                self.state.render_targets[0].format = argument;
                self.state.render_targets[0].enabled = (argument != 0);
            },

            // Clear operations
            Method.CLEAR_BUFFERS => {
                try self.clearBuffers(argument);
            },

            // Texture descriptor pools
            Method.TIC_POOL_ADDRESS_HIGH => {
                self.state.tic_pool_address = (@as(u64, argument) << 32) | (self.state.tic_pool_address & 0xFFFFFFFF);
            },
            Method.TIC_POOL_ADDRESS_LOW => {
                self.state.tic_pool_address = (self.state.tic_pool_address & 0xFFFFFFFF00000000) | argument;
            },
            Method.TSC_POOL_ADDRESS_HIGH => {
                self.state.tsc_pool_address = (@as(u64, argument) << 32) | (self.state.tsc_pool_address & 0xFFFFFFFF);
            },
            Method.TSC_POOL_ADDRESS_LOW => {
                self.state.tsc_pool_address = (self.state.tsc_pool_address & 0xFFFFFFFF00000000) | argument;
            },

            else => {
                // Unhandled method - log but don't fail
                // std.log.debug("Maxwell3D: Unhandled method 0x{X:0>3} = 0x{X:0>8}", .{ method, argument });
            },
        }
    }

    /// Set TIC pool address for texture descriptors
    pub fn setTICPoolAddress(self: *Self, address: u64) void {
        self.state.tic_pool_address = address;
    }

    /// Set TSC pool address for sampler descriptors
    pub fn setTSCPoolAddress(self: *Self, address: u64) void {
        self.state.tsc_pool_address = address;
    }

    /// Bind texture to slot
    pub fn bindTexture(self: *Self, slot: u8, tic_index: u32, tsc_index: u32) void {
        if (slot >= 32) return;
        self.state.texture_bindings[slot] = tic_index;
        self.state.sampler_bindings[slot] = tsc_index;
    }

    /// Get texture descriptor addresses
    pub fn getTextureDescriptor(self: *const Self, slot: u8) ?struct {
        tic_address: u64,
        tsc_address: u64,
    } {
        if (slot >= 32) return null;

        const tic_index = self.state.texture_bindings[slot];
        const tsc_index = self.state.sampler_bindings[slot];

        if (tic_index == 0 and tsc_index == 0) return null;

        return .{
            .tic_address = self.state.tic_pool_address + (tic_index * 32), // TIC is 32 bytes
            .tsc_address = self.state.tsc_pool_address + (tsc_index * 32), // TSC is 32 bytes
        };
    }

    /// Set vertex shader address in guest memory
    pub fn setVertexShaderAddress(self: *Self, address: u64) void {
        self.state.vertex_shader_address = address;
    }

    /// Set fragment shader address in guest memory
    pub fn setFragmentShaderAddress(self: *Self, address: u64) void {
        self.state.fragment_shader_address = address;
    }

    /// Set geometry shader address in guest memory
    pub fn setGeometryShaderAddress(self: *Self, address: u64) void {
        self.state.geometry_shader_address = address;
    }

    /// Set compute shader address in guest memory
    pub fn setComputeShaderAddress(self: *Self, address: u64) void {
        self.state.compute_shader_address = address;
    }

    /// Draw arrays (non-indexed)
    fn drawArrays(self: *Self, argument: u32) !void {
        const first_vertex = argument & 0xFFFF;
        const vertex_count = (argument >> 16) & 0xFFFF;

        if (self.execute_draw_fn) |func| {
            try func(&self.state, self.state.current_primitive, first_vertex, vertex_count);
        }

        self.state.draw_calls += 1;

        // Estimate triangles
        switch (self.state.current_primitive) {
            .Triangles => self.state.triangles_drawn += vertex_count / 3,
            .TriangleStrip, .TriangleFan => self.state.triangles_drawn += vertex_count -| 2,
            else => {},
        }
    }

    /// Draw elements (indexed)
    fn drawElements(self: *Self, argument: u32) !void {
        const first_index = argument & 0xFFFF;
        const index_count = (argument >> 16) & 0xFFFF;

        // For now, treat as draw arrays
        if (self.execute_draw_fn) |func| {
            try func(&self.state, self.state.current_primitive, first_index, index_count);
        }

        self.state.draw_calls += 1;
        switch (self.state.current_primitive) {
            .Triangles => self.state.triangles_drawn += index_count / 3,
            .TriangleStrip, .TriangleFan => self.state.triangles_drawn += index_count -| 2,
            else => {},
        }
    }

    /// Clear buffers
    fn clearBuffers(self: *Self, mask: u32) !void {
        _ = self;
        _ = mask;
        // TODO: Implement clear using stored clear colors
        // Bit 0 = color, bit 1 = depth, bit 2 = stencil
    }

    /// Get class ID for this engine
    pub fn getClassId(_: *const Self) u16 {
        return CLASS_ID;
    }

    /// Get statistics
    pub fn getStats(self: *const Self) struct {
        draw_calls: u64,
        triangles_drawn: u64,
        state_changes: u64,
    } {
        return .{
            .draw_calls = self.state.draw_calls,
            .triangles_drawn = self.state.triangles_drawn,
            .state_changes = self.state.state_changes,
        };
    }

    /// Reset statistics
    pub fn resetStats(self: *Self) void {
        self.state.draw_calls = 0;
        self.state.triangles_drawn = 0;
        self.state.state_changes = 0;
    }
};

// Tests
const testing = std.testing;

test "Maxwell3D: init and deinit" {
    const allocator = testing.allocator;

    var engine = try Maxwell3D.init(allocator);
    defer engine.deinit();

    try testing.expectEqual(@as(u16, CLASS_ID), engine.getClassId());
    try testing.expectEqual(false, engine.state.blend.enabled);
    try testing.expectEqual(PrimitiveTopology.Triangles, engine.state.current_primitive);
}

test "Maxwell3D: blend state changes" {
    const allocator = testing.allocator;

    var engine = try Maxwell3D.init(allocator);
    defer engine.deinit();

    // Enable blend
    try engine.callMethod(Method.BLEND_ENABLE, 1, false);
    try testing.expectEqual(true, engine.state.blend.enabled);
    try testing.expectEqual(@as(u64, 1), engine.state.state_changes);

    // Set blend equation
    try engine.callMethod(Method.BLEND_EQUATION_RGB, @intFromEnum(BlendEquation.Add), false);
    try testing.expectEqual(BlendEquation.Add, engine.state.blend.equation_rgb);
}

test "Maxwell3D: draw command tracking" {
    const allocator = testing.allocator;

    var engine = try Maxwell3D.init(allocator);
    defer engine.deinit();

    // Begin primitive
    try engine.callMethod(Method.VERTEX_BEGIN_GL, @intFromEnum(PrimitiveTopology.Triangles), false);
    try testing.expectEqual(true, engine.state.is_drawing);

    // Draw 6 vertices (2 triangles)
    const draw_arg = 0 | (6 << 16); // first=0, count=6
    try engine.callMethod(Method.DRAW_ARRAYS, draw_arg, false);

    try testing.expectEqual(@as(u64, 1), engine.state.draw_calls);
    try testing.expectEqual(@as(u64, 2), engine.state.triangles_drawn);

    // End primitive
    try engine.callMethod(Method.VERTEX_END_GL, 0, true);
    try testing.expectEqual(false, engine.state.is_drawing);
}

test "Maxwell3D: texture binding" {
    const allocator = testing.allocator;

    var engine = try Maxwell3D.init(allocator);
    defer engine.deinit();

    // Set TIC/TSC pool addresses
    try engine.callMethod(Method.TIC_POOL_ADDRESS_HIGH, 0x0000_0001, false);
    try engine.callMethod(Method.TIC_POOL_ADDRESS_LOW, 0x0000_0000, false);
    try testing.expectEqual(@as(u64, 0x0000_0001_0000_0000), engine.state.tic_pool_address);

    try engine.callMethod(Method.TSC_POOL_ADDRESS_HIGH, 0x0000_0002, false);
    try engine.callMethod(Method.TSC_POOL_ADDRESS_LOW, 0x0000_0000, false);
    try testing.expectEqual(@as(u64, 0x0000_0002_0000_0000), engine.state.tsc_pool_address);

    // Bind texture
    engine.bindTexture(0, 5, 10);
    try testing.expectEqual(@as(u32, 5), engine.state.texture_bindings[0]);
    try testing.expectEqual(@as(u32, 10), engine.state.sampler_bindings[0]);

    // Get descriptor addresses
    const desc = engine.getTextureDescriptor(0);
    try testing.expect(desc != null);
    try testing.expectEqual(@as(u64, 0x0000_0001_0000_0000 + (5 * 32)), desc.?.tic_address);
    try testing.expectEqual(@as(u64, 0x0000_0002_0000_0000 + (10 * 32)), desc.?.tsc_address);
}

test "Maxwell3D: render target configuration" {
    const allocator = testing.allocator;

    var engine = try Maxwell3D.init(allocator);
    defer engine.deinit();

    // Set render target address
    try engine.callMethod(Method.RT_ADDRESS_HIGH, 0x8000, false);
    try engine.callMethod(Method.RT_ADDRESS_LOW, 0x0000, false);
    try testing.expectEqual(@as(u64, 0x800000000000), engine.state.render_targets[0].address);

    // Set dimensions
    try engine.callMethod(Method.RT_WIDTH, 1920, false);
    try engine.callMethod(Method.RT_HEIGHT, 1080, false);
    try testing.expectEqual(@as(u32, 1920), engine.state.render_targets[0].width);
    try testing.expectEqual(@as(u32, 1080), engine.state.render_targets[0].height);
}
