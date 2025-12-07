// SDL2 Input Module
// Port of Ryujinx.Input.SDL2

pub const sdl2_common = @import("sdl2_common.zig");
pub const sdl2_backend = @import("sdl2_backend.zig");

pub const SDL2Backend = sdl2_backend.SDL2Backend;

test {
    @import("std").testing.refAllDecls(@This());
}
