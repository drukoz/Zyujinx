const std = @import("std");
const device = @import("../device.zig");
const common = @import("../../common.zig");
const Allocator = std.mem.Allocator;

/// Video Image Compositor (VIC) device for compositing and color conversion
pub const VicDevice = struct {
    allocator: Allocator,

    memory_manager: *device.DeviceMemoryManager,
    resource_manager: *ResourceManager,
    device_state: *device.DeviceState(VicRegisters),

    const Self = @This();

    pub fn init(allocator: Allocator, memory_manager: *device.DeviceMemoryManager) !*Self {
        var self = try allocator.create(Self);
        errdefer allocator.destroy(self);

        self.* = .{
            .allocator = allocator,
            .memory_manager = memory_manager,
            .resource_manager = try ResourceManager.init(allocator, memory_manager),
            .device_state = try device.DeviceState(VicRegisters).init(allocator),
        };

        // Register execute callback
        try self.device_state.registerCallback("Execute", executeCallback, self);

        return self;
    }

    pub fn deinit(self: *Self) void {
        self.resource_manager.deinit();
        self.device_state.deinit();
        self.allocator.destroy(self);
    }

    /// Read from device register
    pub fn read(self: *Self, offset: i32) i32 {
        return self.device_state.read(offset);
    }

    /// Write to device register
    pub fn write(self: *Self, offset: i32, data: i32) void {
        self.device_state.write(offset, data);
    }

    /// Execute VIC operation (triggered by register write)
    fn executeCallback(ctx: *anyopaque, data: i32) void {
        _ = data;
        const self: *Self = @ptrCast(@alignCast(ctx));
        self.execute() catch |err| {
            common.log.err("VIC: Execute failed: {}", .{err});
        };
    }

    /// Execute compositor operation
    fn execute(self: *Self) !void {
        // Read configuration structure
        const config = try self.readIndirect(ConfigStruct, self.device_state.state.set_config_struct_offset);

        // Create output surface
        const output_width = config.output_surface_config.out_surface_width + 1;
        const output_height = config.output_surface_config.out_surface_height + 1;
        var output = try Surface.init(self.resource_manager.surface_pool, output_width, output_height);
        defer output.deinit();

        // Process all enabled slots
        for (config.slot_struct, 0..) |slot, i| {
            if (!slot.slot_config.slot_enable) continue;

            // Get surface offsets for this slot
            const offsets = self.device_state.state.set_surfacex_slotx[i];

            // Read input surface
            var src = try SurfaceReader.read(
                self.resource_manager,
                &slot.slot_config,
                &slot.slot_surface_config,
                offsets,
            );
            defer src.deinit();

            // Calculate target rectangle
            const x1 = config.output_config.target_rect_left;
            const y1 = config.output_config.target_rect_top;
            const x2 = config.output_config.target_rect_right + 1;
            const y2 = config.output_config.target_rect_bottom + 1;

            const target_x = @min(x1, x2);
            const target_y = @min(y1, y2);
            const target_w = @min(output.width -| target_x, @abs(x2 - x1));
            const target_h = @min(output.height -| target_y, @abs(y2 - y1));

            const target_rect = Rectangle{
                .x = target_x,
                .y = target_y,
                .width = target_w,
                .height = target_h,
            };

            // Blend source onto output
            try Blender.blendOne(&output, &src, &slot, target_rect);
        }

        // Write output surface to device memory
        try SurfaceWriter.write(
            self.resource_manager,
            &output,
            &config.output_surface_config,
            &self.device_state.state.set_output_surface,
        );
    }

    /// Read indirect structure from device memory
    fn readIndirect(self: *Self, comptime T: type, offset: u32) !T {
        return self.memory_manager.read(T, @as(u64, offset) << 8);
    }
};

