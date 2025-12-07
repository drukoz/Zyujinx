/// Main UI module
/// Exports all UI components and provides unified interface
const std = @import("std");
const common = @import("common");

pub const tui = @import("tui.zig");
pub const input = @import("input.zig");
pub const library = @import("library.zig");
pub const settings = @import("settings.zig");
pub const emulator_bridge = @import("emulator_bridge.zig");
pub const rom_scanner = @import("rom_scanner.zig");
pub const sdl2 = @import("sdl2.zig"); // Using zig translate-c bindings
pub const opengl = @import("opengl.zig"); // OpenGL bindings via @cImport
// pub const emulation_window = @import("emulation_window.zig"); // TODO: Port to SDL2 bindings

// GUI components - only import when SDL2 is available
// pub const window = @import("window.zig");
// pub const imgui = @import("imgui.zig");

pub const Screen = tui.Screen;
pub const Color = tui.Color;
pub const Style = tui.Style;
pub const Cell = tui.Cell;
pub const Rect = tui.Rect;
pub const Box = tui.Box;

pub const Key = input.Key;
pub const Event = input.Event;
pub const InputReader = input.InputReader;

pub const GameInfo = library.GameInfo;
pub const LibraryState = library.LibraryState;
pub const SortMode = library.SortMode;
pub const SettingsState = settings.SettingsState;
pub const SettingsTab = settings.SettingsTab;

pub const Emulator = emulator_bridge.Emulator;
pub const EmulatorState = emulator_bridge.EmulatorState;

/// UI State Machine
pub const UIMode = enum {
    library, // Main game library browser (TUI)
    settings, // Settings UI (TUI)
    controller_config, // Controller mapping (GUI only)
    emulation, // Game running (GUI window only)
};

// Global reference to screen for signal handler cleanup
var global_screen: ?*Screen = null;

// Signal handler for Ctrl+C (SIGINT)
fn handleSignal(sig: c_int) callconv(.C) void {
    _ = sig;
    if (global_screen) |screen| {
        // Force terminal cleanup
        screen.disableRawMode() catch {};
    }
    // Exit the process
    std.process.exit(0);
}

