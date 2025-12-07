// Demo: GPU Context with FIFO Processing
// Shows integrated command queue and frame presentation

const std = @import("std");
const gpu = @import("graphics").gpu;
const ui = @import("ui");
const graphics = @import("graphics");

const Allocator = std.mem.Allocator;

const GpuContext = gpu.GpuContext;
const PresentationTexture = gpu.PresentationTexture;
const ImageCrop = gpu.ImageCrop;
const SDL2Backend = graphics.SDL2Backend;

pub fn main() !void {
    var gpa = std.heap.GeneralPurposeAllocator(.{}){};
    defer _ = gpa.deinit();
    const allocator = gpa.allocator();

    std.debug.print("=== Zyujinx GPU Context Demo ===\n\n", .{});

    // Initialize SDL2 backend for rendering
    std.debug.print("[1/5] Initializing SDL2 + OpenGL...\n", .{});
    var sdl_backend = try SDL2Backend.init(
        allocator,
        "Zyujinx - GPU Context Demo",
        1280,
        720,
    );
    defer sdl_backend.deinit();
    std.debug.print("  ✓ Window created\n", .{});

    // Create mock GPU memory
    std.debug.print("\n[2/5] Setting up GPU memory...\n", .{});
    const gpu_memory_size = 64 * 1024 * 1024; // 64MB
    const gpu_memory = try allocator.alloc(u8, gpu_memory_size);
    defer allocator.free(gpu_memory);
    @memset(gpu_memory, 0);

    // Fill with test pattern
    for (0..1024) |i| {
        const offset = i * 4;
        if (offset + 4 <= gpu_memory.len) {
            std.mem.writeInt(u32, gpu_memory[offset..][0..4], @intCast(i), .little);
        }
    }
    std.debug.print("  ✓ GPU memory: {} MB\n", .{gpu_memory_size / 1024 / 1024});

    // Create memory read function
    const MemoryContext = struct {
        memory: []const u8,
        allocator: Allocator,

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

    // Initialize GPU context
    std.debug.print("\n[3/5] Initializing GPU context...\n", .{});

    // Create GPU context with bound read function
    const readFn = struct {
        var context: *const MemoryContext = undefined;

        fn read(address: u64, size: usize) ![]const u8 {
            return context.readMemory(address, size);
        }
    };
    readFn.context = &mem_ctx;

    var gpu_ctx = try GpuContext.init(allocator, &readFn.read);
    defer gpu_ctx.deinit();

    std.debug.print("  ✓ GPFIFO device ready\n", .{});
    std.debug.print("  ✓ Frame queue initialized\n", .{});
    std.debug.print("  ✓ Command processor ready\n", .{});

    // Push some test GPFIFO entries
    std.debug.print("\n[4/5] Pushing test GPFIFO entries...\n", .{});

    // Create test GPFIFO entries
    const test_entries = [_]u64{
        // Entry 1: Address 0x1000, length 16 words
        (@as(u64, 0x1000 >> 2)) | (@as(u64, 16) << 40),
        // Entry 2: Address 0x2000, length 32 words
        (@as(u64, 0x2000 >> 2)) | (@as(u64, 32) << 40),
    };

    var dummy_processor: usize = 0;
    try gpu_ctx.pushGpfifoEntries(@ptrCast(&dummy_processor), &test_entries);
    std.debug.print("  ✓ Pushed {} GPFIFO entries\n", .{test_entries.len});

    // Enqueue a test frame
    std.debug.print("\n[5/5] Enqueueing test frame...\n", .{});

    const test_frame = PresentationTexture{
        .address = 0x10000,
        .width = 1280,
        .height = 720,
        .stride = 1280 * 4,
        .format = 0, // RGBA8
        .crop = ImageCrop.default(),
        .data = null,
        .user_data = null,
    };

    try gpu_ctx.enqueueFrame(test_frame);
    std.debug.print("  ✓ Frame enqueued\n", .{});

    // Run the GPU processing loop
    std.debug.print("\n=== Running GPU Loop ===\n", .{});
    std.debug.print("Processing commands and rendering...\n", .{});

    var frame_count: u32 = 0;
    const max_frames = 180; // 3 seconds at 60fps

    while (frame_count < max_frames and sdl_backend.pollEvents()) {
        // Wait for FIFO commands (with timeout)
        if (gpu_ctx.waitFifo()) {
            // Process GPU commands
            gpu_ctx.processFrame() catch |err| {
                std.debug.print("Error processing frame: {}\n", .{err});
            };
        }

        // Try to present frames
        while (gpu_ctx.consumeFrameAvailable()) {
            const PresentFunction = struct {
                fn present(texture: PresentationTexture) !void {
                    // In a real implementation, this would:
                    // 1. Read texture data from GPU memory at texture.address
                    // 2. Upload to OpenGL texture
                    // 3. Render to screen with crop settings
                    _ = texture;
                }
            };

            _ = try gpu_ctx.presentFrame(&PresentFunction.present);
        }

        // Render test triangle (to show something on screen)
        const backend = sdl_backend.getBackend();
        backend.vtable.clearColor(@ptrCast(sdl_backend), 0.1, 0.1, 0.2, 1.0);

        sdl_backend.present();
        frame_count += 1;

        if (frame_count % 60 == 0) {
            const stats = gpu_ctx.getStats();
            std.debug.print("Frame {}: FIFO waits={}, Buffers processed={}, Queue depth={}\n", .{
                frame_count,
                stats.fifo_waits,
                stats.gpfifo_stats.buffers_processed,
                stats.frame_queue_stats.queue_depth,
            });
        }

        std.time.sleep(16_666_666); // ~60 FPS
    }

    // Print final statistics
    const final_stats = gpu_ctx.getStats();
    std.debug.print("\n=== Final Statistics ===\n", .{});
    std.debug.print("Frames rendered: {}\n", .{frame_count});
    std.debug.print("FIFO waits: {}\n", .{final_stats.fifo_waits});
    std.debug.print("Command buffers processed: {}\n", .{final_stats.gpfifo_stats.buffers_processed});
    std.debug.print("Frames enqueued: {}\n", .{final_stats.frame_queue_stats.frames_enqueued});
    std.debug.print("Frames presented: {}\n", .{final_stats.frame_queue_stats.frames_presented});
    std.debug.print("Commands processed: {}\n", .{final_stats.command_processor_stats.commands_processed});
    std.debug.print("Methods called: {}\n", .{final_stats.command_processor_stats.methods_called});

    std.debug.print("\n✅ GPU Context Demo Complete!\n", .{});
}