/// VIC hardware registers
pub const VicRegisters = struct {
    set_config_struct_offset: u32 = 0,
    set_output_surface: OutputSurfaceOffsets = .{},
    set_surfacex_slotx: [8]PlaneOffsets = [_]PlaneOffsets{.{}} ** 8,
    execute: u32 = 0,
};

/// Configuration structure
pub const ConfigStruct = struct {
    output_surface_config: OutputSurfaceConfig,
    output_config: OutputConfig,
    slot_struct: [8]SlotStruct,
};

/// Output surface configuration
pub const OutputSurfaceConfig = struct {
    out_surface_width: u32,
    out_surface_height: u32,
    out_luma_width: u32,
    out_luma_height: u32,
    out_chroma_width: u32,
    out_chroma_height: u32,
};

/// Output configuration
pub const OutputConfig = struct {
    target_rect_left: u32,
    target_rect_top: u32,
    target_rect_right: u32,
    target_rect_bottom: u32,
    background_alpha: u8,
    background_r: u8,
    background_g: u8,
    background_b: u8,
};

/// Slot structure for input surface
pub const SlotStruct = struct {
    slot_config: SlotConfig,
    slot_surface_config: SlotSurfaceConfig,
};

/// Slot configuration
pub const SlotConfig = struct {
    slot_enable: bool,
    current_field_enable: bool,
    planar_alpha: u8,
    constant_alpha: bool,
    source_rect_left: u32,
    source_rect_right: u32,
    source_rect_top: u32,
    source_rect_bottom: u32,
    dest_rect_left: u32,
    dest_rect_right: u32,
    dest_rect_top: u32,
    dest_rect_bottom: u32,
};

/// Slot surface configuration
pub const SlotSurfaceConfig = struct {
    slot_pixel_format: PixelFormat,
    slot_chroma_loc_horiz: u8,
    slot_chroma_loc_vert: u8,
    slot_surface_width: u32,
    slot_surface_height: u32,
    slot_luma_width: u32,
    slot_luma_height: u32,
    slot_chroma_width: u32,
    slot_chroma_height: u32,
};

/// Plane offsets
pub const PlaneOffsets = struct {
    luma_offset: u32 = 0,
    chroma_u_offset: u32 = 0,
    chroma_v_offset: u32 = 0,
};

/// Output surface offsets
pub const OutputSurfaceOffsets = struct {
    out_luma_offset: u32 = 0,
    out_chroma_u_offset: u32 = 0,
    out_chroma_v_offset: u32 = 0,
};

/// Pixel format enumeration
pub const PixelFormat = enum(u8) {
    A8R8G8B8,
    A8B8G8R8,
    R8G8B8A8,
    Y8_U8V8_N420,
    Y8_V8U8_N420,
    NV12,
    NV21,
    YUV420,
    _,
};

/// Rectangle for blending operations
pub const Rectangle = struct {
    x: u32,
    y: u32,
    width: u32,
    height: u32,
};

