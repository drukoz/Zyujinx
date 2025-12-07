/// TUI Settings Interface
/// Configuration interface in terminal UI
const std = @import("std");
const tui = @import("tui.zig");
const input = @import("input.zig");

const BoolOption = struct {
    name: []const u8,
    value: bool,
};

pub const SettingsTab = enum {
    general,
    graphics,
    audio,
    input,
    system,

    pub fn name(self: SettingsTab) []const u8 {
        return switch (self) {
            .general => "General",
            .graphics => "Graphics",
            .audio => "Audio",
            .input => "Input",
            .system => "System",
        };
    }

    pub fn next(self: SettingsTab) SettingsTab {
        return switch (self) {
            .general => .graphics,
            .graphics => .audio,
            .audio => .input,
            .input => .system,
            .system => .general,
        };
    }

    pub fn prev(self: SettingsTab) SettingsTab {
        return switch (self) {
            .general => .system,
            .graphics => .general,
            .audio => .graphics,
            .input => .audio,
            .system => .input,
        };
    }
};

pub const ActionResult = enum { none, back, save, discard, controller_config };

pub const SettingsState = struct {
    current_tab: SettingsTab,
    selected_option: usize,
    modified: bool,
    showing_save_prompt: bool,
    allocator: std.mem.Allocator,

    // Settings values
    enable_vsync: bool,
    enable_multicore: bool,
    enable_pptc: bool,
    enable_jit: bool,
    cpu_threads: u32,
    enable_audio: bool,
    audio_volume: u8, // 0-100
    audio_backend: enum { openal, sdl2, soundio },
    graphics_backend: enum { vulkan, opengl },
    resolution_scale: u8, // 1-4
    max_anisotropy: f32,
    roms_path: ?[]const u8,

    pub fn init(allocator: std.mem.Allocator) !*SettingsState {
        const state = try allocator.create(SettingsState);
        state.* = .{
            .current_tab = .general,
            .selected_option = 0,
            .modified = false,
            .showing_save_prompt = false,
            .allocator = allocator,
            .enable_vsync = true,
            .enable_multicore = true,
            .enable_pptc = true,
            .enable_jit = true,
            .cpu_threads = 4,
            .enable_audio = true,
            .audio_volume = 100,
            .audio_backend = .openal,
            .graphics_backend = .vulkan,
            .resolution_scale = 1,
            .max_anisotropy = 16.0,
            .roms_path = null,
        };

        // Load existing config if available
        _ = state.load() catch {};

        return state;
    }

    pub fn deinit(self: *SettingsState) void {
        if (self.roms_path) |path| {
            self.allocator.free(path);
        }
        self.allocator.destroy(self);
    }

    pub fn handleInput(self: *SettingsState, event: input.Event) !ActionResult {
        switch (event) {
            .key => |key| return try self.handleKey(key),
            else => return .none,
        }
    }

    fn handleKey(self: *SettingsState, key: input.Key) !ActionResult {
        if (self.showing_save_prompt) {
            return self.handlePromptKey(key);
        }

        switch (key) {
            .char => |c| {
                switch (c) {
                    'q', 'h' => {
                        if (self.modified) {
                            self.showing_save_prompt = true;
                            return .none;
                        }
                        return .back;
                    },
                    'j', 's' => self.moveDown(),
                    'k', 'w' => self.moveUp(),
                    'l', ' ' => self.toggleOption(),
                    'H' => self.current_tab = self.current_tab.prev(),
                    'L' => self.current_tab = self.current_tab.next(),
                    'S' => return .save,
                    'c' => {
                        if (self.current_tab == .input) {
                            return .controller_config;
                        }
                    },
                    else => {},
                }
            },
            .arrow_down => self.moveDown(),
            .arrow_up => self.moveUp(),
            .arrow_left => self.current_tab = self.current_tab.prev(),
            .arrow_right => self.current_tab = self.current_tab.next(),
            .escape, .ctrl_c => {
                if (self.modified) {
                    self.showing_save_prompt = true;
                    return .none;
                }
                return .back;
            },
            .enter => self.toggleOption(),
            else => {},
        }
        return .none;
    }

    fn handlePromptKey(self: *SettingsState, key: input.Key) ActionResult {
        switch (key) {
            .char => |c| {
                switch (c) {
                    'y', 'Y' => {
                        self.showing_save_prompt = false;
                        return .save;
                    },
                    'n', 'N' => {
                        self.showing_save_prompt = false;
                        return .discard;
                    },
                    else => {},
                }
            },
            .escape => {
                self.showing_save_prompt = false;
                return .none;
            },
            else => {},
        }
        return .none;
    }

    fn moveDown(self: *SettingsState) void {
        const max_options = self.getTabOptionCount();
        if (self.selected_option + 1 < max_options) {
            self.selected_option += 1;
        }
    }

    fn moveUp(self: *SettingsState) void {
        if (self.selected_option > 0) {
            self.selected_option -= 1;
        }
    }

    fn toggleOption(self: *SettingsState) void {
        self.modified = true;

        switch (self.current_tab) {
            .general => {
                switch (self.selected_option) {
                    0 => self.enable_multicore = !self.enable_multicore,
                    1 => self.enable_pptc = !self.enable_pptc,
                    2 => self.enable_jit = !self.enable_jit,
                    3 => {
                        // Cycle CPU threads: 1, 2, 4, 8, 16
                        self.cpu_threads = switch (self.cpu_threads) {
                            1 => 2,
                            2 => 4,
                            4 => 8,
                            8 => 16,
                            else => 1,
                        };
                    },
                    else => {},
                }
            },
            .graphics => {
                switch (self.selected_option) {
                    0 => self.enable_vsync = !self.enable_vsync,
                    1 => self.graphics_backend = if (self.graphics_backend == .vulkan) .opengl else .vulkan,
                    2 => {
                        if (self.resolution_scale < 4) {
                            self.resolution_scale += 1;
                        } else {
                            self.resolution_scale = 1;
                        }
                    },
                    3 => {
                        // Cycle anisotropy: 2.0, 4.0, 8.0, 16.0
                        self.max_anisotropy = switch (@as(u32, @intFromFloat(self.max_anisotropy))) {
                            2 => 4.0,
                            4 => 8.0,
                            8 => 16.0,
                            else => 2.0,
                        };
                    },
                    else => {},
                }
            },
            .audio => {
                switch (self.selected_option) {
                    0 => self.enable_audio = !self.enable_audio,
                    1 => {
                        // Adjust volume
                        if (self.audio_volume >= 100) {
                            self.audio_volume = 0;
                        } else if (self.audio_volume >= 90) {
                            self.audio_volume = 100;
                        } else {
                            self.audio_volume += 10;
                        }
                    },
                    2 => {
                        // Cycle audio backend
                        self.audio_backend = switch (self.audio_backend) {
                            .openal => .sdl2,
                            .sdl2 => .soundio,
                            .soundio => .openal,
                        };
                    },
                    else => {},
                }
            },
            .input => {
                // Input settings would go here
            },
            .system => {
                // System settings would go here
            },
        }
    }

    fn getTabOptionCount(self: *SettingsState) usize {
        return switch (self.current_tab) {
            .general => 4, // multicore, pptc, jit, cpu_threads
            .graphics => 4, // vsync, backend, resolution, anisotropy
            .audio => 3, // enable, volume, backend
            .input => 3,
            .system => 1, // roms_path
        };
    }

    pub fn save(self: *SettingsState) !void {
        // Save config in current directory
        const config_path = "config.json";

        var config = std.ArrayList(u8).init(self.allocator);
        defer config.deinit();

        const writer = config.writer();

        try writer.writeAll("{\n");
        try std.fmt.format(writer, "  \"enable_vsync\": {s},\n", .{if (self.enable_vsync) "true" else "false"});
        try std.fmt.format(writer, "  \"enable_multicore\": {s},\n", .{if (self.enable_multicore) "true" else "false"});
        try std.fmt.format(writer, "  \"enable_pptc\": {s},\n", .{if (self.enable_pptc) "true" else "false"});
        try std.fmt.format(writer, "  \"enable_jit\": {s},\n", .{if (self.enable_jit) "true" else "false"});
        try std.fmt.format(writer, "  \"cpu_threads\": {d},\n", .{self.cpu_threads});
        try std.fmt.format(writer, "  \"enable_audio\": {s},\n", .{if (self.enable_audio) "true" else "false"});
        try std.fmt.format(writer, "  \"audio_volume\": {d},\n", .{self.audio_volume});
        try std.fmt.format(writer, "  \"audio_backend\": \"{s}\",\n", .{@tagName(self.audio_backend)});
        try std.fmt.format(writer, "  \"graphics_backend\": \"{s}\",\n", .{@tagName(self.graphics_backend)});
        try std.fmt.format(writer, "  \"resolution_scale\": {d},\n", .{self.resolution_scale});
        try std.fmt.format(writer, "  \"max_anisotropy\": {d:.1}", .{self.max_anisotropy});
        if (self.roms_path) |path| {
            try writer.writeAll(",\n");
            try std.fmt.format(writer, "  \"roms_path\": \"{s}\"\n", .{path});
        } else {
            try writer.writeAll("\n");
        }
        try writer.writeAll("}\n");

        // Write to file
        const file = try std.fs.cwd().createFile(config_path, .{});
        defer file.close();

        try file.writeAll(config.items);

        self.modified = false;
    }

    pub fn load(self: *SettingsState) !void {
        const config_path = "config.json";

        const file = std.fs.cwd().openFile(config_path, .{}) catch |err| {
            if (err == error.FileNotFound) {
                // No config file yet, use defaults
                return;
            }
            return err;
        };
        defer file.close();

        const content = try file.readToEndAlloc(self.allocator, 1024 * 1024);
        defer self.allocator.free(content);

        const parsed = try std.json.parseFromSlice(std.json.Value, self.allocator, content, .{});
        defer parsed.deinit();

        const root = parsed.value.object;

        if (root.get("enable_vsync")) |v| {
            if (v == .bool) self.enable_vsync = v.bool;
        }
        if (root.get("enable_multicore")) |v| {
            if (v == .bool) self.enable_multicore = v.bool;
        }
        if (root.get("enable_pptc")) |v| {
            if (v == .bool) self.enable_pptc = v.bool;
        }
        if (root.get("enable_jit")) |v| {
            if (v == .bool) self.enable_jit = v.bool;
        }
        if (root.get("cpu_threads")) |v| {
            if (v == .integer) self.cpu_threads = @intCast(v.integer);
        }
        if (root.get("enable_audio")) |v| {
            if (v == .bool) self.enable_audio = v.bool;
        }
        if (root.get("audio_volume")) |v| {
            if (v == .integer) self.audio_volume = @intCast(v.integer);
        }
        if (root.get("audio_backend")) |v| {
            if (v == .string) {
                if (std.mem.eql(u8, v.string, "sdl2")) {
                    self.audio_backend = .sdl2;
                } else if (std.mem.eql(u8, v.string, "soundio")) {
                    self.audio_backend = .soundio;
                } else {
                    self.audio_backend = .openal;
                }
            }
        }
        if (root.get("graphics_backend")) |v| {
            if (v == .string) {
                if (std.mem.eql(u8, v.string, "opengl")) {
                    self.graphics_backend = .opengl;
                } else {
                    self.graphics_backend = .vulkan;
                }
            }
        }
        if (root.get("resolution_scale")) |v| {
            if (v == .integer) self.resolution_scale = @intCast(v.integer);
        }
        if (root.get("max_anisotropy")) |v| {
            if (v == .float) {
                self.max_anisotropy = @floatCast(v.float);
            } else if (v == .integer) {
                self.max_anisotropy = @floatFromInt(v.integer);
            }
        }
        if (root.get("roms_path")) |v| {
            if (v == .string) {
                self.roms_path = try self.allocator.dupe(u8, v.string);
            }
        }
    }
};

