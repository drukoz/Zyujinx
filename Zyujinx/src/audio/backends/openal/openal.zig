//! OpenAL audio backend implementation for Zyujinx
//! Port of Ryujinx.Audio.Backends.OpenAL

const std = @import("std");
const backend = @import("../backend.zig");
const c = @cImport({
    @cInclude("AL/al.h");
    @cInclude("AL/alc.h");
});

const Allocator = std.mem.Allocator;
const IHardwareDeviceDriver = backend.IHardwareDeviceDriver;
const IHardwareDeviceSession = backend.IHardwareDeviceSession;
const Direction = backend.Direction;
const SampleFormat = backend.SampleFormat;
const AudioBuffer = backend.AudioBuffer;

/// OpenAL audio buffer tracking structure
const OpenALAudioBuffer = struct {
    buffer_id: c.ALuint,
    driver_identifier: usize,
    sample_count: u64,
};

/// OpenAL device session
pub const OpenALHardwareDeviceSession = struct {
    allocator: Allocator,
    driver: *OpenALHardwareDeviceDriver,
    source_id: c.ALuint,
    target_format: c.ALenum,
    is_active: bool,
    queued_buffers: std.ArrayList(OpenALAudioBuffer),
    played_sample_count: std.atomic.Value(u64),
    volume: f32,
    mutex: std.Thread.Mutex,
    sample_format: SampleFormat,
    sample_rate: u32,
    channel_count: u32,

    const Self = @This();

    pub fn init(
        allocator: Allocator,
        driver: *OpenALHardwareDeviceDriver,
        sample_format: SampleFormat,
        sample_rate: u32,
        channel_count: u32,
    ) !*Self {
        const self = try allocator.create(Self);
        errdefer allocator.destroy(self);

        const source_id = c.alGenSource();
        if (source_id == 0) return error.OpenALSourceCreationFailed;

        const target_format = getALFormat(sample_format, channel_count) catch {
            c.alDeleteSources(1, &source_id);
            return error.UnsupportedFormat;
        };

        self.* = .{
            .allocator = allocator,
            .driver = driver,
            .source_id = source_id,
            .target_format = target_format,
            .is_active = false,
            .queued_buffers = std.ArrayList(OpenALAudioBuffer).init(allocator),
            .played_sample_count = std.atomic.Value(u64).init(0),
            .volume = 1.0,
            .mutex = .{},
            .sample_format = sample_format,
            .sample_rate = sample_rate,
            .channel_count = channel_count,
        };

        self.setVolume(1.0);
        return self;
    }

    fn getALFormat(sample_format: SampleFormat, channel_count: u32) !c.ALenum {
        return switch (sample_format) {
            .pcm_int16 => switch (channel_count) {
                1 => c.AL_FORMAT_MONO16,
                2 => c.AL_FORMAT_STEREO16,
                6 => c.AL_FORMAT_51CHN16, // 5.1 surround
                else => error.UnsupportedChannelCount,
            },
            else => error.UnsupportedSampleFormat,
        };
    }

    fn startIfNotPlaying(self: *Self) void {
        var state: c.ALint = 0;
        c.alGetSourcei(self.source_id, c.AL_SOURCE_STATE, &state);

        if (state != c.AL_PLAYING) {
            c.alSourcePlay(self.source_id);
        }
    }

    pub fn prepareToClose(self: *Self) void {
        _ = self;
        // No-op in OpenAL backend
    }

    pub fn queueBuffer(self: *Self, buffer: AudioBuffer) void {
        self.mutex.lock();
        defer self.mutex.unlock();

        const buffer_id = c.alGenBuffer();
        if (buffer_id == 0) return;

        const sample_count = backend.getSampleCount(buffer.data.len, self.sample_format, self.channel_count);

        c.alBufferData(
            buffer_id,
            self.target_format,
            buffer.data.ptr,
            @intCast(buffer.data.len),
            @intCast(self.sample_rate),
        );

        const driver_buffer = OpenALAudioBuffer{
            .buffer_id = buffer_id,
            .driver_identifier = buffer.data_pointer,
            .sample_count = sample_count,
        };

        self.queued_buffers.append(driver_buffer) catch return;

        c.alSourceQueueBuffers(self.source_id, 1, &driver_buffer.buffer_id);

        if (self.is_active) {
            self.startIfNotPlaying();
        }
    }

    pub fn setVolume(self: *Self, volume: f32) void {
        self.volume = volume;
        self.updateMasterVolume(self.driver.getVolume());
    }

    pub fn getVolume(self: *Self) f32 {
        return self.volume;
    }

    pub fn updateMasterVolume(self: *Self, master_volume: f32) void {
        self.mutex.lock();
        defer self.mutex.unlock();

        const gain = master_volume * self.volume;
        c.alSourcef(self.source_id, c.AL_GAIN, gain);
    }

    pub fn start(self: *Self) void {
        self.mutex.lock();
        defer self.mutex.unlock();

        self.is_active = true;
        self.startIfNotPlaying();
    }

    pub fn stop(self: *Self) void {
        self.mutex.lock();
        defer self.mutex.unlock();

        self.setVolume(0.0);
        c.alSourceStop(self.source_id);
        self.is_active = false;
    }

    pub fn unregisterBuffer(self: *Self, buffer: AudioBuffer) void {
        _ = self;
        _ = buffer;
        // No-op in OpenAL backend
    }

    pub fn wasBufferFullyConsumed(self: *Self, buffer: AudioBuffer) bool {
        self.mutex.lock();
        defer self.mutex.unlock();

        if (self.queued_buffers.items.len == 0) return true;

        const first_buffer = self.queued_buffers.items[0];
        return first_buffer.driver_identifier != buffer.data_pointer;
    }

    pub fn getPlayedSampleCount(self: *Self) u64 {
        return self.played_sample_count.load(.monotonic);
    }

    pub fn update(self: *Self) bool {
        self.mutex.lock();
        defer self.mutex.unlock();

        if (!self.is_active) return false;

        var released_count: c.ALint = 0;
        c.alGetSourcei(self.source_id, c.AL_BUFFERS_PROCESSED, &released_count);

        if (released_count > 0) {
            const buffer_ids = self.allocator.alloc(c.ALuint, @intCast(released_count)) catch return false;
            defer self.allocator.free(buffer_ids);

            c.alSourceUnqueueBuffers(self.source_id, released_count, buffer_ids.ptr);

            var i: usize = 0;
            var buffer_idx: usize = 0;
            while (buffer_idx < self.queued_buffers.items.len and i < buffer_ids.len) {
                const buffer = self.queued_buffers.items[buffer_idx];
                if (buffer.buffer_id == buffer_ids[i]) {
                    _ = self.played_sample_count.fetchAdd(buffer.sample_count, .monotonic);
                    _ = self.queued_buffers.orderedRemove(buffer_idx);
                    i += 1;
                } else {
                    buffer_idx += 1;
                }
            }

            c.alDeleteBuffers(@intCast(buffer_ids.len), buffer_ids.ptr);
            return true;
        }

        return false;
    }

    pub fn deinit(self: *Self) void {
        self.mutex.lock();
        defer self.mutex.unlock();

        self.prepareToClose();
        self.stop();
        c.alDeleteSources(1, &self.source_id);

        // Clean up remaining buffers
        for (self.queued_buffers.items) |buffer| {
            c.alDeleteBuffers(1, &buffer.buffer_id);
        }
        self.queued_buffers.deinit();

        self.allocator.destroy(self);
    }

    // VTable implementation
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

/// OpenAL hardware device driver
pub const OpenALHardwareDeviceDriver = struct {
    allocator: Allocator,
    device: ?*c.ALCdevice,
    context: ?*c.ALCcontext,
    sessions: std.ArrayList(*OpenALHardwareDeviceSession),
    volume: f32,
    still_running: std.atomic.Value(bool),
    updater_thread: ?std.Thread,
    mutex: std.Thread.Mutex,

    const Self = @This();

    pub fn init(allocator: Allocator) !*Self {
        const device = c.alcOpenDevice(null);
        if (device == null) return error.OpenALDeviceOpenFailed;

        const context = c.alcCreateContext(device, null);
        if (context == null) {
            c.alcCloseDevice(device);
            return error.OpenALContextCreationFailed;
        }

        _ = c.alcMakeContextCurrent(context);

        const self = try allocator.create(Self);
        self.* = .{
            .allocator = allocator,
            .device = device,
            .context = context,
            .sessions = std.ArrayList(*OpenALHardwareDeviceSession).init(allocator),
            .volume = 1.0,
            .still_running = std.atomic.Value(bool).init(true),
            .updater_thread = null,
            .mutex = .{},
        };

        // Start updater thread
        self.updater_thread = try std.Thread.spawn(.{}, updateThread, .{self});

        return self;
    }

    pub fn isSupported() bool {
        const device = c.alcOpenDevice(null);
        if (device == null) return false;
        c.alcCloseDevice(device);
        return true;
    }

    fn updateThread(self: *Self) void {
        _ = c.alcMakeContextCurrent(self.context);

        while (self.still_running.load(.monotonic)) {
            var update_required = false;

            self.mutex.lock();
            for (self.sessions.items) |session| {
                if (session.update()) {
                    update_required = true;
                }
            }
            self.mutex.unlock();

            // Sleep to avoid wasting CPU cycles
            std.time.sleep(10 * std.time.ns_per_ms);
            _ = update_required;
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
        if (!self.supportsChannelCount(actual_channel_count)) return error.UnsupportedChannelCount;

        const session = try OpenALHardwareDeviceSession.init(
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

    pub fn unregister(self: *Self, session: *OpenALHardwareDeviceSession) bool {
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
        _ = self;
        _ = sample_rate;
        return true; // OpenAL supports arbitrary sample rates
    }

    pub fn supportsSampleFormat(self: *Self, format: SampleFormat) bool {
        _ = self;
        return format == .pcm_int16; // Currently only support PCM16
    }

    pub fn supportsChannelCount(self: *Self, channel_count: u32) bool {
        _ = self;
        return channel_count == 1 or channel_count == 2 or channel_count == 6;
    }

    pub fn supportsDirection(self: *Self, direction: Direction) bool {
        _ = self;
        return direction == .output;
    }

    pub fn deinit(self: *Self) void {
        self.still_running.store(false, .monotonic);

        if (self.updater_thread) |thread| {
            thread.join();
        }

        self.mutex.lock();
        defer self.mutex.unlock();

        // Clean up all sessions
        for (self.sessions.items) |session| {
            session.deinit();
        }
        self.sessions.deinit();

        if (self.context) |ctx| {
            _ = c.alcMakeContextCurrent(null);
            c.alcDestroyContext(ctx);
        }

        if (self.device) |dev| {
            _ = c.alcCloseDevice(dev);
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