/// Surface for image data
pub const Surface = struct {
    allocator: Allocator,
    width: u32,
    height: u32,
    pixel_format: PixelFormat,

    // For RGB formats
    pixel_data: ?[]u8,

    // For YUV formats
    luma_buffer: ?[]u8,
    chroma_u_buffer: ?[]u8,
    chroma_v_buffer: ?[]u8,

    pub fn init(allocator: Allocator, width: u32, height: u32) !Surface {
        return initWithFormat(allocator, width, height, .A8R8G8B8);
    }

    pub fn initWithFormat(allocator: Allocator, width: u32, height: u32, format: PixelFormat) !Surface {
        var surface = Surface{
            .allocator = allocator,
            .width = width,
            .height = height,
            .pixel_format = format,
            .pixel_data = null,
            .luma_buffer = null,
            .chroma_u_buffer = null,
            .chroma_v_buffer = null,
        };

        switch (format) {
            .A8R8G8B8, .A8B8G8R8, .R8G8B8A8 => {
                const size = width * height * 4; // RGBA
                surface.pixel_data = try allocator.alloc(u8, size);
                @memset(surface.pixel_data.?, 0);
            },
            .Y8_U8V8_N420, .Y8_V8U8_N420, .NV12, .NV21, .YUV420 => {
                const luma_size = width * height;
                const chroma_size = (width / 2) * (height / 2);
                surface.luma_buffer = try allocator.alloc(u8, luma_size);
                surface.chroma_u_buffer = try allocator.alloc(u8, chroma_size);
                surface.chroma_v_buffer = try allocator.alloc(u8, chroma_size);
                @memset(surface.luma_buffer.?, 0);
                @memset(surface.chroma_u_buffer.?, 128);
                @memset(surface.chroma_v_buffer.?, 128);
            },
            else => return error.UnsupportedPixelFormat,
        }

        return surface;
    }

    pub fn deinit(self: *Surface) void {
        if (self.pixel_data) |data| {
            self.allocator.free(data);
        }
        if (self.luma_buffer) |buf| {
            self.allocator.free(buf);
        }
        if (self.chroma_u_buffer) |buf| {
            self.allocator.free(buf);
        }
        if (self.chroma_v_buffer) |buf| {
            self.allocator.free(buf);
        }
    }

    /// Get pixel at (x, y) as RGBA
    pub fn getPixel(self: *const Surface, x: u32, y: u32) [4]u8 {
        if (x >= self.width or y >= self.height) return .{ 0, 0, 0, 0 };

        switch (self.pixel_format) {
            .A8R8G8B8 => {
                const idx = (y * self.width + x) * 4;
                const data = self.pixel_data.?;
                return .{ data[idx + 2], data[idx + 1], data[idx], data[idx + 3] }; // ARGB -> RGBA
            },
            .A8B8G8R8 => {
                const idx = (y * self.width + x) * 4;
                const data = self.pixel_data.?;
                return .{ data[idx], data[idx + 1], data[idx + 2], data[idx + 3] }; // ABGR -> RGBA
            },
            .R8G8B8A8 => {
                const idx = (y * self.width + x) * 4;
                const data = self.pixel_data.?;
                return .{ data[idx], data[idx + 1], data[idx + 2], data[idx + 3] };
            },
            else => {
                // YUV to RGB conversion
                return yuvToRgb(self, x, y);
            },
        }
    }

    /// Set pixel at (x, y) from RGBA
    pub fn setPixel(self: *Surface, x: u32, y: u32, rgba: [4]u8) void {
        if (x >= self.width or y >= self.height) return;

        switch (self.pixel_format) {
            .A8R8G8B8 => {
                const idx = (y * self.width + x) * 4;
                var data = self.pixel_data.?;
                data[idx] = rgba[2]; // B
                data[idx + 1] = rgba[1]; // G
                data[idx + 2] = rgba[0]; // R
                data[idx + 3] = rgba[3]; // A
            },
            .A8B8G8R8 => {
                const idx = (y * self.width + x) * 4;
                var data = self.pixel_data.?;
                data[idx] = rgba[0]; // R
                data[idx + 1] = rgba[1]; // G
                data[idx + 2] = rgba[2]; // B
                data[idx + 3] = rgba[3]; // A
            },
            .R8G8B8A8 => {
                const idx = (y * self.width + x) * 4;
                var data = self.pixel_data.?;
                data[idx] = rgba[0];
                data[idx + 1] = rgba[1];
                data[idx + 2] = rgba[2];
                data[idx + 3] = rgba[3];
            },
            else => {
                // RGB to YUV conversion
                rgbToYuv(self, x, y, rgba);
            },
        }
    }

    /// Convert YUV to RGB at (x, y)
    fn yuvToRgb(self: *const Surface, x: u32, y: u32) [4]u8 {
        const luma_idx = y * self.width + x;
        const chroma_x = x / 2;
        const chroma_y = y / 2;
        const chroma_idx = chroma_y * (self.width / 2) + chroma_x;

        const luma_buf = self.luma_buffer.?;
        const u_buf = self.chroma_u_buffer.?;
        const v_buf = self.chroma_v_buffer.?;

        const y_val: i32 = @intCast(luma_buf[luma_idx]);
        const u_val: i32 = @intCast(u_buf[chroma_idx]);
        const v_val: i32 = @intCast(v_buf[chroma_idx]);

        // BT.601 conversion
        const c = y_val - 16;
        const d = u_val - 128;
        const e = v_val - 128;

        var r = (298 * c + 409 * e + 128) >> 8;
        var g = (298 * c - 100 * d - 208 * e + 128) >> 8;
        var b = (298 * c + 516 * d + 128) >> 8;

        r = @max(0, @min(255, r));
        g = @max(0, @min(255, g));
        b = @max(0, @min(255, b));

        return .{ @intCast(r), @intCast(g), @intCast(b), 255 };
    }

    /// Convert RGB to YUV at (x, y)
    fn rgbToYuv(self: *Surface, x: u32, y: u32, rgba: [4]u8) void {
        const luma_idx = y * self.width + x;
        const chroma_x = x / 2;
        const chroma_y = y / 2;
        const chroma_idx = chroma_y * (self.width / 2) + chroma_x;

        const r: i32 = @intCast(rgba[0]);
        const g: i32 = @intCast(rgba[1]);
        const b: i32 = @intCast(rgba[2]);

        // BT.601 conversion
        const y_val = ((66 * r + 129 * g + 25 * b + 128) >> 8) + 16;
        const u_val = ((-38 * r - 74 * g + 112 * b + 128) >> 8) + 128;
        const v_val = ((112 * r - 94 * g - 18 * b + 128) >> 8) + 128;

        var luma_buf = self.luma_buffer.?;
        var u_buf = self.chroma_u_buffer.?;
        var v_buf = self.chroma_v_buffer.?;

        luma_buf[luma_idx] = @intCast(@max(0, @min(255, y_val)));

        // Only update chroma if we're at an even position
        if (x % 2 == 0 and y % 2 == 0) {
            u_buf[chroma_idx] = @intCast(@max(0, @min(255, u_val)));
            v_buf[chroma_idx] = @intCast(@max(0, @min(255, v_val)));
        }
    }
};

