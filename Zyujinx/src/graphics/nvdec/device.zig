const std = @import("std");
const device = @import("../device.zig");
const video = @import("../video.zig");
const common = @import("../../common.zig");
const Allocator = std.mem.Allocator;

/// NVDEC (NVIDIA Video Decoder) device implementation
pub const NvdecDevice = struct {
    allocator: Allocator,

    // Resource management
    resource_manager: *ResourceManager,
    device_state: *device.DeviceState(NvdecRegisters),

    // Context management
    contexts: std.AutoHashMap(i64, *NvdecDecoderContext),
    current_context: ?*NvdecDecoderContext,
    next_context_id: std.atomic.Value(i64),
    context_mutex: std.Thread.Mutex,

    const Self = @This();

    pub fn init(allocator: Allocator, memory_manager: *device.DeviceMemoryManager) !*Self {
        const self = try allocator.create(Self);
        errdefer allocator.destroy(self);

        // Setup callbacks for device state
        var callbacks = std.StringHashMap(device.RwCallback).init(allocator);
        defer callbacks.deinit();

        // Register execute callback
        try callbacks.put("execute", .{
            .read = null,
            .write = struct {
                fn callback(data: u32) void {
                    _ = data;
                    // Execute will be handled in the write callback below
                }
            }.callback,
        });

        self.* = .{
            .allocator = allocator,
            .resource_manager = try ResourceManager.init(allocator, memory_manager),
            .device_state = try device.DeviceState(NvdecRegisters).init(allocator, callbacks, null),
            .contexts = std.AutoHashMap(i64, *NvdecDecoderContext).init(allocator),
            .current_context = null,
            .next_context_id = std.atomic.Value(i64).init(0),
            .context_mutex = .{},
        };

        return self;
    }

    pub fn deinit(self: *Self) void {
        var iter = self.contexts.valueIterator();
        while (iter.next()) |ctx| {
            ctx.*.deinit();
        }
        self.contexts.deinit();
        self.resource_manager.deinit();
        self.device_state.deinit();
        self.allocator.destroy(self);
    }

    /// Create a new decoder context
    pub fn createContext(self: *Self) i64 {
        const id = self.next_context_id.fetchAdd(1, .seq_cst);
        const ctx = NvdecDecoderContext.init(self.allocator) catch return -1;

        self.context_mutex.lock();
        defer self.context_mutex.unlock();

        self.contexts.put(id, ctx) catch {
            ctx.deinit();
            return -1;
        };

        return id;
    }

    /// Destroy a decoder context
    pub fn destroyContext(self: *Self, context_id: i64) void {
        self.context_mutex.lock();
        defer self.context_mutex.unlock();

        if (self.contexts.fetchRemove(context_id)) |kv| {
            kv.value.deinit();
        }

        self.resource_manager.cache.trim();
    }

    /// Bind a context as the current active context
    pub fn bindContext(self: *Self, context_id: i64) void {
        self.context_mutex.lock();
        defer self.context_mutex.unlock();

        self.current_context = self.contexts.get(context_id);
    }

    /// Read from device register
    pub fn read(self: *Self, offset: i32) i32 {
        return self.device_state.read(offset);
    }

    /// Write to device register
    pub fn write(self: *Self, offset: i32, data: i32) void {
        self.device_state.write(offset, data);
    }

    /// Execute decode operation
    pub fn execute(self: *Self) void {
        const app_id: ApplicationId = @enumFromInt(self.device_state.state.set_application_id);
        self.decode(app_id);
    }

    /// Decode video frame based on codec type
    fn decode(self: *Self, application_id: ApplicationId) void {
        if (self.current_context == null) {
            common.log.err("NVDEC: No active context for decode", .{});
            return;
        }

        switch (application_id) {
            .H264 => H264Decoder.decode(self.current_context.?, self.resource_manager, &self.device_state.state),
            .Vp8 => Vp8Decoder.decode(self.current_context.?, self.resource_manager, &self.device_state.state),
            .Vp9 => Vp9Decoder.decode(self.current_context.?, self.resource_manager, &self.device_state.state),
            else => common.log.err("NVDEC: Unsupported codec {}", .{application_id}),
        }
    }

    /// Convert to IDeviceStateWithContext interface
    pub fn asContextDevice(self: *Self) *device.IDeviceStateWithContext {
        return @ptrCast(self);
    }
};