pub const UIState = struct {
    mode: UIMode,
    allocator: std.mem.Allocator,
    logger: *common.Logger,
    screen: *Screen,
    input_reader: InputReader,
    library_state: ?*LibraryState,
    settings_state: ?*SettingsState,
    emulator: *Emulator,
    rom_scanner: ?*rom_scanner.RomScanner,
    last_rom_scan: i64,
    // GUI windows - TODO: Re-enable when emulation_window is ported to manual SDL2 bindings
    // emulation_window: ?*emulation_window.EmulationWindow = null,
    running: bool,

    pub fn init(allocator: std.mem.Allocator) !*UIState {
        // Initialize file logger for TUI mode
        var logger = try allocator.create(common.Logger);
        errdefer allocator.destroy(logger);

        // Create logger without default console target
        logger.* = .{
            .allocator = allocator,
            .targets = std.ArrayList(common.LogTarget).init(allocator),
            .start_time = std.time.milliTimestamp(),
        };

        // Add file target only
        var file_target = try allocator.create(common.FileLogTarget);
        errdefer allocator.destroy(file_target);
        file_target.* = try common.FileLogTarget.init("zyujinx.log");
        try logger.targets.append(file_target.logTarget());

        logger.info(.ui, "=== Zyujinx TUI started ===", .{});

        const screen = try Screen.init(allocator);
        errdefer screen.deinit();

        try screen.enableRawMode();

        // Set up global reference for signal handler
        global_screen = screen;

        // Install signal handler for SIGINT (Ctrl+C)
        const SIGINT = 2;
        const act = std.posix.Sigaction{
            .handler = .{ .handler = handleSignal },
            .mask = std.posix.empty_sigset,
            .flags = 0,
        };
        _ = std.posix.sigaction(SIGINT, &act, null);

        const library_state = try LibraryState.init(allocator);
        errdefer library_state.deinit();

        // Initialize ROM scanner
        const roms_path = rom_scanner.getDefaultRomsPath(allocator) catch |err| blk: {
            logger.warn(.ui, "Could not get default ROMs path: {}", .{err});
            break :blk try allocator.dupe(u8, "./games");
        };
        defer allocator.free(roms_path);

        // Create ROMs directory if it doesn't exist
        rom_scanner.ensureRomsDirectory(roms_path) catch |err| {
            logger.warn(.ui, "Could not create ROMs directory: {}", .{err});
        };

        var scanner: ?*rom_scanner.RomScanner = null;
        scanner = rom_scanner.RomScanner.init(allocator, roms_path) catch |err| blk: {
            logger.warn(.ui, "Could not initialize ROM scanner: {}", .{err});
            break :blk null;
        };
        errdefer if (scanner) |s| s.deinit();

        // Perform initial ROM scan
        if (scanner) |s| {
            s.scan() catch |err| {
                logger.warn(.ui, "Initial ROM scan failed: {}", .{err});
            };
            try loadRomsIntoLibrary(library_state, s);
        }

        // Scan current directory for .nro files
        scanCurrentDirectory(allocator, library_state) catch |err| {
            logger.warn(.ui, "Could not scan current directory: {}", .{err});
        };

        // If no ROMs found, add sample games for demonstration
        if (library_state.games.items.len == 0) {
            try addSampleGames(library_state);
        }

        const emulator = try Emulator.initWithLogger(allocator, logger);
        errdefer emulator.deinit();

        const state = try allocator.create(UIState);
        state.* = .{
            .mode = .library,
            .allocator = allocator,
            .logger = logger,
            .screen = screen,
            .input_reader = InputReader.init(std.io.getStdIn()),
            .library_state = library_state,
            .settings_state = null,
            .emulator = emulator,
            .rom_scanner = scanner,
            .last_rom_scan = std.time.timestamp(),
            .running = true,
        };

        return state;
    }

    pub fn deinit(self: *UIState) void {
        // Clear global reference first
        global_screen = null;

        self.logger.info(.ui, "=== Zyujinx TUI shutting down ===", .{});

        // Free file target
        for (self.logger.targets.items) |target| {
            target.deinit();
            const ptr: *common.FileLogTarget = @ptrCast(@alignCast(target.ptr));
            self.allocator.destroy(ptr);
        }
        self.logger.targets.deinit();
        self.allocator.destroy(self.logger);

        if (self.rom_scanner) |scanner| {
            scanner.deinit();
        }
        if (self.library_state) |lib| {
            lib.deinit();
        }
        if (self.settings_state) |set| {
            set.deinit();
        }
        // Clean up emulation window if running
        // TODO: Re-enable when emulation_window is ported
        // if (self.emulation_window) |win| {
        //     self.emulator.stop();
        //     win.deinit();
        // }
        self.emulator.deinit();
        self.screen.deinit();
        self.allocator.destroy(self);
    }

    pub fn run(self: *UIState) !void {
        defer {
            // Ensure terminal is always restored, even on error
            self.screen.disableRawMode() catch {};
        }

        while (self.running) {
            // Check if we need to rescan ROMs (every 1 second)
            if (self.rom_scanner) |scanner| {
                if (scanner.needsRescan(1)) {
                    scanner.scan() catch |err| {
                        std.debug.print("ROM rescan failed: {}\n", .{err});
                    };
                    if (self.library_state) |lib| {
                        try loadRomsIntoLibrary(lib, scanner);
                        // Also rescan current directory
                        scanCurrentDirectory(self.allocator, lib) catch |err| {
                            std.log.warn("Could not rescan current directory: {}", .{err});
                        };
                    }
                    self.last_rom_scan = std.time.timestamp();
                }
            }

            // Handle input
            const event = self.input_reader.readEvent() catch |err| {
                std.log.err("Input error: {}", .{err});
                continue;
            };
            self.handleEvent(event) catch |err| {
                std.log.err("Event handling error: {}", .{err});
                continue;
            };

            // Render current screen
            self.render() catch |err| {
                std.log.err("Render error: {}", .{err});
                continue;
            };

            // Small sleep to avoid spinning
            std.time.sleep(16 * std.time.ns_per_ms); // ~60 FPS
        }
    }

    fn handleEvent(self: *UIState, event: Event) !void {
        switch (event) {
            .resize => {
                try self.screen.resize();
            },
            .none => {},
            else => {
                switch (self.mode) {
                    .library => {
                        if (self.library_state) |lib| {
                            const action = try lib.handleInput(event);
                            switch (action) {
                                .quit => self.running = false,
                                .launch => {
                                    // Get selected game and launch emulator
                                    if (lib.getSelectedGame()) |game| {
                                        // Disable TUI terminal mode temporarily
                                        try self.screen.disableRawMode();

                                        // Initialize SDL2 if not already done
                                        sdl2.init(.{ .video = true, .audio = true, .gamecontroller = true }) catch |err| {
                                            self.logger.err(.ui, "SDL2 initialization failed: {}", .{err});
                                            try self.screen.enableRawMode();
                                            return;
                                        };

                                        // Load and start the game
                                        try self.emulator.loadGame(game.path);
                                        try self.emulator.start();

                                        // Create simple SDL2 window for testing
                                        const window_title = try std.fmt.allocPrintZ(
                                            self.allocator,
                                            "Zyujinx - {s}",
                                            .{game.title},
                                        );
                                        defer self.allocator.free(window_title);

                                        var window = try sdl2.Window.create(window_title, 1280, 720);
                                        defer {
                                            window.destroy();
                                            sdl2.quit();
                                        }

                                        self.logger.info(.ui, "Launched game: {s}", .{game.title});

                                        // Main emulation loop with rendering
                                        var running = true;
                                        while (running) {
                                            // Handle SDL events
                                            while (sdl2.Event.poll()) |ev| {
                                                if (ev.type == .quit) {
                                                    running = false;
                                                }
                                            }

                                            // Run one emulator frame
                                            self.emulator.runFrame() catch |err| {
                                                self.logger.err(.ui, "Frame error: {}", .{err});
                                                running = false;
                                                break;
                                            };

                                            // Get framebuffer from display manager and render
                                            if (self.emulator.core) |core| {
                                                if (core.display_manager) |dm| {
                                                    const fb = dm.getCurrentFramebuffer();
                                                    const fb_data = fb.getData();

                                                    if (fb_data.len > 0) {
                                                        // Update SDL texture with framebuffer data
                                                        window.updateTexture(fb_data);
                                                        window.clear(0, 0, 0);
                                                        window.renderTexture();
                                                    } else {
                                                        // Fallback to dark blue if no framebuffer data
                                                        window.clear(0, 32, 64);
                                                    }
                                                } else {
                                                    // No display manager, show placeholder
                                                    window.clear(0, 32, 64);
                                                }
                                            } else {
                                                // No core, show placeholder
                                                window.clear(0, 32, 64);
                                            }

                                            window.present();
                                            sdl2.delay(16); // ~60 FPS
                                        }

                                        // Clean up after window closes
                                        self.emulator.stop();

                                        // Re-enable TUI terminal mode
                                        try self.screen.enableRawMode();
                                        self.mode = .library;
                                    }
                                },
                                .settings => {
                                    // Switch to settings TUI
                                    if (self.settings_state == null) {
                                        self.settings_state = try SettingsState.init(self.allocator);
                                    }
                                    self.mode = .settings;
                                },
                                .none => {},
                            }
                        }
                    },
                    .settings => {
                        if (self.settings_state) |set| {
                            const action = try set.handleInput(event);
                            switch (action) {
                                .back => self.mode = .library,
                                .save => {
                                    try set.save();
                                    self.mode = .library;
                                },
                                .discard => {
                                    // Discard changes and go back
                                    self.mode = .library;
                                },
                                .controller_config => {
                                    // Open controller config GUI window
                                    // In a full implementation with SDL2:
                                    // if (self.controller_window == null) {
                                    //     self.controller_window = try window.ControllerWindow.init(
                                    //         self.allocator,
                                    //         800, 600
                                    //     );
                                    // }
                                    // self.mode = .controller_config;

                                    // For TUI-only build, log message
                                    std.log.info("Controller config requires SDL2 build", .{});
                                },
                                .none => {},
                            }
                        }
                    },
                    .controller_config => {
                        // Handle controller config input
                        // In a full SDL2 implementation:
                        // if (self.controller_window) |win| {
                        //     const action = win.handleInput(event);
                        //     switch (action) {
                        //         .close => {
                        //             win.deinit();
                        //             self.controller_window = null;
                        //             self.mode = .settings;
                        //         },
                        //         .save => {
                        //             try win.saveConfig();
                        //             win.deinit();
                        //             self.controller_window = null;
                        //             self.mode = .settings;
                        //         },
                        //         .none => {},
                        //     }
                        // }

                        // For TUI-only, return to settings on any key
                        if (event == .key) {
                            self.mode = .settings;
                        }
                    },
                    .emulation => {
                        // Handle emulation input
                        // In a full SDL2 implementation:
                        // if (self.emulation_window) |win| {
                        //     const action = win.handleInput(event);
                        //     switch (action) {
                        //         .quit => {
                        //             self.emulator.stop();
                        //             win.deinit();
                        //             self.emulation_window = null;
                        //             self.mode = .library;
                        //         },
                        //         .pause => self.emulator.pause(),
                        //         .resume => self.emulator.resumeEmulation(),
                        //         .none => {},
                        //     }
                        //
                        //     // Forward controller input to emulator
                        //     try self.emulator.processInput(event);
                        // }

                        // For TUI-only, stop emulation and return to library on ESC
                        if (event == .key and event.key == .escape) {
                            self.emulator.stop();
                            self.mode = .library;
                        }
                    },
                }
            },
        }
    }

    fn render(self: *UIState) !void {
        switch (self.mode) {
            .library => {
                if (self.library_state) |lib| {
                    try library.render(self.screen, lib);
                }
            },
            .settings => {
                if (self.settings_state) |set| {
                    try settings.render(self.screen, set);
                }
            },
            .controller_config => {
                // Render controller config (GUI with SDL2)
                // In a full SDL2 implementation:
                // if (self.controller_window) |win| {
                //     try win.render();
                // }

                // For TUI-only, show a simple message
                self.screen.clear();
                const msg = "Controller Config (GUI mode - requires SDL2)";
                const msg2 = "Press any key to return to settings";
                self.screen.writeText(2, 1, msg, .cyan, .default, .{ .bold = true });
                self.screen.writeText(2, 3, msg2, .white, .default, .{});
                try self.screen.render();
            },
            .emulation => {
                // Render emulation status in TUI
                // In a full SDL2 implementation, this would render the game window
                // For TUI-only, show emulation status
                self.screen.clear();

                const title = "Emulation Running";
                self.screen.writeText(2, 1, title, .green, .default, .{ .bold = true });

                if (self.emulator.getCurrentGame()) |game| {
                    const name_slice = game.getName();
                    var buf: [512]u8 = undefined;
                    const game_str = try std.fmt.bufPrint(&buf, "Game: {s}", .{name_slice});
                    self.screen.writeText(2, 3, game_str, .white, .default, .{});

                    const frame_str = try std.fmt.bufPrint(&buf, "Frames: {d}", .{self.emulator.getFrameCount()});
                    self.screen.writeText(2, 4, frame_str, .white, .default, .{});

                    const state_name = switch (self.emulator.getState()) {
                        .running => "Running",
                        .paused => "Paused",
                        .stopped => "Stopped",
                    };
                    const state_str = try std.fmt.bufPrint(&buf, "State: {s}", .{state_name});
                    self.screen.writeText(2, 5, state_str, .yellow, .default, .{});
                }

                const help = "Press ESC to stop emulation and return to library";
                self.screen.writeText(2, 7, help, .bright_black, .default, .{});

                try self.screen.render();

                // Run one frame of emulation
                try self.emulator.runFrame();
            },
        }
    }
};

