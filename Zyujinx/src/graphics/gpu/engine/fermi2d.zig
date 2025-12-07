// Fermi 2D Engine (Class 0x902D)
// Handles 2D operations: texture copies, format conversion, block linear swizzle/deswizzle
// Critical for texture uploads and surface operations

const std = @import("std");
const Allocator = std.mem.Allocator;

/// Fermi 2D class ID
pub const CLASS_ID: u16 = 0x902D;

/// Fermi 2D method register offsets
pub const Method = struct {
    // Source surface
    pub const SRC_ADDRESS_HIGH = 0x00;
    pub const SRC_ADDRESS_LOW = 0x01;
    pub const SRC_WIDTH = 0x02;
    pub const SRC_HEIGHT = 0x03;
    pub const SRC_PITCH = 0x04;
    pub const SRC_FORMAT = 0x05;
    pub const SRC_MEMORY_LAYOUT = 0x06; // 0=pitch, 1=block linear

    // Destination surface
    pub const DST_ADDRESS_HIGH = 0x10;
    pub const DST_ADDRESS_LOW = 0x11;
    pub const DST_WIDTH = 0x12;
    pub const DST_HEIGHT = 0x13;
    pub const DST_PITCH = 0x14;
    pub const DST_FORMAT = 0x15;
    pub const DST_MEMORY_LAYOUT = 0x16;

    // Blit rectangle
    pub const BLIT_SRC_X = 0x20;
    pub const BLIT_SRC_Y = 0x21;
    pub const BLIT_DST_X = 0x22;
    pub const BLIT_DST_Y = 0x23;
    pub const BLIT_WIDTH = 0x24;
    pub const BLIT_HEIGHT = 0x25;

    // Blit control
    pub const BLIT_CONTROL = 0x30;
    pub const BLIT_TRIGGER = 0x31;

    // Block linear parameters
    pub const SRC_BLOCK_SIZE = 0x40; // GOB height
    pub const DST_BLOCK_SIZE = 0x41;
};

/// Surface memory layout
pub const MemoryLayout = enum(u32) {
    Pitch = 0, // Linear pitch layout
    BlockLinear = 1, // Block linear (tiled) layout
};

/// Surface format (simplified, matches common formats)
pub const SurfaceFormat = enum(u32) {
    R8_UNORM = 0x00,
    R8G8_UNORM = 0x01,
    R8G8B8A8_UNORM = 0x02,
    R8G8B8X8_UNORM = 0x03,
    B8G8R8A8_UNORM = 0x04,
    B8G8R8X8_UNORM = 0x05,
    R16G16B16A16_FLOAT = 0x10,
    R32G32B32A32_FLOAT = 0x11,

    pub fn getBytesPerPixel(self: SurfaceFormat) u32 {
        return switch (self) {
            .R8_UNORM => 1,
            .R8G8_UNORM => 2,
            .R8G8B8A8_UNORM, .R8G8B8X8_UNORM, .B8G8R8A8_UNORM, .B8G8R8X8_UNORM => 4,
            .R16G16B16A16_FLOAT => 8,
            .R32G32B32A32_FLOAT => 16,
        };
    }
};

/// Blit control flags
pub const BlitControl = packed struct(u32) {
    filter: u1, // 0=nearest, 1=bilinear
    _reserved1: u7,
    origin: u2, // 0=corner, 1=center
    _reserved2: u22,
};

/// Surface descriptor
pub const Surface = struct {
    address: u64,
    width: u32,
    height: u32,
    pitch: u32, // Bytes per row (for pitch layout)
    format: SurfaceFormat,
    layout: MemoryLayout,
    block_height: u32, // GOB blocks in Y (for block linear)
};

/// Blit parameters
pub const BlitParams = struct {
    src_x: u32,
    src_y: u32,
    dst_x: u32,
    dst_y: u32,
    width: u32,
    height: u32,
    control: BlitControl,
};

/// Fermi 2D Engine State
pub const Fermi2DState = struct {
    src_surface: Surface,
    dst_surface: Surface,
    blit_params: BlitParams,
    blit_count: u64,
};

