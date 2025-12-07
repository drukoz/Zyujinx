//! Common audio backend interface for Zyujinx
//! Port of Ryujinx.Audio.Integration.IHardwareDeviceDriver

const std = @import("std");

/// Audio direction enum
pub const Direction = enum(u8) {
    input = 0,
    output = 1,
};

/// Sample format definition
pub const SampleFormat = enum(u8) {
    invalid = 0,
    pcm_int8 = 1,
    pcm_int16 = 2,
    pcm_int24 = 3,
    pcm_int32 = 4,
    pcm_float = 5,
    adpcm = 6,
};

/// Audio buffer structure for backend operations
pub const AudioBuffer = struct {
    data: []u8,
    data_pointer: usize,
    sample_count: usize,
    timestamp: u64,
};

/// Backend session interface - must be implemented by all backend sessions
pub const IHardwareDeviceSession = struct {
    ptr: *anyopaque,
    vtable: *const VTable,

    pub const VTable = struct {
        prepareToClose: *const fn (ctx: *anyopaque) void,
        queueBuffer: *const fn (ctx: *anyopaque, buffer: AudioBuffer) void,
        setVolume: *const fn (ctx: *anyopaque, volume: f32) void,
        getVolume: *const fn (ctx: *anyopaque) f32,
        start: *const fn (ctx: *anyopaque) void,
        stop: *const fn (ctx: *anyopaque) void,
        unregisterBuffer: *const fn (ctx: *anyopaque, buffer: AudioBuffer) void,
        wasBufferFullyConsumed: *const fn (ctx: *anyopaque, buffer: AudioBuffer) bool,
        getPlayedSampleCount: *const fn (ctx: *anyopaque) u64,
        dispose: *const fn (ctx: *anyopaque) void,
    };

    pub fn prepareToClose(self: IHardwareDeviceSession) void {
        return self.vtable.prepareToClose(self.ptr);
    }

    pub fn queueBuffer(self: IHardwareDeviceSession, buffer: AudioBuffer) void {
        return self.vtable.queueBuffer(self.ptr, buffer);
    }

    pub fn setVolume(self: IHardwareDeviceSession, volume: f32) void {
        return self.vtable.setVolume(self.ptr, volume);
    }

    pub fn getVolume(self: IHardwareDeviceSession) f32 {
        return self.vtable.getVolume(self.ptr);
    }

    pub fn start(self: IHardwareDeviceSession) void {
        return self.vtable.start(self.ptr);
    }

    pub fn stop(self: IHardwareDeviceSession) void {
        return self.vtable.stop(self.ptr);
    }

    pub fn unregisterBuffer(self: IHardwareDeviceSession, buffer: AudioBuffer) void {
        return self.vtable.unregisterBuffer(self.ptr, buffer);
    }

    pub fn wasBufferFullyConsumed(self: IHardwareDeviceSession, buffer: AudioBuffer) bool {
        return self.vtable.wasBufferFullyConsumed(self.ptr, buffer);
    }

    pub fn getPlayedSampleCount(self: IHardwareDeviceSession) u64 {
        return self.vtable.getPlayedSampleCount(self.ptr);
    }

    pub fn dispose(self: IHardwareDeviceSession) void {
        return self.vtable.dispose(self.ptr);
    }
};

/// Backend driver interface - must be implemented by all backend drivers
pub const IHardwareDeviceDriver = struct {
    ptr: *anyopaque,
    vtable: *const VTable,

    pub const VTable = struct {
        openDeviceSession: *const fn (
            ctx: *anyopaque,
            direction: Direction,
            sample_format: SampleFormat,
            sample_rate: u32,
            channel_count: u32,
        ) anyerror!IHardwareDeviceSession,
        getVolume: *const fn (ctx: *anyopaque) f32,
        setVolume: *const fn (ctx: *anyopaque, volume: f32) void,
        supportsSampleRate: *const fn (ctx: *anyopaque, sample_rate: u32) bool,
        supportsSampleFormat: *const fn (ctx: *anyopaque, format: SampleFormat) bool,
        supportsChannelCount: *const fn (ctx: *anyopaque, channel_count: u32) bool,
        supportsDirection: *const fn (ctx: *anyopaque, direction: Direction) bool,
        dispose: *const fn (ctx: *anyopaque) void,
    };

    pub fn openDeviceSession(
        self: IHardwareDeviceDriver,
        direction: Direction,
        sample_format: SampleFormat,
        sample_rate: u32,
        channel_count: u32,
    ) !IHardwareDeviceSession {
        return self.vtable.openDeviceSession(self.ptr, direction, sample_format, sample_rate, channel_count);
    }

    pub fn getVolume(self: IHardwareDeviceDriver) f32 {
        return self.vtable.getVolume(self.ptr);
    }

    pub fn setVolume(self: IHardwareDeviceDriver, volume: f32) void {
        return self.vtable.setVolume(self.ptr, volume);
    }

    pub fn supportsSampleRate(self: IHardwareDeviceDriver, sample_rate: u32) bool {
        return self.vtable.supportsSampleRate(self.ptr, sample_rate);
    }

    pub fn supportsSampleFormat(self: IHardwareDeviceDriver, format: SampleFormat) bool {
        return self.vtable.supportsSampleFormat(self.ptr, format);
    }

    pub fn supportsChannelCount(self: IHardwareDeviceDriver, channel_count: u32) bool {
        return self.vtable.supportsChannelCount(self.ptr, channel_count);
    }

    pub fn supportsDirection(self: IHardwareDeviceDriver, direction: Direction) bool {
        return self.vtable.supportsDirection(self.ptr, direction);
    }

    pub fn dispose(self: IHardwareDeviceDriver) void {
        return self.vtable.dispose(self.ptr);
    }
};

/// Helper function to get sample count from buffer length
pub fn getSampleCount(buffer_len: usize, sample_format: SampleFormat, channel_count: u32) usize {
    const bytes_per_sample = switch (sample_format) {
        .pcm_int8 => 1,
        .pcm_int16 => 2,
        .pcm_int24 => 3,
        .pcm_int32 => 4,
        .pcm_float => 4,
        else => 0,
    };
    if (bytes_per_sample == 0) return 0;
    return buffer_len / (bytes_per_sample * channel_count);
}

test {
    std.testing.refAllDecls(@This());
}