/// Application (codec) identifier
pub const ApplicationId = enum(u32) {
    H264 = 1,
    Vp8 = 2,
    Vp9 = 3,
    H265 = 4,
    _,
};

/// NVDEC hardware registers
pub const NvdecRegisters = struct {
    set_application_id: u32,
    set_drv_pic_setup_offset: u64,
    set_in_buf_base_offset: u64,
    set_picture_luma_offset: [8]u32,
    set_picture_chroma_offset: [8]u32,
    execute: u32,

    pub fn init() NvdecRegisters {
        return .{
            .set_application_id = 0,
            .set_drv_pic_setup_offset = 0,
            .set_in_buf_base_offset = 0,
            .set_picture_luma_offset = [_]u32{0} ** 8,
            .set_picture_chroma_offset = [_]u32{0} ** 8,
            .execute = 0,
        };
    }
};

/// Decoder context holding codec-specific state
pub const NvdecDecoderContext = struct {
    allocator: Allocator,

    // Codec-specific decoders
    h264_decoder: ?*video.H264Decoder,
    vp8_decoder: ?*video.Vp8Decoder,
    vp9_decoder: ?*video.Vp9Decoder,

    mutex: std.Thread.Mutex,

    const Self = @This();

    pub fn init(allocator: Allocator) !*Self {
        const self = try allocator.create(Self);
        self.* = .{
            .allocator = allocator,
            .h264_decoder = null,
            .vp8_decoder = null,
            .vp9_decoder = null,
            .mutex = .{},
        };
        return self;
    }

    pub fn deinit(self: *Self) void {
        if (self.h264_decoder) |d| d.deinit();
        if (self.vp8_decoder) |d| d.deinit();
        if (self.vp9_decoder) |d| d.deinit();
        self.allocator.destroy(self);
    }

    /// Get or create H.264 decoder
    pub fn getH264Decoder(self: *Self) !*video.H264Decoder {
        self.mutex.lock();
        defer self.mutex.unlock();

        if (self.h264_decoder == null) {
            self.h264_decoder = try video.H264Decoder.init(self.allocator);
        }
        return self.h264_decoder.?;
    }

    /// Get or create VP8 decoder
    pub fn getVp8Decoder(self: *Self) !*video.Vp8Decoder {
        self.mutex.lock();
        defer self.mutex.unlock();

        if (self.vp8_decoder == null) {
            self.vp8_decoder = try video.Vp8Decoder.init(self.allocator);
        }
        return self.vp8_decoder.?;
    }

    /// Get or create VP9 decoder
    pub fn getVp9Decoder(self: *Self) !*video.Vp9Decoder {
        self.mutex.lock();
        defer self.mutex.unlock();

        if (self.vp9_decoder == null) {
            self.vp9_decoder = try video.Vp9Decoder.init(self.allocator);
        }
        return self.vp9_decoder.?;
    }
};

