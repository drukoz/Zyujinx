/// Display Manager - Handles framebuffer presentation and display output
/// Manages the connection between GPU rendering and SDL2/native window display
const std = @import("std");
const gal_types = @import("gal/types.zig");

/// Display configuration
pub const DisplayConfig = struct {
    width: u32 = 1280,
    height: u32 = 720,
    refresh_rate: u32 = 60,
    use_vsync: bool = true,
};

/// Framebuffer for display output
pub const Framebuffer = struct {
    width: u32,
    height: u32,
    format: gal_types.Format,
    texture: ?*anyopaque = null,
    data: ?[]u8 = null,
    allocator: std.mem.Allocator,

    pub fn init(allocator: std.mem.Allocator, width: u32, height: u32, format: gal_types.Format) !*Framebuffer {
        const fb = try allocator.create(Framebuffer);
        fb.* = .{
            .width = width,
            .height = height,
            .format = format,
            .allocator = allocator,
        };

        // Allocate backing buffer for CPU-side framebuffer
        const bytes_per_pixel = formatBytesPerPixel(format);
        const buffer_size = width * height * bytes_per_pixel;
        fb.data = try allocator.alloc(u8, buffer_size);
        @memset(fb.data.?, 0);

        return fb;
    }

    pub fn deinit(self: *Framebuffer) void {
        if (self.data) |data| {
            self.allocator.free(data);
        }
        self.allocator.destroy(self);
    }

    pub fn clear(self: *Framebuffer, color: gal_types.ColorF) void {
        if (self.data) |data| {
            const r = @as(u8, @intFromFloat(std.math.clamp(color.r * 255.0, 0.0, 255.0)));
            const g = @as(u8, @intFromFloat(std.math.clamp(color.g * 255.0, 0.0, 255.0)));
            const b = @as(u8, @intFromFloat(std.math.clamp(color.b * 255.0, 0.0, 255.0)));
            const a = @as(u8, @intFromFloat(std.math.clamp(color.a * 255.0, 0.0, 255.0)));

            // Assume RGBA8 format for now
            var i: usize = 0;
            while (i < data.len) : (i += 4) {
                data[i + 0] = r;
                data[i + 1] = g;
                data[i + 2] = b;
                data[i + 3] = a;
            }
        }
    }

    pub fn getData(self: *Framebuffer) []u8 {
        return self.data orelse &[_]u8{};
    }

    fn formatBytesPerPixel(format: gal_types.Format) u32 {
        return switch (format) {
            .r8_unorm, .r8_snorm, .r8_uint, .r8_sint => 1,
            .r16_float, .r16_unorm, .r16_snorm, .r16_uint, .r16_sint => 2,
            .r8g8_unorm, .r8g8_snorm, .r8g8_uint, .r8g8_sint => 2,
            .r32_float, .r32_uint, .r32_sint => 4,
            .r16g16_float, .r16g16_unorm, .r16g16_snorm, .r16g16_uint, .r16g16_sint => 4,
            .r8g8b8a8_unorm, .r8g8b8a8_srgb, .r8g8b8a8_snorm, .r8g8b8a8_uint, .r8g8b8a8_sint => 4,
            .b8g8r8a8_unorm, .b8g8r8a8_srgb => 4,
            .r16g16b16a16_float, .r16g16b16a16_unorm, .r16g16b16a16_snorm, .r16g16b16a16_uint, .r16g16b16a16_sint => 8,
            .r32g32_float, .r32g32_uint, .r32g32_sint => 8,
            .r32g32b32a32_float, .r32g32b32a32_uint, .r32g32b32a32_sint => 16,
            else => 4, // Default to 4 bytes per pixel
        };
    }
};

