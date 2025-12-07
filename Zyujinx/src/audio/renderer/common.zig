//! Common audio renderer types and constants
//! Matches types from Ryujinx.Audio.Common and Ryujinx.Audio.Renderer namespaces

const std = @import("std");

/// Sample format definition (matches C# SampleFormat enum)
pub const SampleFormat = enum(u8) {
    /// Invalid sample format
    invalid = 0,
    /// PCM8 sample format (unsupported)
    pcm_int8 = 1,
    /// PCM16 sample format
    pcm_int16 = 2,
    /// PCM24 sample format (unsupported)
    pcm_int24 = 3,
    /// PCM32 sample format
    pcm_int32 = 4,
    /// PCM Float sample format
    pcm_float = 5,
    /// ADPCM sample format (also known as GC-ADPCM)
    adpcm = 6,

    /// Check if the sample format is valid
    pub fn isValid(self: SampleFormat) bool {
        return self != .invalid;
    }

    /// Get the size in bytes per sample
    pub fn getBytesPerSample(self: SampleFormat) usize {
        return switch (self) {
            .invalid => 0,
            .pcm_int8 => 1,
            .pcm_int16 => 2,
            .pcm_int24 => 3,
            .pcm_int32 => 4,
            .pcm_float => 4,
            .adpcm => 0, // ADPCM is compressed, size varies
        };
    }
};

/// Audio device state (matches C# AudioDeviceState)
pub const AudioDeviceState = enum(u32) {
    started = 0,
    stopped = 1,
};

/// Audio renderer constants (matches C# Constants class)
pub const Constants = struct {
    /// Maximum number of channels supported (6 channels for 5.1 surround)
    pub const channel_count_max: u32 = 6;

    /// Maximum number of channels supported per voice
    pub const voice_channel_count_max: u32 = channel_count_max;

    /// Maximum count of mix buffers supported
    pub const mix_buffer_count_max: u32 = 24;

    /// The id of the final mix
    pub const final_mix_id: i32 = 0;

    /// The id defining an unused mix id
    pub const unused_mix_id: i32 = std.math.maxInt(i32);

    /// The id defining an unused splitter id as signed integer
    pub const unused_splitter_id_int: i32 = -1;

    /// The id defining an unused splitter id
    pub const unused_splitter_id: u32 = std.math.maxInt(u32);

    /// The id of invalid/unused node id
    pub const invalid_node_id: i32 = -268435456;

    /// Maximum number of wave buffers per voice
    pub const voice_wave_buffer_count: u32 = 4;

    /// Target sample rate for audio renderer
    pub const target_sample_rate: u32 = 48000;
};

/// Audio configuration parameters
pub const AudioConfiguration = struct {
    sample_rate: u32,
    channel_count: u32,
    sample_format: SampleFormat,

    pub fn init(sample_rate: u32, channel_count: u32, sample_format: SampleFormat) AudioConfiguration {
        return .{
            .sample_rate = sample_rate,
            .channel_count = channel_count,
            .sample_format = sample_format,
        };
    }
};

/// Audio input configuration (matches C# AudioInputConfiguration)
pub const AudioInputConfiguration = struct {
    /// Target sample rate (only 48000Hz is valid)
    sample_rate: u32,
    /// Target channel count (stereo or surround)
    channel_count: u16,
    /// Reserved/unused
    _reserved: u16 = 0,

    pub fn init(sample_rate: u32, channel_count: u16) AudioInputConfiguration {
        return .{
            .sample_rate = sample_rate,
            .channel_count = channel_count,
        };
    }
};

/// Audio output configuration (matches C# AudioOutputConfiguration)
pub const AudioOutputConfiguration = struct {
    /// Target sample rate of the system
    sample_rate: u32,
    /// Target channel count of the system
    channel_count: u32,
    /// Sample format
    sample_format: SampleFormat,
    /// Padding (3 bytes to match C# Array3<byte>)
    _padding: [3]u8 = [_]u8{0} ** 3,
    /// Audio device state
    audio_out_state: AudioDeviceState,

    pub fn init(sample_rate: u32, channel_count: u32, sample_format: SampleFormat, state: AudioDeviceState) AudioOutputConfiguration {
        return .{
            .sample_rate = sample_rate,
            .channel_count = channel_count,
            .sample_format = sample_format,
            ._padding = [_]u8{0} ** 3,
            .audio_out_state = state,
        };
    }
};

/// Device name for audio devices (up to 256 bytes)
pub const DeviceName = struct {
    name: [256]u8,
    length: usize,

    pub fn init(name: []const u8) DeviceName {
        var result = DeviceName{
            .name = [_]u8{0} ** 256,
            .length = @min(name.len, 256),
        };
        @memcpy(result.name[0..result.length], name[0..result.length]);
        return result;
    }

    pub fn asSlice(self: *const DeviceName) []const u8 {
        return self.name[0..self.length];
    }
};

test "SampleFormat validity" {
    const testing = std.testing;
    try testing.expect(SampleFormat.pcm_int16.isValid());
    try testing.expect(!SampleFormat.invalid.isValid());
}

test "SampleFormat bytes per sample" {
    const testing = std.testing;
    try testing.expectEqual(@as(usize, 0), SampleFormat.invalid.getBytesPerSample());
    try testing.expectEqual(@as(usize, 1), SampleFormat.pcm_int8.getBytesPerSample());
    try testing.expectEqual(@as(usize, 2), SampleFormat.pcm_int16.getBytesPerSample());
    try testing.expectEqual(@as(usize, 3), SampleFormat.pcm_int24.getBytesPerSample());
    try testing.expectEqual(@as(usize, 4), SampleFormat.pcm_int32.getBytesPerSample());
    try testing.expectEqual(@as(usize, 4), SampleFormat.pcm_float.getBytesPerSample());
    try testing.expectEqual(@as(usize, 0), SampleFormat.adpcm.getBytesPerSample());
}

test "AudioInputConfiguration" {
    const testing = std.testing;
    const config = AudioInputConfiguration.init(48000, 2);
    try testing.expectEqual(@as(u32, 48000), config.sample_rate);
    try testing.expectEqual(@as(u16, 2), config.channel_count);
    try testing.expectEqual(@as(u16, 0), config._reserved);
}

test "AudioOutputConfiguration" {
    const testing = std.testing;
    const config = AudioOutputConfiguration.init(48000, 2, .pcm_int16, .started);
    try testing.expectEqual(@as(u32, 48000), config.sample_rate);
    try testing.expectEqual(@as(u32, 2), config.channel_count);
    try testing.expectEqual(SampleFormat.pcm_int16, config.sample_format);
    try testing.expectEqual(AudioDeviceState.started, config.audio_out_state);
}

test "DeviceName" {
    const testing = std.testing;
    const name = DeviceName.init("Test Device");
    try testing.expectEqual(@as(usize, 11), name.length);
    try testing.expectEqualStrings("Test Device", name.asSlice());
}
