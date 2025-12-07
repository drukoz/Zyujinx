// Visual/Display (vi) service - Display and layer management
// Based on Ryujinx's vi service implementation

const std = @import("std");
const Allocator = std.mem.Allocator;

/// Display ID
pub const DisplayId = u64;

/// Layer ID
pub const LayerId = u64;

/// Display state
pub const DisplayState = enum(u32) {
    closed = 0,
    opened = 1,
};

/// Display scaling mode
pub const ScalingMode = enum(u32) {
    none = 0,
    freeze = 1,
    scale_to_window = 2,
    preserve_aspect_ratio = 3,
};

/// Display resolution
pub const Resolution = struct {
    width: u32,
    height: u32,

    pub fn init(width: u32, height: u32) Resolution {
        return Resolution{ .width = width, .height = height };
    }
};

/// Display information
pub const Display = struct {
    id: DisplayId,
    name: [64]u8,
    state: DisplayState,
    resolution: Resolution,
    vsync_interval: u64,
    vblank_counter: u64,
    last_vblank_timestamp: i128,

    pub fn init(id: DisplayId, name: []const u8, width: u32, height: u32) !Display {
        if (name.len > 64) return error.NameTooLong;

        var display_name: [64]u8 = [_]u8{0} ** 64;
        @memcpy(display_name[0..name.len], name);

        return Display{
            .id = id,
            .name = display_name,
            .state = .closed,
            .resolution = Resolution.init(width, height),
            .vsync_interval = 16666667, // ~60Hz in nanoseconds
            .vblank_counter = 0,
            .last_vblank_timestamp = 0,
        };
    }

    pub fn open(self: *Display) void {
        self.state = .opened;
    }

    pub fn close(self: *Display) void {
        self.state = .closed;
    }

    /// Trigger VBlank for this display
    pub fn triggerVBlank(self: *Display) void {
        // Increment VBlank counter (used by games for frame timing)
        self.vblank_counter +%= 1;

        // Update timestamp to current time in nanoseconds
        self.last_vblank_timestamp = std.time.nanoTimestamp();

        std.log.debug("Display {d}: VBlank #{d} at timestamp {d}ns", .{
            self.id,
            self.vblank_counter,
            self.last_vblank_timestamp,
        });
    }

    /// Get VBlank counter
    pub fn getVBlankCounter(self: *const Display) u64 {
        return self.vblank_counter;
    }

    /// Get last VBlank timestamp
    pub fn getLastVBlankTimestamp(self: *const Display) i128 {
        return self.last_vblank_timestamp;
    }

    /// Get time since last VBlank in nanoseconds
    pub fn getTimeSinceLastVBlank(self: *const Display) i128 {
        if (self.last_vblank_timestamp == 0) return 0;
        return std.time.nanoTimestamp() - self.last_vblank_timestamp;
    }
};

/// Layer information
pub const Layer = struct {
    id: LayerId,
    display_id: DisplayId,
    width: u32,
    height: u32,
    scaling_mode: ScalingMode,
    z_order: i32,
    visible: bool,
    frame_buffers: std.ArrayList(FrameBuffer),

    pub fn init(allocator: Allocator, id: LayerId, display_id: DisplayId, width: u32, height: u32) Layer {
        return Layer{
            .id = id,
            .display_id = display_id,
            .width = width,
            .height = height,
            .scaling_mode = .preserve_aspect_ratio,
            .z_order = 0,
            .visible = true,
            .frame_buffers = std.ArrayList(FrameBuffer).init(allocator),
        };
    }

    pub fn deinit(self: *Layer, allocator: Allocator) void {
        for (self.frame_buffers.items) |*fb| {
            if (fb.data) |data| {
                allocator.free(data);
            }
        }
        self.frame_buffers.deinit();
    }
};

/// Frame buffer
pub const FrameBuffer = struct {
    width: u32,
    height: u32,
    format: PixelFormat,
    data: ?[]u8,
    gpu_address: u64,

    pub fn init(width: u32, height: u32, format: PixelFormat) FrameBuffer {
        return FrameBuffer{
            .width = width,
            .height = height,
            .format = format,
            .data = null,
            .gpu_address = 0,
        };
    }
};

/// Pixel format
pub const PixelFormat = enum(u32) {
    rgba8888 = 0,
    rgb565 = 1,
    bgra8888 = 2,
};

