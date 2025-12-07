// Graphics Abstraction Layer - Core Types
// API-neutral interfaces for graphics operations

const std = @import("std");

/// Texture/buffer formats
pub const Format = enum(u8) {
    // 8-bit formats
    r8_unorm,
    r8_snorm,
    r8_uint,
    r8_sint,
    r8_uscaled,
    r8_sscaled,
    
    // 16-bit single-component formats
    r16_float,
    r16_unorm,
    r16_snorm,
    r16_uint,
    r16_sint,
    r16_uscaled,
    r16_sscaled,
    
    // 32-bit single-component formats
    r32_float,
    r32_uint,
    r32_sint,
    r32_uscaled,
    r32_sscaled,
    
    // 8-bit two-component formats
    r8g8_unorm,
    r8g8_snorm,
    r8g8_uint,
    r8g8_sint,
    r8g8_uscaled,
    r8g8_sscaled,
    
    // 16-bit two-component formats
    r16g16_float,
    r16g16_unorm,
    r16g16_snorm,
    r16g16_uint,
    r16g16_sint,
    r16g16_uscaled,
    r16g16_sscaled,
    
    // 32-bit two-component formats
    r32g32_float,
    r32g32_uint,
    r32g32_sint,
    r32g32_uscaled,
    r32g32_sscaled,
    
    // 8-bit three-component formats
    r8g8b8_unorm,
    r8g8b8_snorm,
    r8g8b8_uint,
    r8g8b8_sint,
    r8g8b8_uscaled,
    r8g8b8_sscaled,
    
    // 16-bit three-component formats
    r16g16b16_float,
    r16g16b16_unorm,
    r16g16b16_snorm,
    r16g16b16_uint,
    r16g16b16_sint,
    r16g16b16_uscaled,
    r16g16b16_sscaled,
    
    // 32-bit three-component formats
    r32g32b32_float,
    r32g32b32_uint,
    r32g32b32_sint,
    r32g32b32_uscaled,
    r32g32b32_sscaled,
    
    // 8-bit four-component formats
    r8g8b8a8_unorm,
    r8g8b8a8_snorm,
    r8g8b8a8_uint,
    r8g8b8a8_sint,
    r8g8b8a8_srgb,
    r8g8b8a8_uscaled,
    r8g8b8a8_sscaled,
    
    // 16-bit four-component formats
    r16g16b16a16_float,
    r16g16b16a16_unorm,
    r16g16b16a16_snorm,
    r16g16b16a16_uint,
    r16g16b16a16_sint,
    r16g16b16a16_uscaled,
    r16g16b16a16_sscaled,
    
    // 32-bit four-component formats
    r32g32b32a32_float,
    r32g32b32a32_uint,
    r32g32b32a32_sint,
    r32g32b32a32_uscaled,
    r32g32b32a32_sscaled,
    
    // Depth/stencil formats
    s8_uint,
    d16_unorm,
    s8_uint_d24_unorm,
    d32_float,
    d24_unorm_s8_uint,
    d32_float_s8_uint,
    x8_uint_d24_unorm,
    
    // Packed formats
    r4g4_unorm,
    r4g4b4a4_unorm,
    r5g5b5x1_unorm,
    r5g5b5a1_unorm,
    r5g6b5_unorm,
    r10g10b10a2_unorm,
    r10g10b10a2_uint,
    r10g10b10a2_snorm,
    r10g10b10a2_sint,
    r10g10b10a2_uscaled,
    r10g10b10a2_sscaled,
    r11g11b10_float,
    r9g9b9e5_float,
    
    // BGR formats
    b5g6r5_unorm,
    b5g5r5a1_unorm,
    a1b5g5r5_unorm,
    b8g8r8a8_unorm,
    b8g8r8a8_srgb,
    b10g10r10a2_unorm,
    a8b8g8r8_uint,
    
    // Block compression formats
    bc1_rgba_unorm,
    bc1_rgba_srgb,
    bc2_unorm,
    bc2_srgb,
    bc3_unorm,
    bc3_srgb,
    bc4_unorm,
    bc4_snorm,
    bc5_unorm,
    bc5_snorm,
    bc6h_sfloat,
    bc6h_ufloat,
    bc7_unorm,
    bc7_srgb,
    
    // ETC2 formats
    etc2_rgb_unorm,
    etc2_rgba_unorm,
    etc2_rgb_pta_unorm,
    etc2_rgb_srgb,
    etc2_rgba_srgb,
    etc2_rgb_pta_srgb,
    
    // ASTC formats
    astc_4x4_unorm,
    astc_5x4_unorm,
    astc_5x5_unorm,
    astc_6x5_unorm,
    astc_6x6_unorm,
    astc_8x5_unorm,
    astc_8x6_unorm,
    astc_8x8_unorm,
    astc_10x5_unorm,
    astc_10x6_unorm,
    astc_10x8_unorm,
    astc_10x10_unorm,
    astc_12x10_unorm,
    astc_12x12_unorm,
    astc_4x4_srgb,
    astc_5x4_srgb,
    astc_5x5_srgb,
    astc_6x5_srgb,
    astc_6x6_srgb,
    astc_8x5_srgb,
    astc_8x6_srgb,
    astc_8x8_srgb,
    astc_10x5_srgb,
    astc_10x6_srgb,
    astc_10x8_srgb,
    astc_10x10_srgb,
    astc_12x10_srgb,
    astc_12x12_srgb,

    pub fn getScalarSize(self: Format) u32 {
        return switch (self) {
            .r8_unorm, .r8_snorm, .r8_uint, .r8_sint, .r8_uscaled, .r8_sscaled,
            .r8g8_unorm, .r8g8_snorm, .r8g8_uint, .r8g8_sint, .r8g8_uscaled, .r8g8_sscaled,
            .r8g8b8_unorm, .r8g8b8_snorm, .r8g8b8_uint, .r8g8b8_sint, .r8g8b8_uscaled, .r8g8b8_sscaled,
            .r8g8b8a8_unorm, .r8g8b8a8_snorm, .r8g8b8a8_uint, .r8g8b8a8_sint, .r8g8b8a8_srgb, .r8g8b8a8_uscaled, .r8g8b8a8_sscaled,
            .r4g4_unorm, .b8g8r8a8_unorm, .b8g8r8a8_srgb => 1,
            
            .r16_float, .r16_unorm, .r16_snorm, .r16_uint, .r16_sint, .r16_uscaled, .r16_sscaled,
            .r16g16_float, .r16g16_unorm, .r16g16_snorm, .r16g16_uint, .r16g16_sint, .r16g16_uscaled, .r16g16_sscaled,
            .r16g16b16_float, .r16g16b16_unorm, .r16g16b16_snorm, .r16g16b16_uint, .r16g16b16_sint, .r16g16b16_uscaled, .r16g16b16_sscaled,
            .r16g16b16a16_float, .r16g16b16a16_unorm, .r16g16b16a16_snorm, .r16g16b16a16_uint, .r16g16b16a16_sint, .r16g16b16a16_uscaled, .r16g16b16a16_sscaled,
            .r4g4b4a4_unorm, .r5g5b5x1_unorm, .r5g5b5a1_unorm, .r5g6b5_unorm,
            .b5g6r5_unorm, .b5g5r5a1_unorm, .a1b5g5r5_unorm, .d16_unorm => 2,
            
            .r32_float, .r32_uint, .r32_sint, .r32_uscaled, .r32_sscaled,
            .r32g32_float, .r32g32_uint, .r32g32_sint, .r32g32_uscaled, .r32g32_sscaled,
            .r32g32b32_float, .r32g32b32_uint, .r32g32b32_sint, .r32g32b32_uscaled, .r32g32b32_sscaled,
            .r32g32b32a32_float, .r32g32b32a32_uint, .r32g32b32a32_sint, .r32g32b32a32_uscaled, .r32g32b32a32_sscaled,
            .r10g10b10a2_unorm, .r10g10b10a2_uint, .r10g10b10a2_snorm, .r10g10b10a2_sint, .r10g10b10a2_uscaled, .r10g10b10a2_sscaled,
            .r11g11b10_float, .r9g9b9e5_float,
            .b10g10r10a2_unorm,
            .s8_uint_d24_unorm, .x8_uint_d24_unorm, .d32_float, .d24_unorm_s8_uint => 4,
            
            .s8_uint => 1,
            .d32_float_s8_uint => 8,
            
            .bc1_rgba_unorm, .bc1_rgba_srgb, .etc2_rgb_unorm, .etc2_rgb_pta_unorm, .etc2_rgb_srgb, .etc2_rgb_pta_srgb => 8,
            
            .bc2_unorm, .bc2_srgb, .bc3_unorm, .bc3_srgb, .bc4_unorm, .bc4_snorm,
            .bc5_unorm, .bc5_snorm, .bc6h_sfloat, .bc6h_ufloat, .bc7_unorm, .bc7_srgb,
            .etc2_rgba_unorm, .etc2_rgba_srgb,
            .astc_4x4_unorm, .astc_5x4_unorm, .astc_5x5_unorm, .astc_6x5_unorm, .astc_6x6_unorm,
            .astc_8x5_unorm, .astc_8x6_unorm, .astc_8x8_unorm, .astc_10x5_unorm, .astc_10x6_unorm,
            .astc_10x8_unorm, .astc_10x10_unorm, .astc_12x10_unorm, .astc_12x12_unorm,
            .astc_4x4_srgb, .astc_5x4_srgb, .astc_5x5_srgb, .astc_6x5_srgb, .astc_6x6_srgb,
            .astc_8x5_srgb, .astc_8x6_srgb, .astc_8x8_srgb, .astc_10x5_srgb, .astc_10x6_srgb,
            .astc_10x8_srgb, .astc_10x10_srgb, .astc_12x10_srgb, .astc_12x12_srgb => 16,
            
            else => 1,
        };
    }

    pub fn hasDepth(self: Format) bool {
        return switch (self) {
            .d16_unorm, .d24_unorm_s8_uint, .s8_uint_d24_unorm, .x8_uint_d24_unorm,
            .d32_float, .d32_float_s8_uint => true,
            else => false,
        };
    }

    pub fn hasStencil(self: Format) bool {
        return switch (self) {
            .d24_unorm_s8_uint, .s8_uint_d24_unorm, .d32_float_s8_uint, .s8_uint => true,
            else => false,
        };
    }

    pub fn isDepthOrStencil(self: Format) bool {
        return self.hasDepth() or self.hasStencil();
    }

    pub fn isImageCompatible(self: Format) bool {
        return switch (self) {
            .r8_unorm, .r8_snorm, .r8_uint, .r8_sint,
            .r16_float, .r16_unorm, .r16_snorm, .r16_uint, .r16_sint,
            .r32_float, .r32_uint, .r32_sint,
            .r8g8_unorm, .r8g8_snorm, .r8g8_uint, .r8g8_sint,
            .r16g16_float, .r16g16_unorm, .r16g16_snorm, .r16g16_uint, .r16g16_sint,
            .r32g32_float, .r32g32_uint, .r32g32_sint,
            .r8g8b8a8_unorm, .r8g8b8a8_snorm, .r8g8b8a8_uint, .r8g8b8a8_sint,
            .r16g16b16a16_float, .r16g16b16a16_unorm, .r16g16b16a16_snorm, .r16g16b16a16_uint, .r16g16b16a16_sint,
            .r32g32b32a32_float, .r32g32b32a32_uint, .r32g32b32a32_sint,
            .r10g10b10a2_unorm, .r10g10b10a2_uint, .r11g11b10_float,
            .b8g8r8a8_unorm => true,
            else => false,
        };
    }

    pub fn isInteger(self: Format) bool {
        return self.isUint() or self.isSint();
    }

    pub fn isUint(self: Format) bool {
        return switch (self) {
            .r8_uint, .r16_uint, .r32_uint,
            .r8g8_uint, .r16g16_uint, .r32g32_uint,
            .r8g8b8_uint, .r16g16b16_uint, .r32g32b32_uint,
            .r8g8b8a8_uint, .r16g16b16a16_uint, .r32g32b32a32_uint,
            .r10g10b10a2_uint => true,
            else => false,
        };
    }

    pub fn isSint(self: Format) bool {
        return switch (self) {
            .r8_sint, .r16_sint, .r32_sint,
            .r8g8_sint, .r16g16_sint, .r32g32_sint,
            .r8g8b8_sint, .r16g16b16_sint, .r32g32b32_sint,
            .r8g8b8a8_sint, .r16g16b16a16_sint, .r32g32b32a32_sint,
            .r10g10b10a2_sint => true,
            else => false,
        };
    }
};

