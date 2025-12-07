//! Graphics emulation module
//! Contains GPU emulation, shader translation, and backend implementations

const std = @import("std");
const ui = @import("ui");

// Re-export OpenGL bindings from ui module for graphics subsystem
pub const gl = ui.opengl.gl;

// GPU emulation
pub const gpu = @import("gpu/gpu.zig");

// Shader translation and execution
pub const shader = @import("shader/shader.zig");
pub const shader_executor = @import("shader_executor.zig");
pub const opengl_backend = @import("opengl_backend.zig");
pub const sdl2_backend = @import("sdl2_backend.zig");

// Texture support
pub const texture = struct {
    pub const format = @import("texture/format.zig");
    pub const swizzle = @import("texture/swizzle.zig");
    pub const compression = @import("texture/compression.zig");
    pub const mipmap = @import("texture/mipmap.zig");
    pub const decoder = @import("texture/decoder.zig");
};

// Display management
pub const display_manager = @import("display_manager.zig");

// Re-export commonly used types
pub const MemoryManager = gpu.MemoryManager;
pub const GPFifoProcessor = gpu.GPFifoProcessor;
pub const Instruction = shader.Instruction;
pub const ShaderStage = shader.ShaderStage;
pub const ShaderExecutor = shader_executor.ShaderExecutor;
pub const OpenGLBackend = opengl_backend.OpenGLBackend;
pub const SDL2Backend = sdl2_backend.SDL2Backend;
pub const RenderPipeline = gpu.RenderPipeline;
pub const GraphicsBackend = gpu.GraphicsBackend;
pub const DisplayManager = display_manager.DisplayManager;
pub const Framebuffer = display_manager.Framebuffer;
pub const PixelFormat = texture.format.PixelFormat;

test "graphics module" {
    _ = gpu;
    _ = shader;
    try std.testing.expect(true);
}
