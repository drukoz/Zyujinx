//! Headless emulator mode
//! Runs the emulator without UI for testing, benchmarking, and automation

const std = @import("std");
const common = @import("common");
const emulator = @import("emulator");

const HeadlessOptions = struct {
    rom_path: ?[]const u8 = null,
    frames_to_run: ?u64 = null,
    enable_logging: bool = true,
    log_level: common.LogLevel = .info,
    enable_jit: bool = true,
    enable_pptc: bool = false,
    graphics_backend: common.Config.GraphicsBackend = .headless,
    enable_audio: bool = false,
    benchmark_mode: bool = false,
};

pub fn runHeadless(allocator: std.mem.Allocator, options: HeadlessOptions) !void {
    // Initialize logger
    var logger = try common.Logger.init(allocator);
    defer logger.deinit();

    // Note: Logger currently doesn't have setMinLevel method
    // Logging configuration would go here when implemented

    logger.info(.application, "=== Zyujinx Headless Mode ===", .{});
    logger.info(.application, "Build: {s}", .{@import("config").version});

    // Create configuration
    var config = common.Config.default();
    config.enable_jit = options.enable_jit;
    config.enable_pptc = options.enable_pptc;
    config.graphics_backend = options.graphics_backend;
    config.audio.enable_audio = options.enable_audio;

    // Initialize emulator
    logger.info(.application, "Initializing emulator...", .{});
    const emu = try emulator.Emulator.initWithConfig(allocator, &logger, config);
    defer emu.deinit();

    try emu.initialize();
    logger.info(.application, "Emulator initialized successfully", .{});

    // Load ROM if provided
    if (options.rom_path) |rom_path| {
        logger.info(.application, "Loading ROM: {s}", .{rom_path});
        emu.loadGame(rom_path) catch |err| {
            logger.err(.application, "Failed to load ROM: {}", .{err});
            return err;
        };
    }

    // Run emulation
    if (options.frames_to_run) |frame_count| {
        logger.info(.application, "Running {} frames...", .{frame_count});

        const start_time = std.time.milliTimestamp();

        try emu.start();

        var frame: u64 = 0;
        while (frame < frame_count) : (frame += 1) {
            emu.runFrame() catch |err| {
                logger.err(.application, "Error running frame {}: {}", .{ frame, err });
                break;
            };

            // Progress reporting
            if (frame > 0 and frame % 1000 == 0) {
                logger.info(.application, "Frame {}/{}", .{ frame, frame_count });
            }
        }

        emu.stop();

        const end_time = std.time.milliTimestamp();
        const elapsed_ms = @as(u64, @intCast(end_time - start_time));

        // Report statistics
        const stats = emu.getStats();
        logger.info(.application, "\n=== Execution Statistics ===", .{});
        logger.info(.application, "Frames executed: {}", .{stats.frame_count});
        logger.info(.application, "Time elapsed: {} ms", .{elapsed_ms});
        if (elapsed_ms > 0) {
            const fps = @as(f64, @floatFromInt(stats.frame_count * 1000)) / @as(f64, @floatFromInt(elapsed_ms));
            logger.info(.application, "Average FPS: {d:.2}", .{fps});
        }
        logger.info(.application, "Memory usage: {} bytes", .{stats.memory_usage});
    } else {
        logger.info(.application, "No frame count specified, running in interactive mode", .{});
        logger.info(.application, "Press Ctrl+C to stop", .{});

        try emu.start();

        // Run indefinitely (or until interrupted)
        while (emu.is_running) {
            emu.runFrame() catch |err| {
                logger.err(.application, "Error running frame: {}", .{err});
                break;
            };

            // Small sleep to prevent CPU spinning
            std.time.sleep(1 * std.time.ns_per_ms);
        }

        emu.stop();
    }

    logger.info(.application, "Headless mode complete", .{});
}

pub fn main() !void {
    var gpa = std.heap.GeneralPurposeAllocator(.{}){};
    defer _ = gpa.deinit();
    const allocator = gpa.allocator();

    // Parse command line arguments
    const args = try std.process.argsAlloc(allocator);
    defer std.process.argsFree(allocator, args);

    var options = HeadlessOptions{};

    // Simple argument parsing
    var i: usize = 1;
    while (i < args.len) : (i += 1) {
        const arg = args[i];

        if (std.mem.eql(u8, arg, "--help") or std.mem.eql(u8, arg, "-h")) {
            printHelp();
            return;
        } else if (std.mem.eql(u8, arg, "--rom") and i + 1 < args.len) {
            i += 1;
            options.rom_path = args[i];
        } else if (std.mem.eql(u8, arg, "--frames") and i + 1 < args.len) {
            i += 1;
            options.frames_to_run = try std.fmt.parseInt(u64, args[i], 10);
        } else if (std.mem.eql(u8, arg, "--no-jit")) {
            options.enable_jit = false;
        } else if (std.mem.eql(u8, arg, "--pptc")) {
            options.enable_pptc = true;
        } else if (std.mem.eql(u8, arg, "--audio")) {
            options.enable_audio = true;
        } else if (std.mem.eql(u8, arg, "--benchmark")) {
            options.benchmark_mode = true;
            options.enable_logging = false;
        } else if (std.mem.eql(u8, arg, "--quiet")) {
            options.enable_logging = false;
        } else if (std.mem.eql(u8, arg, "--verbose")) {
            options.log_level = .debug;
        } else {
            std.debug.print("Unknown argument: {s}\n", .{arg});
            std.debug.print("Use --help for usage information\n", .{});
            return error.InvalidArgument;
        }
    }

    try runHeadless(allocator, options);
}

fn printHelp() void {
    const help_text =
        \\Zyujinx Headless Mode - Run emulator without UI
        \\
        \\USAGE:
        \\    zyujinx-headless [OPTIONS]
        \\
        \\OPTIONS:
        \\    --rom <path>        Path to ROM file to load
        \\    --frames <count>    Number of frames to execute (default: infinite)
        \\    --no-jit            Disable JIT compilation (use interpreter)
        \\    --pptc              Enable PPTC (Profiled Persistent Translation Cache)
        \\    --audio             Enable audio emulation
        \\    --benchmark         Benchmark mode (disables logging)
        \\    --quiet             Disable most logging
        \\    --verbose           Enable verbose logging
        \\    -h, --help          Show this help message
        \\
        \\EXAMPLES:
        \\    # Run emulator initialization test
        \\    zyujinx-headless --frames 1
        \\
        \\    # Load and run a ROM for 10000 frames
        \\    zyujinx-headless --rom game.nro --frames 10000
        \\
        \\    # Benchmark mode (minimal logging)
        \\    zyujinx-headless --rom game.nro --frames 5000 --benchmark
        \\
        \\    # Run with interpreter (no JIT)
        \\    zyujinx-headless --rom game.nro --no-jit
        \\
    ;

    std.debug.print("{s}\n", .{help_text});
}

test "headless initialization" {
    const testing = std.testing;
    const allocator = testing.allocator;

    const options = HeadlessOptions{
        .frames_to_run = 0,
        .enable_logging = false,
    };

    try runHeadless(allocator, options);
}
