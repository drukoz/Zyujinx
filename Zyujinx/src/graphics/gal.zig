// Graphics Abstraction Layer (GAL)
// API-neutral graphics interface for Vulkan, OpenGL, etc.

pub const types = @import("types.zig");
pub const interfaces = @import("interfaces.zig");

// Re-export core types
pub const Format = types.Format;
pub const Target = types.Target;
pub const BufferHandle = types.BufferHandle;
pub const BufferRange = types.BufferRange;
pub const BufferAccess = types.BufferAccess;
pub const PrimitiveTopology = types.PrimitiveTopology;
pub const IndexType = types.IndexType;
pub const CompareOp = types.CompareOp;
pub const BlendFactor = types.BlendFactor;
pub const BlendOp = types.BlendOp;
pub const StencilOp = types.StencilOp;
pub const Face = types.Face;
pub const FrontFace = types.FrontFace;
pub const PolygonMode = types.PolygonMode;
pub const LogicalOp = types.LogicalOp;
pub const SwizzleComponent = types.SwizzleComponent;
pub const DepthStencilMode = types.DepthStencilMode;
pub const CounterType = types.CounterType;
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
pub const TextureCreateInfo = types.TextureCreateInfo;
pub const BufferAssignment = types.BufferAssignment;

// Re-export interfaces
pub const Capabilities = interfaces.Capabilities;
pub const HardwareInfo = interfaces.HardwareInfo;
pub const ShaderSource = interfaces.ShaderSource;
pub const ShaderInfo = interfaces.ShaderInfo;
pub const ProgramLinkStatus = interfaces.ProgramLinkStatus;
pub const SamplerCreateInfo = interfaces.SamplerCreateInfo;
pub const AdvancedBlendDescriptor = interfaces.AdvancedBlendDescriptor;
pub const PolygonModeMask = interfaces.PolygonModeMask;
pub const DepthMode = interfaces.DepthMode;
pub const ITexture = interfaces.ITexture;
pub const IProgram = interfaces.IProgram;
pub const ISampler = interfaces.ISampler;
pub const IImageArray = interfaces.IImageArray;
pub const ITextureArray = interfaces.ITextureArray;
pub const ICounterEvent = interfaces.ICounterEvent;
pub const IPipeline = interfaces.IPipeline;
pub const IWindow = interfaces.IWindow;
pub const IRenderer = interfaces.IRenderer;

test {
    @import("std").testing.refAllDecls(@This());
}
