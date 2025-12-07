# Zyujinx Audio Subsystem

Port of Ryujinx audio renderer and effects system to Zig.

## Overview

The audio subsystem provides:
- **Voice Processing**: Up to 256 simultaneous voices with pitch/volume control
- **Effects**: Delay, reverb, 3D reverb, biquad filters, limiter
- **Mixing**: 24 mix buses with dependency-based routing
- **Low-Latency Buffering**: Ring buffers with underrun/overrun detection
- **DSP Processing**: PCM conversion, ADPCM decoding, resampling, filters

## Module Structure

```
src/audio/
├── audio.zig              # Main module
├── common.zig             # Common types and constants
├── audio_manager.zig      # Audio manager
├── input.zig              # Input management
├── output.zig             # Output management
├── renderer/              # Audio renderer
│   ├── voice.zig          # Voice processing
│   ├── effect.zig         # Effects system
│   ├── mix.zig            # Mixing system
│   ├── buffering.zig      # Buffer management
│   └── audio_render_system.zig  # Main renderer
└── dsp/                   # DSP processing
    ├── helpers.zig        # DSP helper functions
    └── audio_processor.zig  # Audio processor thread
```

## Usage Example

```zig
const std = @import("std");
const audio = @import("audio.zig");

pub fn main() !void {
    const allocator = std.heap.page_allocator;
    
    // Create render system
    const params = audio.renderer.AudioRenderSystem.InitParams{
        .sample_rate = 48000,
        .sample_count = 240,  // 5ms @ 48kHz
        .mix_buffer_count = 24,
        .voice_count = 256,
        .effect_count = 256,
        .mix_count = 24,
        .revision = 5,
    };
    
    var render_system = try audio.renderer.AudioRenderSystem.init(allocator, params);
    defer render_system.deinit();
    
    // Start rendering
    render_system.start();
    
    // Process frames
    while (true) {
        try render_system.processFrame();
        std.time.sleep(5 * std.time.ns_per_ms);
    }
}
```

## Features

### Voice Processing
- Sample formats: PCM16, PCM32, Float, ADPCM
- Sample rate conversion (linear/cubic interpolation)
- Pitch adjustment
- 2 biquad filters per voice
- Volume control with ramping
- Priority-based scheduling
- Wave buffer management (4 buffers per voice)

### Audio Effects
- **Delay**: Configurable delay time, feedback, multi-channel
- **Reverb**: Room/hall/plate modes with decay/diffusion
- **3D Reverb**: Advanced modes with early reflections
- **Biquad Filter**: Low-pass, high-pass, band-pass filters
- **Limiter**: Threshold-based limiting with envelope tracking

### Mixing System
- 24 mix buses
- Topological sorting (dependency-based)
- Volume control per mix
- Surround sound support (up to 6 channels)
- Upmixing/downmixing

### Low-Latency Buffering
- Thread-safe ring buffers
- Configurable latency targets
- Underrun/overrun detection
- Performance statistics
- Buffer level monitoring

## Performance

### Target Performance (240 samples @ 48kHz = 5ms frame)
- Voice processing: < 1.5ms
- Effect processing: < 1.5ms
- Mixing: < 1.0ms
- Overhead: < 1.0ms

### Memory Usage
- Voice context (256 voices): ~500 KB
- Effect context (256 effects): ~200 KB
- Mix buffers: ~25 KB
- Ring buffers: 100-500 KB (configurable)
- Total: ~1-2 MB per render system

## Testing

Run all audio tests:
```bash
zig build test --summary all
```

Run specific test:
```bash
zig test src/audio/renderer/voice.zig
zig test src/audio/dsp/helpers.zig
```

## Architecture Notes

### Thread Safety
- Mutexes protect shared state in managers
- Atomics for performance counters
- Lock-free ring buffers for audio path

### Memory Management
- Allocator-based design
- Explicit init/deinit lifecycle
- Zero-copy where possible
- Pre-allocated buffers

### Revision-Based Features
The audio renderer supports multiple hardware revisions (REV1-REV8):
- REV1: Basic voice and mixing
- REV2: Splitters
- REV3: Long pre-delay (350ms)
- REV4: Increased time limit (75%)
- REV5: Float biquad, voice flushing, 80% time limit
- REV6+: Additional effects and optimizations

## Next Steps

See TASK_17_COMPLETION.md for:
- Detailed implementation notes
- Known limitations
- Integration with audio backends (Task 18)
- Future enhancements

## References

- C# Source: `ryujinx-master/src/Ryujinx.Audio/`
- Nintendo Switch Audio Hardware: [switchbrew.org](https://switchbrew.org/wiki/Audio_services)