/// H.264 decoder implementation
pub const H264Decoder = struct {
    const mb_size_in_pixels = 16;

    pub fn decode(context: *NvdecDecoderContext, rm: *ResourceManager, state: *NvdecRegisters) void {
        // Read picture info from device memory
        const picture_info = rm.memory_manager.deviceRead(PictureInfo, state.set_drv_pic_setup_offset) catch {
            common.log.err("H264: Failed to read picture info", .{});
            return;
        };

        // Get bitstream data
        const bitstream = rm.memory_manager.deviceGetSpan(state.set_in_buf_base_offset, picture_info.bitstream_size) catch {
            common.log.err("H264: Failed to read bitstream", .{});
            return;
        };

        // Calculate dimensions
        const width = picture_info.pic_width_in_mbs * mb_size_in_pixels;
        const height = picture_info.pic_height_in_mbs * mb_size_in_pixels;

        const surface_index = picture_info.output_surface_index;
        const luma_offset = state.set_picture_luma_offset[surface_index];
        const chroma_offset = state.set_picture_chroma_offset[surface_index];

        // Get decoder and output surface
        const decoder = context.getH264Decoder() catch {
            common.log.err("H264: Failed to get decoder", .{});
            return;
        };

        const output_surface = rm.cache.get(decoder, 0, 0, width, height) catch {
            common.log.err("H264: Failed to get output surface", .{});
            return;
        };
        defer rm.cache.put(output_surface);

        // Decode frame using FFmpeg H.264 decoder
        if (decoder.decode(bitstream, output_surface) catch false) {
            if (output_surface.field == .Progressive) {
                SurfaceWriter.write(
                    rm.memory_manager,
                    output_surface,
                    luma_offset + picture_info.luma_frame_offset,
                    chroma_offset + picture_info.chroma_frame_offset,
                ) catch |err| {
                    common.log.err("H264: Failed to write surface: {}", .{err});
                };
            } else {
                SurfaceWriter.writeInterlaced(
                    rm.memory_manager,
                    output_surface,
                    luma_offset + picture_info.luma_top_field_offset,
                    chroma_offset + picture_info.chroma_top_field_offset,
                    luma_offset + picture_info.luma_bottom_field_offset,
                    chroma_offset + picture_info.chroma_bottom_field_offset,
                ) catch |err| {
                    common.log.err("H264: Failed to write interlaced surface: {}", .{err});
                };
            }
        } else {
            common.log.err("H264: Decode failed", .{});
        }
    }
};

/// VP8 decoder implementation
pub const Vp8Decoder = struct {
    pub fn decode(context: *NvdecDecoderContext, rm: *ResourceManager, state: *NvdecRegisters) void {
        // Read picture info from device memory
        const picture_info = rm.memory_manager.deviceRead(Vp8PictureInfo, state.set_drv_pic_setup_offset) catch {
            common.log.err("VP8: Failed to read picture info", .{});
            return;
        };

        // Get bitstream data
        const bitstream = rm.memory_manager.deviceGetSpan(state.set_in_buf_base_offset, picture_info.bitstream_size) catch {
            common.log.err("VP8: Failed to read bitstream", .{});
            return;
        };

        const width = picture_info.width;
        const height = picture_info.height;
        const surface_index = picture_info.output_surface_index;
        const luma_offset = state.set_picture_luma_offset[surface_index];
        const chroma_offset = state.set_picture_chroma_offset[surface_index];

        // Get decoder and output surface
        const decoder = context.getVp8Decoder() catch {
            common.log.err("VP8: Failed to get decoder", .{});
            return;
        };

        const output_surface = rm.cache.get(decoder, 0, 0, width, height) catch {
            common.log.err("VP8: Failed to get output surface", .{});
            return;
        };
        defer rm.cache.put(output_surface);

        // Decode frame using FFmpeg VP8 decoder
        if (decoder.decode(bitstream, output_surface) catch false) {
            SurfaceWriter.write(
                rm.memory_manager,
                output_surface,
                luma_offset + picture_info.luma_frame_offset,
                chroma_offset + picture_info.chroma_frame_offset,
            ) catch |err| {
                common.log.err("VP8: Failed to write surface: {}", .{err});
            };
        } else {
            common.log.err("VP8: Decode failed", .{});
        }
    }
};