pub fn render(screen: *tui.Screen, state: *SettingsState) !void {
    screen.clear();

    const height = screen.height;

    // Draw header with tabs
    drawHeader(screen, state);

    // Draw current tab content
    const content_y: u16 = 4;
    const content_height = height - 6;

    switch (state.current_tab) {
        .general => drawGeneralTab(screen, state, content_y, content_height),
        .graphics => drawGraphicsTab(screen, state, content_y, content_height),
        .audio => drawAudioTab(screen, state, content_y, content_height),
        .input => drawInputTab(screen, state, content_y, content_height),
        .system => drawSystemTab(screen, state, content_y, content_height),
    }

    // Draw footer
    drawFooter(screen, state, height - 2);

    // Draw save prompt if showing
    if (state.showing_save_prompt) {
        drawSavePrompt(screen);
    }

    try screen.flush();
}

fn drawHeader(screen: *tui.Screen, state: *SettingsState) void {
    // Title bar
    screen.fillRect(
        .{ .x = 0, .y = 0, .width = screen.width, .height = 1 },
        ' ',
        .white,
        .blue,
        .{ .bold = true },
    );
    screen.writeText(2, 0, "ZYUJINX SETTINGS", .white, .blue, .{ .bold = true });

    if (state.modified) {
        screen.writeText(screen.width - 12, 0, "[MODIFIED]", .bright_yellow, .blue, .{ .bold = true });
    }

    // Tab bar
    var x: u16 = 2;
    const tabs = [_]SettingsTab{ .general, .graphics, .audio, .input, .system };
    for (tabs) |tab| {
        const is_active = tab == state.current_tab;
        const fg = if (is_active) tui.Color.black else tui.Color.bright_white;
        const bg = if (is_active) tui.Color.cyan else tui.Color.default;
        const style = if (is_active) tui.Style{ .bold = true } else tui.Style{};

        const tab_name = tab.name();
        const tab_text = if (is_active)
            std.fmt.allocPrint(state.allocator, " {s} ", .{tab_name}) catch tab_name
        else
            std.fmt.allocPrint(state.allocator, " {s} ", .{tab_name}) catch tab_name;
        defer if (is_active or !is_active) state.allocator.free(tab_text);

        screen.writeText(x, 2, tab_text, fg, bg, style);
        x += @intCast(tab_text.len + 1);
    }

    // Separator
    screen.fillRect(
        .{ .x = 0, .y = 3, .width = screen.width, .height = 1 },
        '─',
        .bright_black,
        .default,
        .{},
    );
}

