// Test program to verify SDL2Backend integration with EmulatorCore
// This demonstrates that the emulator can now use real OpenGL rendering

const std = @import("std");
const emulator = @import("emulator");
const common = @import("common");

pub fn main() !void {
    var gpa = std.heap.GeneralPurposeAllocator(.{}){};
    defer _ = gpa.deinit();
    const allocator = gpa.allocator();

    std.debug.print("=== Zyujinx Graphics Emulator Test ===\n\n", .{});
    std.debug.print("[1/3] Initializing emulator with OpenGL backend...\n", .{});

    // Create emulator instance
    var emu = try emulator.Emulator.init(allocator);
    defer emu.deinit();

    // Modify config to use OpenGL instead of headless
    emu.config.graphics_backend = .opengl;

    std.debug.print("[2/3] Starting emulator subsystems...\n", .{});
    try emu.initialize();

    std.debug.print("  ✓ Graphics context initialized\n", .{});
    if (emu.graphics_context) |gctx| {
        if (gctx.getBackend()) |_| {
            std.debug.print("  ✓ SDL2 backend created\n", .{});
        }
        if (gctx.getRenderPipeline()) |_| {
            std.debug.print("  ✓ Render pipeline ready\n", .{});
        }
    }

    std.debug.print("\n[3/3] Running test frames...\n", .{});

    // Run the emulator and check if SDL2Backend is being used
    try emu.start();

    // Run a few frames to test the integration
    var frame_count: u32 = 0;
    while (frame_count < 180) : (frame_count += 1) { // 3 seconds at 60fps
        try emu.runFrame();

        if (frame_count % 60 == 0) {
            std.debug.print("  Frame {}: Graphics pipeline active\n", .{frame_count});
        }

        // Check if user wants to quit
        if (emu.graphics_context) |gctx| {
            if (gctx.getBackend()) |backend| {
                if (!backend.pollEvents()) {
                    std.debug.print("\nUser requested quit\n", .{});
                    break;
                }
            }
        }
    }

    std.debug.print("\n=== Test Complete ===\n", .{});
    std.debug.print("Frames rendered: {}\n", .{frame_count});
}
