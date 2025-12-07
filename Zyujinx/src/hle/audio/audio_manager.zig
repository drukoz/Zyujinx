// HLE audio manager bridge to core audio subsystem
// Provides access to the shared AudioManager implementation without duplicating logic

const std = @import("std");
const audio = @import("audio");

pub const AudioManager = audio.AudioManager;
pub const AudioRenderSystem = audio.renderer.AudioRenderSystem;
pub const VoiceState = audio.renderer.VoiceState;
pub const SampleFormat = audio.common.SampleFormat;

/// Convenience helper used by HLE services to provision an audio manager instance.
pub fn createAudioManager(allocator: std.mem.Allocator) !*AudioManager {
    const manager = try allocator.create(AudioManager);
    manager.* = AudioManager.init(allocator);
    return manager;
}

/// Destroy an audio manager previously created by `createAudioManager`.
pub fn destroyAudioManager(allocator: std.mem.Allocator, manager: *AudioManager) void {
    manager.deinit();
    allocator.destroy(manager);
}
