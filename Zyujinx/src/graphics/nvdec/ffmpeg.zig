const std = @import("std");
const c = @cImport({
    @cInclude("libavcodec/avcodec.h");
    @cInclude("libavutil/log.h");
    @cInclude("libavutil/opt.h");
});
const video = @import("../../video.zig");
const common = @import("../../../common.zig");
const Allocator = std.mem.Allocator;

/// FFmpeg-based video decoder context
pub const FFmpegContext = struct {
    allocator: Allocator,

    // FFmpeg structures
    codec: ?*c.AVCodec,
    context: ?*c.AVCodecContext,
    packet: ?*c.AVPacket,
    frame: ?*c.AVFrame,

    codec_id: c.AVCodecID,

    const Self = @This();

    /// Initialize FFmpeg decoder with specified codec
    pub fn init(allocator: Allocator, codec_id: CodecId) !*Self {
        var self = try allocator.create(Self);
        errdefer allocator.destroy(self);

        const av_codec_id = codec_id.toAVCodecID();

        self.* = .{
            .allocator = allocator,
            .codec = null,
            .context = null,
            .packet = null,
            .frame = null,
            .codec_id = av_codec_id,
        };

        // Setup logging
        setupLogging();

        // Find decoder
        self.codec = c.avcodec_find_decoder(av_codec_id);
        if (self.codec == null) {
            common.log.err("FFmpeg: Codec not found for codec_id {}", .{codec_id});
            return error.CodecNotFound;
        }

        // Allocate codec context
        self.context = c.avcodec_alloc_context3(self.codec);
        if (self.context == null) {
            common.log.err("FFmpeg: Failed to allocate codec context", .{});
            return error.AllocationFailed;
        }

        // Open codec
        if (c.avcodec_open2(self.context, self.codec, null) < 0) {
            common.log.err("FFmpeg: Failed to open codec", .{});
            return error.CodecOpenFailed;
        }

        // Allocate packet
        self.packet = c.av_packet_alloc();
        if (self.packet == null) {
            common.log.err("FFmpeg: Failed to allocate packet", .{});
            return error.AllocationFailed;
        }

        // Allocate frame
        self.frame = c.av_frame_alloc();
        if (self.frame == null) {
            common.log.err("FFmpeg: Failed to allocate frame", .{});
            return error.AllocationFailed;
        }

        return self;
    }

    pub fn deinit(self: *Self) void {
        if (self.frame) |frame| c.av_frame_free(@ptrCast(&frame));
        if (self.packet) |packet| c.av_packet_free(@ptrCast(&packet));
        if (self.context) |ctx| c.avcodec_free_context(@ptrCast(&ctx));
        self.allocator.destroy(self);
    }

    /// Decode a video frame from bitstream
    pub fn decode(self: *Self, bitstream: []const u8, surface: *video.Surface) !bool {
        if (self.packet == null or self.context == null or self.frame == null) {
            return error.NotInitialized;
        }

        // Setup packet with bitstream data
        self.packet.?.data = @constCast(bitstream.ptr);
        self.packet.?.size = @intCast(bitstream.len);

        // Send packet to decoder
        var ret = c.avcodec_send_packet(self.context, self.packet);
        if (ret < 0) {
            common.log.err("FFmpeg: Error sending packet to decoder: {}", .{ret});
            return false;
        }

        // Receive decoded frame
        ret = c.avcodec_receive_frame(self.context, self.frame);
        if (ret == c.AVERROR(c.EAGAIN) or ret == c.AVERROR_EOF) {
            return false; // Need more data or end of stream
        } else if (ret < 0) {
            common.log.err("FFmpeg: Error receiving frame from decoder: {}", .{ret});
            return false;
        }

        // Copy frame data to surface
        try self.copySurface(self.frame.?, surface);

        // Unref frame for next use
        c.av_frame_unref(self.frame);

        return true;
    }

    /// Copy AVFrame data to Surface
    fn copySurface(self: *Self, frame: *c.AVFrame, surface: *video.Surface) !void {
        _ = self;

        // Copy luma plane
        if (frame.data[0]) |luma_data| {
            const luma_linesize: usize = @intCast(frame.linesize[0]);
            const height: usize = @intCast(frame.height);

            for (0..height) |y| {
                const src_offset = y * luma_linesize;
                const dst_offset = y * surface.luma_stride;
                const line = luma_data[src_offset .. src_offset + surface.width];
                @memcpy(surface.luma_data[dst_offset .. dst_offset + surface.width], line);
            }
        }

        // Copy chroma planes (assuming NV12 format)
        if (frame.data[1]) |chroma_data| {
            const chroma_linesize: usize = @intCast(frame.linesize[1]);
            const chroma_height: usize = @intCast(frame.height / 2);

            for (0..chroma_height) |y| {
                const src_offset = y * chroma_linesize;
                const dst_offset = y * surface.chroma_stride;
                const line = chroma_data[src_offset .. src_offset + surface.width];
                @memcpy(surface.chroma_data[dst_offset .. dst_offset + surface.width], line);
            }
        }
    }

    /// Flush decoder state
    pub fn flush(self: *Self) void {
        if (self.context) |ctx| {
            c.avcodec_flush_buffers(ctx);
        }
    }

    /// Setup FFmpeg logging callback
    fn setupLogging() void {
        c.av_log_set_level(c.AV_LOG_MAX_OFFSET);
        c.av_log_set_callback(logCallback);
    }

    /// FFmpeg log callback
    fn logCallback(
        ptr: ?*anyopaque,
        level: c_int,
        fmt: [*c]const u8,
        vl: ?*std.c.va_list,
    ) callconv(.C) void {
        if (level > c.av_log_get_level()) return;

        var line_buffer: [1024]u8 = undefined;
        var print_prefix: c_int = 1;

        _ = c.av_log_format_line(ptr, level, fmt, vl, &line_buffer, 1024, &print_prefix);

        const line = std.mem.sliceTo(&line_buffer, 0);
        const trimmed = std.mem.trim(u8, line, " \t\n\r");

        switch (level) {
            c.AV_LOG_PANIC, c.AV_LOG_FATAL, c.AV_LOG_ERROR => {
                common.log.err("FFmpeg: {s}", .{trimmed});
            },
            c.AV_LOG_WARNING => {
                common.log.warn("FFmpeg: {s}", .{trimmed});
            },
            c.AV_LOG_INFO => {
                common.log.info("FFmpeg: {s}", .{trimmed});
            },
            else => {
                common.log.debug("FFmpeg: {s}", .{trimmed});
            },
        }
    }
};