/// Resource manager
pub const ResourceManager = struct {
    allocator: Allocator,
    memory_manager: *device.DeviceMemoryManager,
    surface_pool: *SurfacePool,

    pub fn init(allocator: Allocator, memory_manager: *device.DeviceMemoryManager) !*ResourceManager {
        var self = try allocator.create(ResourceManager);
        self.* = .{
            .allocator = allocator,
            .memory_manager = memory_manager,
            .surface_pool = try SurfacePool.init(allocator),
        };
        return self;
    }

    pub fn deinit(self: *ResourceManager) void {
        self.surface_pool.deinit();
        self.allocator.destroy(self);
    }
};

/// Surface pool for reusable surfaces
pub const SurfacePool = struct {
    allocator: Allocator,

    pub fn init(allocator: Allocator) !*SurfacePool {
        var self = try allocator.create(SurfacePool);
        self.* = .{ .allocator = allocator };
        return self;
    }

    pub fn deinit(self: *SurfacePool) void {
        self.allocator.destroy(self);
    }
};

/// Surface reader for loading from device memory
pub const SurfaceReader = struct {
    pub fn read(
        rm: *ResourceManager,
        slot_config: *const SlotConfig,
        slot_surface_config: *const SlotSurfaceConfig,
        offsets: PlaneOffsets,
    ) !Surface {
        _ = slot_config;

        var surface = try Surface.initWithFormat(
            rm.allocator,
            slot_surface_config.slot_surface_width,
            slot_surface_config.slot_surface_height,
            slot_surface_config.slot_pixel_format,
        );
        errdefer surface.deinit();

        // Read surface data from device memory based on pixel format
        switch (slot_surface_config.slot_pixel_format) {
            .A8R8G8B8, .A8B8G8R8, .R8G8B8A8 => {
                const size = surface.width * surface.height * 4;
                const data = try rm.memory_manager.readBytes(@as(u64, offsets.luma_offset) << 8, size);
                @memcpy(surface.pixel_data.?, data);
            },
            .Y8_U8V8_N420, .Y8_V8U8_N420, .NV12, .NV21, .YUV420 => {
                const luma_size = surface.width * surface.height;
                const chroma_size = (surface.width / 2) * (surface.height / 2);

                const luma_data = try rm.memory_manager.readBytes(@as(u64, offsets.luma_offset) << 8, luma_size);
                @memcpy(surface.luma_buffer.?, luma_data);

                const chroma_u_data = try rm.memory_manager.readBytes(@as(u64, offsets.chroma_u_offset) << 8, chroma_size);
                @memcpy(surface.chroma_u_buffer.?, chroma_u_data);

                const chroma_v_data = try rm.memory_manager.readBytes(@as(u64, offsets.chroma_v_offset) << 8, chroma_size);
                @memcpy(surface.chroma_v_buffer.?, chroma_v_data);
            },
            else => return error.UnsupportedPixelFormat,
        }

        return surface;
    }
};

