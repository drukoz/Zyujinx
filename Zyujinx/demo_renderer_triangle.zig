// Demo: Renderer Backend with Triangle
// Tests the complete rendering pipeline: GPU Context → IRenderer → OpenGL
// Shows a simple triangle using the emulated GPU command stream

const std = @import("std");
const gpu = @import("graphics").gpu;
const ui = @import("ui");
const graphics = @import("graphics");

const GpuContext = gpu.GpuContext;
const IRenderer = gpu.IRenderer;

// OpenGL 3.0+ functions not in translated bindings
extern fn glVertexAttribPointer(index: c_uint, size: c_int, type_: c_uint, normalized: u8, stride: c_int, pointer: ?*const anyopaque) void;
extern fn glEnableVertexAttribArray(index: c_uint) void;
const OpenGLRendererBackend = gpu.OpenGLRendererBackend;
const PrimitiveTopology = gpu.PrimitiveTopology;
const SDL2Backend = graphics.SDL2Backend;

pub fn main() !void {
    var gpa = std.heap.GeneralPurposeAllocator(.{}){};
    defer _ = gpa.deinit();
    const allocator = gpa.allocator();

    std.debug.print("=== Zyujinx Renderer Triangle Demo ===\n\n", .{});

    // Initialize SDL2 backend for window
    std.debug.print("[1/6] Initializing SDL2 + OpenGL...\n", .{});
    var sdl_backend = try SDL2Backend.init(
        allocator,
        "Zyujinx - Triangle Renderer Demo",
        1280,
        720,
    );
    defer sdl_backend.deinit();
    std.debug.print("  ✓ Window created\n", .{});

    // Create OpenGL renderer backend
    std.debug.print("\n[2/6] Initializing OpenGL renderer...\n", .{});
    var renderer_backend = try OpenGLRendererBackend.init(allocator);
    const renderer = renderer_backend.asRenderer();
    std.debug.print("  ✓ Renderer initialized\n", .{});

    // Create mock GPU memory
    std.debug.print("\n[3/6] Setting up GPU memory...\n", .{});
    const gpu_memory_size = 64 * 1024 * 1024; // 64MB
    const gpu_memory = try allocator.alloc(u8, gpu_memory_size);
    defer allocator.free(gpu_memory);
    @memset(gpu_memory, 0);
    std.debug.print("  ✓ GPU memory: {} MB\n", .{gpu_memory_size / 1024 / 1024});

    // Create memory read function
    const MemoryContext = struct {
        memory: []const u8,
        allocator: std.mem.Allocator,

        fn readMemory(self: *const @This(), address: u64, size: usize) ![]const u8 {
            if (address + size > self.memory.len) {
                return error.OutOfBounds;
            }
            const data = try self.allocator.alloc(u8, size);
            @memcpy(data, self.memory[address..][0..size]);
            return data;
        }
    };

    const mem_ctx = MemoryContext{
        .memory = gpu_memory,
        .allocator = allocator,
    };

    // Create GPU context
    std.debug.print("\n[4/6] Initializing GPU context...\n", .{});
    const readFn = struct {
        var context: *const MemoryContext = undefined;

        fn read(address: u64, size: usize) ![]const u8 {
            return context.readMemory(address, size);
        }
    };
    readFn.context = &mem_ctx;

    var gpu_ctx = try GpuContext.init(allocator, &readFn.read);
    defer gpu_ctx.deinit();

    // Connect renderer to GPU context
    try gpu_ctx.setRenderer(renderer);
    std.debug.print("  ✓ GPU context ready\n", .{});
    std.debug.print("  ✓ Renderer connected\n", .{});

    // Create vertex buffer with triangle data
    std.debug.print("\n[5/6] Creating triangle geometry...\n", .{});

    // Simple triangle vertices (x, y, z)
    const vertices = [_]f32{
        0.0, 0.5, 0.0, // Top
        -0.5, -0.5, 0.0, // Bottom left
        0.5, -0.5, 0.0, // Bottom right
    };

    const vertex_buffer = try renderer.createBuffer(
        @sizeOf(@TypeOf(vertices)),
        .Default,
    );
    defer renderer.deleteBuffer(vertex_buffer);

    try renderer.setBufferData(
        vertex_buffer,
        0,
        std.mem.sliceAsBytes(&vertices),
    );
    std.debug.print("  ✓ Vertex buffer created\n", .{});

    // Create simple shaders
    const vertex_shader =
        \\#version 330 core
        \\layout(location = 0) in vec3 position;
        \\void main() {
        \\    gl_Position = vec4(position, 1.0);
        \\}
    ;

    const fragment_shader =
        \\#version 330 core
        \\out vec4 fragColor;
        \\void main() {
        \\    fragColor = vec4(0.0, 1.0, 0.0, 1.0); // Green
        \\}
    ;

    const shader_program = try renderer.createProgram(vertex_shader, fragment_shader);
    defer renderer.deleteProgram(shader_program);
    std.debug.print("  ✓ Shaders compiled\n", .{});

    // Create vertex array and configure attributes
    const vao = try renderer.createVertexArray();
    defer renderer.deleteVertexArray(vao);
    renderer.bindVertexArray(vao);

    // Set up vertex attributes
    // The renderer backend bound the GL buffer when we called setBufferData
    // Now we need to configure the vertex attribute pointers
    const gl = graphics.gl;

    // Re-bind the vertex buffer to ensure it's active for glVertexAttribPointer
    try renderer.setBufferData(vertex_buffer, 0, std.mem.sliceAsBytes(&vertices));

    // Configure vertex attribute 0 (position)
    glVertexAttribPointer(
        0, // attribute location
        3, // number of components (x, y, z)
        gl.GL_FLOAT, // type
        gl.GL_FALSE, // normalized
        @sizeOf(f32) * 3, // stride
        null, // offset
    );
    glEnableVertexAttribArray(0);

    std.debug.print("  ✓ Vertex array created\n", .{});

    // Main render loop
    std.debug.print("\n[6/6] Starting render loop...\n", .{});
    std.debug.print("  Press ESC or close window to exit\n\n", .{});

    var frame_count: u32 = 0;
    var running = true;

    while (running) {
        // Process SDL events
        var event: ui.sdl2.c.SDL_Event = undefined;
        while (ui.sdl2.c.SDL_PollEvent(&event) != 0) {
            if (event.type == ui.sdl2.c.SDL_QUIT) {
                running = false;
            } else if (event.type == ui.sdl2.c.SDL_KEYDOWN) {
                if (event.key.keysym.sym == ui.sdl2.c.SDLK_ESCAPE) {
                    running = false;
                }
            }
        }

        // Clear screen
        renderer.clear(0.1, 0.1, 0.1, 1.0);

        // Setup rendering state
        renderer.useProgram(shader_program);
        renderer.bindVertexArray(vao);

        // Draw triangle
        renderer.drawArrays(.Triangles, 0, 3);

        // Present frame
        ui.sdl2.c.SDL_GL_SwapWindow(sdl_backend.window);

        frame_count += 1;
        if (frame_count % 60 == 0) {
            std.debug.print("  Frame {}: Triangle rendering\n", .{frame_count});
        }

        // Limit to ~60 FPS
        std.time.sleep(16_666_666); // ~16.67ms
    }

    std.debug.print("\n=== Demo Statistics ===\n", .{});
    std.debug.print("Total frames: {}\n", .{frame_count});
    const stats = gpu_ctx.getStats();
    std.debug.print("GPU stats:\n", .{});
    std.debug.print("  Frames processed: {}\n", .{stats.frames_processed});
    std.debug.print("  FIFO waits: {}\n", .{stats.fifo_waits});

    std.debug.print("\n✅ Renderer Demo Complete!\n", .{});

    // Clean up renderer through IRenderer interface
    renderer.deinit();
}