fn drawGeneralTab(screen: *tui.Screen, state: *SettingsState, y: u16, height: u16) void {
    _ = height;
    var row = y + 1;

    // Multicore
    drawOption(screen, state, row, 0, "Enable Multicore CPU Emulation", state.enable_multicore);
    row += 1;

    // PPTC
    drawOption(screen, state, row, 1, "Enable PPTC (Profiled Persistent Translation Cache)", state.enable_pptc);
    row += 1;

    // JIT
    drawOption(screen, state, row, 2, "Enable JIT Compilation", state.enable_jit);
    row += 1;

    // CPU Threads
    var buf: [64]u8 = undefined;
    const threads_str = std.fmt.bufPrint(&buf, "CPU Threads: {}", .{state.cpu_threads}) catch "";
    drawOptionLine(screen, state, row, 3, threads_str);
}

fn drawGraphicsTab(screen: *tui.Screen, state: *SettingsState, y: u16, height: u16) void {
    _ = height;

    var row = y + 1;
    var buf: [64]u8 = undefined;

    // VSync
    drawOption(screen, state, row, 0, "Enable VSync", state.enable_vsync);
    row += 1;

    // Graphics Backend
    const backend_text = if (state.graphics_backend == .vulkan) "Vulkan" else "OpenGL";
    const backend_str = std.fmt.bufPrint(&buf, "Graphics Backend: {s}", .{backend_text}) catch "";
    drawOptionLine(screen, state, row, 1, backend_str);
    row += 1;

    // Resolution Scale
    const scale_str = std.fmt.bufPrint(&buf, "Resolution Scale: {}x", .{state.resolution_scale}) catch "";
    drawOptionLine(screen, state, row, 2, scale_str);
    row += 1;

    // Max Anisotropy
    const aniso_str = std.fmt.bufPrint(&buf, "Max Anisotropy: {d:.0}x", .{state.max_anisotropy}) catch "";
    drawOptionLine(screen, state, row, 3, aniso_str);
}

