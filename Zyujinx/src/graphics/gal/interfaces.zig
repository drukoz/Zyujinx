// Graphics Abstraction Layer - Core Interfaces
// API-neutral renderer, pipeline, texture, and program interfaces

const std = @import("std");
const types = @import("types.zig");

pub const BufferHandle = types.BufferHandle;
pub const BufferRange = types.BufferRange;
pub const BufferAccess = types.BufferAccess;
pub const Format = types.Format;
pub const Target = types.Target;
pub const TextureCreateInfo = types.TextureCreateInfo;
pub const PrimitiveTopology = types.PrimitiveTopology;
pub const IndexType = types.IndexType;
pub const ShaderStage = types.ShaderStage;
pub const ColorF = types.ColorF;
pub const Rectangle = types.Rectangle;
pub const Extents2D = types.Extents2D;
pub const Extents2DF = types.Extents2DF;
pub const Viewport = types.Viewport;
pub const VertexAttribDescriptor = types.VertexAttribDescriptor;
pub const VertexBufferDescriptor = types.VertexBufferDescriptor;
pub const DepthTestDescriptor = types.DepthTestDescriptor;
pub const StencilTestDescriptor = types.StencilTestDescriptor;
pub const BlendDescriptor = types.BlendDescriptor;
pub const MultisampleDescriptor = types.MultisampleDescriptor;
pub const BufferAssignment = types.BufferAssignment;
pub const CompareOp = types.CompareOp;
pub const LogicalOp = types.LogicalOp;
pub const Face = types.Face;
pub const FrontFace = types.FrontFace;
pub const PolygonMode = types.PolygonMode;
pub const CounterType = types.CounterType;

/// Graphics API capabilities
pub const Capabilities = struct {
    has_frontfacing_bug: bool = false,
    has_vector_indexing_bug: bool = false,
    supports_astc_compression: bool = false,
    supports_bc_compression: bool = false,
    supports_etc2_compression: bool = false,
    supports_3d_texture_compression: bool = false,
    supports_bptc_compression: bool = false,
    supports_fragment_shader_interlock: bool = false,
    supports_fragment_shader_ordering: bool = false,
    supports_geometry_shader: bool = false,
    supports_geometry_shader_passthrough: bool = false,
    supports_image_load_formatted: bool = false,
    supports_layered_framebuffer: bool = false,
    supports_indirect_parameters: bool = false,
    supports_parallel_shader_compile: bool = false,
    supports_quads: bool = false,
    supports_shader_ballot: bool = false,
    supports_texture_shadow_lod: bool = false,
    supports_viewport_index: bool = false,
    supports_viewport_swizzle: bool = false,
    supports_draw_texture: bool = false,
    maximum_compute_shared_memory_size: u32 = 0,
    maximum_supported_anisotropy: u32 = 0,
    storage_buffer_offset_alignment: u32 = 16,
};

/// Hardware information
pub const HardwareInfo = struct {
    gpu_vendor: []const u8,
    gpu_renderer: []const u8,
    gpu_version: []const u8,
};

/// Shader source code
pub const ShaderSource = struct {
    data: []const u8,
    language: enum { glsl, spirv },
    stage: ShaderStage,
    entry_point: []const u8 = "main",
};

/// Shader info for program creation
pub const ShaderInfo = struct {
    fragment_output_map: ?[]const u32 = null,
};

/// Program link status
pub const ProgramLinkStatus = enum {
    incomplete,
    success,
    failure,
};

/// Sampler creation parameters
pub const SamplerCreateInfo = struct {
    min_filter: enum { nearest, linear } = .linear,
    mag_filter: enum { nearest, linear } = .linear,
    address_u: enum { repeat, mirrored_repeat, clamp_to_edge, clamp_to_border } = .repeat,
    address_v: enum { repeat, mirrored_repeat, clamp_to_edge, clamp_to_border } = .repeat,
    address_p: enum { repeat, mirrored_repeat, clamp_to_edge, clamp_to_border } = .repeat,
    compare_op: CompareOp = .never,
    compare_mode: enum { none, compare_ref_to_texture } = .none,
    min_lod: f32 = -1000.0,
    max_lod: f32 = 1000.0,
    max_anisotropy: f32 = 1.0,
};

/// Advanced blend descriptor
pub const AdvancedBlendDescriptor = struct {
    enable: bool = false,
    op: enum {
        zero,
        src,
        dst,
        src_over,
        dst_over,
        src_in,
        dst_in,
        src_out,
        dst_out,
        src_atop,
        dst_atop,
        xor,
        multiply,
        screen,
        overlay,
        darken,
        lighten,
        colordodge,
        colorburn,
        hardlight,
        softlight,
        difference,
        exclusion,
        hsl_hue,
        hsl_saturation,
        hsl_color,
        hsl_luminosity,
        plus,
        plus_clamped,
        plus_clamped_alpha,
        plus_darker,
        minus,
        minus_clamped,
        contrast,
        invert_ovg,
        red,
        green,
        blue,
    } = .zero,
    overlap: enum { uncorrelated, disjoint, conjoint } = .uncorrelated,
    src_premultiplied: bool = false,
    dst_premultiplied: bool = false,
};