/// VP9 decoder implementation
pub const Vp9Decoder = struct {
    pub fn decode(context: *NvdecDecoderContext, rm: *ResourceManager, state: *NvdecRegisters) void {
        // Read extended picture info from device memory
        const picture_info_ext = rm.memory_manager.deviceRead(Vp9PictureInfoExt, state.set_drv_pic_setup_offset) catch {
            common.log.err("VP9: Failed to read picture info", .{});
            return;
        };

        // Get bitstream data
        const bitstream = rm.memory_manager.deviceGetSpan(state.set_in_buf_base_offset, picture_info_ext.bitstream_size) catch {
            common.log.err("VP9: Failed to read bitstream", .{});
            return;
        };

        const width = picture_info_ext.base.width;
        const height = picture_info_ext.base.height;
        const surface_index = picture_info_ext.output_surface_index;
        const luma_offset = state.set_picture_luma_offset[surface_index];
        const chroma_offset = state.set_picture_chroma_offset[surface_index];

        // Get decoder and output surface
        const decoder = context.getVp9Decoder() catch {
            common.log.err("VP9: Failed to get decoder", .{});
            return;
        };

        const output_surface = rm.cache.get(decoder, 0, 0, width, height) catch {
            common.log.err("VP9: Failed to get output surface", .{});
            return;
        };
        defer rm.cache.put(output_surface);

        // Allocate motion vector buffers
        const mv_count = ((width + 63) / 64) * ((height + 63) / 64) * 8 * 8; // 8x8 blocks
        const mvs_in = rm.allocator.alloc(video.Vp9MvRef, mv_count) catch {
            common.log.err("VP9: Failed to allocate input MVs", .{});
            return;
        };
        defer rm.allocator.free(mvs_in);
        @memset(mvs_in, std.mem.zeroes(video.Vp9MvRef));

        const mvs_out = rm.allocator.alloc(video.Vp9MvRef, mv_count) catch {
            common.log.err("VP9: Failed to allocate output MVs", .{});
            return;
        };
        defer rm.allocator.free(mvs_out);

        // Decode frame using VP9 decoder
        if (decoder.decode(&picture_info_ext.base, output_surface, bitstream, mvs_in, mvs_out) catch false) {
            SurfaceWriter.write(
                rm.memory_manager,
                output_surface,
                luma_offset,
                chroma_offset,
            ) catch |err| {
                common.log.err("VP9: Failed to write surface: {}", .{err});
            };
        } else {
            common.log.err("VP9: Decode failed", .{});
        }
    }
};

/// Extended device memory manager with additional helper methods
pub const DeviceMemoryManagerExt = struct {
    base: *device.DeviceMemoryManager,
    allocator: Allocator,

    /// Read a structure from device memory
    pub fn deviceRead(self: *DeviceMemoryManagerExt, comptime T: type, offset: u64) !T {
        const data = self.base.translate(offset) orelse return error.InvalidAddress;
        if (data.len < @sizeOf(T)) return error.BufferTooSmall;

        const ptr: *const T = @ptrCast(@alignCast(data.ptr));
        return ptr.*;
    }

    /// Get a span of bytes from device memory
    pub fn deviceGetSpan(self: *DeviceMemoryManagerExt, offset: u64, size: u32) ![]const u8 {
        const data = self.base.translate(offset) orelse return error.InvalidAddress;
        if (data.len < size) return error.BufferTooSmall;
        return data[0..size];
    }

    /// Write data to device memory
    pub fn write(self: *DeviceMemoryManagerExt, offset: u32, data: []const u8) !void {
        const mem = self.base.translate(offset) orelse return error.InvalidAddress;
        if (mem.len < data.len) return error.BufferTooSmall;
        @memcpy(mem[0..data.len], data);
    }
};

/// Resource manager for video surfaces
pub const ResourceManager = struct {
    allocator: Allocator,
    memory_manager: *DeviceMemoryManagerExt,
    cache: *SurfaceCache,

    pub fn init(allocator: Allocator, memory_manager: *device.DeviceMemoryManager) !*ResourceManager {
        const self = try allocator.create(ResourceManager);

        // Wrap the device memory manager with extensions
        const ext_mm = try allocator.create(DeviceMemoryManagerExt);
        ext_mm.* = .{
            .base = memory_manager,
            .allocator = allocator,
        };

        self.* = .{
            .allocator = allocator,
            .memory_manager = ext_mm,
            .cache = try SurfaceCache.init(allocator, ext_mm),
        };
        return self;
    }

    pub fn deinit(self: *ResourceManager) void {
        self.cache.deinit();
        self.allocator.destroy(self.memory_manager);
        self.allocator.destroy(self);
    }
};

