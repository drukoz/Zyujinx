// GPU Context
// Main GPU emulation context integrating FIFO, frame queue, and command processing
// Based on Ryujinx's GpuContext.cs

const std = @import("std");
const Allocator = std.mem.Allocator;
const GPFifoDevice = @import("gpfifo_device.zig").GPFifoDevice;
const FrameQueue = @import("frame_queue.zig").FrameQueue;
const PresentationTexture = @import("frame_queue.zig").PresentationTexture;
const CommandProcessor = @import("command_processor.zig").CommandProcessor;
const IRenderer = @import("renderer.zig").IRenderer;
const PrimitiveTopology = @import("renderer.zig").PrimitiveTopology;
const IndexType = @import("renderer.zig").IndexType;
const Maxwell3D = @import("engine/maxwell3d.zig").Maxwell3D;
const Maxwell3DState = @import("engine/maxwell3d.zig").Maxwell3DState;
const M3DPrimitiveTopology = @import("engine/maxwell3d.zig").PrimitiveTopology;

/// Context for draw callbacks
var draw_context: ?struct {
    renderer: IRenderer,
} = null;

/// GPU emulation context
pub const GpuContext = struct {
    const Self = @This();

    allocator: Allocator,

    /// GPFIFO device for command queue management
    gpfifo: *GPFifoDevice,

    /// Frame queue for presentation
    frame_queue: *FrameQueue,

    /// Command processor
    command_processor: CommandProcessor,

    /// GPU memory read function
    read_memory_fn: *const fn (address: u64, size: usize) anyerror![]const u8,

    /// Graphics renderer backend
    renderer: ?IRenderer,

    /// Maxwell 3D engine
    maxwell3d: ?*Maxwell3D,

    /// GPU thread handle (optional)
    gpu_thread: ?std.Thread,

    /// Running flag
    running: std.atomic.Value(bool),

    /// Sequence number for synchronization
    sequence_number: std.atomic.Value(u32),

    /// Sync number for host synchronization points
    sync_number: std.atomic.Value(u64),

    /// Statistics
    frames_processed: u64,
    fifo_waits: u64, // Last field - must have comma in Zig

    // Methods
    pub fn init(
        allocator: Allocator,
        read_memory_fn: *const fn (address: u64, size: usize) anyerror![]const u8,
    ) !*Self {
        const self = try allocator.create(Self);
        errdefer allocator.destroy(self);

        const gpfifo = try GPFifoDevice.init(allocator);
        errdefer gpfifo.deinit();

        const frame_queue = try FrameQueue.init(allocator);
        errdefer frame_queue.deinit();

        self.* = .{
            .allocator = allocator,
            .gpfifo = gpfifo,
            .frame_queue = frame_queue,
            .command_processor = CommandProcessor.init(allocator),
            .read_memory_fn = read_memory_fn,
            .renderer = null,
            .maxwell3d = null,
            .gpu_thread = null,
            .running = std.atomic.Value(bool).init(false),
            .sequence_number = std.atomic.Value(u32).init(0),
            .sync_number = std.atomic.Value(u64).init(0),
            .frames_processed = 0,
            .fifo_waits = 0,
        };

        return self;
    }

    /// Set the renderer backend
    pub fn setRenderer(self: *Self, renderer: IRenderer) !void {
        self.renderer = renderer;

        // Set global draw context for callbacks
        draw_context = .{ .renderer = renderer };

        // Create Maxwell3D engine if not already created
        if (self.maxwell3d == null) {
            const maxwell = try Maxwell3D.init(self.allocator);
            self.maxwell3d = maxwell;

            // Set up draw callback to use renderer
            maxwell.execute_draw_fn = executeDrawCallback;
        }
    }

    /// Convert Maxwell3D topology to renderer topology
    fn convertTopology(m3d_topo: M3DPrimitiveTopology) PrimitiveTopology {
        return switch (m3d_topo) {
            .Points => .Points,
            .Lines => .Lines,
            .LineLoop => .LineStrip, // Convert line loop to line strip
            .LineStrip => .LineStrip,
            .Triangles => .Triangles,
            .TriangleStrip => .TriangleStrip,
            .TriangleFan => .TriangleFan,
            .Quads => .Triangles, // Convert quads to triangles
            .QuadStrip => .TriangleStrip,
            .Polygon => .TriangleFan,
            else => .Triangles,
        };
    }

    /// Callback for Maxwell3D to execute draw commands through renderer
    fn executeDrawCallback(
        state: *const Maxwell3DState,
        topology: M3DPrimitiveTopology,
        first_vertex: u32,
        vertex_count: u32,
    ) !void {
        _ = state; // Will use state for viewport, blend, etc. later

        // Get renderer from context
        const ctx = draw_context orelse return;
        const renderer = ctx.renderer;

        // Convert topology
        const render_topology = convertTopology(topology);

        // Execute draw command (drawArrays is void, not error union)
        renderer.drawArrays(render_topology, first_vertex, vertex_count);
    }

    pub fn deinit(self: *Self) void {
        self.running.store(false, .release);

        // Clean up Maxwell3D
        if (self.maxwell3d) |maxwell| {
            maxwell.deinit();
        }

        if (self.gpu_thread) |thread| {
            thread.join();
        }

        self.frame_queue.deinit();
        self.gpfifo.deinit();
        self.command_processor.deinit();
        self.allocator.destroy(self);
    }

    /// Start GPU processing thread
    pub fn startGpuThread(self: *Self) !void {
        if (self.gpu_thread != null) {
            return error.AlreadyRunning;
        }

        self.running.store(true, .release);
        self.gpu_thread = try std.Thread.spawn(.{}, gpuThreadMain, .{self});
    }

    /// GPU thread main loop
    fn gpuThreadMain(self: *Self) void {
        self.runLoop() catch |err| {
            std.debug.print("GPU thread error: {}\n", .{err});
        };
    }

    /// Main GPU run loop (can be called directly without thread)
    pub fn runLoop(self: *Self) !void {
        while (self.running.load(.acquire)) {
            // Wait for FIFO commands
            if (self.waitFifo()) {
                try self.processFrame();
            }

            // Present any available frames
            while (self.consumeFrameAvailable()) {
                // Frame will be presented by the render loop
                self.frames_processed += 1;
            }

            // Small yield to prevent spinning
            std.time.sleep(100_000); // 0.1ms
        }
    }

    /// Wait for FIFO commands with timeout
    pub fn waitFifo(self: *Self) bool {
        self.fifo_waits += 1;
        return self.gpfifo.waitForCommands(8); // 8ms timeout like C#
    }

    /// Process a frame worth of GPU commands
    pub fn processFrame(self: *Self) !void {
        // Advance sequence for this frame
        _ = self.sequence_number.fetchAdd(1, .monotonic);

        // Dispatch all queued command buffers
        try self.gpfifo.dispatchCalls(
            &processCommandBuffer,
            self.read_memory_fn,
        );
    }

    /// Process a single command buffer (callback for gpfifo)
    fn processCommandBuffer(
        processor: *anyopaque,
        address: u64,
        words: []const u32,
    ) !void {
        _ = address;

        const self: *Self = @ptrCast(@alignCast(processor));

        // Parse commands and execute them
        // Each command is a 32-bit word with method/subchannel/args
        var i: usize = 0;
        while (i < words.len) : (i += 1) {
            const cmd_word = words[i];

            // Command format: [31:29] = subchannel, [28:16] = method, [15:0] = reserved/increment
            const subchannel = @as(u8, @truncate((cmd_word >> 29) & 0x7));
            const method = @as(u16, @truncate((cmd_word >> 16) & 0x1FFF));

            // Next word is the argument (if available)
            if (i + 1 < words.len) {
                const argument = words[i + 1];

                // Route to Maxwell3D engine (typically subchannel 0)
                if (subchannel == 0 and self.maxwell3d != null) {
                    const maxwell = self.maxwell3d.?;
                    try maxwell.callMethod(method, argument, false);
                }

                i += 1; // Skip argument word
            }
        }
    }

    /// Consume a frame from the available counter
    pub fn consumeFrameAvailable(self: *Self) bool {
        return self.frame_queue.consumeFrameAvailable();
    }

    /// Present a frame (called by render thread)
    pub fn presentFrame(
        self: *Self,
        present_fn: *const fn (texture: PresentationTexture) anyerror!void,
    ) !bool {
        return try self.frame_queue.present(present_fn);
    }

    /// Enqueue a frame for presentation (called by GPU commands)
    pub fn enqueueFrame(self: *Self, texture: PresentationTexture) !void {
        try self.frame_queue.enqueueFrame(texture);
        self.frame_queue.signalFrameReady();
    }

    /// Push GPFIFO entries (from guest)
    /// Push GPFIFO entries (from guest)
    pub fn pushGpfifoEntries(
        self: *Self,
        processor: *anyopaque,
        entries: []const u64,
    ) !void {
        _ = processor; // Use self instead
        try self.gpfifo.pushEntries(self, entries, self.read_memory_fn);
    }

    /// Advance sequence number
    pub fn advanceSequence(self: *Self) u32 {
        return self.sequence_number.fetchAdd(1, .monotonic);
    }

    /// Get current sequence number
    pub fn getSequenceNumber(self: *const Self) u32 {
        return self.sequence_number.load(.monotonic);
    }

    /// Advance sync number (for host synchronization)
    pub fn advanceSync(self: *Self) u64 {
        return self.sync_number.fetchAdd(1, .monotonic);
    }

    /// Get statistics
    pub fn getStats(self: *const Self) struct {
        frames_processed: u64,
        fifo_waits: u64,
        gpfifo_stats: @TypeOf(self.gpfifo.getStats()),
        frame_queue_stats: @TypeOf(self.frame_queue.getStats()),
        command_processor_stats: @TypeOf(self.command_processor.getStats()),
    } {
        return .{
            .frames_processed = self.frames_processed,
            .fifo_waits = self.fifo_waits,
            .gpfifo_stats = self.gpfifo.getStats(),
            .frame_queue_stats = self.frame_queue.getStats(),
            .command_processor_stats = self.command_processor.getStats(),
        };
    }

    /// Stop GPU processing
    pub fn stop(self: *Self) void {
        self.running.store(false, .release);
        self.gpfifo.interrupt_processing();
    }
};

