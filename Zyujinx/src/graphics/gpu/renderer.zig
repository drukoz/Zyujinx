// GPU Renderer Interface
// Abstract interface for graphics backends (OpenGL, Vulkan, etc.)
// Based on Ryujinx's IRenderer interface

const std = @import("std");
const Allocator = std.mem.Allocator;

/// Buffer handle (opaque reference to GPU buffer)
pub const BufferHandle = struct {
    id: u32,
};

/// Texture handle (opaque reference to GPU texture)
pub const TextureHandle = struct {
    id: u32,
};

/// Shader program handle
pub const ProgramHandle = struct {
    id: u32,
};

/// Framebuffer handle
pub const FramebufferHandle = struct {
    id: u32,
};

/// Vertex array handle
pub const VertexArrayHandle = struct {
    id: u32,
};

/// Buffer access flags
pub const BufferAccess = enum {
    Default,
    Stream,
    Dynamic,
};

/// Texture format
pub const TextureFormat = enum {
    R8Unorm,
    R8G8Unorm,
    R8G8B8A8Unorm,
    R16Float,
    R16G16Float,
    R16G16B16A16Float,
    R32Float,
    R32G32Float,
    R32G32B32A32Float,
    D24UnormS8Uint,
    D32Float,
};

/// Texture creation info
pub const TextureCreateInfo = struct {
    width: u32,
    height: u32,
    depth: u32 = 1,
    format: TextureFormat,
    mip_levels: u32 = 1,
};

/// Primitive topology
pub const PrimitiveTopology = enum {
    Points,
    Lines,
    LineStrip,
    Triangles,
    TriangleStrip,
    TriangleFan,
};

/// Index type
pub const IndexType = enum {
    UInt8,
    UInt16,
    UInt32,
};

/// Blend factor
pub const BlendFactor = enum {
    Zero,
    One,
    SrcColor,
    OneMinusSrcColor,
    DstColor,
    OneMinusDstColor,
    SrcAlpha,
    OneMinusSrcAlpha,
    DstAlpha,
    OneMinusDstAlpha,
};

/// Comparison function
pub const CompareFunction = enum {
    Never,
    Less,
    Equal,
    LessOrEqual,
    Greater,
    NotEqual,
    GreaterOrEqual,
    Always,
};

