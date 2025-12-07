const std = @import("std");

pub const ShaderStage = enum {
    compute,
    vertex,
    tessellation_control,
    tessellation_evaluation,
    geometry,
    fragment,

    pub fn supportsRenderScale(self: ShaderStage) bool {
        return switch (self) {
            .vertex, .fragment, .compute => true,
            else => false,
        };
    }

    pub fn isVtg(self: ShaderStage) bool {
        return switch (self) {
            .vertex, .tessellation_control, .tessellation_evaluation, .geometry => true,
            else => false,
        };
    }
};

pub const SamplerType = enum {
    texture_1d,
    texture_2d,
    texture_3d,
    texture_cube,
    texture_buffer,
    texture_1d_array,
    texture_2d_array,
    texture_cube_array,
    texture_2d_multisample,
    texture_2d_multisample_array,

    shadow,
    shadow_cube,
};

pub const TextureFormat = enum {
    unknown,
    r8_unorm,
    r8_snorm,
    r8_uint,
    r8_sint,
    r16_float,
    r16_unorm,
    r16_snorm,
    r16_uint,
    r16_sint,
    r32_float,
    r32_uint,
    r32_sint,
    rg8_unorm,
    rg8_snorm,
    rg8_uint,
    rg8_sint,
    rg16_float,
    rg16_unorm,
    rg16_snorm,
    rg16_uint,
    rg16_sint,
    rg32_float,
    rg32_uint,
    rg32_sint,
    rgb32_float,
    rgb32_uint,
    rgb32_sint,
    rgba8_unorm,
    rgba8_snorm,
    rgba8_uint,
    rgba8_sint,
    rgba16_float,
    rgba16_unorm,
    rgba16_snorm,
    rgba16_uint,
    rgba16_sint,
    rgba32_float,
    rgba32_uint,
    rgba32_sint,
    rgb10_a2_unorm,
    rgb10_a2_uint,
    rg11_b10_float,
};

pub const BufferUsageFlags = packed struct {
    load_storage: bool = false,
    store_storage: bool = false,
    write: bool = false,

    pub fn none() BufferUsageFlags {
        return .{};
    }
};

pub const TextureUsageFlags = packed struct {
    sample: bool = false,
    image_load_store: bool = false,
    image_coherent: bool = false,

    pub fn none() TextureUsageFlags {
        return .{};
    }
};

pub const BufferDescriptor = struct {
    binding: u32,
    slot: u32,
    flags: BufferUsageFlags,

    pub fn init(bind: u32, slt: u32, flgs: BufferUsageFlags) BufferDescriptor {
        return .{
            .binding = bind,
            .slot = slt,
            .flags = flgs,
        };
    }
};

pub const TextureDescriptor = struct {
    binding: u32,
    handle_index: u32,
    cbuf_slot: u32,
    cbuf_offset: u32,
    sampler_type: SamplerType,
    format: TextureFormat,
    flags: TextureUsageFlags,

    pub fn init(
        bind: u32,
        handle: u32,
        slot: u32,
        offset: u32,
        sampler: SamplerType,
        fmt: TextureFormat,
        flgs: TextureUsageFlags,
    ) TextureDescriptor {
        return .{
            .binding = bind,
            .handle_index = handle,
            .cbuf_slot = slot,
            .cbuf_offset = offset,
            .sampler_type = sampler,
            .format = fmt,
            .flags = flgs,
        };
    }
};

pub const InputTopology = enum {
    points,
    lines,
    lines_adjacency,
    triangles,
    triangles_adjacency,
};

pub const OutputTopology = enum {
    point_list,
    line_strip,
    triangle_strip,
};

pub const AlphaTestOp = enum {
    never,
    less,
    equal,
    less_or_equal,
    greater,
    not_equal,
    greater_or_equal,
    always,
};

pub const TessPatchType = enum {
    isolines,
    triangles,
    quads,
};

pub const TessSpacing = enum {
    equal_spacing,
    fractional_even_spacing,
    fractional_odd_spacing,
};
