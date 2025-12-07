// GPU Module - Main Export
// Maxwell GPU emulation and command processing

pub const memory = @import("memory/memory_manager.zig");
pub const engine = @import("engine/engine.zig");

// Tier 2 components
pub const texture_cache = @import("texture_cache.zig");
pub const command_processor = @import("command_processor.zig");
pub const framebuffer_manager = @import("framebuffer_manager.zig");
pub const vertex_buffer_manager = @import("vertex_buffer_manager.zig");
pub const index_buffer_manager = @import("index_buffer_manager.zig");
pub const render_pipeline = @import("render_pipeline.zig");

// Tier 3 components - FIFO and Frame Queue
pub const gpfifo_device = @import("gpfifo_device.zig");
pub const frame_queue = @import("frame_queue.zig");
pub const gpu_context = @import("gpu_context.zig");
pub const renderer = @import("renderer.zig");
pub const opengl_renderer_backend = @import("opengl_renderer_backend.zig");

// Re-export commonly used types
pub const MemoryManager = memory.MemoryManager;
pub const PhysicalMemory = memory.PhysicalMemory;
pub const PteKind = memory.PteKind;
pub const PAGE_SIZE = memory.PAGE_SIZE;

pub const GPFifoProcessor = engine.GPFifoProcessor;
pub const CompressedMethod = engine.CompressedMethod;
pub const ClassId = engine.ClassId;
pub const IEngine = engine.IEngine;
pub const EngineState = engine.EngineState;

// Tier 2 exports
pub const TextureCache = texture_cache.TextureCache;
pub const TextureDescriptor = texture_cache.TextureDescriptor;
pub const CommandProcessor = command_processor.CommandProcessor;
pub const PushBufferEntry = command_processor.PushBufferEntry;
pub const Command = command_processor.Command;
pub const MethodCall = command_processor.MethodCall;
pub const FramebufferManager = framebuffer_manager.FramebufferManager;
pub const RenderTargetDescriptor = framebuffer_manager.RenderTargetDescriptor;
pub const DepthStencilDescriptor = framebuffer_manager.DepthStencilDescriptor;
pub const FramebufferConfig = framebuffer_manager.FramebufferConfig;
pub const VertexBufferManager = vertex_buffer_manager.VertexBufferManager;
pub const VertexBufferDescriptor = vertex_buffer_manager.VertexBufferDescriptor;
pub const IndexBufferManager = index_buffer_manager.IndexBufferManager;
pub const IndexBufferDescriptor = index_buffer_manager.IndexBufferDescriptor;
pub const IndexFormat = index_buffer_manager.IndexFormat;
pub const RenderPipeline = render_pipeline.RenderPipeline;
pub const GraphicsBackend = render_pipeline.GraphicsBackend;
pub const MaxwellRegs = render_pipeline.MaxwellRegs;

// Tier 3 exports
pub const GPFifoDevice = gpfifo_device.GPFifoDevice;
pub const GPEntry = gpfifo_device.GPEntry;
pub const CommandBuffer = gpfifo_device.CommandBuffer;
pub const FrameQueue = frame_queue.FrameQueue;
pub const PresentationTexture = frame_queue.PresentationTexture;
pub const ImageCrop = frame_queue.ImageCrop;
pub const GpuContext = gpu_context.GpuContext;
pub const IRenderer = renderer.IRenderer;
pub const BufferHandle = renderer.BufferHandle;
pub const TextureHandle = renderer.TextureHandle;
pub const ProgramHandle = renderer.ProgramHandle;
pub const FramebufferHandle = renderer.FramebufferHandle;
pub const VertexArrayHandle = renderer.VertexArrayHandle;
pub const BufferAccess = renderer.BufferAccess;
pub const TextureFormat = renderer.TextureFormat;
pub const TextureCreateInfo = renderer.TextureCreateInfo;
pub const PrimitiveTopology = renderer.PrimitiveTopology;
pub const IndexType = renderer.IndexType;
pub const BlendFactor = renderer.BlendFactor;
pub const CompareFunction = renderer.CompareFunction;
pub const OpenGLRendererBackend = opengl_renderer_backend.OpenGLRendererBackend;