/// Fermi 2D Engine
pub const Fermi2D = struct {
    const Self = @This();

    allocator: Allocator,
    state: Fermi2DState,

    // Callback for executing actual blit
    execute_blit_fn: ?*const fn (
        src: *const Surface,
        dst: *const Surface,
        params: *const BlitParams,
        read_memory_fn: *const fn (address: u64, size: usize) anyerror![]const u8,
        write_memory_fn: *const fn (address: u64, data: []const u8) anyerror!void,
    ) anyerror!void = null,

    // Memory access callbacks
    read_memory_fn: ?*const fn (address: u64, size: usize) anyerror![]const u8 = null,
    write_memory_fn: ?*const fn (address: u64, data: []const u8) anyerror!void = null,

    pub fn init(allocator: Allocator) !*Self {
        const self = try allocator.create(Self);
        self.* = .{
            .allocator = allocator,
            .state = initState(),
        };
        return self;
    }

    pub fn deinit(self: *Self) void {
        self.allocator.destroy(self);
    }

    fn initState() Fermi2DState {
        return .{
            .src_surface = std.mem.zeroes(Surface),
            .dst_surface = std.mem.zeroes(Surface),
            .blit_params = std.mem.zeroes(BlitParams),
            .blit_count = 0,
        };
    }

    /// Call a method (write to register)
    pub fn callMethod(self: *Self, method: u32, argument: u32, is_last: bool) !void {
        _ = is_last;

        switch (method) {
            // Source surface
            Method.SRC_ADDRESS_HIGH => {
                self.state.src_surface.address = (@as(u64, argument) << 32) |
                    (self.state.src_surface.address & 0xFFFFFFFF);
            },
            Method.SRC_ADDRESS_LOW => {
                self.state.src_surface.address = (self.state.src_surface.address & 0xFFFFFFFF00000000) | argument;
            },
            Method.SRC_WIDTH => {
                self.state.src_surface.width = argument;
            },
            Method.SRC_HEIGHT => {
                self.state.src_surface.height = argument;
            },
            Method.SRC_PITCH => {
                self.state.src_surface.pitch = argument;
            },
            Method.SRC_FORMAT => {
                self.state.src_surface.format = @enumFromInt(argument);
            },
            Method.SRC_MEMORY_LAYOUT => {
                self.state.src_surface.layout = @enumFromInt(argument);
            },
            Method.SRC_BLOCK_SIZE => {
                self.state.src_surface.block_height = argument;
            },

            // Destination surface
            Method.DST_ADDRESS_HIGH => {
                self.state.dst_surface.address = (@as(u64, argument) << 32) |
                    (self.state.dst_surface.address & 0xFFFFFFFF);
            },
            Method.DST_ADDRESS_LOW => {
                self.state.dst_surface.address = (self.state.dst_surface.address & 0xFFFFFFFF00000000) | argument;
            },
            Method.DST_WIDTH => {
                self.state.dst_surface.width = argument;
            },
            Method.DST_HEIGHT => {
                self.state.dst_surface.height = argument;
            },
            Method.DST_PITCH => {
                self.state.dst_surface.pitch = argument;
            },
            Method.DST_FORMAT => {
                self.state.dst_surface.format = @enumFromInt(argument);
            },
            Method.DST_MEMORY_LAYOUT => {
                self.state.dst_surface.layout = @enumFromInt(argument);
            },
            Method.DST_BLOCK_SIZE => {
                self.state.dst_surface.block_height = argument;
            },

            // Blit parameters
            Method.BLIT_SRC_X => {
                self.state.blit_params.src_x = argument;
            },
            Method.BLIT_SRC_Y => {
                self.state.blit_params.src_y = argument;
            },
            Method.BLIT_DST_X => {
                self.state.blit_params.dst_x = argument;
            },
            Method.BLIT_DST_Y => {
                self.state.blit_params.dst_y = argument;
            },
            Method.BLIT_WIDTH => {
                self.state.blit_params.width = argument;
            },
            Method.BLIT_HEIGHT => {
                self.state.blit_params.height = argument;
            },

            Method.BLIT_CONTROL => {
                self.state.blit_params.control = @bitCast(argument);
            },

            Method.BLIT_TRIGGER => {
                try self.executeBlit();
            },

            else => {
                // Unhandled method
            },
        }
    }

    /// Execute a blit operation
    fn executeBlit(self: *Self) !void {
        // Use callback if available
        if (self.execute_blit_fn) |func| {
            if (self.read_memory_fn) |read_fn| {
                if (self.write_memory_fn) |write_fn| {
                    try func(
                        &self.state.src_surface,
                        &self.state.dst_surface,
                        &self.state.blit_params,
                        read_fn,
                        write_fn,
                    );
                }
            }
        }

        self.state.blit_count += 1;
    }

    /// Perform software blit (fallback implementation)
    pub fn softwareBlit(
        self: *Self,
        src_data: []const u8,
        dst_data: []u8,
    ) !void {
        const src = &self.state.src_surface;
        const dst = &self.state.dst_surface;
        const params = &self.state.blit_params;

        // Simple pitch-to-pitch copy
        if (src.layout == .Pitch and dst.layout == .Pitch) {
            const bpp = src.format.getBytesPerPixel();

            var y: u32 = 0;
            while (y < params.height) : (y += 1) {
                const src_row = (params.src_y + y) * src.pitch + params.src_x * bpp;
                const dst_row = (params.dst_y + y) * dst.pitch + params.dst_x * bpp;
                const row_bytes = params.width * bpp;

                if (src_row + row_bytes <= src_data.len and
                    dst_row + row_bytes <= dst_data.len)
                {
                    @memcpy(
                        dst_data[dst_row..][0..row_bytes],
                        src_data[src_row..][0..row_bytes],
                    );
                }
            }
        } else {
            // Block linear operations would require swizzle/deswizzle
            // This is a placeholder for complex cases
            return error.UnsupportedLayout;
        }
    }

    /// Get class ID
    pub fn getClassId(_: *const Self) u16 {
        return CLASS_ID;
    }

    /// Get statistics
    pub fn getStats(self: *const Self) struct { blit_count: u64 } {
        return .{ .blit_count = self.state.blit_count };
    }

    /// Reset statistics
    pub fn resetStats(self: *Self) void {
        self.state.blit_count = 0;
    }
};