/// Display manager coordinates rendering output to the screen
pub const DisplayManager = struct {
    allocator: std.mem.Allocator,
    config: DisplayConfig,
    framebuffers: [2]*Framebuffer, // Double buffering
    current_fb_index: u1 = 0,
    frame_ready: bool = false,

    pub fn init(allocator: std.mem.Allocator, config: DisplayConfig) !*DisplayManager {
        const dm = try allocator.create(DisplayManager);
        errdefer allocator.destroy(dm);

        // Create double-buffered framebuffers
        const fb0 = try Framebuffer.init(allocator, config.width, config.height, .r8g8b8a8_unorm);
        errdefer fb0.deinit();

        const fb1 = try Framebuffer.init(allocator, config.width, config.height, .r8g8b8a8_unorm);
        errdefer fb1.deinit();

        dm.* = .{
            .allocator = allocator,
            .config = config,
            .framebuffers = .{ fb0, fb1 },
        };

        return dm;
    }

    pub fn deinit(self: *DisplayManager) void {
        for (self.framebuffers) |fb| {
            fb.deinit();
        }
        // Note: Caller is responsible for destroying the DisplayManager pointer
    }

    /// Get the current framebuffer for rendering
    pub fn getCurrentFramebuffer(self: *DisplayManager) *Framebuffer {
        return self.framebuffers[self.current_fb_index];
    }

    /// Get the framebuffer ready for presentation
    pub fn getPresentFramebuffer(self: *DisplayManager) *Framebuffer {
        return self.framebuffers[1 - self.current_fb_index];
    }

    /// Begin a new frame - clears the current framebuffer
    pub fn beginFrame(self: *DisplayManager) void {
        const fb = self.getCurrentFramebuffer();
        fb.clear(.{ .r = 0.0, .g = 0.0, .b = 0.0, .a = 1.0 }); // Clear to black
        self.frame_ready = false;
    }

    /// End frame and swap buffers
    pub fn endFrame(self: *DisplayManager) void {
        self.current_fb_index = 1 - self.current_fb_index;
        self.frame_ready = true;
    }

    /// Check if a frame is ready for presentation
    pub fn hasFrameReady(self: *DisplayManager) bool {
        return self.frame_ready;
    }

    /// Get display dimensions
    pub fn getDisplaySize(self: *DisplayManager) struct { width: u32, height: u32 } {
        return .{ .width = self.config.width, .height = self.config.height };
    }

    /// Clear the current framebuffer with a specific color
    pub fn clearFramebuffer(self: *DisplayManager, color: gal_types.ColorF) void {
        const fb = self.getCurrentFramebuffer();
        fb.clear(color);
    }

    /// Write pixel data directly to framebuffer (for simple graphics)
    pub fn writePixels(self: *DisplayManager, x: u32, y: u32, width: u32, height: u32, data: []const u8) !void {
        const fb = self.getCurrentFramebuffer();
        if (fb.data) |fb_data| {
            const fb_width = fb.width;
            const bytes_per_pixel: u32 = 4; // RGBA8

            var src_idx: usize = 0;
            var row: u32 = 0;
            while (row < height) : (row += 1) {
                const dst_y = y + row;
                if (dst_y >= fb.height) break;

                var col: u32 = 0;
                while (col < width) : (col += 1) {
                    const dst_x = x + col;
                    if (dst_x >= fb.width) break;

                    const dst_idx = (dst_y * fb_width + dst_x) * bytes_per_pixel;
                    const copy_size = @min(bytes_per_pixel, data.len - src_idx);

                    if (dst_idx + copy_size <= fb_data.len and src_idx + copy_size <= data.len) {
                        @memcpy(fb_data[dst_idx..][0..copy_size], data[src_idx..][0..copy_size]);
                    }

                    src_idx += bytes_per_pixel;
                    if (src_idx >= data.len) return;
                }
            }
        }
    }

    /// Simple rectangle drawing (useful for UI elements)
    pub fn drawRect(self: *DisplayManager, x: u32, y: u32, width: u32, height: u32, color: gal_types.ColorF) void {
        const fb = self.getCurrentFramebuffer();
        if (fb.data) |fb_data| {
            const r = @as(u8, @intFromFloat(std.math.clamp(color.r * 255.0, 0.0, 255.0)));
            const g = @as(u8, @intFromFloat(std.math.clamp(color.g * 255.0, 0.0, 255.0)));
            const b = @as(u8, @intFromFloat(std.math.clamp(color.b * 255.0, 0.0, 255.0)));
            const a = @as(u8, @intFromFloat(std.math.clamp(color.a * 255.0, 0.0, 255.0)));

            var row: u32 = 0;
            while (row < height) : (row += 1) {
                const dst_y = y + row;
                if (dst_y >= fb.height) break;

                var col: u32 = 0;
                while (col < width) : (col += 1) {
                    const dst_x = x + col;
                    if (dst_x >= fb.width) break;

                    const idx = ((dst_y * fb.width) + dst_x) * 4;
                    if (idx + 4 <= fb_data.len) {
                        fb_data[idx + 0] = r;
                        fb_data[idx + 1] = g;
                        fb_data[idx + 2] = b;
                        fb_data[idx + 3] = a;
                    }
                }
            }
        }
    }
};
