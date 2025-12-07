//! SoundIo audio backend implementation for Zyujinx
//! Port of Ryujinx.Audio.Backends.SoundIo

const std = @import("std");
const backend = @import("../backend.zig");
const c = @cImport({
    @cInclude("soundio/soundio.h");
});

const Allocator = std.mem.Allocator;
const IHardwareDeviceDriver = backend.IHardwareDeviceDriver;
const IHardwareDeviceSession = backend.IHardwareDeviceSession;
const Direction = backend.Direction;
const SampleFormat = backend.SampleFormat;
const AudioBuffer = backend.AudioBuffer;

/// SoundIo audio buffer tracking structure
const SoundIoAudioBuffer = struct {
    driver_identifier: usize,
    sample_count: u64,
    sample_played: std.atomic.Value(u64),

    fn init(driver_identifier: usize, sample_count: u64) SoundIoAudioBuffer {
        return .{
            .driver_identifier = driver_identifier,
            .sample_count = sample_count,
            .sample_played = std.atomic.Value(u64).init(0),
        };
    }
};

/// Dynamic ring buffer for audio streaming (same as SDL2 backend)
const DynamicRingBuffer = struct {
    buffer: std.ArrayList(u8),
    read_pos: usize,
    write_pos: usize,
    mutex: std.Thread.Mutex,

    fn init(allocator: Allocator) DynamicRingBuffer {
        return .{
            .buffer = std.ArrayList(u8).init(allocator),
            .read_pos = 0,
            .write_pos = 0,
            .mutex = .{},
        };
    }

    fn deinit(self: *DynamicRingBuffer) void {
        self.buffer.deinit();
    }

    fn write(self: *DynamicRingBuffer, data: []const u8) !void {
        self.mutex.lock();
        defer self.mutex.unlock();

        try self.buffer.appendSlice(data);
        self.write_pos += data.len;
    }

    fn read(self: *DynamicRingBuffer, dest: []u8) usize {
        self.mutex.lock();
        defer self.mutex.unlock();

        const available = self.write_pos - self.read_pos;
        const to_read = @min(available, dest.len);

        if (to_read == 0) return 0;

        const buffer_offset = self.read_pos % self.buffer.items.len;
        @memcpy(dest[0..to_read], self.buffer.items[buffer_offset .. buffer_offset + to_read]);

        self.read_pos += to_read;

        if (self.read_pos > self.buffer.items.len) {
            self.buffer.clearRetainingCapacity();
            self.read_pos = 0;
            self.write_pos = 0;
        }

        return to_read;
    }

    fn length(self: *DynamicRingBuffer) usize {
        self.mutex.lock();
        defer self.mutex.unlock();
        return self.write_pos - self.read_pos;
    }
};

