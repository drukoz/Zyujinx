/// GUI Window System
/// Handles SDL2-based windows for settings, controller config, and emulation display
const std = @import("std");
const sdl2 = @import("sdl2.zig");
const imgui = @import("imgui.zig");

pub const Window = struct {
    allocator: std.mem.Allocator,
    sdl_window: sdl2.Window,
    gui_ctx: imgui.Context,
    running: bool = true,

    pub fn init(allocator: std.mem.Allocator, config: sdl2.WindowConfig) !*Window {
        const sdl_window = try sdl2.Window.create(config);
        const size = sdl_window.getSize();

        const window = try allocator.create(Window);
        window.* = .{
            .allocator = allocator,
            .sdl_window = sdl_window,
            .gui_ctx = imgui.Context.init(allocator, size.width, size.height),
        };
        return window;
    }

    pub fn deinit(self: *Window) void {
        self.sdl_window.destroy();
        self.allocator.destroy(self);
    }

    pub fn processEvents(self: *Window) !bool {
        while (sdl2.Event.poll()) |event| {
            if (event.type == .quit) {
                self.running = false;
            }
            self.gui_ctx.processEvent(event);
        }
        return self.running;
    }

    pub fn beginFrame(self: *Window) !void {
        self.gui_ctx.beginFrame();
        // Clear OpenGL framebuffer
        sdl2.c.glClearColor(0.0, 0.0, 0.0, 1.0);
        sdl2.c.glClear(sdl2.c.GL_COLOR_BUFFER_BIT | sdl2.c.GL_DEPTH_BUFFER_BIT);
    }

    pub fn endFrame(self: *Window) !void {
        self.gui_ctx.endFrame();
        self.sdl_window.swapBuffers();
    }
};

/// Controller Button Mapping
pub const ControllerButton = enum {
    a,
    b,
    x,
    y,
    l,
    r,
    zl,
    zr,
    plus,
    minus,
    left_stick,
    right_stick,
    dpad_up,
    dpad_down,
    dpad_left,
    dpad_right,

    pub fn toString(self: ControllerButton) []const u8 {
        return switch (self) {
            .a => "A",
            .b => "B",
            .x => "X",
            .y => "Y",
            .l => "L",
            .r => "R",
            .zl => "ZL",
            .zr => "ZR",
            .plus => "+",
            .minus => "-",
            .left_stick => "L-Stick",
            .right_stick => "R-Stick",
            .dpad_up => "D-Up",
            .dpad_down => "D-Down",
            .dpad_left => "D-Left",
            .dpad_right => "D-Right",
        };
    }
};

pub const ControllerMapping = struct {
    name: [64]u8 = [_]u8{0} ** 64,
    mappings: std.EnumArray(ControllerButton, ?i32) = std.EnumArray(ControllerButton, ?i32).initFill(null),

    pub fn setMapping(self: *ControllerMapping, button: ControllerButton, sdl_button: i32) void {
        self.mappings.set(button, sdl_button);
    }

    pub fn getMapping(self: *ControllerMapping, button: ControllerButton) ?i32 {
        return self.mappings.get(button);
    }
};