/// Texture target types
pub const Target = enum(u8) {
    texture_1d,
    texture_2d,
    texture_3d,
    texture_1d_array,
    texture_2d_array,
    texture_2d_multisample,
    texture_2d_multisample_array,
    cubemap,
    cubemap_array,
    texture_buffer,

    pub fn isMultisample(self: Target) bool {
        return self == .texture_2d_multisample or self == .texture_2d_multisample_array;
    }

    pub fn hasDepthOrLayers(self: Target) bool {
        return switch (self) {
            .texture_3d, .texture_1d_array, .texture_2d_array,
            .texture_2d_multisample_array, .cubemap, .cubemap_array => true,
            else => false,
        };
    }
};

/// Buffer handle (opaque 64-bit identifier)
pub const BufferHandle = extern struct {
    value: u64,

    pub const null_handle = BufferHandle{ .value = 0 };

    pub fn isNull(self: BufferHandle) bool {
        return self.value == 0;
    }
};

/// Buffer range specification
pub const BufferRange = extern struct {
    handle: BufferHandle,
    offset: i32,
    size: i32,
    write: bool = false,

    pub const empty = BufferRange{
        .handle = BufferHandle.null_handle,
        .offset = 0,
        .size = 0,
        .write = false,
    };
};

/// Buffer access mode
pub const BufferAccess = enum(u8) {
    default,
    stream,
    device_local,
    device_local_mapped,
    host_memory,
};