/// Codec identifier enumeration
pub const CodecId = enum {
    H264,
    H265,
    VP8,
    VP9,

    pub fn toAVCodecID(self: CodecId) c.AVCodecID {
        return switch (self) {
            .H264 => c.AV_CODEC_ID_H264,
            .H265 => c.AV_CODEC_ID_HEVC,
            .VP8 => c.AV_CODEC_ID_VP8,
            .VP9 => c.AV_CODEC_ID_VP9,
        };
    }
};

/// H.264 decoder using FFmpeg
pub const H264Decoder = struct {
    context: *FFmpegContext,

    pub fn init(allocator: Allocator) !*H264Decoder {
        var self = try allocator.create(H264Decoder);
        errdefer allocator.destroy(self);

        self.context = try FFmpegContext.init(allocator, .H264);
        return self;
    }

    pub fn deinit(self: *H264Decoder) void {
        self.context.deinit();
        self.context.allocator.destroy(self);
    }

    pub fn decode(self: *H264Decoder, bitstream: []const u8, surface: *video.Surface) !bool {
        return self.context.decode(bitstream, surface);
    }

    pub fn flush(self: *H264Decoder) void {
        self.context.flush();
    }
};

/// H.265/HEVC decoder using FFmpeg
pub const H265Decoder = struct {
    context: *FFmpegContext,

    pub fn init(allocator: Allocator) !*H265Decoder {
        var self = try allocator.create(H265Decoder);
        errdefer allocator.destroy(self);

        self.context = try FFmpegContext.init(allocator, .H265);
        return self;
    }

    pub fn deinit(self: *H265Decoder) void {
        self.context.deinit();
        self.context.allocator.destroy(self);
    }

    pub fn decode(self: *H265Decoder, bitstream: []const u8, surface: *video.Surface) !bool {
        return self.context.decode(bitstream, surface);
    }

    pub fn flush(self: *H265Decoder) void {
        self.context.flush();
    }
};

/// VP8 decoder using FFmpeg
pub const VP8Decoder = struct {
    context: *FFmpegContext,

    pub fn init(allocator: Allocator) !*VP8Decoder {
        var self = try allocator.create(VP8Decoder);
        errdefer allocator.destroy(self);

        self.context = try FFmpegContext.init(allocator, .VP8);
        return self;
    }

    pub fn deinit(self: *VP8Decoder) void {
        self.context.deinit();
        self.context.allocator.destroy(self);
    }

    pub fn decode(self: *VP8Decoder, bitstream: []const u8, surface: *video.Surface) !bool {
        return self.context.decode(bitstream, surface);
    }

    pub fn flush(self: *VP8Decoder) void {
        self.context.flush();
    }
};