/// Controller Configuration Window
pub const ControllerWindow = struct {
    window: *Window,
    mapping: ControllerMapping = .{},
    waiting_for_input: ?ControllerButton = null,
    selected_profile: usize = 0,
    profiles: [8]ControllerMapping = [_]ControllerMapping{.{}} ** 8,

    pub fn init(allocator: std.mem.Allocator) !*ControllerWindow {
        const window = try Window.init(allocator, .{
            .title = "Controller Configuration",
            .width = 1024,
            .height = 768,
            .resizable = true,
            .vsync = true,
            .opengl = true,
        });

        const controller = try allocator.create(ControllerWindow);
        controller.* = .{
            .window = window,
        };

        // Set default profile name
        const default_name = "Default Profile";
        @memcpy(controller.profiles[0].name[0..default_name.len], default_name);

        return controller;
    }

    pub fn deinit(self: *ControllerWindow) void {
        const allocator = self.window.allocator;
        self.window.deinit();
        allocator.destroy(self);
    }

    pub fn run(self: *ControllerWindow) !void {
        while (try self.window.processEvents()) {
            try self.window.beginFrame();
            try self.render();
            try self.window.endFrame();
            sdl2.delay(16); // ~60 FPS
        }
    }

    pub fn render(self: *ControllerWindow) !void {
        const gui = &self.window.gui_ctx;

        // Title
        gui.label("Controller Configuration", 20, 20, imgui.Color.white);

        // Profile selector
        var layout = imgui.Layout.init(20, 60, 300);
        gui.label("Profile:", layout.x, layout.current_y, imgui.Color.lightGray);
        layout.space(25);

        // Profile selection buttons
        for (0..4) |i| {
            var buf: [32]u8 = undefined;
            const profile_name = std.fmt.bufPrint(&buf, "Profile {d}", .{i + 1}) catch "Profile";

            if (gui.button(profile_name, layout.nextRect(40))) {
                self.selected_profile = i;
            }
        }

        layout.space(20);

        // Save/Load buttons
        if (gui.button("Save Profile", layout.nextRect(40))) {
            self.saveProfile() catch |err| {
                std.log.err("Failed to save profile: {}", .{err});
            };
        }
        if (gui.button("Load Profile", layout.nextRect(40))) {
            self.loadProfile() catch |err| {
                std.log.err("Failed to load profile: {}", .{err});
            };
        }

        // Button mapping section
        var map_layout = imgui.Layout.init(350, 60, 600);
        gui.label("Button Mapping", map_layout.x, map_layout.current_y, imgui.Color.white);
        map_layout.space(25);

        gui.panel(.{ .x = map_layout.x - 10, .y = map_layout.current_y, .width = 620, .height = 600 }, imgui.Color.darkGray);

        // Draw controller diagram (simplified)
        const diagram_x = map_layout.x + 200;
        const diagram_y = map_layout.current_y + 50;

        // Face buttons (right side)
        self.drawButton(gui, .y, diagram_x + 40, diagram_y, 30);
        self.drawButton(gui, .b, diagram_x + 70, diagram_y + 30, 30);
        self.drawButton(gui, .a, diagram_x + 40, diagram_y + 60, 30);
        self.drawButton(gui, .x, diagram_x + 10, diagram_y + 30, 30);

        // D-pad (left side)
        self.drawButton(gui, .dpad_up, diagram_x - 150, diagram_y, 30);
        self.drawButton(gui, .dpad_right, diagram_x - 120, diagram_y + 30, 30);
        self.drawButton(gui, .dpad_down, diagram_x - 150, diagram_y + 60, 30);
        self.drawButton(gui, .dpad_left, diagram_x - 180, diagram_y + 30, 30);

        // Shoulder buttons
        self.drawButton(gui, .l, diagram_x - 150, diagram_y - 80, 60);
        self.drawButton(gui, .r, diagram_x + 40, diagram_y - 80, 60);
        self.drawButton(gui, .zl, diagram_x - 150, diagram_y - 120, 60);
        self.drawButton(gui, .zr, diagram_x + 40, diagram_y - 120, 60);

        // Center buttons
        self.drawButton(gui, .minus, diagram_x - 40, diagram_y + 30, 25);
        self.drawButton(gui, .plus, diagram_x + 15, diagram_y + 30, 25);

        // Stick buttons
        self.drawButton(gui, .left_stick, diagram_x - 100, diagram_y + 120, 40);
        self.drawButton(gui, .right_stick, diagram_x + 50, diagram_y + 120, 40);

        // Instructions
        map_layout.current_y += 500;
        if (self.waiting_for_input) |button| {
            var buf: [64]u8 = undefined;
            const msg = std.fmt.bufPrint(&buf, "Press a button for: {s}", .{button.toString()}) catch "Waiting...";
            gui.label(msg, map_layout.x, map_layout.current_y, imgui.Color.green);
        } else {
            gui.label("Click a button above to configure", map_layout.x, map_layout.current_y, imgui.Color.lightGray);
        }
    }

    fn drawButton(self: *ControllerWindow, gui: *imgui.Context, button: ControllerButton, x: f32, y: f32, size: f32) void {
        const rect = imgui.Rect{ .x = x, .y = y, .width = size, .height = size };

        const is_waiting = if (self.waiting_for_input) |w| w == button else false;
        const is_mapped = self.mapping.getMapping(button) != null;

        _ = is_waiting;
        _ = is_mapped;

        if (gui.button(button.toString(), rect)) {
            self.waiting_for_input = button;
        }
    }

    /// Save current profile to JSON file
    fn saveProfile(self: *ControllerWindow) !void {
        // Create config directory if it doesn't exist
        const home_dir = std.os.getenv("HOME") orelse return error.NoHomeDir;
        var path_buf: [std.fs.MAX_PATH_BYTES]u8 = undefined;
        const config_dir = try std.fmt.bufPrint(&path_buf, "{s}/.config/zyujinx", .{home_dir});
        std.fs.makeDirAbsolute(config_dir) catch |err| {
            if (err != error.PathAlreadyExists) return err;
        };

        // Create profile filename
        const profile = &self.profiles[self.selected_profile];
        const profile_name = std.mem.sliceTo(&profile.name, 0);
        const safe_name = if (profile_name.len == 0) "profile" else profile_name;

        var filename_buf: [std.fs.MAX_PATH_BYTES]u8 = undefined;
        const filepath = try std.fmt.bufPrint(&filename_buf, "{s}/controller_{s}_{d}.json", .{ config_dir, safe_name, self.selected_profile });

        // Create JSON content
        const file = try std.fs.createFileAbsolute(filepath, .{});
        defer file.close();

        var writer = file.writer();
        try writer.writeAll("{\n");
        try writer.print("  \"name\": \"{s}\",\n", .{safe_name});
        try writer.writeAll("  \"mappings\": {\n");

        var first = true;
        inline for (@typeInfo(ControllerButton).Enum.fields) |field| {
            const btn = @field(ControllerButton, field.name);
            if (profile.mappings.get(btn)) |mapping| {
                if (!first) try writer.writeAll(",\n");
                first = false;
                try writer.print("    \"{s}\": {d}", .{ btn.toString(), mapping });
            }
        }

        try writer.writeAll("\n  }\n");
        try writer.writeAll("}\n");

        std.log.info("Saved controller profile to: {s}", .{filepath});
    }

    /// Load profile from JSON file
    fn loadProfile(self: *ControllerWindow) !void {
        const home_dir = std.os.getenv("HOME") orelse return error.NoHomeDir;
        var path_buf: [std.fs.MAX_PATH_BYTES]u8 = undefined;
        const config_dir = try std.fmt.bufPrint(&path_buf, "{s}/.config/zyujinx", .{home_dir});

        const profile = &self.profiles[self.selected_profile];
        const profile_name = std.mem.sliceTo(&profile.name, 0);
        const safe_name = if (profile_name.len == 0) "profile" else profile_name;

        var filename_buf: [std.fs.MAX_PATH_BYTES]u8 = undefined;
        const filepath = try std.fmt.bufPrint(&filename_buf, "{s}/controller_{s}_{d}.json", .{ config_dir, safe_name, self.selected_profile });

        // Read file
        const file = try std.fs.openFileAbsolute(filepath, .{});
        defer file.close();

        const content = try file.readToEndAlloc(self.window.allocator, 1024 * 1024); // 1MB max
        defer self.window.allocator.free(content);

        // Simple JSON parsing - look for button mappings
        // This is a basic implementation; for production use std.json
        var iter = std.mem.tokenizeAny(u8, content, "\n\r\t ,{}\":");
        var key: ?[]const u8 = null;
        while (iter.next()) |token| {
            if (std.mem.eql(u8, token, "name")) {
                if (iter.next()) |name_val| {
                    const len = @min(name_val.len, profile.name.len - 1);
                    @memcpy(profile.name[0..len], name_val[0..len]);
                    profile.name[len] = 0;
                }
            } else if (std.mem.eql(u8, token, "mappings")) {
                // Next tokens are button mappings
                continue;
            } else if (key == null) {
                // Check if this is a button name
                inline for (@typeInfo(ControllerButton).Enum.fields) |field| {
                    const btn = @field(ControllerButton, field.name);
                    if (std.mem.eql(u8, token, btn.toString())) {
                        key = field.name;
                        break;
                    }
                }
            } else {
                // This should be the value for the key
                const value = std.fmt.parseInt(i32, token, 10) catch continue;
                inline for (@typeInfo(ControllerButton).Enum.fields) |field| {
                    if (std.mem.eql(u8, key.?, field.name)) {
                        const btn = @field(ControllerButton, field.name);
                        profile.mappings.set(btn, value);
                        break;
                    }
                }
                key = null;
            }
        }

        std.log.info("Loaded controller profile from: {s}", .{filepath});
    }
};