/// Primitive topology
pub const PrimitiveTopology = enum(u8) {
    points,
    lines,
    line_strip,
    triangles,
    triangle_strip,
    triangle_fan,
    lines_adjacency,
    line_strip_adjacency,
    triangles_adjacency,
    triangle_strip_adjacency,
    patches,
    polygon,
    quads,
    quad_strip,
    line_loop,
};

/// Index buffer type
pub const IndexType = enum(u8) {
    ubyte,
    ushort,
    uint,
};

/// Comparison operations
pub const CompareOp = enum(u8) {
    never,
    less,
    equal,
    less_or_equal,
    greater,
    not_equal,
    greater_or_equal,
    always,
};

/// Blend factors
pub const BlendFactor = enum(u8) {
    zero,
    one,
    src_color,
    one_minus_src_color,
    dst_color,
    one_minus_dst_color,
    src_alpha,
    one_minus_src_alpha,
    dst_alpha,
    one_minus_dst_alpha,
    constant_color,
    one_minus_constant_color,
    constant_alpha,
    one_minus_constant_alpha,
    src_alpha_saturate,
    src1_color,
    one_minus_src1_color,
    src1_alpha,
    one_minus_src1_alpha,
};

/// Blend operations
pub const BlendOp = enum(u8) {
    add,
    subtract,
    reverse_subtract,
    minimum,
    maximum,
};