/// Scan current working directory for .nro files and add them to the library
fn scanCurrentDirectory(allocator: std.mem.Allocator, lib: *LibraryState) !void {
    var cwd = std.fs.cwd();

    // Try to open current directory
    var dir = cwd.openDir(".", .{ .iterate = true }) catch return;
    defer dir.close();

    var iter = dir.iterate();
    while (try iter.next()) |entry| {
        if (entry.kind != .file) continue;

        // Check if file has supported extension
        const ext = std.fs.path.extension(entry.name);
        const file_type = rom_scanner.RomScanner.RomInfo.FileType.fromExtension(ext);
        if (file_type == .unknown) continue;

        // Get file size
        const stat = dir.statFile(entry.name) catch continue;

        // Get absolute path
        const abs_path = try std.fs.cwd().realpathAlloc(allocator, entry.name);
        errdefer allocator.free(abs_path);

        // Extract title from filename (remove extension)
        const title = std.fs.path.stem(entry.name);

        try lib.addGame(.{
            .title = try allocator.dupe(u8, title),
            .path = abs_path,
            .title_id = try allocator.dupe(u8, "Unknown"),
            .version = try std.fmt.allocPrint(allocator, "{s}", .{file_type.toString()}),
            .publisher = try allocator.dupe(u8, if (file_type == .nro) "Homebrew" else "Unknown"),
            .size = stat.size,
            .last_played = null,
            .play_time = 0,
        });
    }

    // Also check zig-out/bin directory if it exists
    var bin_dir = cwd.openDir("zig-out/bin", .{ .iterate = true }) catch return;
    defer bin_dir.close();

    var bin_iter = bin_dir.iterate();
    while (try bin_iter.next()) |entry| {
        if (entry.kind != .file) continue;

        // Check if file has supported extension
        const ext = std.fs.path.extension(entry.name);
        const file_type = rom_scanner.RomScanner.RomInfo.FileType.fromExtension(ext);
        if (file_type == .unknown) continue;

        const stat = bin_dir.statFile(entry.name) catch continue;
        const rel_path = try std.fmt.allocPrint(allocator, "zig-out/bin/{s}", .{entry.name});
        defer allocator.free(rel_path);

        const abs_path = try std.fs.cwd().realpathAlloc(allocator, rel_path);
        errdefer allocator.free(abs_path);

        const title = std.fs.path.stem(entry.name);

        try lib.addGame(.{
            .title = try allocator.dupe(u8, title),
            .path = abs_path,
            .title_id = try allocator.dupe(u8, "Unknown"),
            .version = try std.fmt.allocPrint(allocator, "{s}", .{file_type.toString()}),
            .publisher = try allocator.dupe(u8, if (file_type == .nro) "Homebrew" else "Unknown"),
            .size = stat.size,
            .last_played = null,
            .play_time = 0,
        });
    }
}

