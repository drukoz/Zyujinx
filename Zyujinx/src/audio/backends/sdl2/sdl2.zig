//! SDL2 audio backend implementation for Zyujinx
//! Port of Ryujinx.Audio.Backends.SDL2

const std = @import("std");
const backend = @import("../backend.zig");
const c = @cImport({
    @cInclude("SDL2/SDL.h");
});

const Allocator = std.mem.Allocator;
const IHardwareDeviceDriver = backend.IHardwareDeviceDriver;
const IHardwareDeviceSession = backend.IHardwareDeviceSession;
const Direction = backend.Direction;
const SampleFormat = backend.SampleFormat;
const AudioBuffer = backend.AudioBuffer;

/// SDL2 audio buffer tracking structure
const SDL2AudioBuffer = struct {
    driver_identifier: usize,
    sample_count: u64,
    sample_played: std.atomic.Value(u64),

    fn init(driver_identifier: usize, sample_count: u64) SDL2AudioBuffer {
        return .{
            .driver_identifier = driver_identifier,
            .sample_count = sample_count,
            .sample_played = std.atomic.Value(u64).init(0),
        };
    }
};

/// Dynamic ring buffer for audio streaming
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

        // Clear old data if read position is far ahead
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

/// SDL2 device session
pub const SDL2HardwareDeviceSession = struct {
    allocator: Allocator,
    driver: *SDL2HardwareDeviceDriver,
    queued_buffers: std.fifo.LinearFifo(SDL2AudioBuffer, .Dynamic),
    ring_buffer: DynamicRingBuffer,
    played_sample_count: std.atomic.Value(u64),
    output_stream: c.SDL_AudioDeviceID,
    has_setup_error: bool,
    bytes_per_frame: u32,
    sample_count: u32,
    started: bool,
    volume: f32,
    sample_format: SampleFormat,
    sample_rate: u32,
    channel_count: u32,
    native_sample_format: u16,
    mutex: std.Thread.Mutex,

    const Self = @This();

    pub fn init(
        allocator: Allocator,
        driver: *SDL2HardwareDeviceDriver,
        sample_format: SampleFormat,
        sample_rate: u32,
        channel_count: u32,
    ) !*Self {
        const self = try allocator.create(Self);

        const bytes_per_sample = switch (sample_format) {
            .pcm_int8 => 1,
            .pcm_int16 => 2,
            .pcm_int32 => 4,
            .pcm_float => 4,
            else => return error.UnsupportedSampleFormat,
        };

        self.* = .{
            .allocator = allocator,
            .driver = driver,
            .queued_buffers = std.fifo.LinearFifo(SDL2AudioBuffer, .Dynamic).init(allocator),
            .ring_buffer = DynamicRingBuffer.init(allocator),
            .played_sample_count = std.atomic.Value(u64).init(0),
            .output_stream = 0,
            .has_setup_error = false,
            .bytes_per_frame = bytes_per_sample * channel_count,
            .sample_count = std.math.maxInt(u32),
            .started = false,
            .volume = 1.0,
            .sample_format = sample_format,
            .sample_rate = sample_rate,
            .channel_count = channel_count,
            .native_sample_format = getSDL2Format(sample_format),
            .mutex = .{},
        };

        return self;
    }

    fn getSDL2Format(format: SampleFormat) u16 {
        return switch (format) {
            .pcm_int8 => c.AUDIO_S8,
            .pcm_int16 => c.AUDIO_S16,
            .pcm_int32 => c.AUDIO_S32,
            .pcm_float => c.AUDIO_F32,
            else => c.AUDIO_S16,
        };
    }

    fn ensureAudioStreamSetup(self: *Self, buffer: AudioBuffer) void {
        const buffer_sample_count: u32 = @intCast(backend.getSampleCount(buffer.data.len, self.sample_format, self.channel_count));
        const target_sample_count: u32 = 1024; // Constant from C# code

        const need_setup = (self.output_stream == 0 and !self.has_setup_error) or
            (buffer_sample_count >= target_sample_count and buffer_sample_count < self.sample_count);

        if (need_setup) {
            self.sample_count = @max(target_sample_count, buffer_sample_count);

            const new_stream = SDL2HardwareDeviceDriver.openStream(
                self.sample_format,
                self.sample_rate,
                self.channel_count,
                self.sample_count,
                audioCallback,
                self,
            );

            self.has_setup_error = (new_stream == 0);

            if (!self.has_setup_error) {
                if (self.output_stream != 0) {
                    c.SDL_CloseAudioDevice(self.output_stream);
                }

                self.output_stream = new_stream;
                c.SDL_PauseAudioDevice(self.output_stream, if (self.started) 0 else 1);
            }
        }
    }

    fn audioCallback(userdata: ?*anyopaque, stream: [*c]u8, stream_len: c_int) callconv(.C) void {
        const self: *Self = @ptrCast(@alignCast(userdata.?));
        const stream_slice = stream[0..@intCast(stream_len)];

        const max_frame_count = backend.getSampleCount(@intCast(stream_len), self.sample_format, self.channel_count);
        const buffered_frames = self.ring_buffer.length() / self.bytes_per_frame;
        const frame_count = @min(buffered_frames, max_frame_count);

        if (frame_count == 0) {
            @memset(stream_slice, 0);
            return;
        }

        const samples_len = frame_count * self.bytes_per_frame;
        const samples = self.allocator.alloc(u8, samples_len) catch {
            @memset(stream_slice, 0);
            return;
        };
        defer self.allocator.free(samples);

        const read_count = self.ring_buffer.read(samples);
        if (read_count == 0) {
            @memset(stream_slice, 0);
            return;
        }

        // Clear stream first
        @memset(stream_slice, 0);

        // Mix audio with volume
        const driver_volume = self.driver.getVolume();
        const total_volume = driver_volume * self.volume;
        const sdl_volume: c_int = @intFromFloat(total_volume * @as(f32, @floatFromInt(c.SDL_MIX_MAXVOLUME)));

        c.SDL_MixAudioFormat(
            stream,
            samples.ptr,
            self.native_sample_format,
            @intCast(read_count),
            sdl_volume,
        );

        // Update played sample count
        const sample_count_played = backend.getSampleCount(read_count, self.sample_format, self.channel_count);
        var available_sample_count = sample_count_played;

        var need_update = false;

        while (available_sample_count > 0) {
            const buffer_opt = self.queued_buffers.peekItem(0);
            if (buffer_opt == null) break;

            const driver_buffer = buffer_opt.?;
            const sample_still_needed = driver_buffer.sample_count - driver_buffer.sample_played.load(.monotonic);
            const played_audio_buffer_sample_count = @min(sample_still_needed, available_sample_count);

            const current_sample_played = driver_buffer.sample_played.fetchAdd(played_audio_buffer_sample_count, .monotonic) + played_audio_buffer_sample_count;
            available_sample_count -= played_audio_buffer_sample_count;

            if (current_sample_played == driver_buffer.sample_count) {
                _ = self.queued_buffers.readItem();
                need_update = true;
            }

            _ = self.played_sample_count.fetchAdd(played_audio_buffer_sample_count, .monotonic);
        }

        _ = need_update;
    }

    pub fn prepareToClose(self: *Self) void {
        _ = self;
    }

    pub fn queueBuffer(self: *Self, buffer: AudioBuffer) void {
        self.ensureAudioStreamSetup(buffer);

        if (self.output_stream != 0) {
            const sample_count = backend.getSampleCount(buffer.data.len, self.sample_format, self.channel_count);
            const driver_buffer = SDL2AudioBuffer.init(buffer.data_pointer, sample_count);

            self.ring_buffer.write(buffer.data) catch return;
            self.queued_buffers.writeItem(driver_buffer) catch return;
        } else {
            const sample_count = backend.getSampleCount(buffer.data.len, self.sample_format, self.channel_count);
            _ = self.played_sample_count.fetchAdd(sample_count, .monotonic);
        }
    }

    pub fn setVolume(self: *Self, volume: f32) void {
        self.volume = volume;
    }

    pub fn getVolume(self: *Self) f32 {
        return self.volume;
    }

    pub fn start(self: *Self) void {
        if (!self.started) {
            if (self.output_stream != 0) {
                c.SDL_PauseAudioDevice(self.output_stream, 0);
            }
            self.started = true;
        }
    }

    pub fn stop(self: *Self) void {
        if (self.started) {
            if (self.output_stream != 0) {
                c.SDL_PauseAudioDevice(self.output_stream, 1);
            }
            self.started = false;
        }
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

        if (self.output_stream != 0) {
            c.SDL_CloseAudioDevice(self.output_stream);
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

/// SDL2 hardware device driver
pub const SDL2HardwareDeviceDriver = struct {
    allocator: Allocator,
    sessions: std.ArrayList(*SDL2HardwareDeviceSession),
    support_surround_configuration: bool,
    volume: f32,
    mutex: std.Thread.Mutex,

    const Self = @This();

    pub fn init(allocator: Allocator) !*Self {
        // Initialize SDL audio subsystem
        if (c.SDL_InitSubSystem(c.SDL_INIT_AUDIO) < 0) {
            return error.SDL2AudioInitFailed;
        }

        const self = try allocator.create(Self);

        // Check for surround sound support
        var spec: c.SDL_AudioSpec = undefined;
        const res = c.SDL_GetDefaultAudioInfo(null, &spec, 0);
        const support_surround = if (res != 0) true else spec.channels >= 6;

        self.* = .{
            .allocator = allocator,
            .sessions = std.ArrayList(*SDL2HardwareDeviceSession).init(allocator),
            .support_surround_configuration = support_surround,
            .volume = 1.0,
            .mutex = .{},
        };

        return self;
    }

    pub fn isSupported() bool {
        if (c.SDL_InitSubSystem(c.SDL_INIT_AUDIO) < 0) {
            return false;
        }
        defer c.SDL_QuitSubSystem(c.SDL_INIT_AUDIO);

        const device = openStream(.pcm_int16, 48000, 2, 1024, null, null);
        if (device != 0) {
            c.SDL_CloseAudioDevice(device);
            return true;
        }
        return false;
    }

    pub fn openStream(
        sample_format: SampleFormat,
        sample_rate: u32,
        channel_count: u32,
        sample_count: u32,
        callback: ?*const fn (?*anyopaque, [*c]u8, c_int) callconv(.C) void,
        userdata: ?*anyopaque,
    ) c.SDL_AudioDeviceID {
        var desired: c.SDL_AudioSpec = undefined;
        desired.channels = @intCast(channel_count);
        desired.format = SDL2HardwareDeviceSession.getSDL2Format(sample_format);
        desired.freq = @intCast(sample_rate);
        desired.samples = @intCast(sample_count);
        desired.callback = callback;
        desired.userdata = userdata;

        var got: c.SDL_AudioSpec = undefined;
        const device = c.SDL_OpenAudioDevice(null, 0, &desired, &got, 0);

        if (device == 0) {
            return 0;
        }

        const is_valid = got.format == desired.format and
            got.freq == desired.freq and
            got.channels == desired.channels;

        if (!is_valid) {
            c.SDL_CloseAudioDevice(device);
            return 0;
        }

        return device;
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

        const session = try SDL2HardwareDeviceSession.init(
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

    pub fn unregister(self: *Self, session: *SDL2HardwareDeviceSession) bool {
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
    }

    pub fn supportsSampleRate(self: *Self, sample_rate: u32) bool {
        _ = self;
        _ = sample_rate;
        return true;
    }

    pub fn supportsSampleFormat(self: *Self, format: SampleFormat) bool {
        _ = self;
        return format != .pcm_int24; // SDL2 doesn't support 24-bit
    }

    pub fn supportsChannelCount(self: *Self, channel_count: u32) bool {
        if (channel_count == 6) {
            return self.support_surround_configuration;
        }
        return true;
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

        c.SDL_QuitSubSystem(c.SDL_INIT_AUDIO);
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