/// Surface cache for decoded frames
pub const SurfaceCache = struct {
    allocator: Allocator,
    memory_manager: *DeviceMemoryManagerExt,

    // Surface pool for reuse
    free_surfaces: std.ArrayList(*video.Surface),
    active_surfaces: std.ArrayList(*video.Surface),
    max_cached: usize,
    mutex: std.Thread.Mutex,

    pub fn init(allocator: Allocator, memory_manager: *DeviceMemoryManagerExt) !*SurfaceCache {
        const self = try allocator.create(SurfaceCache);
        self.* = .{
            .allocator = allocator,
            .memory_manager = memory_manager,
            .free_surfaces = std.ArrayList(*video.Surface).init(allocator),
            .active_surfaces = std.ArrayList(*video.Surface).init(allocator),
            .max_cached = 16, // Cache up to 16 surfaces
            .mutex = .{},
        };
        return self;
    }

    pub fn deinit(self: *SurfaceCache) void {
        // Free all surfaces
        for (self.free_surfaces.items) |surface| {
            surface.deinit();
        }
        self.free_surfaces.deinit();

        for (self.active_surfaces.items) |surface| {
            surface.deinit();
        }
        self.active_surfaces.deinit();

        self.allocator.destroy(self);
    }

    pub fn get(self: *SurfaceCache, decoder: anytype, x: u32, y: u32, width: u32, height: u32) !*video.Surface {
        _ = decoder;
        _ = x;
        _ = y;

        self.mutex.lock();
        defer self.mutex.unlock();

        // Try to reuse a free surface with matching dimensions
        var i: usize = 0;
        while (i < self.free_surfaces.items.len) {
            const surface = self.free_surfaces.items[i];
            if (surface.width == width and surface.height == height) {
                // Reuse this surface
                _ = self.free_surfaces.swapRemove(i);
                try self.active_surfaces.append(surface);
                return surface;
            }
            i += 1;
        }

        // No suitable surface found, allocate a new one
        const surface = try video.Surface.init(self.allocator, width, height);
        try self.active_surfaces.append(surface);
        return surface;
    }

    pub fn put(self: *SurfaceCache, surface: *video.Surface) void {
        self.mutex.lock();
        defer self.mutex.unlock();

        // Remove from active list
        for (self.active_surfaces.items, 0..) |s, i| {
            if (s == surface) {
                _ = self.active_surfaces.swapRemove(i);
                break;
            }
        }

        // Add to free list if under limit, otherwise destroy
        if (self.free_surfaces.items.len < self.max_cached) {
            self.free_surfaces.append(surface) catch {
                // If append fails, just destroy the surface
                surface.deinit();
            };
        } else {
            surface.deinit();
        }
    }

    pub fn trim(self: *SurfaceCache) void {
        self.mutex.lock();
        defer self.mutex.unlock();

        // Free half of the cached surfaces to reduce memory usage
        const to_free = self.free_surfaces.items.len / 2;
        var i: usize = 0;
        while (i < to_free and self.free_surfaces.items.len > 0) : (i += 1) {
            const surface = self.free_surfaces.pop();
            surface.deinit();
        }
    }
};

