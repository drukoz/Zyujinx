// Tier 4 Demo - Real Graphics with SDL2 + OpenGL
// Demonstrates actual rendering to a window

const std = @import("std");
const graphics = @import("graphics");
const ui = @import("ui");
const SDL2Backend = graphics.SDL2Backend;
const gl = ui.opengl.gl;

// OpenGL constants from translated bindings
const GL_TRIANGLES = gl.GL_TRIANGLES;

pub fn main() !void {
    var gpa = std.heap.GeneralPurposeAllocator(.{}){};
    defer _ = gpa.deinit();
    const allocator = gpa.allocator();

    std.debug.print("=== Zyujinx Tier 4: Real Graphics Demo ===\n\n", .{});

    // Initialize SDL2 + OpenGL backend
    std.debug.print("[1/4] Initializing SDL2 + OpenGL...\n", .{});
    var sdl_backend = try SDL2Backend.init(
        allocator,
        "Zyujinx - Nintendo Switch Emulator",
        1280,
        720,
    );
    defer sdl_backend.deinit();

    const backend = sdl_backend.getBackend();
    std.debug.print("  ✓ Window created: 1280x720\n", .{});
    std.debug.print("  ✓ OpenGL 3.3 context ready\n", .{});

    // Initialize render pipeline
    std.debug.print("\n[2/4] Creating GPU render pipeline...\n", .{});
    const gpu_memory = try allocator.alloc(u8, 4 * 1024 * 1024 * 1024);
    defer allocator.free(gpu_memory);
    @memset(gpu_memory, 0);

    var pipeline = try graphics.RenderPipeline.init(
        allocator,
        backend,
        @ptrCast(sdl_backend),
        gpu_memory,
    );
    defer pipeline.deinit();
    std.debug.print("  ✓ Command processor ready\n", .{});
    std.debug.print("  ✓ Texture cache initialized\n", .{});
    std.debug.print("  ✓ Shader executor ready\n", .{});

    // Create test shaders and geometry
    std.debug.print("\n[3/4] Compiling shaders...\n", .{});
    const vs = backend.vtable.createShader(
        @ptrCast(sdl_backend),
        .Vertex,
        graphics.sdl2_backend.default_vertex_shader,
    );
    const fs = backend.vtable.createShader(
        @ptrCast(sdl_backend),
        .Fragment,
        graphics.sdl2_backend.default_fragment_shader,
    );
    const program = backend.vtable.linkProgram(@ptrCast(sdl_backend), vs, fs);
    std.debug.print("  ✓ Vertex shader compiled\n", .{});
    std.debug.print("  ✓ Fragment shader compiled\n", .{});
    std.debug.print("  ✓ Program linked\n", .{});

    // Create test geometry
    const vbo = try graphics.sdl2_backend.createTestVertexBuffer();
    const vao = try graphics.sdl2_backend.createTestVAO(vbo);
    std.debug.print("  ✓ Test triangle created\n", .{});

    // Main render loop
    std.debug.print("\n[4/4] Starting render loop...\n", .{});
    std.debug.print("Press ESC to exit\n\n", .{});

    var frame_count: u64 = 0;
    const start_time = std.time.milliTimestamp();

    while (sdl_backend.pollEvents()) {
        // Begin frame
        pipeline.beginFrame();

        // Use our shader program
        backend.vtable.useProgram(@ptrCast(sdl_backend), program);

        // Bind geometry
        graphics.sdl2_backend.bindVertexArray(vao);

        // Draw triangle
        backend.vtable.drawArrays(@ptrCast(sdl_backend), GL_TRIANGLES, 0, 3);

        // Track this draw call in the GPU pipeline
        pipeline.trackDrawCall(1); // 1 triangle

        sdl_backend.present();

        frame_count += 1;

        // Print stats every second
        const current_time = std.time.milliTimestamp();
        if (frame_count % 60 == 0) {
            const elapsed = current_time - start_time;
            const fps = @as(f64, @floatFromInt(frame_count * 1000)) / @as(f64, @floatFromInt(elapsed));
            std.debug.print("Frame {}: {d:.1} FPS\n", .{ frame_count, fps });
        }

        // Cap at 60 FPS
        std.time.sleep(16_666_666); // ~16.67ms
    }

    // Final statistics
    const total_time = std.time.milliTimestamp() - start_time;
    const avg_fps = @as(f64, @floatFromInt(frame_count * 1000)) / @as(f64, @floatFromInt(total_time));

    const stats = pipeline.getStats();
    std.debug.print("\n=== Final Statistics ===\n", .{});
    std.debug.print("Frames Rendered: {}\n", .{frame_count});
    std.debug.print("Average FPS: {d:.2}\n", .{avg_fps});
    std.debug.print("Draw Calls: {}\n", .{stats.draw_calls});
    std.debug.print("SDL2 Draw Calls: {}\n", .{sdl_backend.draw_calls});
    std.debug.print("State Changes: {}\n", .{sdl_backend.state_changes});

    std.debug.print("\n✅ Tier 4 Graphics Demo Complete!\n", .{});
}
