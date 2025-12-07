// DSP (Digital Signal Processing) module
const std = @import("std");

pub const helpers = @import("dsp/helpers.zig");
pub const processor = @import("dsp/audio_processor.zig");
pub const effect_processor = @import("dsp/effect_processor.zig");

// Re-export commonly used helpers
pub const PcmHelper = helpers.PcmHelper;
pub const AdpcmHelper = helpers.AdpcmHelper;
pub const BiquadFilterHelper = helpers.BiquadFilterHelper;
pub const ResamplerHelper = helpers.ResamplerHelper;
pub const FixedPointHelper = helpers.FixedPointHelper;
pub const AudioProcessor = processor.AudioProcessor;

test {
    std.testing.refAllDecls(@This());
}