// Tests
const testing = std.testing;

test "GpuContext: initialization" {
    const allocator = testing.allocator;

    const MockReadMemory = struct {
        fn readMemory(address: u64, size: usize) ![]const u8 {
            _ = address;
            const data = try testing.allocator.alloc(u8, size);
            @memset(data, 0);
            return data;
        }
    };

    var ctx = try GpuContext.init(allocator, &MockReadMemory.readMemory);
    defer ctx.deinit();

    try testing.expect(ctx.gpfifo != @as(*GPFifoDevice, @ptrFromInt(0)));
    try testing.expect(ctx.frame_queue != @as(*FrameQueue, @ptrFromInt(0)));
    try testing.expectEqual(@as(u32, 0), ctx.getSequenceNumber());
}

test "GpuContext: sequence and sync counters" {
    const allocator = testing.allocator;

    const MockReadMemory = struct {
        fn readMemory(address: u64, size: usize) ![]const u8 {
            _ = address;
            const data = try testing.allocator.alloc(u8, size);
            @memset(data, 0);
            return data;
        }
    };

    var ctx = try GpuContext.init(allocator, &MockReadMemory.readMemory);
    defer ctx.deinit();

    const seq1 = ctx.advanceSequence();
    const seq2 = ctx.advanceSequence();
    try testing.expectEqual(@as(u32, 0), seq1);
    try testing.expectEqual(@as(u32, 1), seq2);

    const sync1 = ctx.advanceSync();
    const sync2 = ctx.advanceSync();
    try testing.expectEqual(@as(u64, 0), sync1);
    try testing.expectEqual(@as(u64, 1), sync2);
}