fn addSampleGames(lib: *LibraryState) !void {
    try lib.addGame(.{
        .title = try lib.allocator.dupe(u8, "The Legend of Zelda: Breath of the Wild"),
        .path = try lib.allocator.dupe(u8, "/games/zelda_botw.nsp"),
        .title_id = try lib.allocator.dupe(u8, "01007EF00011E000"),
        .version = try lib.allocator.dupe(u8, "1.6.0"),
        .publisher = try lib.allocator.dupe(u8, "Nintendo"),
        .size = 14_500_000_000,
        .last_played = std.time.timestamp(),
        .play_time = 72000, // 20 hours
    });

    try lib.addGame(.{
        .title = try lib.allocator.dupe(u8, "Super Mario Odyssey"),
        .path = try lib.allocator.dupe(u8, "/games/mario_odyssey.nsp"),
        .title_id = try lib.allocator.dupe(u8, "0100000000010000"),
        .version = try lib.allocator.dupe(u8, "1.3.0"),
        .publisher = try lib.allocator.dupe(u8, "Nintendo"),
        .size = 5_700_000_000,
        .last_played = std.time.timestamp() - 86400,
        .play_time = 36000, // 10 hours
    });

    try lib.addGame(.{
        .title = try lib.allocator.dupe(u8, "Splatoon 2"),
        .path = try lib.allocator.dupe(u8, "/games/splatoon2.nsp"),
        .title_id = try lib.allocator.dupe(u8, "01003BC0000A0000"),
        .version = try lib.allocator.dupe(u8, "5.5.1"),
        .publisher = try lib.allocator.dupe(u8, "Nintendo"),
        .size = 6_200_000_000,
        .last_played = null,
        .play_time = 0,
    });

    try lib.addGame(.{
        .title = try lib.allocator.dupe(u8, "Pokemon Sword"),
        .path = try lib.allocator.dupe(u8, "/games/pokemon_sword.nsp"),
        .title_id = try lib.allocator.dupe(u8, "0100ABF008968000"),
        .version = try lib.allocator.dupe(u8, "1.3.2"),
        .publisher = try lib.allocator.dupe(u8, "The Pokemon Company"),
        .size = 10_300_000_000,
        .last_played = std.time.timestamp() - 604800,
        .play_time = 144000, // 40 hours
    });

    try lib.addGame(.{
        .title = try lib.allocator.dupe(u8, "Animal Crossing: New Horizons"),
        .path = try lib.allocator.dupe(u8, "/games/animal_crossing.nsp"),
        .title_id = try lib.allocator.dupe(u8, "01006F8002326000"),
        .version = try lib.allocator.dupe(u8, "2.0.6"),
        .publisher = try lib.allocator.dupe(u8, "Nintendo"),
        .size = 7_100_000_000,
        .last_played = std.time.timestamp() - 604800,
        .play_time = 144000, // 40 hours
    });
}

