/// OpenGL bindings using zig translate-c
/// Wrapper around auto-generated OpenGL bindings from SDL_opengl.h

// Import the translated OpenGL bindings
pub const gl = @import("opengl_translated.zig");

// Re-export common types for convenience
pub const GLuint = gl.GLuint;
pub const GLint = gl.GLint;
pub const GLenum = gl.GLenum;
pub const GLsizei = gl.GLsizei;
pub const GLboolean = gl.GLboolean;
pub const GLchar = gl.GLchar;
