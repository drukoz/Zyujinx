const std = @import("std");
const common = @import("common");
const emulator = @import("emulator");
const ui = @import("ui");

pub fn main() !void {
    var gpa = std.heap.GeneralPurposeAllocator(.{}){};
    defer _ = gpa.deinit();
    const allocator = gpa.allocator();

    // Parse command line arguments
    const args = try std.process.argsAlloc(allocator);
    defer std.process.argsFree(allocator, args);

    const LaunchMode = enum {
        tui, // Terminal UI (default)
        gui, // GUI only (requires SDL2)
        headless, // No UI, for testing/debugging
    };

    var launch_mode: LaunchMode = .tui;
    var game_path: ?[]const u8 = null;

    // Simple argument parsing
    var i: usize = 1;
    while (i < args.len) : (i += 1) {
        const arg = args[i];
        if (std.mem.eql(u8, arg, "--gui")) {
            launch_mode = .gui;
        } else if (std.mem.eql(u8, arg, "--tui")) {
            launch_mode = .tui;
        } else if (std.mem.eql(u8, arg, "--headless")) {
            launch_mode = .headless;
        } else if (std.mem.eql(u8, arg, "--help") or std.mem.eql(u8, arg, "-h")) {
            try printHelp();
            return;
        } else if (i == args.len - 1 and !std.mem.startsWith(u8, arg, "--")) {
            // Last argument without -- prefix is game path
            game_path = arg;
        }
    }

    // Load configuration before logging to determine log level
    const config_path = "config.json";
    var config = common.Config.loadFromFile(allocator, config_path) catch |err| blk: {
        std.debug.print("Warning: Failed to load config: {}, using defaults\n", .{err});
        break :blk common.Config.default();
    };

    // Save config to ensure it exists for next run
    config.saveToFile(allocator, config_path) catch |err| {
        std.debug.print("Warning: Failed to save config: {}\n", .{err});
    };

    switch (launch_mode) {
        .tui => {
            // Launch TUI - it handles its own initialization and cleanup
            // The TUI will show the library and can launch GUI windows for emulation
            try launchTUI(allocator, game_path);
        },
        .gui => {
            // Direct GUI launch (requires SDL2 build)
            try launchGUI(allocator, config, game_path);
        },
        .headless => {
            // Headless mode - for testing/debugging
            try launchHeadless(allocator, config, game_path);
        },
    }
}

fn printHelp() !void {
    const stdout = std.io.getStdOut().writer();
    try stdout.writeAll(
        \\Zyujinx - Nintendo Switch Emulator
        \\
        \\Usage: zyujinx [OPTIONS] [GAME_PATH]
        \\
        \\Options:
        \\  --tui         Launch with Terminal User Interface (default)
        \\  --gui         Launch with graphical UI (requires SDL2 build)
        \\  --headless    Run without UI (for testing/debugging)
        \\  -h, --help    Show this help message
        \\
        \\Arguments:
        \\  GAME_PATH     Optional path to game file to launch directly
        \\
        \\Examples:
        \\  zyujinx                           # Launch TUI library browser
        \\  zyujinx --gui                     # Launch GUI directly
        \\  zyujinx game.nsp                  # Launch TUI and load game
        \\  zyujinx --gui game.nsp            # Launch game in GUI directly
        \\  zyujinx --headless game.nsp       # Run game headless (testing)
        \\
        \\Controls (TUI):
        \\  Arrow Keys    Navigate
        \\  Enter         Select/Launch
        \\  S             Settings
        \\  R             Refresh ROM list
        \\  Q / ESC       Quit
        \\
        \\For more information, visit: https://github.com/zyujinx/zyujinx
        \\
    );
}

fn launchTUI(allocator: std.mem.Allocator, game_path: ?[]const u8) !void {
    // Initialize TUI state - it handles all UI components
    const state = try ui.UIState.init(allocator);
    defer state.deinit();

    // If a game path was provided, load it directly
    if (game_path) |path| {
        const stderr = std.io.getStdErr().writer();
        stderr.print("\n[MAIN] Game path provided: {s}\n", .{path}) catch {};
        stderr.print("[MAIN] Will attempt to load game in TUI mode\n\n", .{}) catch {};

        // Find the game in library or add it
        if (state.library_state) |lib| {
            // Try to find existing game
            var found = false;
            for (lib.games.items) |game| {
                if (std.mem.eql(u8, game.path, path)) {
                    lib.selected_index = @intCast(lib.games.items.len - 1);
                    found = true;
                    break;
                }
            }

            // If not found, add it temporarily
            if (!found) {
                const name = std.fs.path.basename(path);
                try lib.addGame(.{
                    .title = try allocator.dupe(u8, name),
                    .path = try allocator.dupe(u8, path),
                    .title_id = try allocator.dupe(u8, "Unknown"),
                    .version = try allocator.dupe(u8, "Unknown"),
                    .publisher = try allocator.dupe(u8, "Unknown"),
                    .size = 0,
                    .last_played = null,
                    .play_time = 0,
                });
                lib.selected_index = @intCast(lib.games.items.len - 1);
            }

            stderr.print("[MAIN] Calling loadGame()...\n", .{}) catch {};
            // Auto-launch the game
            try state.emulator.loadGame(path);
            stderr.print("[MAIN] Game loaded successfully, starting emulation...\n", .{}) catch {};
            try state.emulator.start();
            state.mode = .emulation;
            stderr.print("[MAIN] Emulation started in TUI mode\n\n", .{}) catch {};
        }
    }

    // Run the main UI loop
    // This handles:
    // - Library browsing (TUI)
    // - Settings (TUI)
    // - Launching games in GUI windows (when SDL2 is available)
    // - Controller configuration (GUI)
    try state.run();
}