/// Helper: Convert block linear to pitch linear (simplified)
pub fn deswizzleBlockLinear(
    src: []const u8,
    dst: []u8,
    width: u32,
    height: u32,
    block_height: u32,
    bpp: u32,
) void {
    // GOB (Group of Bytes) = 64 bytes wide × 8 rows
    const gob_width = 64;
    const gob_height = 8;
    const gob_size = gob_width * gob_height;

    const pitch = width * bpp;
    const gobs_per_block_y = block_height;
    const block_y_size = gob_size * gobs_per_block_y;

    var y: u32 = 0;
    while (y < height) : (y += 1) {
        var x: u32 = 0;
        while (x < width) : (x += 1) {
            // Calculate block linear offset
            const block_y = y / (gob_height * gobs_per_block_y);
            const gob_y = (y % (gob_height * gobs_per_block_y)) / gob_height;
            const local_y = y % gob_height;

            const block_x = (x * bpp) / gob_width;
            const local_x = (x * bpp) % gob_width;

            const block_offset = block_y * ((width * bpp + gob_width - 1) / gob_width) * block_y_size;
            const gob_offset = gob_y * gob_size;
            const row_offset = local_y * gob_width;
            const src_offset = block_offset + (block_x * block_y_size) + gob_offset + row_offset + local_x;

            const dst_offset = y * pitch + x * bpp;

            if (src_offset + bpp <= src.len and dst_offset + bpp <= dst.len) {
                var i: u32 = 0;
                while (i < bpp) : (i += 1) {
                    dst[dst_offset + i] = src[src_offset + i];
                }
            }
        }
    }
}

/// Helper: Convert pitch linear to block linear (simplified)
pub fn swizzleBlockLinear(
    src: []const u8,
    dst: []u8,
    width: u32,
    height: u32,
    block_height: u32,
    bpp: u32,
) void {
    // Inverse of deswizzle
    const gob_width = 64;
    const gob_height = 8;
    const gob_size = gob_width * gob_height;

    const pitch = width * bpp;
    const gobs_per_block_y = block_height;
    const block_y_size = gob_size * gobs_per_block_y;

    var y: u32 = 0;
    while (y < height) : (y += 1) {
        var x: u32 = 0;
        while (x < width) : (x += 1) {
            const block_y = y / (gob_height * gobs_per_block_y);
            const gob_y = (y % (gob_height * gobs_per_block_y)) / gob_height;
            const local_y = y % gob_height;

            const block_x = (x * bpp) / gob_width;
            const local_x = (x * bpp) % gob_width;

            const block_offset = block_y * ((width * bpp + gob_width - 1) / gob_width) * block_y_size;
            const gob_offset = gob_y * gob_size;
            const row_offset = local_y * gob_width;
            const dst_offset = block_offset + (block_x * block_y_size) + gob_offset + row_offset + local_x;

            const src_offset = y * pitch + x * bpp;

            if (src_offset + bpp <= src.len and dst_offset + bpp <= dst.len) {
                var i: u32 = 0;
                while (i < bpp) : (i += 1) {
                    dst[dst_offset + i] = src[src_offset + i];
                }
            }
        }
    }
}