/// SoundIo device session
pub const SoundIoHardwareDeviceSession = struct {
    allocator: Allocator,
    driver: *SoundIoHardwareDeviceDriver,
    output_stream: ?*c.SoundIoOutStream,
    queued_buffers: std.fifo.LinearFifo(SoundIoAudioBuffer, .Dynamic),
    ring_buffer: DynamicRingBuffer,
    played_sample_count: std.atomic.Value(u64),
    volume: f32,
    sample_format: SampleFormat,
    sample_rate: u32,
    channel_count: u32,
    bytes_per_frame: u32,
    bytes_per_sample: u32,

    const Self = @This();

    pub fn init(
        allocator: Allocator,
        driver: *SoundIoHardwareDeviceDriver,
        sample_format: SampleFormat,
        sample_rate: u32,
        channel_count: u32,
    ) !*Self {
        const self = try allocator.create(Self);

        const bytes_per_sample = switch (sample_format) {
            .pcm_int8 => 1,
            .pcm_int16 => 2,
            .pcm_int24 => 3,
            .pcm_int32 => 4,
            .pcm_float => 4,
            else => return error.UnsupportedSampleFormat,
        };

        self.* = .{
            .allocator = allocator,
            .driver = driver,
            .output_stream = null,
            .queued_buffers = std.fifo.LinearFifo(SoundIoAudioBuffer, .Dynamic).init(allocator),
            .ring_buffer = DynamicRingBuffer.init(allocator),
            .played_sample_count = std.atomic.Value(u64).init(0),
            .volume = 1.0,
            .sample_format = sample_format,
            .sample_rate = sample_rate,
            .channel_count = channel_count,
            .bytes_per_frame = bytes_per_sample * channel_count,
            .bytes_per_sample = bytes_per_sample,
        };

        try self.setupOutputStream();
        return self;
    }

    fn getSoundIoFormat(format: SampleFormat) c.SoundIoFormat {
        return switch (format) {
            .pcm_int8 => c.SoundIoFormatS8,
            .pcm_int16 => c.SoundIoFormatS16LE,
            .pcm_int24 => c.SoundIoFormatS24LE,
            .pcm_int32 => c.SoundIoFormatS32LE,
            .pcm_float => c.SoundIoFormatFloat32LE,
            else => c.SoundIoFormatInvalid,
        };
    }

    fn setupOutputStream(self: *Self) !void {
        const stream = try self.driver.openStream(
            self.sample_format,
            self.sample_rate,
            self.channel_count,
        );

        stream.*.write_callback = writeCallback;
        stream.*.userdata = self;
        stream.*.software_latency = 0.0;

        const err = c.soundio_outstream_open(stream);
        if (err != 0) {
            c.soundio_outstream_destroy(stream);
            return error.SoundIoStreamOpenFailed;
        }

        self.output_stream = stream;
    }

    fn writeCallback(
        stream: [*c]c.SoundIoOutStream,
        frame_count_min: c_int,
        frame_count_max: c_int,
    ) callconv(.C) void {
        const self: *Self = @ptrCast(@alignCast(stream.*.userdata.?));
        self.update(@intCast(frame_count_min), @intCast(frame_count_max)) catch {};
    }

    fn update(self: *Self, min_frame_count: i32, max_frame_count: i32) !void {
        _ = min_frame_count;

        const stream = self.output_stream orelse return;
        const buffered_frames = self.ring_buffer.length() / self.bytes_per_frame;
        const frame_count = @min(buffered_frames, @as(usize, @intCast(max_frame_count)));

        if (frame_count == 0) return;

        var actual_frame_count: c_int = @intCast(frame_count);
        var areas: [*c]c.SoundIoChannelArea = undefined;

        const err = c.soundio_outstream_begin_write(stream, &areas, &actual_frame_count);
        if (err != 0) return error.SoundIoBeginWriteFailed;

        const samples_len = @as(usize, @intCast(actual_frame_count)) * self.bytes_per_frame;
        const samples = try self.allocator.alloc(u8, samples_len);
        defer self.allocator.free(samples);

        const read_count = self.ring_buffer.read(samples);
        if (read_count == 0) {
            _ = c.soundio_outstream_end_write(stream);
            return;
        }

        // Copy samples to output areas (simplified version - mono/stereo optimized)
        const channel_count: usize = @intCast(stream.*.layout.channel_count);

        if (channel_count == 1) {
            // Mono
            const area = areas[0];
            var frame: usize = 0;
            while (frame < actual_frame_count) : (frame += 1) {
                const src_offset = frame * self.bytes_per_frame;
                const dst_ptr = area.ptr + @as(usize, @intCast(frame * area.step));
                @memcpy(@as([*]u8, @ptrCast(dst_ptr))[0..self.bytes_per_sample], samples[src_offset .. src_offset + self.bytes_per_sample]);
            }
        } else if (channel_count == 2) {
            // Stereo
            var frame: usize = 0;
            while (frame < actual_frame_count) : (frame += 1) {
                const src_offset = frame * self.bytes_per_frame;
                for (0..2) |ch| {
                    const area = areas[ch];
                    const dst_ptr = area.ptr + @as(usize, @intCast(frame * area.step));
                    const sample_offset = src_offset + (ch * self.bytes_per_sample);
                    @memcpy(@as([*]u8, @ptrCast(dst_ptr))[0..self.bytes_per_sample], samples[sample_offset .. sample_offset + self.bytes_per_sample]);
                }
            }
        } else {
            // Generic multi-channel
            var frame: usize = 0;
            while (frame < actual_frame_count) : (frame += 1) {
                const src_offset = frame * self.bytes_per_frame;
                for (0..channel_count) |ch| {
                    const area = areas[ch];
                    const dst_ptr = area.ptr + @as(usize, @intCast(frame * area.step));
                    const sample_offset = src_offset + (ch * self.bytes_per_sample);
                    @memcpy(@as([*]u8, @ptrCast(dst_ptr))[0..self.bytes_per_sample], samples[sample_offset .. sample_offset + self.bytes_per_sample]);
                }
            }
        }

        _ = c.soundio_outstream_end_write(stream);

        // Update playback tracking
        const sample_count = (@as(u64, @intCast(actual_frame_count)) * channel_count);
        var available_sample_count = sample_count;

        while (available_sample_count > 0) {
            const buffer_opt = self.queued_buffers.peekItem(0);
            if (buffer_opt == null) break;

            const driver_buffer = buffer_opt.?;
            const sample_still_needed = driver_buffer.sample_count - driver_buffer.sample_played.load(.monotonic);
            const played_audio_buffer_sample_count = @min(sample_still_needed, available_sample_count);

            _ = driver_buffer.sample_played.fetchAdd(played_audio_buffer_sample_count, .monotonic);
            available_sample_count -= played_audio_buffer_sample_count;

            if (driver_buffer.sample_played.load(.monotonic) == driver_buffer.sample_count) {
                _ = self.queued_buffers.readItem();
            }

            _ = self.played_sample_count.fetchAdd(played_audio_buffer_sample_count, .monotonic);
        }
    }

    pub fn prepareToClose(self: *Self) void {
        _ = self;
    }

    pub fn queueBuffer(self: *Self, buffer: AudioBuffer) void {
        const sample_count = backend.getSampleCount(buffer.data.len, self.sample_format, self.channel_count);
        const driver_buffer = SoundIoAudioBuffer.init(buffer.data_pointer, sample_count);

        self.ring_buffer.write(buffer.data) catch return;
        self.queued_buffers.writeItem(driver_buffer) catch return;
    }

    pub fn setVolume(self: *Self, volume: f32) void {
        self.volume = volume;
        if (self.output_stream) |stream| {
            stream.*.volume = self.driver.getVolume() * volume;
        }
    }

    pub fn getVolume(self: *Self) f32 {
        return self.volume;
    }

    pub fn updateMasterVolume(self: *Self, master_volume: f32) void {
        if (self.output_stream) |stream| {
            stream.*.volume = master_volume * self.volume;
        }
    }

    pub fn start(self: *Self) void {
        if (self.output_stream) |stream| {
            _ = c.soundio_outstream_start(stream);
            _ = c.soundio_outstream_pause(stream, 0);
        }
        self.driver.flushContextEvents();
    }

    pub fn stop(self: *Self) void {
        if (self.output_stream) |stream| {
            _ = c.soundio_outstream_pause(stream, 1);
        }
        self.driver.flushContextEvents();
    }

    pub fn unregisterBuffer(self: *Self, buffer: AudioBuffer) void {
        _ = self;
        _ = buffer;
    }

    pub fn wasBufferFullyConsumed(self: *Self, buffer: AudioBuffer) bool {
        const first_buffer = self.queued_buffers.peekItem(0);
        if (first_buffer == null) return true;
        return first_buffer.?.driver_identifier != buffer.data_pointer;
    }

    pub fn getPlayedSampleCount(self: *Self) u64 {
        return self.played_sample_count.load(.monotonic);
    }

    pub fn deinit(self: *Self) void {
        self.prepareToClose();
        self.stop();

        if (self.output_stream) |stream| {
            c.soundio_outstream_destroy(stream);
        }

        self.ring_buffer.deinit();
        self.queued_buffers.deinit();
        self.allocator.destroy(self);
    }

    // VTable implementations
    fn vtablePrepareToClose(ctx: *anyopaque) void {
        const self: *Self = @ptrCast(@alignCast(ctx));
        self.prepareToClose();
    }

    fn vtableQueueBuffer(ctx: *anyopaque, buffer: AudioBuffer) void {
        const self: *Self = @ptrCast(@alignCast(ctx));
        self.queueBuffer(buffer);
    }

    fn vtableSetVolume(ctx: *anyopaque, volume: f32) void {
        const self: *Self = @ptrCast(@alignCast(ctx));
        self.setVolume(volume);
    }

    fn vtableGetVolume(ctx: *anyopaque) f32 {
        const self: *Self = @ptrCast(@alignCast(ctx));
        return self.getVolume();
    }

    fn vtableStart(ctx: *anyopaque) void {
        const self: *Self = @ptrCast(@alignCast(ctx));
        self.start();
    }

    fn vtableStop(ctx: *anyopaque) void {
        const self: *Self = @ptrCast(@alignCast(ctx));
        self.stop();
    }

    fn vtableUnregisterBuffer(ctx: *anyopaque, buffer: AudioBuffer) void {
        const self: *Self = @ptrCast(@alignCast(ctx));
        self.unregisterBuffer(buffer);
    }

    fn vtableWasBufferFullyConsumed(ctx: *anyopaque, buffer: AudioBuffer) bool {
        const self: *Self = @ptrCast(@alignCast(ctx));
        return self.wasBufferFullyConsumed(buffer);
    }

    fn vtableGetPlayedSampleCount(ctx: *anyopaque) u64 {
        const self: *Self = @ptrCast(@alignCast(ctx));
        return self.getPlayedSampleCount();
    }

    fn vtableDispose(ctx: *anyopaque) void {
        const self: *Self = @ptrCast(@alignCast(ctx));
        self.deinit();
    }

    pub fn asInterface(self: *Self) IHardwareDeviceSession {
        const vtable = &.{
            .prepareToClose = vtablePrepareToClose,
            .queueBuffer = vtableQueueBuffer,
            .setVolume = vtableSetVolume,
            .getVolume = vtableGetVolume,
            .start = vtableStart,
            .stop = vtableStop,
            .unregisterBuffer = vtableUnregisterBuffer,
            .wasBufferFullyConsumed = vtableWasBufferFullyConsumed,
            .getPlayedSampleCount = vtableGetPlayedSampleCount,
            .dispose = vtableDispose,
        };
        return .{
            .ptr = self,
            .vtable = vtable,
        };
    }
};