/// Surface writer for output to device memory
pub const SurfaceWriter = struct {
    pub fn write(mm: *DeviceMemoryManagerExt, surface: *video.Surface, luma_offset: u32, chroma_offset: u32) !void {
        // Write luma plane
        const luma_size = surface.width * surface.height;
        try mm.write(luma_offset, surface.luma_data[0..luma_size]);

        // Write chroma plane (NV12 format - already interleaved UV)
        const chroma_size = surface.width * surface.height / 2;
        try mm.write(chroma_offset, surface.chroma_data[0..chroma_size]);
    }

    pub fn writeInterlaced(
        mm: *DeviceMemoryManagerExt,
        surface: *video.Surface,
        luma_top: u32,
        chroma_top: u32,
        luma_bottom: u32,
        chroma_bottom: u32,
    ) !void {
        const field_height = surface.height / 2;
        const field_luma_size = surface.width * field_height;
        const field_chroma_size = surface.width * field_height / 2;

        // Write top field luma (even lines)
        var top_luma = try mm.allocator.alloc(u8, field_luma_size);
        defer mm.allocator.free(top_luma);
        var i: usize = 0;
        while (i < field_height) : (i += 1) {
            const src_offset = i * 2 * surface.width;
            const dst_offset = i * surface.width;
            @memcpy(top_luma[dst_offset .. dst_offset + surface.width], surface.luma_data[src_offset .. src_offset + surface.width]);
        }
        try mm.write(luma_top, top_luma);

        // Write bottom field luma (odd lines)
        var bottom_luma = try mm.allocator.alloc(u8, field_luma_size);
        defer mm.allocator.free(bottom_luma);
        i = 0;
        while (i < field_height) : (i += 1) {
            const src_offset = (i * 2 + 1) * surface.width;
            const dst_offset = i * surface.width;
            @memcpy(bottom_luma[dst_offset .. dst_offset + surface.width], surface.luma_data[src_offset .. src_offset + surface.width]);
        }
        try mm.write(luma_bottom, bottom_luma);

        // Write top field chroma (even lines, NV12 already interleaved)
        var top_chroma = try mm.allocator.alloc(u8, field_chroma_size);
        defer mm.allocator.free(top_chroma);
        i = 0;
        while (i < field_height / 2) : (i += 1) {
            const src_offset = i * 2 * surface.width;
            const dst_offset = i * surface.width;
            @memcpy(top_chroma[dst_offset .. dst_offset + surface.width], surface.chroma_data[src_offset .. src_offset + surface.width]);
        }
        try mm.write(chroma_top, top_chroma);

        // Write bottom field chroma (odd lines)
        var bottom_chroma = try mm.allocator.alloc(u8, field_chroma_size);
        defer mm.allocator.free(bottom_chroma);
        i = 0;
        while (i < field_height / 2) : (i += 1) {
            const src_offset = (i * 2 + 1) * surface.width;
            const dst_offset = i * surface.width;
            @memcpy(bottom_chroma[dst_offset .. dst_offset + surface.width], surface.chroma_data[src_offset .. src_offset + surface.width]);
        }
        try mm.write(chroma_bottom, bottom_chroma);
    }
};

/// Picture information structure for H.264
pub const PictureInfo = struct {
    bitstream_size: u32,
    pic_width_in_mbs: u32,
    pic_height_in_mbs: u32,
    output_surface_index: usize,
    luma_frame_offset: u32,
    chroma_frame_offset: u32,
    luma_top_field_offset: u32,
    chroma_top_field_offset: u32,
    luma_bottom_field_offset: u32,
    chroma_bottom_field_offset: u32,

    pub fn convert(self: *const PictureInfo) video.H264PictureInfo {
        var info = video.H264PictureInfo.init();
        info.pic_width_in_mbs = self.pic_width_in_mbs;
        info.pic_height_in_mbs = self.pic_height_in_mbs;
        return info;
    }
};

/// Picture information structure for VP8
pub const Vp8PictureInfo = struct {
    bitstream_size: u32,
    width: u32,
    height: u32,
    output_surface_index: usize,
    luma_frame_offset: u32,
    chroma_frame_offset: u32,
    key_frame: bool,
    version: u8,

    pub fn convert(self: *const Vp8PictureInfo) video.Vp8PictureInfo {
        var info = video.Vp8PictureInfo.init();
        info.width = self.width;
        info.height = self.height;
        info.key_frame = self.key_frame;
        info.version = self.version;
        return info;
    }
};

/// Extended VP9 picture info with additional fields
pub const Vp9PictureInfoExt = struct {
    base: video.Vp9PictureInfo,
    bitstream_size: u32,
    output_surface_index: usize,
};
