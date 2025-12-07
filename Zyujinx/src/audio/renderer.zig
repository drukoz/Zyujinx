// Audio renderer module
const std = @import("std");

pub const voice = @import("renderer/voice.zig");
pub const effect = @import("renderer/effect.zig");
pub const mix = @import("renderer/mix.zig");
pub const buffering = @import("renderer/buffering.zig");

// Re-export commonly used types
pub const VoiceInfo = voice.VoiceInfo;
pub const VoiceContext = voice.VoiceContext;
pub const VoiceState = voice.VoiceState;
pub const EffectContext = effect.EffectContext;
pub const EffectType = effect.EffectType;
pub const MixContext = mix.MixContext;
pub const AudioMixer = mix.AudioMixer;
pub const AudioBufferManager = buffering.AudioBufferManager;
pub const FrameBuffer = buffering.FrameBuffer;

pub const AudioRenderSystem = @import("renderer/audio_render_system.zig").AudioRenderSystem;

test {
    std.testing.refAllDecls(@This());
}
