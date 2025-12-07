// GPU Frame Queue
// Manages presentation of rendered frames
// Based on Ryujinx's Window.cs frame queue system

const std = @import("std");
const Allocator = std.mem.Allocator;

/// Image crop/viewport information
pub const ImageCrop = struct {
    left: i32,
    right: i32,
    top: i32,
    bottom: i32,
    flip_x: bool,
    flip_y: bool,
    is_stretched: bool,
    aspect_ratio_x: f32,
    aspect_ratio_y: f32,

    pub fn default() ImageCrop {
        return .{
            .left = 0,
            .right = 0,
            .top = 0,
            .bottom = 0,
            .flip_x = false,
            .flip_y = false,
            .is_stretched = false,
            .aspect_ratio_x = 1.0,
            .aspect_ratio_y = 1.0,
        };
    }
};

/// Presentation texture information
pub const PresentationTexture = struct {
    /// GPU memory address of framebuffer
    address: u64,

    /// Width in pixels
    width: u32,

    /// Height in pixels
    height: u32,

    /// Stride in bytes
    stride: u32,

    /// Format (0=RGBA8, 1=RGB565, etc.)
    format: u32,

    /// Crop/viewport info
    crop: ImageCrop,

    /// Texture data (if already fetched)
    data: ?[]const u8,

    /// Release callback data
    user_data: ?*anyopaque,
};

/// Frame queue for managing presentation
pub const FrameQueue = struct {
    const Self = @This();

    allocator: Allocator,

    /// Queue of presentation textures
    queue: std.ArrayList(PresentationTexture),

    /// Queue mutex
    mutex: std.Thread.Mutex,

    /// Frame available counter
    frames_available: std.atomic.Value(i32),

    /// Statistics
    frames_enqueued: u64,
    frames_presented: u64,

    pub fn init(allocator: Allocator) !*Self {
        const self = try allocator.create(Self);
        self.* = .{
            .allocator = allocator,
            .queue = std.ArrayList(PresentationTexture).init(allocator),
            .mutex = .{},
            .frames_available = std.atomic.Value(i32).init(0),
            .frames_enqueued = 0,
            .frames_presented = 0,
        };
        return self;
    }

    pub fn deinit(self: *Self) void {
        self.mutex.lock();
        defer self.mutex.unlock();

        // Free any queued texture data
        for (self.queue.items) |texture| {
            if (texture.data) |data| {
                self.allocator.free(@constCast(data));
            }
        }

        self.queue.deinit();
        self.allocator.destroy(self);
    }

    /// Enqueue a frame for presentation
    pub fn enqueueFrame(self: *Self, texture: PresentationTexture) !void {
        self.mutex.lock();
        defer self.mutex.unlock();

        try self.queue.append(texture);
        self.frames_enqueued += 1;
    }

    /// Signal that a frame is ready
    pub fn signalFrameReady(self: *Self) void {
        _ = self.frames_available.fetchAdd(1, .monotonic);
    }

    /// Check if frames are available and consume one
    pub fn consumeFrameAvailable(self: *Self) bool {
        const current = self.frames_available.load(.monotonic);
        if (current > 0) {
            _ = self.frames_available.fetchSub(1, .monotonic);
            return true;
        }
        return false;
    }

    /// Try to dequeue a frame for presentation
    pub fn tryDequeueFrame(self: *Self) ?PresentationTexture {
        self.mutex.lock();
        defer self.mutex.unlock();

        if (self.queue.items.len == 0) {
            return null;
        }

        const texture = self.queue.orderedRemove(0);
        self.frames_presented += 1;
        return texture;
    }

    /// Present the next available frame
    pub fn present(
        self: *Self,
        present_fn: *const fn (texture: PresentationTexture) anyerror!void,
    ) !bool {
        if (self.tryDequeueFrame()) |texture| {
            defer {
                if (texture.data) |data| {
                    self.allocator.free(@constCast(data));
                }
            }

            try present_fn(texture);
            return true;
        }
        return false;
    }

    /// Get queue depth
    pub fn getQueueDepth(self: *const Self) usize {
        return self.queue.items.len;
    }

    /// Get statistics
    pub fn getStats(self: *const Self) struct {
        frames_enqueued: u64,
        frames_presented: u64,
        queue_depth: usize,
        frames_available: i32,
    } {
        return .{
            .frames_enqueued = self.frames_enqueued,
            .frames_presented = self.frames_presented,
            .queue_depth = self.queue.items.len,
            .frames_available = self.frames_available.load(.monotonic),
        };
    }
};

// Tests
const testing = std.testing;

test "FrameQueue: basic operations" {
    const allocator = testing.allocator;

    var queue = try FrameQueue.init(allocator);
    defer queue.deinit();

    // Enqueue a frame
    const texture = PresentationTexture{
        .address = 0x80000000,
        .width = 1280,
        .height = 720,
        .stride = 1280 * 4,
        .format = 0,
        .crop = ImageCrop.default(),
        .data = null,
        .user_data = null,
    };

    try queue.enqueueFrame(texture);
    queue.signalFrameReady();

    try testing.expectEqual(@as(usize, 1), queue.getQueueDepth());
    try testing.expect(queue.consumeFrameAvailable());

    const dequeued = queue.tryDequeueFrame();
    try testing.expect(dequeued != null);
    try testing.expectEqual(@as(u64, 0x80000000), dequeued.?.address);
}

test "FrameQueue: frame available counter" {
    const allocator = testing.allocator;

    var queue = try FrameQueue.init(allocator);
    defer queue.deinit();

    // Signal multiple frames ready
    queue.signalFrameReady();
    queue.signalFrameReady();
    queue.signalFrameReady();

    try testing.expect(queue.consumeFrameAvailable());
    try testing.expect(queue.consumeFrameAvailable());
    try testing.expect(queue.consumeFrameAvailable());
    try testing.expect(!queue.consumeFrameAvailable()); // Should be exhausted
}