/// Emulation Window
pub const EmulationWindow = struct {
    window: *Window,
    frame_buffer: ?[]u8 = null,
    frame_texture_id: u32 = 0,
    frame_width: u32 = 1280,
    frame_height: u32 = 720,
    fps: f32 = 0.0,
    show_overlay: bool = true,
    aspect_ratio: f32 = 16.0 / 9.0,

    pub fn init(allocator: std.mem.Allocator) !*EmulationWindow {
        const window = try Window.init(allocator, .{
            .title = "Zyujinx",
            .width = 1280,
            .height = 720,
            .resizable = true,
            .vsync = true,
            .opengl = true,
        });

        const emu_window = try allocator.create(EmulationWindow);
        emu_window.* = .{ .window = window };
        return emu_window;
    }

    pub fn deinit(self: *EmulationWindow) void {
        const allocator = self.window.allocator;
        if (self.frame_buffer) |fb| {
            allocator.free(fb);
        }
        // Delete OpenGL texture if created
        if (self.frame_texture_id != 0) {
            sdl2.c.glDeleteTextures(1, &self.frame_texture_id);
        }
        self.window.deinit();
        allocator.destroy(self);
    }

    pub fn run(self: *EmulationWindow) !void {
        while (try self.window.processEvents()) {
            try self.window.beginFrame();
            try self.render();
            try self.window.endFrame();
            sdl2.delay(16);
        }
    }

    pub fn displayFrame(self: *EmulationWindow, frame_data: []const u8) !void {
        // Create texture if not already created
        if (self.frame_texture_id == 0) {
            sdl2.c.glGenTextures(1, &self.frame_texture_id);
            sdl2.c.glBindTexture(sdl2.c.GL_TEXTURE_2D, self.frame_texture_id);

            // Set texture parameters
            sdl2.c.glTexParameteri(sdl2.c.GL_TEXTURE_2D, sdl2.c.GL_TEXTURE_MIN_FILTER, sdl2.c.GL_LINEAR);
            sdl2.c.glTexParameteri(sdl2.c.GL_TEXTURE_2D, sdl2.c.GL_TEXTURE_MAG_FILTER, sdl2.c.GL_LINEAR);
            sdl2.c.glTexParameteri(sdl2.c.GL_TEXTURE_2D, sdl2.c.GL_TEXTURE_WRAP_S, sdl2.c.GL_CLAMP_TO_EDGE);
            sdl2.c.glTexParameteri(sdl2.c.GL_TEXTURE_2D, sdl2.c.GL_TEXTURE_WRAP_T, sdl2.c.GL_CLAMP_TO_EDGE);
        } else {
            sdl2.c.glBindTexture(sdl2.c.GL_TEXTURE_2D, self.frame_texture_id);
        }

        // Upload frame data to GPU (assuming RGBA format)
        // Expected format: frame_data contains width * height * 4 bytes (RGBA)
        const expected_size = self.frame_width * self.frame_height * 4;
        if (frame_data.len >= expected_size) {
            sdl2.c.glTexImage2D(
                sdl2.c.GL_TEXTURE_2D,
                0, // mipmap level
                sdl2.c.GL_RGBA, // internal format
                @intCast(self.frame_width),
                @intCast(self.frame_height),
                0, // border
                sdl2.c.GL_RGBA, // format
                sdl2.c.GL_UNSIGNED_BYTE, // type
                frame_data.ptr,
            );
        }
    }

    pub fn render(self: *EmulationWindow) !void {
        const gui = &self.window.gui_ctx;

        // Render game frame with proper aspect ratio
        if (self.frame_texture_id != 0) {
            const window_size = self.window.sdl_window.getSize();
            const window_width: f32 = @floatFromInt(window_size.width);
            const window_height: f32 = @floatFromInt(window_size.height);
            const window_aspect = window_width / window_height;

            // Calculate viewport to maintain aspect ratio
            var render_width: f32 = window_width;
            var render_height: f32 = window_height;
            var offset_x: f32 = 0;
            var offset_y: f32 = 0;

            if (window_aspect > self.aspect_ratio) {
                // Window is wider than game - add black bars on sides
                render_width = window_height * self.aspect_ratio;
                offset_x = (window_width - render_width) / 2;
            } else {
                // Window is taller than game - add black bars on top/bottom
                render_height = window_width / self.aspect_ratio;
                offset_y = (window_height - render_height) / 2;
            }

            // Render textured quad using OpenGL immediate mode (for simplicity)
            sdl2.c.glEnable(sdl2.c.GL_TEXTURE_2D);
            sdl2.c.glBindTexture(sdl2.c.GL_TEXTURE_2D, self.frame_texture_id);

            // Set up orthographic projection
            sdl2.c.glMatrixMode(sdl2.c.GL_PROJECTION);
            sdl2.c.glLoadIdentity();
            sdl2.c.glOrtho(0, window_width, window_height, 0, -1, 1);
            sdl2.c.glMatrixMode(sdl2.c.GL_MODELVIEW);
            sdl2.c.glLoadIdentity();

            // Draw textured quad
            sdl2.c.glBegin(sdl2.c.GL_QUADS);
            sdl2.c.glTexCoord2f(0, 0);
            sdl2.c.glVertex2f(offset_x, offset_y);
            sdl2.c.glTexCoord2f(1, 0);
            sdl2.c.glVertex2f(offset_x + render_width, offset_y);
            sdl2.c.glTexCoord2f(1, 1);
            sdl2.c.glVertex2f(offset_x + render_width, offset_y + render_height);
            sdl2.c.glTexCoord2f(0, 1);
            sdl2.c.glVertex2f(offset_x, offset_y + render_height);
            sdl2.c.glEnd();

            sdl2.c.glDisable(sdl2.c.GL_TEXTURE_2D);
        }

        // Performance overlay
        if (self.show_overlay) {
            var buf: [64]u8 = undefined;
            const fps_str = std.fmt.bufPrint(&buf, "FPS: {d:.1}", .{self.fps}) catch "FPS: ?";
            gui.label(fps_str, 10, 10, imgui.Color.green);
        }
    }

    pub fn setAspectRatio(self: *EmulationWindow, ratio: f32) void {
        self.aspect_ratio = ratio;
    }

    pub fn toggleOverlay(self: *EmulationWindow) void {
        self.show_overlay = !self.show_overlay;
    }
};

test "controller mapping" {
    var mapping = ControllerMapping{};

    mapping.setMapping(.a, 0);
    mapping.setMapping(.b, 1);

    try std.testing.expectEqual(@as(?i32, 0), mapping.getMapping(.a));
    try std.testing.expectEqual(@as(?i32, 1), mapping.getMapping(.b));
    try std.testing.expectEqual(@as(?i32, null), mapping.getMapping(.x));
}
