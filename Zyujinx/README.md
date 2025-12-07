# Zyujinx

**Nintendo Switch Emulator - Zig Edition**

A complete rewrite of [Ryujinx](https://github.com/Ryujinx/Ryujinx) from C# to Zig, focusing on performance, minimal dependencies, and modern systems programming.

## Project Status

🚧 **Early Development** - This is an active rewrite project following the 24-month timeline outlined in `REWRITE_TIMELINE.md`.

**Current Phase:** Month 2 - Infrastructure Setup
- ✅ Build system and project structure
- ✅ Core utilities module
- 🚧 Memory management (in progress)
- ⏳ CPU emulation (upcoming)

## Features (Planned)

- **CPU Emulation:** ARM64/ARM32 JIT compiler (ARMeilleure → Zig)
- **Graphics:** Vulkan and OpenGL backends
- **Audio:** Multiple backend support (OpenAL, SDL2, SoundIO)
- **HLE:** Nintendo Switch OS service emulation
- **Input:** Controller, keyboard, and motion support
- **No .NET Runtime:** Standalone binaries with no external runtime dependencies

## Building from Source

### Prerequisites

- [Zig](https://ziglang.org/download/) 0.13.0 or later
- A C compiler (for linking external libraries)

### Build Instructions

```bash
# Clone the repository
git clone <repository-url>
cd Zyujinx

# Build the project
zig build

# Run the emulator
zig build run

# Run tests
zig build test
```

### Cross-Compilation

Zig's excellent cross-compilation support allows building for multiple platforms:

```bash
# Build for Windows (x86_64)
zig build -Dtarget=x86_64-windows

# Build for Linux (x86_64)
zig build -Dtarget=x86_64-linux

# Build for macOS (x86_64)
zig build -Dtarget=x86_64-macos

# Build for macOS (Apple Silicon)
zig build -Dtarget=aarch64-macos
```

### Build Modes

```bash
# Debug build (default)
zig build

# Release with safety checks
zig build -Doptimize=ReleaseSafe

# Fast release build
zig build -Doptimize=ReleaseFast

# Small binary size
zig build -Doptimize=ReleaseSmall
```

## Project Structure

```
Zyujinx/
├── build.zig              # Build configuration
├── src/
│   ├── main.zig           # Entry point
│   ├── common/            # Common utilities (logging, config, etc.)
│   ├── memory/            # Memory management subsystem
│   ├── cpu/               # CPU emulation (JIT compiler)
│   ├── graphics/          # Graphics emulation and backends
│   ├── audio/             # Audio renderer and backends
│   ├── input/             # Input handling
│   ├── hle/               # High-level emulation (Switch OS services)
│   └── horizon/           # Horizon OS services and IPC
└── REWRITE_TIMELINE.md    # Detailed rewrite plan
```

## Module Overview

### Common (`src/common/`)
Core utilities used across all modules:
- Logging system
- Configuration management
- Error handling
- Data structures

### Memory (`src/memory/`)
Virtual memory management for Switch emulation:
- Memory mapping and protection (mmap/VirtualAlloc)
- Memory tracking and invalidation
- Platform-specific implementations

### CPU (`src/cpu/`)
ARM CPU emulation with JIT compilation:
- ARM64 and ARM32 instruction decoders
- Intermediate representation (IR)
- x86-64 code generation
- Translation cache (PPTC)
- Optimization passes

### Graphics (`src/graphics/`)
GPU emulation and rendering:
- Maxwell GPU emulation
- Shader translation (Maxwell → GLSL/SPIR-V)
- Vulkan backend
- OpenGL backend
- Texture and buffer management

### Audio (`src/audio/`)
Audio rendering and processing:
- Audio command processing
- Voice mixing and effects
- Multiple backend support

### Input (`src/input/`)
Input device handling:
- Controller support
- Keyboard and mouse
- Motion controls
- Haptic feedback

### HLE (`src/hle/`)
High-level emulation of Switch OS:
- System calls (SVCs)
- File system services
- System services (am, fs, hid, etc.)
- Kernel emulation

### Horizon (`src/horizon/`)
Horizon OS layer:
- IPC system
- Service management
- OS abstractions

## Why Zig?

The rewrite to Zig offers several advantages:

- **Performance:** Manual memory management and no GC pauses
- **Safety:** Compile-time memory safety checks
- **Zero Dependencies:** No runtime required (unlike .NET)
- **Cross-Compilation:** Built-in support for all platforms
- **Simplicity:** Explicit, straightforward code
- **Modern:** Language designed with lessons from C/C++/Rust
- **Comptime:** Powerful compile-time metaprogramming

## Development Timeline

See [REWRITE_TIMELINE.md](REWRITE_TIMELINE.md) for the complete 24-month development plan.

**Current Milestones:**
- ✅ Month 1: Analysis & Architecture
- 🚧 Month 2: Infrastructure Setup
- ⏳ Months 3-8: Core Emulation Layer
- ⏳ Months 9-12: Graphics Stack
- ⏳ Months 13-14: Audio & Input
- ⏳ Months 15-16: Horizon OS Services
- ⏳ Months 17-19: User Interface
- ⏳ Months 20-22: Testing & Integration
- ⏳ Months 23-24: Polish & Release

## Contributing

This project is in early development. Contributions are welcome once core infrastructure is established.

### Development Setup

1. Install Zig 0.13.0 or later
2. Clone the repository
3. Run `zig build test` to verify setup
4. See `docs/` for coding guidelines (coming soon)

## License

To be determined - will maintain compatibility with Ryujinx licensing.

## Acknowledgments

- **Ryujinx Team:** Original C# emulator that this project is based on
- **Zig Community:** For the excellent language and tooling
- **Nintendo Switch Community:** For reverse engineering efforts

## Related Projects

- [Ryujinx](https://github.com/Ryujinx/Ryujinx) - Original C# emulator
- [Yuzu](https://github.com/yuzu-emu/yuzu) - Alternative Switch emulator

---

**Note:** This is an independent rewrite project and is not affiliated with the official Ryujinx project.