/// Visual/Display Manager
pub const DisplayManager = struct {
    allocator: Allocator,
    displays: std.AutoHashMap(DisplayId, Display),
    layers: std.AutoHashMap(LayerId, Layer),
    next_display_id: DisplayId,
    next_layer_id: LayerId,

    pub fn init(allocator: Allocator) DisplayManager {
        return DisplayManager{
            .allocator = allocator,
            .displays = std.AutoHashMap(DisplayId, Display).init(allocator),
            .layers = std.AutoHashMap(LayerId, Layer).init(allocator),
            .next_display_id = 0,
            .next_layer_id = 0,
        };
    }

    pub fn deinit(self: *DisplayManager) void {
        // Clean up layers first
        var layer_iter = self.layers.valueIterator();
        while (layer_iter.next()) |layer| {
            layer.deinit(self.allocator);
        }

        self.displays.deinit();
        self.layers.deinit();
    }

    /// Create a display
    pub fn createDisplay(self: *DisplayManager, name: []const u8, width: u32, height: u32) !DisplayId {
        const id = self.next_display_id;
        self.next_display_id += 1;

        const display = try Display.init(id, name, width, height);
        try self.displays.put(id, display);

        return id;
    }

    /// Get display by ID
    pub fn getDisplay(self: *DisplayManager, id: DisplayId) ?*Display {
        return self.displays.getPtr(id);
    }

    /// Open display
    pub fn openDisplay(self: *DisplayManager, id: DisplayId) !void {
        const display = self.displays.getPtr(id) orelse return error.DisplayNotFound;
        display.open();
    }

    /// Close display
    pub fn closeDisplay(self: *DisplayManager, id: DisplayId) !void {
        const display = self.displays.getPtr(id) orelse return error.DisplayNotFound;
        display.close();
    }

    /// Create a layer
    pub fn createLayer(self: *DisplayManager, display_id: DisplayId, width: u32, height: u32) !LayerId {
        // Verify display exists
        if (!self.displays.contains(display_id)) {
            return error.DisplayNotFound;
        }

        const id = self.next_layer_id;
        self.next_layer_id += 1;

        const layer = Layer.init(self.allocator, id, display_id, width, height);
        try self.layers.put(id, layer);

        return id;
    }

    /// Get layer by ID
    pub fn getLayer(self: *DisplayManager, id: LayerId) ?*Layer {
        return self.layers.getPtr(id);
    }

    /// Set layer scaling mode
    pub fn setLayerScalingMode(self: *DisplayManager, id: LayerId, mode: ScalingMode) !void {
        const layer = self.layers.getPtr(id) orelse return error.LayerNotFound;
        layer.scaling_mode = mode;
    }

    /// Set layer visibility
    pub fn setLayerVisibility(self: *DisplayManager, id: LayerId, visible: bool) !void {
        const layer = self.layers.getPtr(id) orelse return error.LayerNotFound;
        layer.visible = visible;
    }

    /// Initialize default displays
    pub fn initDefaultDisplays(self: *DisplayManager) !void {
        // Default display (internal screen)
        _ = try self.createDisplay("Default", 1280, 720);
    }

    /// Allocate frame buffer for a layer
    pub fn allocateFrameBuffer(self: *DisplayManager, layer_id: LayerId, format: PixelFormat) !void {
        const layer = self.layers.getPtr(layer_id) orelse return error.LayerNotFound;

        // Calculate buffer size based on format
        const bytes_per_pixel: u32 = switch (format) {
            .rgba8888, .bgra8888 => 4,
            .rgb565 => 2,
        };
        const buffer_size = layer.width * layer.height * bytes_per_pixel;

        // Allocate buffer (filled with black/transparent)
        const data = try self.allocator.alloc(u8, buffer_size);
        @memset(data, 0);

        var fb = FrameBuffer.init(layer.width, layer.height, format);
        fb.data = data;
        fb.gpu_address = @intFromPtr(data.ptr); // Simulated GPU address

        try layer.frame_buffers.append(fb);
    }

    /// Get frame buffer count for a layer
    pub fn getFrameBufferCount(self: *DisplayManager, layer_id: LayerId) !usize {
        const layer = self.layers.get(layer_id) orelse return error.LayerNotFound;
        return layer.frame_buffers.items.len;
    }
};

test "DisplayManager create display" {
    const allocator = std.testing.allocator;
    var dm = DisplayManager.init(allocator);
    defer dm.deinit();

    const id = try dm.createDisplay("Internal", 1280, 720);
    const display = dm.getDisplay(id);

    try std.testing.expect(display != null);
    try std.testing.expectEqual(@as(u32, 1280), display.?.resolution.width);
    try std.testing.expectEqual(@as(u32, 720), display.?.resolution.height);
}

test "DisplayManager create layer" {
    const allocator = std.testing.allocator;
    var dm = DisplayManager.init(allocator);
    defer dm.deinit();

    const display_id = try dm.createDisplay("Internal", 1280, 720);
    const layer_id = try dm.createLayer(display_id, 1920, 1080);

    const layer = dm.getLayer(layer_id);
    try std.testing.expect(layer != null);
    try std.testing.expectEqual(display_id, layer.?.display_id);
}
