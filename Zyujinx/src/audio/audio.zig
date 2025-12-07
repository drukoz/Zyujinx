//! Audio emulation module
//! Contains audio renderer, effects, and backend implementations

const std = @import("std");

// Re-export common audio types
pub const common = @import("renderer/common.zig");

// Audio manager
pub const AudioManager = @import("audio_manager.zig").AudioManager;

// Input/Output
pub const AudioInputManager = @import("input.zig").AudioInputManager;
pub const AudioOutputManager = @import("output.zig").AudioOutputManager;

// DSP
pub const dsp = @import("dsp.zig");

// Renderer
pub const renderer = @import("renderer.zig");

test "audio module" {
    try std.testing.expect(true);
}

test {
    // Include tests from submodules
    std.testing.refAllDecls(@This());
}