fn drawAudioTab(screen: *tui.Screen, state: *SettingsState, y: u16, height: u16) void {
    _ = height;

    var row = y + 1;
    var buf: [64]u8 = undefined;

    // Enable Audio
    drawOption(screen, state, row, 0, "Enable Audio", state.enable_audio);
    row += 1;

    // Volume
    const volume_str = std.fmt.bufPrint(&buf, "Volume: {}%", .{state.audio_volume}) catch "";
    drawOptionLine(screen, state, row, 1, volume_str);

    // Draw volume bar
    if (state.selected_option == 1 and state.current_tab == .audio) {
        const bar_width: u16 = 40;
        const filled = @as(u16, @intCast(state.audio_volume)) * bar_width / 100;
        var x: u16 = 30;
        while (x < 30 + bar_width) : (x += 1) {
            const char: u21 = if (x < 30 + filled) '█' else '░';
            screen.set(x, row, .{ .char = char, .fg = .bright_cyan, .bg = .default });
        }
    }
    row += 1;

    // Audio Backend
    const backend_name = switch (state.audio_backend) {
        .openal => "OpenAL",
        .sdl2 => "SDL2",
        .soundio => "SoundIO",
    };
    const backend_str = std.fmt.bufPrint(&buf, "Audio Backend: {s}", .{backend_name}) catch "";
    drawOptionLine(screen, state, row, 2, backend_str);
}