/// Polygon mode mask
pub const PolygonModeMask = packed struct(u8) {
    point_enable: bool = false,
    line_enable: bool = false,
    fill_enable: bool = false,
    _padding: u5 = 0,
};

/// Depth mode
pub const DepthMode = enum(u8) {
    minus_one_to_one,
    zero_to_one,
};

/// Texture interface (vtable-based for backend polymorphism)
pub const ITexture = struct {
    ptr: *anyopaque,
    vtable: *const VTable,

    pub const VTable = struct {
        deinit: *const fn (ptr: *anyopaque) void,
        getWidth: *const fn (ptr: *anyopaque) i32,
        getHeight: *const fn (ptr: *anyopaque) i32,
        copyTo: *const fn (ptr: *anyopaque, destination: ITexture, first_layer: i32, first_level: i32) void,
        copyToRegion: *const fn (ptr: *anyopaque, destination: ITexture, src_region: Extents2D, dst_region: Extents2D, linear_filter: bool) void,
        copyToBuffer: *const fn (ptr: *anyopaque, range: BufferRange, layer: i32, level: i32, stride: i32) void,
        createView: *const fn (ptr: *anyopaque, info: TextureCreateInfo, first_layer: i32, first_level: i32) ITexture,
        setData: *const fn (ptr: *anyopaque, data: []const u8, layer: i32, level: i32) void,
        setDataRegion: *const fn (ptr: *anyopaque, data: []const u8, layer: i32, level: i32, region: Rectangle(i32)) void,
        setStorage: *const fn (ptr: *anyopaque, buffer: BufferRange) void,
        release: *const fn (ptr: *anyopaque) void,
    };

    pub fn deinit(self: ITexture) void {
        self.vtable.deinit(self.ptr);
    }

    pub fn getWidth(self: ITexture) i32 {
        return self.vtable.getWidth(self.ptr);
    }

    pub fn getHeight(self: ITexture) i32 {
        return self.vtable.getHeight(self.ptr);
    }

    pub fn release(self: ITexture) void {
        self.vtable.release(self.ptr);
    }
};

/// Program interface
pub const IProgram = struct {
    ptr: *anyopaque,
    vtable: *const VTable,

    pub const VTable = struct {
        deinit: *const fn (ptr: *anyopaque) void,
        checkProgramLink: *const fn (ptr: *anyopaque, blocking: bool) ProgramLinkStatus,
        getBinary: *const fn (ptr: *anyopaque, allocator: std.mem.Allocator) ?[]u8,
    };

    pub fn deinit(self: IProgram) void {
        self.vtable.deinit(self.ptr);
    }

    pub fn checkProgramLink(self: IProgram, blocking: bool) ProgramLinkStatus {
        return self.vtable.checkProgramLink(self.ptr, blocking);
    }
};

/// Sampler interface
pub const ISampler = struct {
    ptr: *anyopaque,
    vtable: *const VTable,

    pub const VTable = struct {
        deinit: *const fn (ptr: *anyopaque) void,
    };

    pub fn deinit(self: ISampler) void {
        self.vtable.deinit(self.ptr);
    }
};

/// Image array interface
pub const IImageArray = struct {
    ptr: *anyopaque,
    vtable: *const VTable,

    pub const VTable = struct {
        deinit: *const fn (ptr: *anyopaque) void,
        setImages: *const fn (ptr: *anyopaque, index: i32, images: []const ITexture) void,
    };

    pub fn deinit(self: IImageArray) void {
        self.vtable.deinit(self.ptr);
    }
};

/// Texture array interface
pub const ITextureArray = struct {
    ptr: *anyopaque,
    vtable: *const VTable,

    pub const VTable = struct {
        deinit: *const fn (ptr: *anyopaque) void,
        setTextures: *const fn (ptr: *anyopaque, index: i32, textures: []const ITexture) void,
    };

    pub fn deinit(self: ITextureArray) void {
        self.vtable.deinit(self.ptr);
    }
};

/// Counter event interface
pub const ICounterEvent = struct {
    ptr: *anyopaque,
    vtable: *const VTable,

    pub const VTable = struct {
        deinit: *const fn (ptr: *anyopaque) void,
        flush: *const fn (ptr: *anyopaque) void,
    };

    pub fn deinit(self: ICounterEvent) void {
        self.vtable.deinit(self.ptr);
    }
};