/// Stencil operations
pub const StencilOp = enum(u8) {
    keep,
    zero,
    replace,
    increment_and_clamp,
    decrement_and_clamp,
    invert,
    increment_and_wrap,
    decrement_and_wrap,
};

/// Face culling
pub const Face = enum(u8) {
    front,
    back,
    front_and_back,
};

/// Front face winding order
pub const FrontFace = enum(u8) {
    counter_clockwise,
    clockwise,
};

/// Polygon fill mode
pub const PolygonMode = enum(u8) {
    fill,
    line,
    point,
};

/// Logical operations
pub const LogicalOp = enum(u8) {
    clear,
    @"and",
    and_reverse,
    copy,
    and_inverted,
    no_op,
    xor,
    @"or",
    nor,
    equivalent,
    invert,
    or_reverse,
    copy_inverted,
    or_inverted,
    nand,
    set,
};

/// Swizzle components
pub const SwizzleComponent = enum(u8) {
    zero,
    one,
    red,
    green,
    blue,
    alpha,
};

/// Depth/stencil mode
pub const DepthStencilMode = enum(u8) {
    depth,
    stencil,
};

/// Counter types for queries
pub const CounterType = enum(u8) {
    samples_passed,
    primitives_generated,
    transform_feedback_primitives_written,
};

/// Shader stage
pub const ShaderStage = enum(u8) {
    vertex,
    tessellation_control,
    tessellation_evaluation,
    geometry,
    fragment,
    compute,
};

/// Rectangle with generic type
pub fn Rectangle(comptime T: type) type {
    return extern struct {
        x: T,
        y: T,
        width: T,
        height: T,
    };
}

/// 2D extents (integer)
pub const Extents2D = extern struct {
    x1: i32,
    y1: i32,
    x2: i32,
    y2: i32,
};

/// 2D extents (float)
pub const Extents2DF = extern struct {
    x1: f32,
    y1: f32,
    x2: f32,
    y2: f32,
};

