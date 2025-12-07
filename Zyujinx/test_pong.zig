/// Test loading and running Pong.nro homebrew
const std = @import("std");
const emulator = @import("emulator");

pub fn main() !void {
    var gpa = std.heap.GeneralPurposeAllocator(.{}){};
    defer _ = gpa.deinit();
    const allocator = gpa.allocator();

    std.debug.print("\n=== Zyujinx Pong.nro Test ===\n\n", .{});

    // Initialize emulator
    std.debug.print("[1/4] Creating emulator instance...\n", .{});
    var emu = try emulator.Emulator.init(allocator);
    defer emu.deinit();

    // Configure for OpenGL rendering
    emu.config.graphics_backend = .opengl;
    emu.config.audio.enable_audio = false;
    emu.config.graphics.enable_vsync = true;

    std.debug.print("[2/4] Initializing emulator subsystems...\n", .{});
    try emu.initialize();

    // Load Pong.nro
    std.debug.print("[3/4] Loading Pong.nro...\n", .{});
    const nro_path = "zig-out/bin/Pong.nro";
    try emu.loadGame(nro_path);
    std.debug.print("  ✓ Pong.nro loaded successfully\n", .{});

    // Start emulation
    std.debug.print("[4/4] Starting emulation...\n\n", .{});
    try emu.start();

    std.debug.print("=== Emulation Running ===\n", .{});
    std.debug.print("Running Pong with frame-by-frame execution\n", .{});
    std.debug.print("Press Ctrl+C to stop\n\n", .{});

    // Run frame loop - execute the game
    var frame_count: u32 = 0;
    const max_frames: u32 = 600; // Run for ~10 seconds at 60fps

    while (frame_count < max_frames and emu.state == .running) {
        // Execute one frame
        emu.runFrame() catch |err| {
            std.debug.print("Frame execution error: {}\n", .{err});
            break;
        };

        frame_count += 1;

        // Print progress every 60 frames (1 second)
        if (frame_count % 60 == 0) {
            std.debug.print("Frame {}: Running... (CPU yielding frequently due to sync loop)\n", .{frame_count});
        }

        // Smaller delay since CPU yields quickly
        std.time.sleep(1_000_000); // ~1ms per frame (CPU is yielding anyway)
    }

    std.debug.print("\n=== Test Complete ===\n", .{});
    std.debug.print("Total frames executed: {}\n", .{frame_count});
}