/// Surface writer for storing to device memory
pub const SurfaceWriter = struct {
    pub fn write(
        rm: *ResourceManager,
        surface: *const Surface,
        config: *const OutputSurfaceConfig,
        offsets: *const OutputSurfaceOffsets,
    ) !void {
        _ = config;

        // Write output surface to device memory based on format
        switch (surface.pixel_format) {
            .A8R8G8B8, .A8B8G8R8, .R8G8B8A8 => {
                // RGB formats - write full RGBA data
                const rgba_size = surface.width * surface.height * 4;
                const data = surface.pixel_data.?;
                try rm.memory_manager.writeBytes(@as(u64, offsets.out_luma_offset) << 8, data[0..rgba_size]);
            },
            .NV12, .NV21 => {
                // Semi-planar YUV formats
                const luma_size = surface.width * surface.height;
                const chroma_width = surface.width / 2;
                const chroma_height = surface.height / 2;
                const chroma_size = chroma_width * chroma_height;

                // Write luma plane
                try rm.memory_manager.writeBytes(@as(u64, offsets.out_luma_offset) << 8, surface.luma_buffer.?[0..luma_size]);

                // Interleave and write chroma
                var chroma_data = try rm.allocator.alloc(u8, chroma_size * 2);
                defer rm.allocator.free(chroma_data);

                var i: usize = 0;
                while (i < chroma_size) : (i += 1) {
                    if (surface.pixel_format == .NV12) {
                        chroma_data[i * 2] = surface.chroma_u_buffer.?[i];
                        chroma_data[i * 2 + 1] = surface.chroma_v_buffer.?[i];
                    } else {
                        chroma_data[i * 2] = surface.chroma_v_buffer.?[i];
                        chroma_data[i * 2 + 1] = surface.chroma_u_buffer.?[i];
                    }
                }

                try rm.memory_manager.writeBytes(@as(u64, offsets.out_chroma_u_offset) << 8, chroma_data);
            },
            .YUV420, .Y8_U8V8_N420, .Y8_V8U8_N420 => {
                // Planar YUV format
                const luma_size = surface.width * surface.height;
                const chroma_width = surface.width / 2;
                const chroma_height = surface.height / 2;
                const chroma_size = chroma_width * chroma_height;

                // Write luma plane
                try rm.memory_manager.writeBytes(@as(u64, offsets.out_luma_offset) << 8, surface.luma_buffer.?[0..luma_size]);

                // Write separate chroma planes
                try rm.memory_manager.writeBytes(@as(u64, offsets.out_chroma_u_offset) << 8, surface.chroma_u_buffer.?[0..chroma_size]);
                try rm.memory_manager.writeBytes(@as(u64, offsets.out_chroma_v_offset) << 8, surface.chroma_v_buffer.?[0..chroma_size]);
            },
            else => return error.UnsupportedPixelFormat,
        }
    }
};