/// Load ROMs from scanner into library state
fn loadRomsIntoLibrary(lib: *LibraryState, scanner: *rom_scanner.RomScanner) !void {
    // Remember the currently selected game path to restore selection after reload
    var selected_path: ?[]const u8 = null;
    if (lib.getSelectedGame()) |selected_game| {
        selected_path = try lib.allocator.dupe(u8, selected_game.path);
    }
    defer if (selected_path) |path| lib.allocator.free(path);

    // Clear existing games (we'll reload all)
    for (lib.games.items) |game| {
        lib.allocator.free(game.title);
        lib.allocator.free(game.path);
        lib.allocator.free(game.title_id);
        lib.allocator.free(game.version);
        lib.allocator.free(game.publisher);
    }
    lib.games.clearRetainingCapacity();

    // Load ROMs
    const roms = scanner.getRoms();
    for (roms) |rom_info| {
        // Extract title from filename (remove extension)
        const name_without_ext = std.fs.path.stem(rom_info.filename);

        try lib.addGame(.{
            .title = try lib.allocator.dupe(u8, name_without_ext),
            .path = try lib.allocator.dupe(u8, rom_info.path),
            .title_id = try lib.allocator.dupe(u8, "Unknown"), // Would need to parse ROM
            .version = try std.fmt.allocPrint(lib.allocator, "{s}", .{rom_info.file_type.toString()}),
            .publisher = try lib.allocator.dupe(u8, "Unknown"),
            .size = rom_info.size,
            .last_played = null,
            .play_time = 0,
        });
    }

    // Restore selection to the same game if it still exists
    if (selected_path) |path| {
        // Need to search through filtered_indices to find the correct selected_index
        for (lib.filtered_indices.items, 0..) |game_idx, filtered_idx| {
            if (std.mem.eql(u8, lib.games.items[game_idx].path, path)) {
                lib.selected_index = filtered_idx;
                // Ensure the selected item is visible
                if (lib.selected_index < lib.scroll_offset) {
                    lib.scroll_offset = lib.selected_index;
                } else if (lib.selected_index >= lib.scroll_offset + lib.visible_lines) {
                    lib.scroll_offset = lib.selected_index - lib.visible_lines + 1;
                }
                break;
            }
        }
    }

    // If the previous selection is no longer valid, ensure selected_index is within bounds
    if (lib.selected_index >= lib.filtered_indices.items.len and lib.filtered_indices.items.len > 0) {
        lib.selected_index = lib.filtered_indices.items.len - 1;
    }
}

test "UI initialization" {
    const allocator = std.testing.allocator;

    const state = UIState.init(allocator) catch |err| {
        if (err == error.NotATerminal or err == error.IoctlFailed) {
            return error.SkipZigTest;
        }
        return err;
    };
    defer state.deinit();

    try std.testing.expect(state.running);
    try std.testing.expectEqual(UIMode.library, state.mode);
}