/// Pipeline interface - main command interface
pub const IPipeline = struct {
    ptr: *anyopaque,
    vtable: *const VTable,

    pub const VTable = struct {
        barrier: *const fn (ptr: *anyopaque) void,
        beginTransformFeedback: *const fn (ptr: *anyopaque, topology: PrimitiveTopology) void,
        clearBuffer: *const fn (ptr: *anyopaque, destination: BufferHandle, offset: i32, size: i32, value: u32) void,
        clearRenderTargetColor: *const fn (ptr: *anyopaque, index: i32, layer: i32, layer_count: i32, component_mask: u32, color: ColorF) void,
        clearRenderTargetDepthStencil: *const fn (ptr: *anyopaque, layer: i32, layer_count: i32, depth_value: f32, depth_mask: bool, stencil_value: i32, stencil_mask: i32) void,
        commandBufferBarrier: *const fn (ptr: *anyopaque) void,
        copyBuffer: *const fn (ptr: *anyopaque, source: BufferHandle, destination: BufferHandle, src_offset: i32, dst_offset: i32, size: i32) void,
        dispatchCompute: *const fn (ptr: *anyopaque, groups_x: i32, groups_y: i32, groups_z: i32) void,
        draw: *const fn (ptr: *anyopaque, vertex_count: i32, instance_count: i32, first_vertex: i32, first_instance: i32) void,
        drawIndexed: *const fn (ptr: *anyopaque, index_count: i32, instance_count: i32, first_index: i32, first_vertex: i32, first_instance: i32) void,
        drawIndexedIndirect: *const fn (ptr: *anyopaque, indirect_buffer: BufferRange) void,
        drawIndirect: *const fn (ptr: *anyopaque, indirect_buffer: BufferRange) void,
        endTransformFeedback: *const fn (ptr: *anyopaque) void,
        setAlphaTest: *const fn (ptr: *anyopaque, enable: bool, reference: f32, op: CompareOp) void,
        setBlendState: *const fn (ptr: *anyopaque, index: i32, blend: BlendDescriptor) void,
        setDepthBias: *const fn (ptr: *anyopaque, enables: PolygonModeMask, factor: f32, units: f32, clamp: f32) void,
        setDepthClamp: *const fn (ptr: *anyopaque, clamp: bool) void,
        setDepthMode: *const fn (ptr: *anyopaque, mode: DepthMode) void,
        setDepthTest: *const fn (ptr: *anyopaque, depth_test: DepthTestDescriptor) void,
        setFaceCulling: *const fn (ptr: *anyopaque, enable: bool, face: Face) void,
        setFrontFace: *const fn (ptr: *anyopaque, front_face: FrontFace) void,
        setIndexBuffer: *const fn (ptr: *anyopaque, buffer: BufferRange, index_type: IndexType) void,
        setImage: *const fn (ptr: *anyopaque, stage: ShaderStage, binding: i32, texture: ITexture) void,
        setLineParameters: *const fn (ptr: *anyopaque, width: f32, smooth: bool) void,
        setLogicOpState: *const fn (ptr: *anyopaque, enable: bool, op: LogicalOp) void,
        setMultisampleState: *const fn (ptr: *anyopaque, multisample: MultisampleDescriptor) void,
        setPointParameters: *const fn (ptr: *anyopaque, size: f32, is_program_point_size: bool, enable_point_sprite: bool) void,
        setPolygonMode: *const fn (ptr: *anyopaque, front_mode: PolygonMode, back_mode: PolygonMode) void,
        setPrimitiveRestart: *const fn (ptr: *anyopaque, enable: bool, index: i32) void,
        setPrimitiveTopology: *const fn (ptr: *anyopaque, topology: PrimitiveTopology) void,
        setProgram: *const fn (ptr: *anyopaque, program: IProgram) void,
        setRasterizerDiscard: *const fn (ptr: *anyopaque, discard: bool) void,
        setRenderTargets: *const fn (ptr: *anyopaque, colors: []const ITexture, depth_stencil: ?ITexture) void,
        setScissors: *const fn (ptr: *anyopaque, regions: []const Rectangle(i32)) void,
        setStencilTest: *const fn (ptr: *anyopaque, stencil_test: StencilTestDescriptor) void,
        setStorageBuffers: *const fn (ptr: *anyopaque, buffers: []const BufferAssignment) void,
        setTextureAndSampler: *const fn (ptr: *anyopaque, stage: ShaderStage, binding: i32, texture: ITexture, sampler: ISampler) void,
        setUniformBuffers: *const fn (ptr: *anyopaque, buffers: []const BufferAssignment) void,
        setVertexAttribs: *const fn (ptr: *anyopaque, vertex_attribs: []const VertexAttribDescriptor) void,
        setVertexBuffers: *const fn (ptr: *anyopaque, vertex_buffers: []const VertexBufferDescriptor) void,
        setViewports: *const fn (ptr: *anyopaque, viewports: []const Viewport) void,
        textureBarrier: *const fn (ptr: *anyopaque) void,
    };

    pub fn barrier(self: IPipeline) void {
        self.vtable.barrier(self.ptr);
    }

    pub fn draw(self: IPipeline, vertex_count: i32, instance_count: i32, first_vertex: i32, first_instance: i32) void {
        self.vtable.draw(self.ptr, vertex_count, instance_count, first_vertex, first_instance);
    }

    pub fn drawIndexed(self: IPipeline, index_count: i32, instance_count: i32, first_index: i32, first_vertex: i32, first_instance: i32) void {
        self.vtable.drawIndexed(self.ptr, index_count, instance_count, first_index, first_vertex, first_instance);
    }

    pub fn setProgram(self: IPipeline, program: IProgram) void {
        self.vtable.setProgram(self.ptr, program);
    }

    pub fn setViewports(self: IPipeline, viewports: []const Viewport) void {
        self.vtable.setViewports(self.ptr, viewports);
    }

    pub fn setPrimitiveTopology(self: IPipeline, topology: PrimitiveTopology) void {
        self.vtable.setPrimitiveTopology(self.ptr, topology);
    }
};