/// Blender for compositing operations
pub const Blender = struct {
    pub fn blendOne(
        output: *Surface,
        src: *const Surface,
        slot: *const SlotStruct,
        target_rect: Rectangle,
    ) !void {
        // Calculate source rectangle
        const src_x1 = @min(slot.slot_config.source_rect_left, slot.slot_config.source_rect_right);
        const src_y1 = @min(slot.slot_config.source_rect_top, slot.slot_config.source_rect_bottom);
        const src_x2 = @max(slot.slot_config.source_rect_left, slot.slot_config.source_rect_right);
        const src_y2 = @max(slot.slot_config.source_rect_top, slot.slot_config.source_rect_bottom);

        const src_width = @min(src.width -| src_x1, src_x2 - src_x1);
        const src_height = @min(src.height -| src_y1, src_y2 - src_y1);

        if (src_width == 0 or src_height == 0 or target_rect.width == 0 or target_rect.height == 0) {
            return; // Nothing to blend
        }

        const src_rect = Rectangle{
            .x = src_x1,
            .y = src_y1,
            .width = src_width,
            .height = src_height,
        };

        // Get alpha value
        const alpha = if (slot.slot_config.constant_alpha)
            slot.slot_config.planar_alpha
        else
            255;

        // If scaling is needed, use the scaler
        if (src_rect.width != target_rect.width or src_rect.height != target_rect.height) {
            try Scaler.scale(output, src, src_rect, target_rect);

            // Apply alpha blending if not opaque
            if (alpha < 255) {
                try applyAlpha(output, target_rect, alpha);
            }
        } else {
            // Direct copy with alpha blending
            var dst_y: u32 = 0;
            while (dst_y < target_rect.height) : (dst_y += 1) {
                const out_y = target_rect.y + dst_y;
                const src_y = src_rect.y + dst_y;

                if (out_y >= output.height or src_y >= src.height) break;

                var dst_x: u32 = 0;
                while (dst_x < target_rect.width) : (dst_x += 1) {
                    const out_x = target_rect.x + dst_x;
                    const src_x = src_rect.x + dst_x;

                    if (out_x >= output.width or src_x >= src.width) break;

                    // Get source pixel (handles color space conversion automatically)
                    const src_pixel = src.getPixel(src_x, src_y);

                    if (alpha == 255 and src_pixel[3] == 255) {
                        // Fully opaque - direct copy
                        output.setPixel(out_x, out_y, src_pixel);
                    } else {
                        // Alpha blending
                        const dst_pixel = output.getPixel(out_x, out_y);
                        const blended = blendPixels(dst_pixel, src_pixel, alpha);
                        output.setPixel(out_x, out_y, blended);
                    }
                }
            }
        }
    }

    /// Blend two pixels with alpha
    fn blendPixels(dst: [4]u8, src: [4]u8, global_alpha: u8) [4]u8 {
        const src_alpha = (@as(u32, src[3]) * @as(u32, global_alpha)) / 255;
        const inv_alpha = 255 - src_alpha;

        return .{
            @intCast(((@as(u32, src[0]) * src_alpha) + (@as(u32, dst[0]) * inv_alpha)) / 255),
            @intCast(((@as(u32, src[1]) * src_alpha) + (@as(u32, dst[1]) * inv_alpha)) / 255),
            @intCast(((@as(u32, src[2]) * src_alpha) + (@as(u32, dst[2]) * inv_alpha)) / 255),
            @intCast(@max(dst[3], src_alpha)),
        };
    }

    /// Apply alpha to a region
    fn applyAlpha(surface: *Surface, rect: Rectangle, alpha: u8) !void {
        if (alpha == 255) return;

        var y: u32 = 0;
        while (y < rect.height) : (y += 1) {
            const surf_y = rect.y + y;
            if (surf_y >= surface.height) break;

            var x: u32 = 0;
            while (x < rect.width) : (x += 1) {
                const surf_x = rect.x + x;
                if (surf_x >= surface.width) break;

                var pixel = surface.getPixel(surf_x, surf_y);
                pixel[3] = @intCast((@as(u32, pixel[3]) * @as(u32, alpha)) / 255);
                surface.setPixel(surf_x, surf_y, pixel);
            }
        }
    }
};

