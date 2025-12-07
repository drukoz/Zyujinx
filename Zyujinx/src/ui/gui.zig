/// GUI module - contains SDL2-dependent code
/// Only import this when building GUI components
const std = @import("std");

pub const sdl2 = @import("sdl2.zig");
pub const imgui = @import("imgui.zig");
pub const window = @import("window.zig");
