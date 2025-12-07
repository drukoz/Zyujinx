//! SDL2 Audio Backend
//! Connects the audio manager to actual SDL2 audio output

const std = @import("std");
const ui = @import("ui");
const sdl = ui.sdl2;
const c = sdl.c;
const audio = @import("audio");
const AudioManager = audio.AudioManager;

pub const SDL2AudioBackend = struct {
    device_id: c.SDL_AudioDeviceID,
    audio_spec: c.SDL_AudioSpec,
    manager: *AudioManager,
    buffer: []f32,
    allocator: std.mem.Allocator,

    /// Initialize SDL2 audio output
    pub fn init(allocator: std.mem.Allocator, manager: *AudioManager) !*SDL2AudioBackend {
        // Initialize SDL audio subsystem
        if (c.SDL_InitSubSystem(c.SDL_INIT_AUDIO) != 0) {
            std.log.err("SDL_InitSubSystem(AUDIO) failed: {s}", .{c.SDL_GetError()});
            return error.SDLAudioInitFailed;
        }

        var backend = try allocator.create(SDL2AudioBackend);
        errdefer allocator.destroy(backend);

        // Request audio spec
        var desired: c.SDL_AudioSpec = undefined;
        desired.freq = 48000; // 48kHz - Switch native sample rate
        desired.format = c.AUDIO_F32SYS; // Float32 format
        desired.channels = 2; // Stereo
        desired.samples = 1024; // Buffer size
        desired.callback = audioCallback;
        desired.userdata = backend;

        // Open audio device
        var obtained: c.SDL_AudioSpec = undefined;
        const device_id = c.SDL_OpenAudioDevice(
            null, // Default device
            0, // Not for recording
            &desired,
            &obtained,
            0, // No allowed changes
        );

        if (device_id == 0) {
            std.log.err("SDL_OpenAudioDevice failed: {s}", .{c.SDL_GetError()});
            return error.AudioDeviceOpenFailed;
        }

        std.log.info("[SDL2Audio] Device opened: {}Hz, {} channels, {} samples", .{
            obtained.freq,
            obtained.channels,
            obtained.samples,
        });

        const buffer_size = @as(usize, @intCast(obtained.samples * obtained.channels));
        const buffer = try allocator.alloc(f32, buffer_size);
        errdefer allocator.free(buffer);

        backend.* = .{
            .device_id = device_id,
            .audio_spec = obtained,
            .manager = manager,
            .buffer = buffer,
            .allocator = allocator,
        };

        // Start audio playback
        c.SDL_PauseAudioDevice(device_id, 0);

        return backend;
    }

    /// Cleanup
    pub fn deinit(self: *SDL2AudioBackend) void {
        c.SDL_CloseAudioDevice(self.device_id);
        self.allocator.free(self.buffer);
        self.allocator.destroy(self);
    }

    /// SDL audio callback - called by SDL2 when audio buffer needs refilling
    fn audioCallback(userdata: ?*anyopaque, stream: [*c]u8, len: c_int) callconv(.C) void {
        const self: *SDL2AudioBackend = @ptrCast(@alignCast(userdata.?));
        
        // Calculate number of samples
        const sample_count: usize = @intCast(@divExact(len, @sizeOf(f32)));
        const output: [*]f32 = @ptrCast(@alignCast(stream));

        // Get samples from audio manager
        const samples_provided = self.manager.getSamplesNeeded();
        
        if (samples_provided > 0) {
            // In a real implementation, copy samples from audio manager buffers
            // For now, just output silence
            @memset(output[0..sample_count], 0.0);
        } else {
            // No audio data available, output silence
            @memset(output[0..sample_count], 0.0);
        }
    }
};