// Tests
const testing = std.testing;

test "Fermi2D: init and deinit" {
    const allocator = testing.allocator;

    var engine = try Fermi2D.init(allocator);
    defer engine.deinit();

    try testing.expectEqual(@as(u16, CLASS_ID), engine.getClassId());
    try testing.expectEqual(@as(u64, 0), engine.state.blit_count);
}

test "Fermi2D: surface configuration" {
    const allocator = testing.allocator;

    var engine = try Fermi2D.init(allocator);
    defer engine.deinit();

    // Configure source surface
    try engine.callMethod(Method.SRC_ADDRESS_HIGH, 0x8000, false);
    try engine.callMethod(Method.SRC_ADDRESS_LOW, 0x0000, false);
    try testing.expectEqual(@as(u64, 0x800000000000), engine.state.src_surface.address);

    try engine.callMethod(Method.SRC_WIDTH, 256, false);
    try engine.callMethod(Method.SRC_HEIGHT, 256, false);
    try testing.expectEqual(@as(u32, 256), engine.state.src_surface.width);
    try testing.expectEqual(@as(u32, 256), engine.state.src_surface.height);

    try engine.callMethod(Method.SRC_FORMAT, @intFromEnum(SurfaceFormat.R8G8B8A8_UNORM), false);
    try testing.expectEqual(SurfaceFormat.R8G8B8A8_UNORM, engine.state.src_surface.format);
}

test "Fermi2D: blit parameters" {
    const allocator = testing.allocator;

    var engine = try Fermi2D.init(allocator);
    defer engine.deinit();

    // Set blit rectangle
    try engine.callMethod(Method.BLIT_SRC_X, 10, false);
    try engine.callMethod(Method.BLIT_SRC_Y, 20, false);
    try engine.callMethod(Method.BLIT_DST_X, 30, false);
    try engine.callMethod(Method.BLIT_DST_Y, 40, false);
    try engine.callMethod(Method.BLIT_WIDTH, 128, false);
    try engine.callMethod(Method.BLIT_HEIGHT, 128, false);

    try testing.expectEqual(@as(u32, 10), engine.state.blit_params.src_x);
    try testing.expectEqual(@as(u32, 20), engine.state.blit_params.src_y);
    try testing.expectEqual(@as(u32, 128), engine.state.blit_params.width);
}

test "Fermi2D: software blit pitch-to-pitch" {
    const allocator = testing.allocator;

    var engine = try Fermi2D.init(allocator);
    defer engine.deinit();

    // Setup 16x16 RGBA surface
    engine.state.src_surface = .{
        .address = 0,
        .width = 16,
        .height = 16,
        .pitch = 16 * 4,
        .format = .R8G8B8A8_UNORM,
        .layout = .Pitch,
        .block_height = 0,
    };

    engine.state.dst_surface = engine.state.src_surface;

    engine.state.blit_params = .{
        .src_x = 0,
        .src_y = 0,
        .dst_x = 0,
        .dst_y = 0,
        .width = 16,
        .height = 16,
        .control = @bitCast(@as(u32, 0)),
    };

    // Create test data
    const src_data = try allocator.alloc(u8, 16 * 16 * 4);
    defer allocator.free(src_data);
    const dst_data = try allocator.alloc(u8, 16 * 16 * 4);
    defer allocator.free(dst_data);

    @memset(src_data, 0x42);
    @memset(dst_data, 0x00);

    try engine.softwareBlit(src_data, dst_data);

    // Check that data was copied
    try testing.expectEqual(src_data[0], dst_data[0]);
    try testing.expectEqual(@as(u8, 0x42), dst_data[100]);
}