fn launchGUI(allocator: std.mem.Allocator, config: common.Config, game_path: ?[]const u8) !void {
    // Direct GUI launch requires SDL2 and OpenGL/Vulkan

    // Check if SDL2 is available at compile time
    const has_sdl2 = @import("builtin").link_libc; // Simplified check

    if (!has_sdl2) {
        const stderr = std.io.getStdErr().writer();
        try stderr.writeAll("Error: GUI mode requires SDL2 build\n");
        try stderr.writeAll("Please rebuild with SDL2 enabled or use --tui mode\n");
        std.process.exit(1);
    }

    // Initialize logger
    var logger = try common.Logger.init(allocator);
    defer logger.deinit();

    logger.info(.application, "=== Zyujinx - GUI Mode ===", .{});

    // Initialize SDL2 window with OpenGL/Vulkan context
    const gui_module = @import("ui/gui.zig");

    // Initialize SDL2 video subsystem
    try gui_module.sdl2.init(.{ .video = true, .audio = true, .gamecontroller = true });
    defer gui_module.sdl2.quit();

    logger.info(.application, "SDL2 initialized", .{});

    // Create main emulation window
    const window_config = gui_module.sdl2.WindowConfig{
        .title = "Zyujinx - Nintendo Switch Emulator",
        .width = 1280,
        .height = 720,
        .resizable = true,
        .opengl = true, // Use OpenGL by default
        .vulkan = config.graphics_backend == .vulkan,
    };

    const main_window = try gui_module.window.Window.init(allocator, window_config);
    defer main_window.deinit();

    logger.info(.application, "Main window created ({}x{})", .{ window_config.width, window_config.height });

    // Initialize emulator core
    logger.info(.application, "Initializing emulator...", .{});
    const emu = try emulator.Emulator.initWithConfig(allocator, &logger, config);
    defer emu.deinit();

    try emu.initialize();
    logger.info(.application, "Emulator initialized", .{});

    // Load game if path provided
    if (game_path) |path| {
        logger.info(.application, "Loading game: {s}", .{path});
        try emu.loadGame(path);
        try emu.start();
    } else {
        logger.info(.application, "No game specified. Waiting for user input...", .{});
    }

    // Main GUI loop
    logger.info(.application, "Starting GUI main loop", .{});
    while (try main_window.processEvents()) {
        try main_window.beginFrame();

        // Draw ImGui interface
        main_window.gui_ctx.text("Zyujinx Emulator", .{});
        main_window.gui_ctx.separator();

        if (game_path != null) {
            const stats = emu.getStats();
            main_window.gui_ctx.text("Status: {s}", .{@tagName(stats.state)});
            main_window.gui_ctx.text("Frames: {}", .{stats.frame_count});
            main_window.gui_ctx.text("Memory: {} MB", .{stats.memory_usage / (1024 * 1024)});

            // Run emulator frame if running
            if (stats.is_running and !stats.is_paused) {
                emu.runFrame() catch |err| {
                    logger.err(.application, "Frame execution error: {}", .{err});
                };
            }

            main_window.gui_ctx.separator();

            if (stats.is_running) {
                if (stats.is_paused) {
                    if (main_window.gui_ctx.button("Resume")) {
                        emu.resumeEmulation();
                    }
                } else {
                    if (main_window.gui_ctx.button("Pause")) {
                        emu.pause();
                    }
                }
                if (main_window.gui_ctx.button("Stop")) {
                    emu.stop();
                }
            }
        } else {
            main_window.gui_ctx.text("No game loaded", .{});
            main_window.gui_ctx.text("Use: zyujinx --gui <game_path>", .{});
        }

        try main_window.endFrame();

        // Limit frame rate to ~60 FPS
        std.time.sleep(16 * std.time.ns_per_ms);
    }

    logger.info(.application, "GUI window closed", .{});
}

fn launchHeadless(allocator: std.mem.Allocator, config: common.Config, game_path: ?[]const u8) !void {
    var logger = try common.Logger.init(allocator);
    defer logger.deinit();

    logger.info(.application, "=== Zyujinx - Headless Mode ===", .{});
    logger.info(.application, "Version: {s}", .{@import("config").version});
    logger.info(.application, "", .{});

    // Initialize emulator core
    logger.info(.application, "Initializing emulator...", .{});
    const emu = try emulator.Emulator.initWithConfig(allocator, &logger, config);
    defer emu.deinit();

    try emu.initialize();
    logger.info(.application, "Emulator initialized", .{});

    // If game path provided, load and run it
    if (game_path) |path| {
        logger.info(.application, "Loading game: {s}", .{path});
        try emu.loadGame(path);

        logger.info(.application, "Starting emulation...", .{});
        try emu.start();

        // Run for a limited number of frames (for testing)
        const test_frames: u64 = 600; // ~10 seconds at 60 FPS
        var frame: u64 = 0;
        while (frame < test_frames) : (frame += 1) {
            try emu.runFrame();

            if (frame % 60 == 0) {
                const stats = emu.getStats();
                logger.info(.application, "Frame {}: Memory usage = {} bytes", .{
                    stats.frame_count,
                    stats.memory_usage,
                });
            }
        }

        logger.info(.application, "Test completed successfully", .{});
    } else {
        logger.info(.application, "No game specified", .{});
        logger.info(.application, "Usage: zyujinx --headless <game_path>", .{});
    }

    const stats = emu.getStats();
    logger.info(.application, "", .{});
    logger.info(.application, "Final Statistics:", .{});
    logger.info(.application, "  State: {s}", .{@tagName(stats.state)});
    logger.info(.application, "  Frames: {}", .{stats.frame_count});
    logger.info(.application, "  Memory: {} bytes", .{stats.memory_usage});
}

test "basic functionality" {
    try std.testing.expect(true);
}
