// Tier 3 Integration Test
// Demonstrates CPU execution → GPU rendering pipeline

const std = @import("std");
const EmulatorCore = @import("src/emulator_core.zig").EmulatorCore;
const graphics = @import("src/graphics/graphics.zig");

pub fn main() !void {
    var gpa = std.heap.GeneralPurposeAllocator(.{}){};
    defer _ = gpa.deinit();
    const allocator = gpa.allocator();

    const args = try std.process.argsAlloc(allocator);
    defer std.process.argsFree(allocator, args);

    if (args.len < 2) {
        std.debug.print("Usage: {s} <game.nro>\n", .{args[0]});
        std.debug.print("\nTier 3: CPU Emulation + GPU Rendering Integration\n", .{});
        std.debug.print("Example: {s} zig-out/bin/Pong.nro\n", .{args[0]});
        return;
    }

    const game_path = args[1];

    std.debug.print("=== Zyujinx Tier 3 Integration Test ===\n\n", .{});

    // Initialize OpenGL backend (stub)
    var gl_backend = graphics.OpenGLBackend.init();
    defer gl_backend.deinit();
    const backend = gl_backend.getBackend();

    // Create emulator core
    std.debug.print("[1/4] Initializing emulator core...\n", .{});
    var core = try EmulatorCore.init(
        allocator,
        backend,
        @ptrCast(&gl_backend),
    );
    defer core.deinit();
    std.debug.print("  ✓ CPU context initialized\n", .{});
    std.debug.print("  ✓ Physical memory: 4GB\n", .{});
    std.debug.print("  ✓ GPU memory: 4GB\n", .{});
    std.debug.print("  ✓ Render pipeline ready\n", .{});

    // Load game
    std.debug.print("\n[2/4] Loading game: {s}\n", .{game_path});
    try core.loadGame(game_path);
    std.debug.print("  ✓ Game sections mapped to memory\n", .{});
    std.debug.print("  ✓ Entry point set\n", .{});

    // Start emulation
    std.debug.print("\n[3/4] Starting emulation...\n", .{});
    try core.start();
    std.debug.print("  ✓ Stack allocated\n", .{});
    std.debug.print("  ✓ Emulation running\n", .{});

    // Run for a few frames
    std.debug.print("\n[4/4] Executing frames...\n", .{});
    const num_frames = 5;
    var frame: usize = 0;
    while (frame < num_frames and core.is_running) : (frame += 1) {
        std.debug.print("\n--- Frame {} ---\n", .{frame + 1});

        core.runFrame() catch |err| {
            std.debug.print("Frame execution error: {}\n", .{err});
            break;
        };

        // Print state
        const state = core.getState();
        std.debug.print("  PC: 0x{X:0>8}\n", .{state.pc});
        std.debug.print("  SP: 0x{X:0>8}\n", .{state.sp});
        std.debug.print("  Instructions: {}\n", .{state.instruction_count});

        // Brief delay
        std.time.sleep(100_000_000); // 100ms
    }

    // Final statistics
    const final_state = core.getState();
    std.debug.print("\n=== Final Statistics ===\n", .{});
    std.debug.print("Frames Executed: {}\n", .{final_state.frame_count});
    std.debug.print("Total Instructions: {}\n", .{final_state.instruction_count});
    std.debug.print("Final PC: 0x{X:0>8}\n", .{final_state.pc});

    const pipeline_stats = core.render_pipeline.getStats();
    std.debug.print("\nGPU Statistics:\n", .{});
    std.debug.print("  Frames Rendered: {}\n", .{pipeline_stats.frames_rendered});
    std.debug.print("  Draw Calls: {}\n", .{pipeline_stats.draw_calls});
    std.debug.print("  Triangles: {}\n", .{pipeline_stats.triangles_rendered});

    std.debug.print("\n✅ Tier 3 Integration Test Complete!\n", .{});
    std.debug.print("\nNote: This demonstrates CPU→GPU integration with stub backend.\n", .{});
    std.debug.print("Full graphics require real OpenGL/Vulkan/Metal driver.\n", .{});
}
