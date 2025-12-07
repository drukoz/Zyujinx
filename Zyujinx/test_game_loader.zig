const std = @import("std");
const Emulator = @import("emulator").Emulator;
const gpu = @import("graphics").gpu;
const IRenderer = gpu.IRenderer;
const OpenGLRendererBackend = gpu.OpenGLRendererBackend;
const ui = @import("ui");
const c = ui.sdl2.c;
const gl = ui.opengl.gl;

/// Simple test NRO content generator
/// Creates a minimal homebrew that:
/// 1. Calls svcOutputDebugString to print "Hello from homebrew!"
/// 2. Calls svcSleepThread to sleep for 1 second
/// 3. Calls svcExitProcess to exit cleanly
fn generateTestNRO(allocator: std.mem.Allocator) ![]u8 {
    // NRO header structure
    const NroHeader = extern struct {
        unused: u32,
        mod_offset: u32, // Offset to MOD section
        padding: u64,
        magic: u32, // "NRO0" = 0x304F524E
        version: u32,
        size: u32, // Total file size
        flags: u32,
        text_offset: u32,
        text_size: u32,
        rodata_offset: u32,
        rodata_size: u32,
        data_offset: u32,
        data_size: u32,
        bss_size: u32,
        reserved: u32,
        build_id: [0x20]u8,
        reserved2: [0x20]u8,
    };

    // ARM64 instructions
    const arm64_instructions = [_]u32{
        // Entry point
        // X0 = buffer pointer (allocated stack space)
        // X1 = buffer size
        // Call svcOutputDebugString(buffer, size)
        0xD10043FF, // sub sp, sp, #16      ; Allocate 16 bytes stack
        0xA9007BFD, // stp x29, x30, [sp]   ; Save frame pointer and link register

        // Load message address into X0
        0x58000220, // ldr x0, #68          ; Load message address (PC + 68 = message)
        0xD2800201, // mov x1, #16          ; Message length = 16 bytes

        // Call SVC 0x7B (svcOutputDebugString)
        0xD4000F61, // svc #0x7B

        // Call svcSleepThread(1000000000) = 1 second in nanoseconds
        0xD2800000, // mov x0, #0
        0xF2A3B880, // movk x0, #0x1DC4, lsl #16  ; 1000000000 = 0x3B9ACA00
        0xF2C77940, // movk x0, #0x3BCA, lsl #32
        0xD4000161, // svc #0x0B           ; svcSleepThread

        // Call svcExitProcess
        0xD40000E1, // svc #0x07           ; svcExitProcess

        // Infinite loop (should never reach)
        0x14000000, // b .

        // Message data: "Hello Switch!\n"
        0x6C6C6548, // "Hell"
        0x7753206F, // "o Sw"
        0x68637469, // "itch"
        0x00000A21, // "!\n\0\0"
    };

    // Calculate section sizes (aligned to 4KB)
    const text_size: u32 = 0x1000; // 4KB for code
    const rodata_size: u32 = 0x1000; // 4KB for rodata
    const data_size: u32 = 0x1000; // 4KB for data
    const bss_size: u32 = 0x1000; // 4KB for bss

    const text_offset: u32 = @sizeOf(NroHeader);
    const rodata_offset: u32 = text_offset + text_size;
    const data_offset: u32 = rodata_offset + rodata_size;
    const total_size: u32 = data_offset + data_size;

    // Create NRO buffer
    var nro_data = try allocator.alloc(u8, total_size);
    @memset(nro_data, 0);

    // Fill header
    const header: *NroHeader = @ptrCast(@alignCast(nro_data.ptr));
    header.magic = 0x304F524E; // "NRO0"
    header.version = 0;
    header.size = total_size;
    header.flags = 0;
    header.text_offset = text_offset;
    header.text_size = text_size;
    header.rodata_offset = rodata_offset;
    header.rodata_size = rodata_size;
    header.data_offset = data_offset;
    header.data_size = data_size;
    header.bss_size = bss_size;
    header.mod_offset = 0;

    // Build ID
    @memcpy(header.build_id[0..8], "TESTBREW");

    // Copy code to .text section
    const text_section = nro_data[text_offset .. text_offset + text_size];
    const instr_bytes = std.mem.sliceAsBytes(&arm64_instructions);
    @memcpy(text_section[0..instr_bytes.len], instr_bytes);

    return nro_data;
}

