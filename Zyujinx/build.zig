const std = @import("std");

pub fn build(b: *std.Build) void {
    // ========================================================================
    // Build Configuration Options
    // ========================================================================

    // Cross-compilation targets (use -Dtarget=<target> to specify)
    // Examples:
    //   zig build -Dtarget=x86_64-windows
    //   zig build -Dtarget=x86_64-linux
    //   zig build -Dtarget=x86_64-macos
    //   zig build -Dtarget=aarch64-macos (Apple Silicon)
    const target = b.standardTargetOptions(.{});

    // Optimization level (use -Doptimize=<level>)
    // Levels: Debug, ReleaseSafe, ReleaseFast, ReleaseSmall
    const optimize = b.standardOptimizeOption(.{});

    // Custom build options
    const enable_tracy = b.option(bool, "tracy", "Enable Tracy profiler integration") orelse false;
    const enable_logging = b.option(bool, "logging", "Enable verbose logging") orelse true;
    const enable_assertions = b.option(bool, "assertions", "Enable runtime assertions") orelse (optimize == .Debug);

    // Build configuration module
    const config = b.addOptions();
    config.addOption(bool, "enable_tracy", enable_tracy);
    config.addOption(bool, "enable_logging", enable_logging);
    config.addOption(bool, "enable_assertions", enable_assertions);
    config.addOption([]const u8, "version", "0.1.0-alpha");
    config.addOption([]const u8, "build_date", "2025-11-05");

    // ========================================================================
    // Module Definitions
    // ========================================================================

    // Common module - base utilities, logging, data structures
    const common = b.addModule("common", .{
        .root_source_file = b.path("src/common/common.zig"),
    });
    common.addImport("config", config.createModule());

    // Memory module - virtual memory management, allocators
    const memory = b.addModule("memory", .{
        .root_source_file = b.path("src/memory/memory.zig"),
    });
    memory.addImport("common", common);
    memory.addImport("config", config.createModule());

    // CPU module - ARM emulation, JIT compiler
    const cpu = b.addModule("cpu", .{
        .root_source_file = b.path("src/cpu/cpu.zig"),
    });
    cpu.addImport("common", common);
    cpu.addImport("memory", memory);
    cpu.addImport("config", config.createModule());

    // Graphics module - GPU emulation, Vulkan/OpenGL backends
    const graphics = b.addModule("graphics", .{
        .root_source_file = b.path("src/graphics/graphics.zig"),
    });
    graphics.addImport("common", common);
    graphics.addImport("memory", memory);
    graphics.addImport("config", config.createModule());

    // Audio module - audio rendering and backends
    const audio = b.addModule("audio", .{
        .root_source_file = b.path("src/audio/audio.zig"),
    });
    audio.addImport("common", common);
    audio.addImport("config", config.createModule());

    // Crypto module - encryption/decryption for NCA files
    const crypto_module = b.addModule("crypto", .{
        .root_source_file = b.path("src/crypto.zig"),
    });
    crypto_module.addImport("common", common);

    // HLE module - high-level emulation of Switch OS services
    const hle = b.addModule("hle", .{
        .root_source_file = b.path("src/hle/hle.zig"),
    });
    hle.addImport("common", common);
    hle.addImport("memory", memory);
    hle.addImport("cpu", cpu);
    hle.addImport("audio", audio);
    hle.addImport("crypto", crypto_module);
    hle.addImport("config", config.createModule());

    // Horizon module - Nintendo Switch OS layer
    const horizon = b.addModule("horizon", .{
        .root_source_file = b.path("src/horizon/horizon.zig"),
    });
    horizon.addImport("common", common);
    horizon.addImport("hle", hle);
    horizon.addImport("config", config.createModule());

    // UI module - hybrid TUI/GUI interface
    const ui = b.addModule("ui", .{
        .root_source_file = b.path("src/ui/main.zig"),
    });
    ui.addImport("common", common);
    ui.addImport("config", config.createModule());

    // Add ui dependency to graphics for SDL2 backend
    graphics.addImport("ui", ui);

    // Input module - controller and input handling (needs hle and ui)
    const input = b.addModule("input", .{
        .root_source_file = b.path("src/input/input.zig"),
    });
    input.addImport("common", common);
    input.addImport("ui", ui);
    input.addImport("hle", hle);
    input.addImport("config", config.createModule());

    // Emulator core - integration layer for all subsystems
    const emulator_module = b.addModule("emulator", .{
        .root_source_file = b.path("src/emulator.zig"),
    });
    emulator_module.addImport("common", common);
    emulator_module.addImport("memory", memory);
    emulator_module.addImport("cpu", cpu);
    emulator_module.addImport("graphics", graphics);
    emulator_module.addImport("audio", audio);
    emulator_module.addImport("input", input);
    emulator_module.addImport("hle", hle);
    emulator_module.addImport("horizon", horizon);
    emulator_module.addImport("crypto", crypto_module);
    emulator_module.addImport("config", config.createModule());

    // UI needs access to emulator for bridge
    ui.addImport("emulator", emulator_module);
    emulator_module.addImport("horizon", horizon);
    emulator_module.addImport("config", config.createModule());

    // ========================================================================
    // Main Executable
    // ========================================================================

    const exe = b.addExecutable(.{
        .name = "zyujinx",
        .root_source_file = b.path("src/main.zig"),
        .target = target,
        .optimize = optimize,
    });

    // Import all modules into the executable
    exe.root_module.addImport("common", common);
    exe.root_module.addImport("memory", memory);
    exe.root_module.addImport("cpu", cpu);
    exe.root_module.addImport("graphics", graphics);
    exe.root_module.addImport("audio", audio);
    exe.root_module.addImport("input", input);
    exe.root_module.addImport("hle", hle);
    exe.root_module.addImport("horizon", horizon);
    exe.root_module.addImport("ui", ui);
    exe.root_module.addImport("emulator", emulator_module);
    exe.root_module.addImport("config", config.createModule());

    // Platform-specific linking
    exe.linkLibC();

    // Audio backend libraries
    // Add library search paths for keg-only Homebrew packages
    exe.addLibraryPath(.{ .cwd_relative = "/opt/homebrew/opt/openal-soft/lib" });
    exe.addIncludePath(.{ .cwd_relative = "/opt/homebrew/opt/openal-soft/include" });
    exe.addLibraryPath(.{ .cwd_relative = "/opt/homebrew/opt/sdl2/lib" });

    // SDL2 - cross-platform multimedia library (includes provided by linkSystemLibrary)
    exe.linkSystemLibrary("sdl2");

    // FFmpeg - video decoding libraries
    exe.addLibraryPath(.{ .cwd_relative = "/opt/homebrew/opt/ffmpeg/lib" });
    exe.addIncludePath(.{ .cwd_relative = "/opt/homebrew/opt/ffmpeg/include" });
    exe.linkSystemLibrary("avcodec");
    exe.linkSystemLibrary("avutil");

    // OpenAL - using openal-soft from Homebrew
    exe.linkSystemLibrary("openal");

    // SoundIO - cross-platform audio library (optional for now)
    // exe.linkSystemLibrary("soundio");

    // TODO: Fix emulator initialization issues
    // b.installArtifact(exe);

    // ========================================================================
    // Headless Mode (for testing and benchmarking)
    // ========================================================================

    const headless = b.addExecutable(.{
        .name = "zyujinx-headless",
        .root_source_file = b.path("src/headless.zig"),
        .target = target,
        .optimize = optimize,
    });

    headless.root_module.addImport("common", common);
    headless.root_module.addImport("emulator", emulator_module);
    headless.root_module.addImport("memory", memory);
    headless.root_module.addImport("cpu", cpu);
    headless.root_module.addImport("graphics", graphics);
    headless.root_module.addImport("audio", audio);
    headless.root_module.addImport("input", input);
    headless.root_module.addImport("hle", hle);
    headless.root_module.addImport("horizon", horizon);
    headless.root_module.addImport("config", config.createModule());
    headless.linkLibC();

    // FFmpeg libraries for video decoding
    headless.addLibraryPath(.{ .cwd_relative = "/opt/homebrew/opt/ffmpeg/lib" });
    headless.addIncludePath(.{ .cwd_relative = "/opt/homebrew/opt/ffmpeg/include" });
    headless.linkSystemLibrary("avcodec");
    headless.linkSystemLibrary("avutil");

    // TODO: Fix module dependency issues
    // b.installArtifact(headless);

    const run_headless = b.addRunArtifact(headless);
    run_headless.step.dependOn(b.getInstallStep());
    if (b.args) |args| {
        run_headless.addArgs(args);
    }

    const headless_step = b.step("run-headless", "Run headless mode");
    headless_step.dependOn(&run_headless.step);

    // ========================================================================
    // TUI Launcher (for testing UI without full emulator)
    // ========================================================================

    const launcher = b.addExecutable(.{
        .name = "zyujinx-tui",
        .root_source_file = b.path("src/launcher.zig"),
        .target = target,
        .optimize = optimize,
    });

    launcher.root_module.addImport("ui", ui);
    launcher.root_module.addImport("common", common);
    launcher.root_module.addImport("config", config.createModule());
    launcher.linkLibC();

    // SDL2 - Add include paths manually before linkSystemLibrary to work around Zig 0.14 @cImport bug
    launcher.addIncludePath(.{ .cwd_relative = "/opt/homebrew/include" });
    launcher.addIncludePath(.{ .cwd_relative = "/opt/homebrew/include/SDL2" });
    launcher.addLibraryPath(.{ .cwd_relative = "/opt/homebrew/lib" });
    launcher.linkSystemLibrary("SDL2");

    // FFmpeg libraries for video decoding
    launcher.addLibraryPath(.{ .cwd_relative = "/opt/homebrew/opt/ffmpeg/lib" });
    launcher.addIncludePath(.{ .cwd_relative = "/opt/homebrew/opt/ffmpeg/include" });
    launcher.linkSystemLibrary("avcodec");
    launcher.linkSystemLibrary("avutil");

    // OpenGL framework (macOS) - needed for SDL2Backend graphics
    launcher.linkFramework("OpenGL");

    b.installArtifact(launcher);

    const run_launcher = b.addRunArtifact(launcher);
    run_launcher.step.dependOn(b.getInstallStep());

    const launcher_step = b.step("run-tui", "Run TUI launcher");
    launcher_step.dependOn(&run_launcher.step);

    // ========================================================================
    // Tier 4 Graphics Demo
    // ========================================================================

    const demo_tier4 = b.addExecutable(.{
        .name = "demo_tier4",
        .root_source_file = b.path("demo_tier4.zig"),
        .target = target,
        .optimize = optimize,
    });

    demo_tier4.root_module.addImport("graphics", graphics);
    demo_tier4.root_module.addImport("common", common);
    demo_tier4.root_module.addImport("memory", memory);
    demo_tier4.root_module.addImport("ui", ui);
    demo_tier4.root_module.addImport("config", config.createModule());
    demo_tier4.linkLibC();

    // SDL2 for windowing
    demo_tier4.addIncludePath(.{ .cwd_relative = "/opt/homebrew/include" });
    demo_tier4.addIncludePath(.{ .cwd_relative = "/opt/homebrew/include/SDL2" });
    demo_tier4.addLibraryPath(.{ .cwd_relative = "/opt/homebrew/lib" });
    demo_tier4.linkSystemLibrary("SDL2");

    // OpenGL framework (macOS)
    demo_tier4.linkFramework("OpenGL");

    b.installArtifact(demo_tier4);

    const run_demo_tier4 = b.addRunArtifact(demo_tier4);
    run_demo_tier4.step.dependOn(b.getInstallStep());

    const demo_tier4_step = b.step("run-demo-tier4", "Run Tier 4 graphics demo");
    demo_tier4_step.dependOn(&run_demo_tier4.step);

    // Demo: GPU Context with FIFO
    const demo_gpu_context = b.addExecutable(.{
        .name = "demo_gpu_context",
        .root_source_file = b.path("demo_gpu_context.zig"),
        .target = target,
        .optimize = optimize,
    });
    demo_gpu_context.root_module.addImport("graphics", graphics);
    demo_gpu_context.root_module.addImport("ui", ui);
    demo_gpu_context.root_module.addImport("common", common);
    demo_gpu_context.root_module.addImport("config", config.createModule());
    demo_gpu_context.linkLibC();
    demo_gpu_context.addIncludePath(.{ .cwd_relative = "/opt/homebrew/include" });
    demo_gpu_context.addIncludePath(.{ .cwd_relative = "/opt/homebrew/include/SDL2" });
    demo_gpu_context.addLibraryPath(.{ .cwd_relative = "/opt/homebrew/lib" });
    demo_gpu_context.linkSystemLibrary("SDL2");
    demo_gpu_context.linkFramework("OpenGL");
    b.installArtifact(demo_gpu_context);

    const run_demo_gpu_context = b.addRunArtifact(demo_gpu_context);
    run_demo_gpu_context.step.dependOn(b.getInstallStep());

    const demo_gpu_context_step = b.step("run-demo-gpu", "Run GPU Context FIFO demo");
    demo_gpu_context_step.dependOn(&run_demo_gpu_context.step);

    // Demo: Renderer Triangle
    const demo_renderer_triangle = b.addExecutable(.{
        .name = "demo_renderer_triangle",
        .root_source_file = b.path("demo_renderer_triangle.zig"),
        .target = target,
        .optimize = optimize,
    });
    demo_renderer_triangle.root_module.addImport("graphics", graphics);
    demo_renderer_triangle.root_module.addImport("ui", ui);
    demo_renderer_triangle.root_module.addImport("common", common);
    demo_renderer_triangle.root_module.addImport("config", config.createModule());
    demo_renderer_triangle.linkLibC();
    demo_renderer_triangle.addIncludePath(.{ .cwd_relative = "/opt/homebrew/include" });
    demo_renderer_triangle.addIncludePath(.{ .cwd_relative = "/opt/homebrew/include/SDL2" });
    demo_renderer_triangle.addLibraryPath(.{ .cwd_relative = "/opt/homebrew/lib" });
    demo_renderer_triangle.linkSystemLibrary("SDL2");
    demo_renderer_triangle.linkFramework("OpenGL");
    b.installArtifact(demo_renderer_triangle);

    const run_demo_renderer_triangle = b.addRunArtifact(demo_renderer_triangle);
    run_demo_renderer_triangle.step.dependOn(b.getInstallStep());

    const demo_renderer_triangle_step = b.step("run-demo-triangle", "Run Renderer Triangle demo");
    demo_renderer_triangle_step.dependOn(&run_demo_renderer_triangle.step);

    // ========================================================================
    // Test: Game Loader (NRO + CPU + HLE integration)
    // ========================================================================

    const test_game_loader = b.addExecutable(.{
        .name = "test_game_loader",
        .root_source_file = b.path("test_game_loader.zig"),
        .target = target,
        .optimize = optimize,
    });
    test_game_loader.root_module.addImport("emulator", emulator_module);
    test_game_loader.root_module.addImport("graphics", graphics);
    test_game_loader.root_module.addImport("ui", ui);
    test_game_loader.root_module.addImport("common", common);
    test_game_loader.root_module.addImport("cpu", cpu);
    test_game_loader.root_module.addImport("memory", memory);
    test_game_loader.root_module.addImport("hle", hle);
    test_game_loader.root_module.addImport("config", config.createModule());
    test_game_loader.linkLibC();
    test_game_loader.addIncludePath(.{ .cwd_relative = "/opt/homebrew/include" });
    test_game_loader.addIncludePath(.{ .cwd_relative = "/opt/homebrew/include/SDL2" });
    test_game_loader.addLibraryPath(.{ .cwd_relative = "/opt/homebrew/lib" });
    test_game_loader.linkSystemLibrary("SDL2");
    test_game_loader.linkFramework("OpenGL");
    b.installArtifact(test_game_loader);

    const run_test_game_loader = b.addRunArtifact(test_game_loader);
    run_test_game_loader.step.dependOn(b.getInstallStep());

    const test_game_loader_step = b.step("test-game-loader", "Test game loading with NRO + CPU + HLE");
    test_game_loader_step.dependOn(&run_test_game_loader.step);

    // ========================================================================
    // Test: Commercial Game Loader (NSP/XCI with full integration)
    // ========================================================================

    const test_commercial_game = b.addExecutable(.{
        .name = "test_commercial_game",
        .root_source_file = b.path("test_commercial_game.zig"),
        .target = target,
        .optimize = optimize,
    });
    test_commercial_game.root_module.addImport("emulator", emulator_module);
    test_commercial_game.root_module.addImport("graphics", graphics);
    test_commercial_game.root_module.addImport("ui", ui);
    test_commercial_game.root_module.addImport("common", common);
    test_commercial_game.root_module.addImport("cpu", cpu);
    test_commercial_game.root_module.addImport("memory", memory);
    test_commercial_game.root_module.addImport("hle", hle);
    test_commercial_game.root_module.addImport("input", input);
    test_commercial_game.root_module.addImport("audio", audio);
    test_commercial_game.root_module.addImport("crypto", crypto_module);
    test_commercial_game.root_module.addImport("config", config.createModule());
    test_commercial_game.linkLibC();
    test_commercial_game.addIncludePath(.{ .cwd_relative = "/opt/homebrew/include" });
    test_commercial_game.addIncludePath(.{ .cwd_relative = "/opt/homebrew/include/SDL2" });
    test_commercial_game.addLibraryPath(.{ .cwd_relative = "/opt/homebrew/lib" });
    test_commercial_game.linkSystemLibrary("SDL2");
    test_commercial_game.linkFramework("OpenGL");
    b.installArtifact(test_commercial_game);

    const run_test_commercial_game = b.addRunArtifact(test_commercial_game);
    run_test_commercial_game.step.dependOn(b.getInstallStep());

    const test_commercial_game_step = b.step("test-commercial-game", "Test commercial game loading (NSP/XCI)");
    test_commercial_game_step.dependOn(&run_test_commercial_game.step);

    // NCA decryption debug test
    const test_nca_decrypt = b.addExecutable(.{
        .name = "test_nca_decrypt",
        .root_source_file = b.path("test_nca_decrypt.zig"),
        .target = target,
        .optimize = optimize,
    });
    test_nca_decrypt.root_module.addImport("crypto", crypto_module);
    test_nca_decrypt.root_module.addImport("common", common);
    b.installArtifact(test_nca_decrypt);

    // NCA game loading test (no graphics)
    const test_nca_load_game = b.addExecutable(.{
        .name = "test_nca_load_game",
        .root_source_file = b.path("test_nca_load_game.zig"),
        .target = target,
        .optimize = optimize,
    });
    test_nca_load_game.root_module.addImport("emulator", emulator_module);
    test_nca_load_game.root_module.addImport("common", common);
    test_nca_load_game.linkLibC();
    test_nca_load_game.addIncludePath(.{ .cwd_relative = "/opt/homebrew/include" });
    test_nca_load_game.addIncludePath(.{ .cwd_relative = "/opt/homebrew/include/SDL2" });
    test_nca_load_game.addLibraryPath(.{ .cwd_relative = "/opt/homebrew/lib" });
    test_nca_load_game.linkSystemLibrary("SDL2");
    test_nca_load_game.linkFramework("OpenGL");
    b.installArtifact(test_nca_load_game);

    // ========================================================================
    // Graphics Emulator Integration Test
    // ========================================================================

    const test_graphics_emu = b.addExecutable(.{
        .name = "test_graphics_emulator",
        .root_source_file = b.path("test_graphics_emulator.zig"),
        .target = target,
        .optimize = optimize,
    });

    test_graphics_emu.root_module.addImport("emulator", emulator_module);
    test_graphics_emu.root_module.addImport("common", common);
    test_graphics_emu.root_module.addImport("graphics", graphics);
    test_graphics_emu.root_module.addImport("ui", ui);
    test_graphics_emu.root_module.addImport("config", config.createModule());
    test_graphics_emu.linkLibC();

    // SDL2 for windowing
    test_graphics_emu.addIncludePath(.{ .cwd_relative = "/opt/homebrew/include" });
    test_graphics_emu.addIncludePath(.{ .cwd_relative = "/opt/homebrew/include/SDL2" });
    test_graphics_emu.addLibraryPath(.{ .cwd_relative = "/opt/homebrew/lib" });
    test_graphics_emu.linkSystemLibrary("SDL2");

    // OpenGL framework (macOS)
    test_graphics_emu.linkFramework("OpenGL");

    b.installArtifact(test_graphics_emu);

    const run_test_graphics_emu = b.addRunArtifact(test_graphics_emu);
    run_test_graphics_emu.step.dependOn(b.getInstallStep());

    const test_graphics_emu_step = b.step("test-gfx-emu", "Test graphics emulator integration");
    test_graphics_emu_step.dependOn(&run_test_graphics_emu.step);

    // ========================================================================
    // Pong.nro Homebrew Test
    // ========================================================================

    const test_pong = b.addExecutable(.{
        .name = "test_pong",
        .root_source_file = b.path("test_pong.zig"),
        .target = target,
        .optimize = optimize,
    });

    test_pong.root_module.addImport("emulator", emulator_module);
    test_pong.root_module.addImport("common", common);
    test_pong.root_module.addImport("graphics", graphics);
    test_pong.root_module.addImport("ui", ui);
    test_pong.root_module.addImport("config", config.createModule());
    test_pong.linkLibC();

    // SDL2 for windowing
    test_pong.addIncludePath(.{ .cwd_relative = "/opt/homebrew/include" });
    test_pong.addIncludePath(.{ .cwd_relative = "/opt/homebrew/include/SDL2" });
    test_pong.addLibraryPath(.{ .cwd_relative = "/opt/homebrew/lib" });
    test_pong.linkSystemLibrary("SDL2");

    // OpenGL framework (macOS)
    test_pong.linkFramework("OpenGL");

    b.installArtifact(test_pong);

    const run_test_pong = b.addRunArtifact(test_pong);
    run_test_pong.step.dependOn(b.getInstallStep());

    const test_pong_step = b.step("test-pong", "Test Pong.nro homebrew");
    test_pong_step.dependOn(&run_test_pong.step);

    // Test PPTC (Profiled Persistent Translation Cache)
    const test_pptc = b.addExecutable(.{
        .name = "test_pptc",
        .root_source_file = b.path("test_pptc.zig"),
        .target = target,
        .optimize = optimize,
    });
    test_pptc.root_module.addImport("config", config.createModule());
    test_pptc.root_module.addImport("common", common);
    test_pptc.root_module.addImport("cpu", cpu);
    test_pptc.root_module.addImport("memory", memory);

    b.installArtifact(test_pptc);

    const run_test_pptc = b.addRunArtifact(test_pptc);
    run_test_pptc.step.dependOn(b.getInstallStep());

    const test_pptc_step = b.step("test-pptc", "Test PPTC disk caching functionality");
    test_pptc_step.dependOn(&run_test_pptc.step);

    // ========================================================================
    // Run Command
    // ========================================================================

    const run_cmd = b.addRunArtifact(exe);
    run_cmd.step.dependOn(b.getInstallStep());
    if (b.args) |args| {
        run_cmd.addArgs(args);
    }

    const run_step = b.step("run", "Run Zyujinx emulator");
    run_step.dependOn(&run_cmd.step);

    // ========================================================================
    // Testing Infrastructure
    // ========================================================================

    // Main test suite
    const main_tests = b.addTest(.{
        .name = "main-tests",
        .root_source_file = b.path("src/main.zig"),
        .target = target,
        .optimize = optimize,
    });
    main_tests.root_module.addImport("config", config.createModule());

    // Module-specific test suites
    const common_tests = b.addTest(.{
        .name = "common-tests",
        .root_source_file = b.path("src/common/common.zig"),
        .target = target,
        .optimize = optimize,
    });
    common_tests.root_module.addImport("config", config.createModule());

    const memory_tests = b.addTest(.{
        .name = "memory-tests",
        .root_source_file = b.path("src/memory/memory.zig"),
        .target = target,
        .optimize = optimize,
    });
    memory_tests.root_module.addImport("common", common);
    memory_tests.root_module.addImport("config", config.createModule());

    const cpu_tests = b.addTest(.{
        .name = "cpu-tests",
        .root_source_file = b.path("src/cpu/cpu.zig"),
        .target = target,
        .optimize = optimize,
    });
    cpu_tests.root_module.addImport("common", common);
    cpu_tests.root_module.addImport("memory", memory);
    cpu_tests.root_module.addImport("config", config.createModule());

    const graphics_tests = b.addTest(.{
        .name = "graphics-tests",
        .root_source_file = b.path("src/graphics/graphics.zig"),
        .target = target,
        .optimize = optimize,
    });
    graphics_tests.root_module.addImport("common", common);
    graphics_tests.root_module.addImport("memory", memory);
    graphics_tests.root_module.addImport("config", config.createModule());

    const audio_tests = b.addTest(.{
        .name = "audio-tests",
        .root_source_file = b.path("src/audio/audio.zig"),
        .target = target,
        .optimize = optimize,
    });
    audio_tests.root_module.addImport("common", common);
    audio_tests.root_module.addImport("config", config.createModule());

    const input_tests = b.addTest(.{
        .name = "input-tests",
        .root_source_file = b.path("src/input/input.zig"),
        .target = target,
        .optimize = optimize,
    });
    input_tests.root_module.addImport("common", common);
    input_tests.root_module.addImport("config", config.createModule());

    const hle_tests = b.addTest(.{
        .name = "hle-tests",
        .root_source_file = b.path("src/hle/hle.zig"),
        .target = target,
        .optimize = optimize,
    });
    hle_tests.root_module.addImport("common", common);
    hle_tests.root_module.addImport("memory", memory);
    hle_tests.root_module.addImport("cpu", cpu);
    hle_tests.root_module.addImport("audio", audio);
    hle_tests.root_module.addImport("graphics", graphics);
    hle_tests.root_module.addImport("crypto", crypto_module);
    hle_tests.root_module.addImport("config", config.createModule());

    const ui_tests = b.addTest(.{
        .name = "ui-tests",
        .root_source_file = b.path("src/ui/main.zig"),
        .target = target,
        .optimize = optimize,
    });
    ui_tests.root_module.addImport("common", common);
    ui_tests.root_module.addImport("config", config.createModule());

    const emulator_tests = b.addTest(.{
        .name = "emulator-tests",
        .root_source_file = b.path("src/emulator.zig"),
        .target = target,
        .optimize = optimize,
    });
    emulator_tests.root_module.addImport("common", common);
    emulator_tests.root_module.addImport("memory", memory);
    emulator_tests.root_module.addImport("cpu", cpu);
    emulator_tests.root_module.addImport("graphics", graphics);
    emulator_tests.root_module.addImport("audio", audio);
    emulator_tests.root_module.addImport("input", input);
    emulator_tests.root_module.addImport("hle", hle);
    emulator_tests.root_module.addImport("horizon", horizon);
    emulator_tests.root_module.addImport("config", config.createModule());

    const headless_tests = b.addTest(.{
        .name = "headless-tests",
        .root_source_file = b.path("src/headless.zig"),
        .target = target,
        .optimize = optimize,
    });
    headless_tests.root_module.addImport("common", common);
    headless_tests.root_module.addImport("emulator", emulator_module);
    headless_tests.root_module.addImport("memory", memory);
    headless_tests.root_module.addImport("cpu", cpu);
    headless_tests.root_module.addImport("graphics", graphics);
    headless_tests.root_module.addImport("audio", audio);
    headless_tests.root_module.addImport("input", input);
    headless_tests.root_module.addImport("hle", hle);
    headless_tests.root_module.addImport("horizon", horizon);
    headless_tests.root_module.addImport("config", config.createModule());

    // Test execution steps
    const run_main_tests = b.addRunArtifact(main_tests);
    const run_common_tests = b.addRunArtifact(common_tests);
    const run_memory_tests = b.addRunArtifact(memory_tests);
    const run_cpu_tests = b.addRunArtifact(cpu_tests);
    const run_graphics_tests = b.addRunArtifact(graphics_tests);
    const run_audio_tests = b.addRunArtifact(audio_tests);
    const run_input_tests = b.addRunArtifact(input_tests);
    const run_hle_tests = b.addRunArtifact(hle_tests);
    const run_ui_tests = b.addRunArtifact(ui_tests);
    const run_emulator_tests = b.addRunArtifact(emulator_tests);
    const run_headless_tests = b.addRunArtifact(headless_tests);

    // Comprehensive test step - runs all tests
    const test_step = b.step("test", "Run all unit tests");
    test_step.dependOn(&run_main_tests.step);
    test_step.dependOn(&run_common_tests.step);
    test_step.dependOn(&run_memory_tests.step);
    test_step.dependOn(&run_cpu_tests.step);
    test_step.dependOn(&run_graphics_tests.step);
    test_step.dependOn(&run_audio_tests.step);
    test_step.dependOn(&run_input_tests.step);
    test_step.dependOn(&run_hle_tests.step);
    test_step.dependOn(&run_ui_tests.step);
    test_step.dependOn(&run_emulator_tests.step);
    test_step.dependOn(&run_headless_tests.step);

    // Integration test step - runs emulator and headless tests
    const integration_test_step = b.step("test-integration", "Run integration tests");
    integration_test_step.dependOn(&run_emulator_tests.step);
    integration_test_step.dependOn(&run_headless_tests.step);

    // Individual module test steps
    const test_common_step = b.step("test-common", "Run common module tests");
    test_common_step.dependOn(&run_common_tests.step);

    const test_memory_step = b.step("test-memory", "Run memory module tests");
    test_memory_step.dependOn(&run_memory_tests.step);

    const test_cpu_step = b.step("test-cpu", "Run CPU module tests");
    test_cpu_step.dependOn(&run_cpu_tests.step);

    const test_graphics_step = b.step("test-graphics", "Run graphics module tests");
    test_graphics_step.dependOn(&run_graphics_tests.step);

    const test_audio_step = b.step("test-audio", "Run audio module tests");
    test_audio_step.dependOn(&run_audio_tests.step);

    const test_input_step = b.step("test-input", "Run input module tests");
    test_input_step.dependOn(&run_input_tests.step);

    const test_hle_step = b.step("test-hle", "Run HLE module tests");
    test_hle_step.dependOn(&run_hle_tests.step);

    const test_ui_step = b.step("test-ui", "Run UI module tests");
    test_ui_step.dependOn(&run_ui_tests.step);

    const test_emulator_step = b.step("test-emulator", "Run emulator core tests");
    test_emulator_step.dependOn(&run_emulator_tests.step);

    const test_headless_step = b.step("test-headless", "Run headless mode tests");
    test_headless_step.dependOn(&run_headless_tests.step);

    // ========================================================================
    // Documentation Generation
    // ========================================================================

    const docs = b.addInstallDirectory(.{
        .source_dir = exe.getEmittedDocs(),
        .install_dir = .prefix,
        .install_subdir = "docs",
    });

    const docs_step = b.step("docs", "Generate and install documentation");
    docs_step.dependOn(&docs.step);

    // ========================================================================
    // Static Analysis & Code Quality
    // ========================================================================

    const fmt_step = b.step("fmt", "Format source code");
    const fmt = b.addFmt(.{
        .paths = &.{ "src", "build.zig" },
        .check = false,
    });
    fmt_step.dependOn(&fmt.step);

    const fmt_check_step = b.step("fmt-check", "Check source code formatting");
    const fmt_check = b.addFmt(.{
        .paths = &.{ "src", "build.zig" },
        .check = true,
    });
    fmt_check_step.dependOn(&fmt_check.step);

    // ========================================================================
    // Multi-Platform Build Targets
    // ========================================================================

    // Helper function to create platform-specific builds
    const PlatformBuild = struct {
        name: []const u8,
        target_query: std.Target.Query,
    };

    const platforms = [_]PlatformBuild{
        .{ .name = "windows-x64", .target_query = .{
            .cpu_arch = .x86_64,
            .os_tag = .windows,
            .abi = .gnu,
        } },
        .{ .name = "linux-x64", .target_query = .{
            .cpu_arch = .x86_64,
            .os_tag = .linux,
            .abi = .gnu,
        } },
        .{ .name = "macos-x64", .target_query = .{
            .cpu_arch = .x86_64,
            .os_tag = .macos,
        } },
        .{ .name = "macos-arm64", .target_query = .{
            .cpu_arch = .aarch64,
            .os_tag = .macos,
        } },
    };

    const build_all_step = b.step("build-all", "Build for all target platforms");

    for (platforms) |platform| {
        const platform_target = b.resolveTargetQuery(platform.target_query);

        const platform_exe = b.addExecutable(.{
            .name = b.fmt("zyujinx-{s}", .{platform.name}),
            .root_source_file = b.path("src/main.zig"),
            .target = platform_target,
            .optimize = optimize,
        });

        // Add all module imports
        platform_exe.root_module.addImport("common", common);
        platform_exe.root_module.addImport("memory", memory);
        platform_exe.root_module.addImport("cpu", cpu);
        platform_exe.root_module.addImport("graphics", graphics);
        platform_exe.root_module.addImport("audio", audio);
        platform_exe.root_module.addImport("input", input);
        platform_exe.root_module.addImport("hle", hle);
        platform_exe.root_module.addImport("horizon", horizon);
        platform_exe.root_module.addImport("config", config.createModule());

        // Platform-specific linking
        platform_exe.linkLibC();

        // Audio backend libraries - only enabled for native builds
        // Cross-compilation would require platform-specific library files
        // For now, disable audio libraries for cross-compilation targets
        // Users building on those platforms can install libraries locally and re-enable
        // platform_exe.linkSystemLibrary("sdl2");
        // platform_exe.linkSystemLibrary("openal");

        const install_platform = b.addInstallArtifact(platform_exe, .{
            .dest_dir = .{ .override = .{ .custom = b.fmt("bin/{s}", .{platform.name}) } },
        });

        build_all_step.dependOn(&install_platform.step);
    }

    // ========================================================================
    // CI/CD Support
    // ========================================================================

    const ci_step = b.step("ci", "Run full CI pipeline (build + test + fmt-check)");
    ci_step.dependOn(&exe.step);
    ci_step.dependOn(test_step);
    ci_step.dependOn(fmt_check_step);

    // ========================================================================
    // Clean Step
    // ========================================================================

    const clean_step = b.step("clean", "Remove build artifacts");
    const remove_zig_cache = b.addRemoveDirTree(b.path(".zig-cache"));
    const remove_zig_out = b.addRemoveDirTree(b.path("zig-out"));
    clean_step.dependOn(&remove_zig_cache.step);
    clean_step.dependOn(&remove_zig_out.step);
}