fn drawInputTab(screen: *tui.Screen, state: *SettingsState, y: u16, height: u16) void {
    _ = state;
    _ = height;

    screen.writeText(2, y + 1, "Controller Configuration", .bright_white, .default, .{});
    screen.writeText(2, y + 2, "Keyboard Mapping", .bright_white, .default, .{});
    screen.writeText(2, y + 3, "Mouse Settings", .bright_white, .default, .{});
    screen.writeText(2, y + 5, "Press 'c' to open Controller Configuration (GUI)", .bright_yellow, .default, .{});
}

fn drawSystemTab(screen: *tui.Screen, state: *SettingsState, y: u16, height: u16) void {
    _ = height;

    var row = y + 1;
    var buf: [128]u8 = undefined;

    // ROMs Path
    const path_display = if (state.roms_path) |path| path else "~/Documents/Zyujinx/games (default)";
    const path_str = std.fmt.bufPrint(&buf, "ROMs Path: {s}", .{path_display}) catch "";
    drawOptionLine(screen, state, row, 0, path_str);
    row += 1;

    // Note about other system settings
    screen.writeText(2, row + 2, "System Language: English", .bright_black, .default, .{});
    screen.writeText(2, row + 3, "System Region: USA", .bright_black, .default, .{});
    screen.writeText(2, row + 5, "(Additional system settings coming soon)", .bright_black, .default, .{ .italic = true });
}

fn drawOptionList(screen: *tui.Screen, state: *SettingsState, y: u16, options: []const BoolOption) void {
    for (options, 0..) |option, i| {
        drawOption(screen, state, y + 1 + @as(u16, @intCast(i)), i, option.name, option.value);
    }
}

fn drawOption(screen: *tui.Screen, state: *SettingsState, y: u16, index: usize, name: []const u8, value: bool) void {
    const is_selected = state.selected_option == index;
    const fg = if (is_selected) tui.Color.bright_yellow else tui.Color.bright_white;
    const prefix = if (is_selected) "> " else "  ";

    screen.writeText(2, y, prefix, fg, .default, .{});
    screen.writeText(4, y, name, fg, .default, .{});

    const checkbox = if (value) "[✓]" else "[ ]";
    const checkbox_fg = if (value) tui.Color.bright_green else tui.Color.bright_black;
    screen.writeText(screen.width - 10, y, checkbox, checkbox_fg, .default, .{});
}

fn drawOptionLine(screen: *tui.Screen, state: *SettingsState, y: u16, index: usize, text: []const u8) void {
    const is_selected = state.selected_option == index;
    const fg = if (is_selected) tui.Color.bright_yellow else tui.Color.bright_white;
    const prefix = if (is_selected) "> " else "  ";

    screen.writeText(2, y, prefix, fg, .default, .{});
    screen.writeText(4, y, text, fg, .default, .{});
}

fn drawFooter(screen: *tui.Screen, state: *SettingsState, y: u16) void {
    _ = state;
    screen.fillRect(
        .{ .x = 0, .y = y, .width = screen.width, .height = 1 },
        '─',
        .bright_black,
        .default,
        .{},
    );

    const help = "←/→/H/L: Switch Tab | ↑/↓: Navigate | Enter/Space: Toggle | S: Save | q/Esc: Back";
    const x = if (screen.width > help.len)
        @as(u16, @intCast((screen.width - help.len) / 2))
    else
        0;
    screen.writeText(x, y + 1, help, .bright_black, .default, .{});
}

fn drawSavePrompt(screen: *tui.Screen) void {
    const box_width: u16 = 50;
    const box_height: u16 = 7;
    const x = (screen.width - box_width) / 2;
    const y = (screen.height - box_height) / 2;

    // Draw semi-transparent background
    screen.fillRect(
        .{ .x = x, .y = y, .width = box_width, .height = box_height },
        ' ',
        .white,
        .black,
        .{},
    );

    // Draw box
    screen.drawBox(
        .{ .x = x, .y = y, .width = box_width, .height = box_height },
        .bright_yellow,
        .black,
        false,
    );

    // Title
    screen.writeText(x + 2, y, " Unsaved Changes ", .bright_yellow, .black, .{ .bold = true });

    // Message
    const message = "You have unsaved changes.";
    screen.writeText(x + @as(u16, @intCast((box_width - message.len) / 2)), y + 2, message, .bright_white, .black, .{});

    const question = "Do you want to save them?";
    screen.writeText(x + @as(u16, @intCast((box_width - question.len) / 2)), y + 3, question, .bright_white, .black, .{});

    // Options
    const options = "Y - Save  |  N - Discard  |  Esc - Cancel";
    screen.writeText(x + @as(u16, @intCast((box_width - options.len) / 2)), y + 5, options, .bright_cyan, .black, .{});
}