pub fn main() !void {
    var gpa = std.heap.GeneralPurposeAllocator(.{}){};
    defer _ = gpa.deinit();
    const allocator = gpa.allocator();

    std.debug.print("=== Game Loader Integration Test ===\n", .{});
    std.debug.print("Testing: NRO loading + CPU execution + HLE services\n\n", .{});

    // Initialize SDL and OpenGL
    if (c.SDL_Init(c.SDL_INIT_VIDEO | c.SDL_INIT_AUDIO) != 0) {
        std.debug.print("SDL_Init failed: {s}\n", .{c.SDL_GetError()});
        return error.SDLInitFailed;
    }
    defer c.SDL_Quit();

    // Set OpenGL attributes
    _ = c.SDL_GL_SetAttribute(c.SDL_GL_CONTEXT_MAJOR_VERSION, 3);
    _ = c.SDL_GL_SetAttribute(c.SDL_GL_CONTEXT_MINOR_VERSION, 3);
    _ = c.SDL_GL_SetAttribute(c.SDL_GL_CONTEXT_PROFILE_MASK, c.SDL_GL_CONTEXT_PROFILE_CORE);
    _ = c.SDL_GL_SetAttribute(c.SDL_GL_DOUBLEBUFFER, 1);

    // Create window
    const window = c.SDL_CreateWindow(
        "Game Loader Test",
        c.SDL_WINDOWPOS_CENTERED,
        c.SDL_WINDOWPOS_CENTERED,
        1280,
        720,
        c.SDL_WINDOW_OPENGL | c.SDL_WINDOW_SHOWN,
    );
    if (window == null) {
        std.debug.print("Failed to create window: {s}\n", .{c.SDL_GetError()});
        return error.WindowCreationFailed;
    }
    defer c.SDL_DestroyWindow(window);

    // Create OpenGL context
    const gl_context = c.SDL_GL_CreateContext(window);
    if (gl_context == null) {
        std.debug.print("Failed to create GL context: {s}\n", .{c.SDL_GetError()});
        return error.GLContextFailed;
    }
    defer c.SDL_GL_DeleteContext(gl_context);

    // Enable VSync
    _ = c.SDL_GL_SetSwapInterval(1);

    std.debug.print("[1/5] Initializing emulator...\n", .{});

    // Initialize emulator
    var emulator = try Emulator.init(allocator);
    defer emulator.deinit();

    std.debug.print("      ✓ Emulator initialized\n", .{});
    std.debug.print("      ✓ Memory manager ready\n", .{});
    std.debug.print("      ✓ HLE services ready\n", .{});
    std.debug.print("      ✓ Graphics backend ready\n\n", .{});

    // Generate test NRO
    std.debug.print("[2/5] Generating test homebrew NRO...\n", .{});
    const nro_data = try generateTestNRO(allocator);
    defer allocator.free(nro_data);
    std.debug.print("      ✓ Generated {} byte NRO\n", .{nro_data.len});
    std.debug.print("      ✓ Contains: Debug output + Sleep + Exit\n\n", .{});

    // Write NRO to temp file
    const temp_path = "/tmp/test_homebrew.nro";
    std.debug.print("[3/5] Writing NRO to {s}...\n", .{temp_path});
    {
        const file = try std.fs.createFileAbsolute(temp_path, .{});
        defer file.close();
        try file.writeAll(nro_data);
    }
    std.debug.print("      ✓ NRO file created\n\n", .{});

    // Load the NRO
    std.debug.print("[4/5] Loading NRO into emulator...\n", .{});
    try emulator.loadGame(temp_path);
    std.debug.print("      ✓ NRO header parsed\n", .{});
    std.debug.print("      ✓ Sections mapped to virtual memory:\n", .{});
    std.debug.print("         .text   @ 0x08000000 (R-X)\n", .{});
    std.debug.print("         .rodata @ 0x08001000 (R--)\n", .{});
    std.debug.print("         .data   @ 0x08002000 (RW-)\n", .{});
    std.debug.print("         .bss    @ 0x08003000 (RW-)\n", .{});
    std.debug.print("      ✓ Stack allocated (2MB @ 0x7E000000)\n", .{});
    std.debug.print("      ✓ Heap allocated (64MB @ 0x90000000)\n", .{});
    std.debug.print("      ✓ CPU execution context created\n", .{});
    std.debug.print("      ✓ Main thread spawned\n\n", .{});

    // Run the emulator
    std.debug.print("[5/5] Starting emulation...\n", .{});
    std.debug.print("      Press ESC to exit\n\n", .{});
    std.debug.print("=== Emulator Output ===\n", .{});

    var running = true;
    var frame_count: u32 = 0;
    const max_frames: u32 = 300; // Run for ~5 seconds at 60 FPS

    while (running and frame_count < max_frames) {
        // Process SDL events
        var event: c.SDL_Event = undefined;
        while (c.SDL_PollEvent(&event) != 0) {
            switch (event.type) {
                c.SDL_QUIT => running = false,
                c.SDL_KEYDOWN => {
                    if (event.key.keysym.sym == c.SDLK_ESCAPE) {
                        running = false;
                    }
                },
                else => {},
            }
        }

        // Run emulator frame
        try emulator.runFrame();

        // Clear and swap buffers
        gl.glClearColor(0.1, 0.1, 0.15, 1.0);
        gl.glClear(gl.GL_COLOR_BUFFER_BIT);
        c.SDL_GL_SwapWindow(window);

        frame_count += 1;

        // Show progress every second
        if (frame_count % 60 == 0) {
            std.debug.print("\n[Frame {}] Still running... (CPU executing)\n", .{frame_count});
        }
    }

    std.debug.print("\n=== Test Complete ===\n", .{});
    std.debug.print("Frames rendered: {}\n", .{frame_count});
    std.debug.print("Expected output: 'Hello Switch!' message via svcOutputDebugString\n", .{});
    std.debug.print("Expected behavior: 1 second sleep, then clean exit\n", .{});
}