/// SoundIo hardware device driver
pub const SoundIoHardwareDeviceDriver = struct {
    allocator: Allocator,
    context: ?*c.SoundIo,
    device: ?*c.SoundIoDevice,
    sessions: std.ArrayList(*SoundIoHardwareDeviceSession),
    volume: f32,
    mutex: std.Thread.Mutex,

    const Self = @This();

    pub fn init(allocator: Allocator) !*Self {
        const context = c.soundio_create() orelse return error.SoundIoCreateFailed;

        const err = c.soundio_connect(context);
        if (err != 0) {
            c.soundio_destroy(context);
            return error.SoundIoConnectFailed;
        }

        c.soundio_flush_events(context);

        const device = findValidAudioDevice(context, true) orelse {
            c.soundio_destroy(context);
            return error.NoValidAudioDevice;
        };

        const self = try allocator.create(Self);
        self.* = .{
            .allocator = allocator,
            .context = context,
            .device = device,
            .sessions = std.ArrayList(*SoundIoHardwareDeviceSession).init(allocator),
            .volume = 1.0,
            .mutex = .{},
        };

        return self;
    }

    pub fn isSupported() bool {
        const context = c.soundio_create() orelse return false;
        defer c.soundio_destroy(context);

        const err = c.soundio_connect(context);
        if (err != 0) return false;

        c.soundio_flush_events(context);

        if (c.soundio_output_device_count(context) == 0) return false;

        const device = findValidAudioDevice(context, false) orelse return false;
        c.soundio_device_unref(device);

        return true;
    }

    fn findValidAudioDevice(context: *c.SoundIo, fallback: bool) ?*c.SoundIoDevice {
        const default_index = c.soundio_default_output_device_index(context);
        const default_device = c.soundio_get_output_device(context, default_index) orelse return null;

        if (!default_device.is_raw) {
            return default_device;
        }

        // Try to find non-raw device with same ID
        const device_count = c.soundio_output_device_count(context);
        var i: c_int = 0;
        while (i < device_count) : (i += 1) {
            const device = c.soundio_get_output_device(context, i) orelse continue;
            if (std.mem.eql(u8, std.mem.span(device.id), std.mem.span(default_device.id)) and !device.is_raw) {
                c.soundio_device_unref(default_device);
                return device;
            }
            c.soundio_device_unref(device);
        }

        if (fallback) {
            return default_device;
        }

        c.soundio_device_unref(default_device);
        return null;
    }

    fn getSoundIoFormat(format: SampleFormat) c.SoundIoFormat {
        return switch (format) {
            .pcm_int8 => c.SoundIoFormatS8,
            .pcm_int16 => c.SoundIoFormatS16LE,
            .pcm_int24 => c.SoundIoFormatS24LE,
            .pcm_int32 => c.SoundIoFormatS32LE,
            .pcm_float => c.SoundIoFormatFloat32LE,
            else => c.SoundIoFormatInvalid,
        };
    }

    pub fn openStream(
        self: *Self,
        sample_format: SampleFormat,
        sample_rate: u32,
        channel_count: u32,
    ) !*c.SoundIoOutStream {
        const device = self.device orelse return error.NoDevice;
        const driver_format = getSoundIoFormat(sample_format);

        if (!c.soundio_device_supports_sample_rate(device, @intCast(sample_rate))) {
            return error.UnsupportedSampleRate;
        }

        if (!c.soundio_device_supports_format(device, driver_format)) {
            return error.UnsupportedFormat;
        }

        const stream = c.soundio_outstream_create(device) orelse return error.StreamCreationFailed;
        stream.*.format = driver_format;
        stream.*.sample_rate = @intCast(sample_rate);
        stream.*.layout = c.soundio_channel_layout_get_default(@intCast(channel_count)).*;
        stream.*.name = "Zyujinx";

        return stream;
    }

    pub fn flushContextEvents(self: *Self) void {
        if (self.context) |ctx| {
            c.soundio_flush_events(ctx);
        }
    }

    pub fn openDeviceSession(
        self: *Self,
        direction: Direction,
        sample_format: SampleFormat,
        sample_rate: u32,
        channel_count: u32,
    ) !IHardwareDeviceSession {
        const actual_channel_count = if (channel_count == 0) 2 else channel_count;
        const actual_sample_rate = if (sample_rate == 0) 48000 else sample_rate;

        if (direction != .output) return error.UnsupportedDirection;

        const session = try SoundIoHardwareDeviceSession.init(
            self.allocator,
            self,
            sample_format,
            actual_sample_rate,
            actual_channel_count,
        );

        self.mutex.lock();
        defer self.mutex.unlock();
        try self.sessions.append(session);

        return session.asInterface();
    }

    pub fn unregister(self: *Self, session: *SoundIoHardwareDeviceSession) bool {
        self.mutex.lock();
        defer self.mutex.unlock();

        for (self.sessions.items, 0..) |s, i| {
            if (s == session) {
                _ = self.sessions.orderedRemove(i);
                return true;
            }
        }
        return false;
    }

    pub fn getVolume(self: *Self) f32 {
        return self.volume;
    }

    pub fn setVolume(self: *Self, volume: f32) void {
        self.volume = volume;

        self.mutex.lock();
        defer self.mutex.unlock();

        for (self.sessions.items) |session| {
            session.updateMasterVolume(volume);
        }
    }

    pub fn supportsSampleRate(self: *Self, sample_rate: u32) bool {
        const device = self.device orelse return false;
        return c.soundio_device_supports_sample_rate(device, @intCast(sample_rate));
    }

    pub fn supportsSampleFormat(self: *Self, format: SampleFormat) bool {
        const device = self.device orelse return false;
        const driver_format = getSoundIoFormat(format);
        return c.soundio_device_supports_format(device, driver_format);
    }

    pub fn supportsChannelCount(self: *Self, channel_count: u32) bool {
        _ = self;
        return channel_count >= 1 and channel_count <= 6;
    }

    pub fn supportsDirection(self: *Self, direction: Direction) bool {
        _ = self;
        return direction == .output;
    }

    pub fn deinit(self: *Self) void {
        self.mutex.lock();
        defer self.mutex.unlock();

        for (self.sessions.items) |session| {
            session.deinit();
        }
        self.sessions.deinit();

        if (self.device) |dev| {
            c.soundio_device_unref(dev);
        }

        if (self.context) |ctx| {
            c.soundio_disconnect(ctx);
            c.soundio_destroy(ctx);
        }

        self.allocator.destroy(self);
    }

    // VTable implementation
    fn vtableOpenDeviceSession(
        ctx: *anyopaque,
        direction: Direction,
        sample_format: SampleFormat,
        sample_rate: u32,
        channel_count: u32,
    ) anyerror!IHardwareDeviceSession {
        const self: *Self = @ptrCast(@alignCast(ctx));
        return self.openDeviceSession(direction, sample_format, sample_rate, channel_count);
    }

    fn vtableGetVolume(ctx: *anyopaque) f32 {
        const self: *Self = @ptrCast(@alignCast(ctx));
        return self.getVolume();
    }

    fn vtableSetVolume(ctx: *anyopaque, volume: f32) void {
        const self: *Self = @ptrCast(@alignCast(ctx));
        self.setVolume(volume);
    }

    fn vtableSupportsSampleRate(ctx: *anyopaque, sample_rate: u32) bool {
        const self: *Self = @ptrCast(@alignCast(ctx));
        return self.supportsSampleRate(sample_rate);
    }

    fn vtableSupportsSampleFormat(ctx: *anyopaque, format: SampleFormat) bool {
        const self: *Self = @ptrCast(@alignCast(ctx));
        return self.supportsSampleFormat(format);
    }

    fn vtableSupportsChannelCount(ctx: *anyopaque, channel_count: u32) bool {
        const self: *Self = @ptrCast(@alignCast(ctx));
        return self.supportsChannelCount(channel_count);
    }

    fn vtableSupportsDirection(ctx: *anyopaque, direction: Direction) bool {
        const self: *Self = @ptrCast(@alignCast(ctx));
        return self.supportsDirection(direction);
    }

    fn vtableDispose(ctx: *anyopaque) void {
        const self: *Self = @ptrCast(@alignCast(ctx));
        self.deinit();
    }

    pub fn asInterface(self: *Self) IHardwareDeviceDriver {
        const vtable = &.{
            .openDeviceSession = vtableOpenDeviceSession,
            .getVolume = vtableGetVolume,
            .setVolume = vtableSetVolume,
            .supportsSampleRate = vtableSupportsSampleRate,
            .supportsSampleFormat = vtableSupportsSampleFormat,
            .supportsChannelCount = vtableSupportsChannelCount,
            .supportsDirection = vtableSupportsDirection,
            .dispose = vtableDispose,
        };
        return .{
            .ptr = self,
            .vtable = vtable,
        };
    }
};

test {
    std.testing.refAllDecls(@This());
}