/// Window/swap chain interface
pub const IWindow = struct {
    ptr: *anyopaque,
    vtable: *const VTable,

    pub const VTable = struct {
        present: *const fn (ptr: *anyopaque, texture: ITexture, image_crop: Rectangle(i32)) void,
        setSize: *const fn (ptr: *anyopaque, width: i32, height: i32) void,
    };

    pub fn present(self: IWindow, texture: ITexture, image_crop: Rectangle(i32)) void {
        self.vtable.present(self.ptr, texture, image_crop);
    }
};

/// Main renderer interface
pub const IRenderer = struct {
    ptr: *anyopaque,
    vtable: *const VTable,

    pub const VTable = struct {
        deinit: *const fn (ptr: *anyopaque) void,
        getPipeline: *const fn (ptr: *anyopaque) IPipeline,
        getWindow: *const fn (ptr: *anyopaque) IWindow,
        createBuffer: *const fn (ptr: *anyopaque, size: i32, access: BufferAccess) BufferHandle,
        createBufferSparse: *const fn (ptr: *anyopaque, storage_buffers: []const BufferRange) BufferHandle,
        createImageArray: *const fn (ptr: *anyopaque, size: i32, is_buffer: bool) IImageArray,
        createProgram: *const fn (ptr: *anyopaque, shaders: []const ShaderSource, info: ShaderInfo) IProgram,
        createSampler: *const fn (ptr: *anyopaque, info: SamplerCreateInfo) ISampler,
        createTexture: *const fn (ptr: *anyopaque, info: TextureCreateInfo) ITexture,
        createTextureArray: *const fn (ptr: *anyopaque, size: i32, is_buffer: bool) ITextureArray,
        deleteBuffer: *const fn (ptr: *anyopaque, buffer: BufferHandle) void,
        setBufferData: *const fn (ptr: *anyopaque, buffer: BufferHandle, offset: i32, data: []const u8) void,
        getBufferData: *const fn (ptr: *anyopaque, buffer: BufferHandle, offset: i32, size: i32, allocator: std.mem.Allocator) ?[]u8,
        getCapabilities: *const fn (ptr: *anyopaque) Capabilities,
        getHardwareInfo: *const fn (ptr: *anyopaque) HardwareInfo,
        initialize: *const fn (ptr: *anyopaque) void,
        preFrame: *const fn (ptr: *anyopaque) void,
    };

    pub fn deinit(self: IRenderer) void {
        self.vtable.deinit(self.ptr);
    }

    pub fn getPipeline(self: IRenderer) IPipeline {
        return self.vtable.getPipeline(self.ptr);
    }

    pub fn createBuffer(self: IRenderer, size: i32, access: BufferAccess) BufferHandle {
        return self.vtable.createBuffer(self.ptr, size, access);
    }

    pub fn createTexture(self: IRenderer, info: TextureCreateInfo) ITexture {
        return self.vtable.createTexture(self.ptr, info);
    }

    pub fn createProgram(self: IRenderer, shaders: []const ShaderSource, info: ShaderInfo) IProgram {
        return self.vtable.createProgram(self.ptr, shaders, info);
    }

    pub fn initialize(self: IRenderer) void {
        self.vtable.initialize(self.ptr);
    }

    pub fn deleteBuffer(self: IRenderer, buffer: BufferHandle) void {
        self.vtable.deleteBuffer(self.ptr, buffer);
    }

    pub fn setBufferData(self: IRenderer, buffer: BufferHandle, offset: i32, data: []const u8) void {
        self.vtable.setBufferData(self.ptr, buffer, offset, data);
    }
};