/// Renderer interface - implemented by OpenGL, Vulkan, etc.
pub const IRenderer = struct {
    ptr: *anyopaque,
    vtable: *const VTable,

    pub const VTable = struct {
        // Lifecycle
        deinit: *const fn (ptr: *anyopaque) void,

        // Buffer operations
        createBuffer: *const fn (ptr: *anyopaque, size: usize, access: BufferAccess) anyerror!BufferHandle,
        deleteBuffer: *const fn (ptr: *anyopaque, handle: BufferHandle) void,
        setBufferData: *const fn (ptr: *anyopaque, handle: BufferHandle, offset: usize, data: []const u8) anyerror!void,
        getBufferData: *const fn (ptr: *anyopaque, handle: BufferHandle, offset: usize, size: usize) anyerror![]u8,

        // Texture operations
        createTexture: *const fn (ptr: *anyopaque, info: TextureCreateInfo) anyerror!TextureHandle,
        deleteTexture: *const fn (ptr: *anyopaque, handle: TextureHandle) void,
        setTextureData: *const fn (ptr: *anyopaque, handle: TextureHandle, level: u32, data: []const u8) anyerror!void,
        bindTexture: *const fn (ptr: *anyopaque, unit: u32, handle: TextureHandle) void,

        // Shader operations
        createProgram: *const fn (ptr: *anyopaque, vertex_src: []const u8, fragment_src: []const u8) anyerror!ProgramHandle,
        deleteProgram: *const fn (ptr: *anyopaque, handle: ProgramHandle) void,
        useProgram: *const fn (ptr: *anyopaque, handle: ProgramHandle) void,

        // Framebuffer operations
        createFramebuffer: *const fn (ptr: *anyopaque) anyerror!FramebufferHandle,
        deleteFramebuffer: *const fn (ptr: *anyopaque, handle: FramebufferHandle) void,
        bindFramebuffer: *const fn (ptr: *anyopaque, handle: FramebufferHandle) void,

        // Vertex array operations
        createVertexArray: *const fn (ptr: *anyopaque) anyerror!VertexArrayHandle,
        deleteVertexArray: *const fn (ptr: *anyopaque, handle: VertexArrayHandle) void,
        bindVertexArray: *const fn (ptr: *anyopaque, handle: VertexArrayHandle) void,

        // Draw operations
        clear: *const fn (ptr: *anyopaque, r: f32, g: f32, b: f32, a: f32) void,
        drawArrays: *const fn (ptr: *anyopaque, topology: PrimitiveTopology, first: u32, count: u32) void,
        drawElements: *const fn (ptr: *anyopaque, topology: PrimitiveTopology, count: u32, index_type: IndexType, offset: usize) void,

        // State management
        setViewport: *const fn (ptr: *anyopaque, x: i32, y: i32, width: u32, height: u32) void,
        setBlendEnabled: *const fn (ptr: *anyopaque, enabled: bool) void,
        setBlendFunc: *const fn (ptr: *anyopaque, src: BlendFactor, dst: BlendFactor) void,
        setDepthTestEnabled: *const fn (ptr: *anyopaque, enabled: bool) void,
        setDepthFunc: *const fn (ptr: *anyopaque, func: CompareFunction) void,
        setCullEnabled: *const fn (ptr: *anyopaque, enabled: bool) void,

        // Frame presentation
        present: *const fn (ptr: *anyopaque) void,
    };

    // Lifecycle
    pub fn deinit(self: IRenderer) void {
        return self.vtable.deinit(self.ptr);
    }

    // Buffer operations
    pub fn createBuffer(self: IRenderer, size: usize, access: BufferAccess) !BufferHandle {
        return self.vtable.createBuffer(self.ptr, size, access);
    }

    pub fn deleteBuffer(self: IRenderer, handle: BufferHandle) void {
        return self.vtable.deleteBuffer(self.ptr, handle);
    }

    pub fn setBufferData(self: IRenderer, handle: BufferHandle, offset: usize, data: []const u8) !void {
        return self.vtable.setBufferData(self.ptr, handle, offset, data);
    }

    pub fn getBufferData(self: IRenderer, handle: BufferHandle, offset: usize, size: usize) ![]u8 {
        return self.vtable.getBufferData(self.ptr, handle, offset, size);
    }

    // Texture operations
    pub fn createTexture(self: IRenderer, info: TextureCreateInfo) !TextureHandle {
        return self.vtable.createTexture(self.ptr, info);
    }

    pub fn deleteTexture(self: IRenderer, handle: TextureHandle) void {
        return self.vtable.deleteTexture(self.ptr, handle);
    }

    pub fn setTextureData(self: IRenderer, handle: TextureHandle, level: u32, data: []const u8) !void {
        return self.vtable.setTextureData(self.ptr, handle, level, data);
    }

    pub fn bindTexture(self: IRenderer, unit: u32, handle: TextureHandle) void {
        return self.vtable.bindTexture(self.ptr, unit, handle);
    }

    // Shader operations
    pub fn createProgram(self: IRenderer, vertex_src: []const u8, fragment_src: []const u8) !ProgramHandle {
        return self.vtable.createProgram(self.ptr, vertex_src, fragment_src);
    }

    pub fn deleteProgram(self: IRenderer, handle: ProgramHandle) void {
        return self.vtable.deleteProgram(self.ptr, handle);
    }

    pub fn useProgram(self: IRenderer, handle: ProgramHandle) void {
        return self.vtable.useProgram(self.ptr, handle);
    }

    // Framebuffer operations
    pub fn createFramebuffer(self: IRenderer) !FramebufferHandle {
        return self.vtable.createFramebuffer(self.ptr);
    }

    pub fn deleteFramebuffer(self: IRenderer, handle: FramebufferHandle) void {
        return self.vtable.deleteFramebuffer(self.ptr, handle);
    }

    pub fn bindFramebuffer(self: IRenderer, handle: FramebufferHandle) void {
        return self.vtable.bindFramebuffer(self.ptr, handle);
    }

    // Vertex array operations
    pub fn createVertexArray(self: IRenderer) !VertexArrayHandle {
        return self.vtable.createVertexArray(self.ptr);
    }

    pub fn deleteVertexArray(self: IRenderer, handle: VertexArrayHandle) void {
        return self.vtable.deleteVertexArray(self.ptr, handle);
    }

    pub fn bindVertexArray(self: IRenderer, handle: VertexArrayHandle) void {
        return self.vtable.bindVertexArray(self.ptr, handle);
    }

    // Draw operations
    pub fn clear(self: IRenderer, r: f32, g: f32, b: f32, a: f32) void {
        return self.vtable.clear(self.ptr, r, g, b, a);
    }

    pub fn drawArrays(self: IRenderer, topology: PrimitiveTopology, first: u32, count: u32) void {
        return self.vtable.drawArrays(self.ptr, topology, first, count);
    }

    pub fn drawElements(self: IRenderer, topology: PrimitiveTopology, count: u32, index_type: IndexType, offset: usize) void {
        return self.vtable.drawElements(self.ptr, topology, count, index_type, offset);
    }

    // State management
    pub fn setViewport(self: IRenderer, x: i32, y: i32, width: u32, height: u32) void {
        return self.vtable.setViewport(self.ptr, x, y, width, height);
    }

    pub fn setBlendEnabled(self: IRenderer, enabled: bool) void {
        return self.vtable.setBlendEnabled(self.ptr, enabled);
    }

    pub fn setBlendFunc(self: IRenderer, src: BlendFactor, dst: BlendFactor) void {
        return self.vtable.setBlendFunc(self.ptr, src, dst);
    }

    pub fn setDepthTestEnabled(self: IRenderer, enabled: bool) void {
        return self.vtable.setDepthTestEnabled(self.ptr, enabled);
    }

    pub fn setDepthFunc(self: IRenderer, func: CompareFunction) void {
        return self.vtable.setDepthFunc(self.ptr, func);
    }

    pub fn setCullEnabled(self: IRenderer, enabled: bool) void {
        return self.vtable.setCullEnabled(self.ptr, enabled);
    }

    // Frame presentation
    pub fn present(self: IRenderer) void {
        return self.vtable.present(self.ptr);
    }
};