/// Viewport
pub const Viewport = extern struct {
    region: Rectangle(f32),
    depth_near: f32,
    depth_far: f32,
    swizzle_x: u8 = 0,
    swizzle_y: u8 = 0,
    swizzle_z: u8 = 0,
    swizzle_w: u8 = 0,
};

/// Color (RGBA float)
pub const ColorF = extern struct {
    r: f32,
    g: f32,
    b: f32,
    a: f32,
};

/// Vertex attribute descriptor
pub const VertexAttribDescriptor = extern struct {
    buffer_index: u32,
    offset: u32,
    format: Format,
    is_instanced: bool = false,
};

/// Vertex buffer descriptor
pub const VertexBufferDescriptor = extern struct {
    buffer: BufferRange,
    stride: u32,
    divisor: u32,
};

/// Depth test descriptor
pub const DepthTestDescriptor = extern struct {
    test_enable: bool,
    write_enable: bool,
    func: CompareOp,
};

/// Stencil test descriptor
pub const StencilTestDescriptor = extern struct {
    test_enable: bool,
    front_func: CompareOp,
    front_sfail: StencilOp,
    front_dpfail: StencilOp,
    front_dppass: StencilOp,
    front_func_ref: u32,
    front_func_mask: u32,
    front_mask: u32,
    back_func: CompareOp,
    back_sfail: StencilOp,
    back_dpfail: StencilOp,
    back_dppass: StencilOp,
    back_func_ref: u32,
    back_func_mask: u32,
    back_mask: u32,
};

/// Blend descriptor
pub const BlendDescriptor = extern struct {
    enable: bool,
    alpha_src_factor: BlendFactor,
    alpha_dst_factor: BlendFactor,
    alpha_op: BlendOp,
    color_src_factor: BlendFactor,
    color_dst_factor: BlendFactor,
    color_op: BlendOp,
};

/// Multisample descriptor
pub const MultisampleDescriptor = extern struct {
    alpha_to_coverage_enable: bool,
    alpha_to_one_enable: bool,
};

/// Texture create info
pub const TextureCreateInfo = extern struct {
    width: i32,
    height: i32,
    depth: i32,
    levels: i32,
    samples: i32,
    block_width: i32,
    block_height: i32,
    bytes_per_pixel: i32,
    format: Format,
    depth_stencil_mode: DepthStencilMode,
    target: Target,
    swizzle_r: SwizzleComponent,
    swizzle_g: SwizzleComponent,
    swizzle_b: SwizzleComponent,
    swizzle_a: SwizzleComponent,

    pub fn isCompressed(self: TextureCreateInfo) bool {
        return (self.block_width != 1) or (self.block_height != 1);
    }

    pub fn getMipSize(self: TextureCreateInfo, level: i32) i32 {
        return self.getMipStride(level) * self.getLevelHeight(level) * self.getLevelDepth(level);
    }

    pub fn getMipSize2D(self: TextureCreateInfo, level: i32) i32 {
        return self.getMipStride(level) * self.getLevelHeight(level);
    }

    pub fn getMipStride(self: TextureCreateInfo, level: i32) i32 {
        const width = self.getLevelWidth(level);
        return ((width * self.bytes_per_pixel) + 3) & ~@as(i32, 3);
    }

    fn getLevelWidth(self: TextureCreateInfo, level: i32) i32 {
        const size = getLevelSize(self.width, level);
        return @divTrunc(size + self.block_width - 1, self.block_width);
    }

    fn getLevelHeight(self: TextureCreateInfo, level: i32) i32 {
        const size = getLevelSize(self.height, level);
        return @divTrunc(size + self.block_height - 1, self.block_height);
    }

    fn getLevelDepth(self: TextureCreateInfo, level: i32) i32 {
        return if (self.target == .texture_3d)
            getLevelSize(self.depth, level)
        else
            self.getLayers();
    }

    pub fn getDepthOrLayers(self: TextureCreateInfo) i32 {
        return if (self.target == .texture_3d)
            self.depth
        else
            self.getLayers();
    }

    pub fn getLayers(self: TextureCreateInfo) i32 {
        return switch (self.target) {
            .texture_2d_array, .texture_2d_multisample_array, .cubemap_array => self.depth,
            .cubemap => 6,
            else => 1,
        };
    }

    fn getLevelSize(size: i32, level: i32) i32 {
        const shifted = size >> @intCast(level);
        return if (shifted > 0) shifted else 1;
    }
};

/// Buffer assignment for uniforms/storage
pub const BufferAssignment = extern struct {
    binding: i32,
    range: BufferRange,
};