/// Scaler for image resize operations
pub const Scaler = struct {
    pub fn scale(
        output: *Surface,
        src: *const Surface,
        src_rect: Rectangle,
        dst_rect: Rectangle,
    ) !void {
        // Use bilinear interpolation for scaling
        var dst_y: u32 = 0;
        while (dst_y < dst_rect.height) : (dst_y += 1) {
            const out_y = dst_rect.y + dst_y;
            if (out_y >= output.height) break;

            // Calculate source Y coordinate with sub-pixel precision
            const src_y_f = @as(f32, @floatFromInt(dst_y)) * @as(f32, @floatFromInt(src_rect.height)) / @as(f32, @floatFromInt(dst_rect.height));
            const src_y0 = @as(u32, @intFromFloat(src_y_f));
            const src_y1 = @min(src_y0 + 1, src_rect.height - 1);
            const y_frac = src_y_f - @as(f32, @floatFromInt(src_y0));

            var dst_x: u32 = 0;
            while (dst_x < dst_rect.width) : (dst_x += 1) {
                const out_x = dst_rect.x + dst_x;
                if (out_x >= output.width) break;

                // Calculate source X coordinate with sub-pixel precision
                const src_x_f = @as(f32, @floatFromInt(dst_x)) * @as(f32, @floatFromInt(src_rect.width)) / @as(f32, @floatFromInt(dst_rect.width));
                const src_x0 = @as(u32, @intFromFloat(src_x_f));
                const src_x1 = @min(src_x0 + 1, src_rect.width - 1);
                const x_frac = src_x_f - @as(f32, @floatFromInt(src_x0));

                // Bilinear interpolation: sample 2x2 pixels
                const p00 = src.getPixel(src_rect.x + src_x0, src_rect.y + src_y0);
                const p10 = src.getPixel(src_rect.x + src_x1, src_rect.y + src_y0);
                const p01 = src.getPixel(src_rect.x + src_x0, src_rect.y + src_y1);
                const p11 = src.getPixel(src_rect.x + src_x1, src_rect.y + src_y1);

                const interpolated = bilinearInterpolate(p00, p10, p01, p11, x_frac, y_frac);
                output.setPixel(out_x, out_y, interpolated);
            }
        }
    }

    /// Bilinear interpolation of 4 pixels
    fn bilinearInterpolate(
        p00: [4]u8,
        p10: [4]u8,
        p01: [4]u8,
        p11: [4]u8,
        x_frac: f32,
        y_frac: f32,
    ) [4]u8 {
        var result: [4]u8 = undefined;

        for (0..4) |i| {
            const top = lerp(@as(f32, @floatFromInt(p00[i])), @as(f32, @floatFromInt(p10[i])), x_frac);
            const bottom = lerp(@as(f32, @floatFromInt(p01[i])), @as(f32, @floatFromInt(p11[i])), x_frac);
            const final = lerp(top, bottom, y_frac);
            result[i] = @intFromFloat(@max(0.0, @min(255.0, final)));
        }

        return result;
    }

    /// Linear interpolation
    fn lerp(a: f32, b: f32, t: f32) f32 {
        return a + (b - a) * t;
    }
};
