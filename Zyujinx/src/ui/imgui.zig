/// Immediate-mode GUI system
/// Simple IMGUI implementation for controller config and emulation overlay
const std = @import("std");
const sdl2 = @import("sdl2.zig");
const c = @cImport({
    @cInclude("SDL2/SDL_opengl.h");
});

const Color = struct {
    r: f32,
    g: f32,
    b: f32,
    a: f32,

    pub const white = Color{ .r = 1.0, .g = 1.0, .b = 1.0, .a = 1.0 };
    pub const black = Color{ .r = 0.0, .g = 0.0, .b = 0.0, .a = 1.0 };
    pub const gray = Color{ .r = 0.5, .g = 0.5, .b = 0.5, .a = 1.0 };
    pub const lightGray = Color{ .r = 0.8, .g = 0.8, .b = 0.8, .a = 1.0 };
    pub const darkGray = Color{ .r = 0.3, .g = 0.3, .b = 0.3, .a = 1.0 };
    pub const blue = Color{ .r = 0.2, .g = 0.4, .b = 0.8, .a = 1.0 };
    pub const lightBlue = Color{ .r = 0.4, .g = 0.6, .b = 1.0, .a = 1.0 };
    pub const green = Color{ .r = 0.2, .g = 0.8, .b = 0.2, .a = 1.0 };
    pub const red = Color{ .r = 0.8, .g = 0.2, .b = 0.2, .a = 1.0 };
};

const Rect = struct {
    x: f32,
    y: f32,
    width: f32,
    height: f32,

    pub fn contains(self: Rect, px: f32, py: f32) bool {
        return px >= self.x and px <= self.x + self.width and
            py >= self.y and py <= self.y + self.height;
    }
};

pub const Context = struct {
    allocator: std.mem.Allocator,
    window_width: f32,
    window_height: f32,
    mouse_x: f32 = 0,
    mouse_y: f32 = 0,
    mouse_down: bool = false,
    mouse_clicked: bool = false,
    hot_item: u64 = 0, // Item under mouse
    active_item: u64 = 0, // Item being interacted with

    pub fn init(allocator: std.mem.Allocator, width: c_int, height: c_int) Context {
        return .{
            .allocator = allocator,
            .window_width = @floatFromInt(width),
            .window_height = @floatFromInt(height),
        };
    }

    pub fn beginFrame(self: *Context) void {
        self.hot_item = 0;
        self.mouse_clicked = false;
    }

    pub fn endFrame(self: *Context) void {
        if (!self.mouse_down) {
            self.active_item = 0;
        }
    }

    pub fn processEvent(self: *Context, event: sdl2.Event) void {
        switch (event.type) {
            .mouse_motion => {
                self.mouse_x = @floatFromInt(event.data.mouse_motion.x);
                self.mouse_y = @floatFromInt(event.data.mouse_motion.y);
            },
            .mouse_button_down => {
                if (event.data.mouse_button.button == 1) { // Left button
                    self.mouse_down = true;
                    self.mouse_clicked = true;
                }
            },
            .mouse_button_up => {
                if (event.data.mouse_button.button == 1) {
                    self.mouse_down = false;
                }
            },
            .window_resized => {
                self.window_width = @floatFromInt(event.data.window_resized.width);
                self.window_height = @floatFromInt(event.data.window_resized.height);
            },
            else => {},
        }
    }

    fn getId(self: *Context, label_text: []const u8) u64 {
        _ = self;
        var hash: u64 = 0;
        for (label_text) |ch| {
            hash = hash *% 31 +% ch;
        }
        return hash;
    }

    pub fn button(self: *Context, label_text: []const u8, rect: Rect) bool {
        const id = self.getId(label_text);
        const hovered = rect.contains(self.mouse_x, self.mouse_y);

        if (hovered) {
            self.hot_item = id;
        }

        if (self.active_item == 0 and hovered and self.mouse_clicked) {
            self.active_item = id;
        }

        // Draw button
        const color = if (self.active_item == id)
            Color.lightBlue
        else if (self.hot_item == id)
            Color.blue
        else
            Color.gray;

        self.drawRect(rect, color);
        self.drawText(label_text, rect.x + 10, rect.y + rect.height / 2 - 8, Color.white);

        // Return true if button was clicked
        return self.active_item == id and !self.mouse_down;
    }

    pub fn text(self: *Context, str: []const u8, x: f32, y: f32, color: Color) void {
        self.drawText(str, x, y, color);
    }

    pub fn label(self: *Context, str: []const u8, x: f32, y: f32, color: Color) void {
        self.drawText(str, x, y, color);
    }

    pub fn panel(self: *Context, rect: Rect, color: Color) void {
        self.drawRect(rect, color);
    }

    pub fn checkbox(self: *Context, label_text: []const u8, rect: Rect, checked: *bool) bool {
        const id = self.getId(label_text);
        const box_size: f32 = 20;
        const box_rect = Rect{
            .x = rect.x,
            .y = rect.y + (rect.height - box_size) / 2,
            .width = box_size,
            .height = box_size,
        };

        const hovered = box_rect.contains(self.mouse_x, self.mouse_y);

        if (hovered) {
            self.hot_item = id;
        }

        var changed = false;
        if (self.active_item == 0 and hovered and self.mouse_clicked) {
            self.active_item = id;
            checked.* = !checked.*;
            changed = true;
        }

        // Draw checkbox
        const box_color = if (self.hot_item == id) Color.lightGray else Color.gray;
        self.drawRect(box_rect, box_color);

        if (checked.*) {
            const check_rect = Rect{
                .x = box_rect.x + 4,
                .y = box_rect.y + 4,
                .width = box_size - 8,
                .height = box_size - 8,
            };
            self.drawRect(check_rect, Color.green);
        }

        // Draw label
        self.drawText(label_text, rect.x + box_size + 10, rect.y + rect.height / 2 - 8, Color.white);

        return changed;
    }

    pub fn slider(self: *Context, label_text: []const u8, rect: Rect, value: *f32, min: f32, max: f32) bool {
        const id = self.getId(label_text);
        const track_height: f32 = 8;
        const thumb_size: f32 = 16;

        const track_rect = Rect{
            .x = rect.x,
            .y = rect.y + (rect.height - track_height) / 2,
            .width = rect.width - 100, // Leave space for value display
            .height = track_height,
        };

        const normalized = (value.* - min) / (max - min);
        const thumb_x = track_rect.x + normalized * track_rect.width - thumb_size / 2;
        const thumb_rect = Rect{
            .x = thumb_x,
            .y = track_rect.y - (thumb_size - track_height) / 2,
            .width = thumb_size,
            .height = thumb_size,
        };

        const hovered = thumb_rect.contains(self.mouse_x, self.mouse_y) or
            track_rect.contains(self.mouse_x, self.mouse_y);

        if (hovered) {
            self.hot_item = id;
        }

        var changed = false;
        if (self.active_item == 0 and hovered and self.mouse_clicked) {
            self.active_item = id;
        }

        if (self.active_item == id and self.mouse_down) {
            const new_normalized = (self.mouse_x - track_rect.x) / track_rect.width;
            const clamped = @max(0, @min(1, new_normalized));
            value.* = min + clamped * (max - min);
            changed = true;
        }

        // Draw track
        self.drawRect(track_rect, Color.darkGray);

        // Draw thumb
        const thumb_color = if (self.active_item == id)
            Color.lightBlue
        else if (self.hot_item == id)
            Color.blue
        else
            Color.gray;
        self.drawRect(thumb_rect, thumb_color);

        // Draw label and value
        self.drawText(label_text, rect.x, rect.y - 20, Color.white);

        var buf: [32]u8 = undefined;
        const value_str = std.fmt.bufPrint(&buf, "{d:.2}", .{value.*}) catch "?";
        self.drawText(value_str, rect.x + rect.width - 80, rect.y + rect.height / 2 - 8, Color.white);

        return changed;
    }

    // Low-level drawing primitives (implemented with OpenGL)
    fn drawRect(self: *Context, rect: Rect, color: Color) void {
        // Convert screen coordinates to OpenGL normalized device coordinates
        const x1 = (rect.x / self.window_width) * 2.0 - 1.0;
        const y1 = 1.0 - (rect.y / self.window_height) * 2.0;
        const x2 = ((rect.x + rect.width) / self.window_width) * 2.0 - 1.0;
        const y2 = 1.0 - ((rect.y + rect.height) / self.window_height) * 2.0;

        // Set color
        c.glColor4f(color.r, color.g, color.b, color.a);

        // Draw filled rectangle using GL_QUADS
        c.glBegin(c.GL_QUADS);
        c.glVertex2f(x1, y1); // Top-left
        c.glVertex2f(x2, y1); // Top-right
        c.glVertex2f(x2, y2); // Bottom-right
        c.glVertex2f(x1, y2); // Bottom-left
        c.glEnd();
    }

    fn drawText(self: *Context, str: []const u8, x: f32, y: f32, color: Color) void {
        // Simple bitmap font rendering (8x16 character cells)
        const char_width: f32 = 8.0;
        const char_height: f32 = 16.0;

        c.glColor4f(color.r, color.g, color.b, color.a);

        for (str, 0..) |ch, i| {
            const char_x = x + @as(f32, @floatFromInt(i)) * char_width;
            const char_y = y;

            // Convert to NDC
            const x1 = (char_x / self.window_width) * 2.0 - 1.0;
            const y1 = 1.0 - (char_y / self.window_height) * 2.0;
            const x2 = ((char_x + char_width) / self.window_width) * 2.0 - 1.0;
            const y2 = 1.0 - ((char_y + char_height) / self.window_height) * 2.0;

            // Skip spaces
            if (ch == ' ') continue;

            // Simple glyph rendering based on character
            // This uses a minimal stroke-based representation
            self.drawCharGlyph(ch, x1, y1, x2, y2);
        }
    }

    fn drawCharGlyph(self: *Context, ch: u8, x1: f32, y1: f32, x2: f32, y2: f32) void {
        _ = self;
        const mid_x = (x1 + x2) / 2.0;
        const mid_y = (y1 + y2) / 2.0;

        c.glBegin(c.GL_LINES);

        // Simple character representations using line segments
        switch (ch) {
            'A', 'a' => {
                // Draw an A shape
                c.glVertex2f(x1, y2);
                c.glVertex2f(mid_x, y1);
                c.glVertex2f(mid_x, y1);
                c.glVertex2f(x2, y2);
                c.glVertex2f(x1 + (x2 - x1) * 0.25, mid_y);
                c.glVertex2f(x2 - (x2 - x1) * 0.25, mid_y);
            },
            'B', 'b' => {
                c.glVertex2f(x1, y1);
                c.glVertex2f(x1, y2);
                c.glVertex2f(x1, y1);
                c.glVertex2f(x2 - (x2 - x1) * 0.2, y1);
                c.glVertex2f(x1, mid_y);
                c.glVertex2f(x2 - (x2 - x1) * 0.2, mid_y);
                c.glVertex2f(x1, y2);
                c.glVertex2f(x2 - (x2 - x1) * 0.2, y2);
            },
            'C', 'c' => {
                c.glVertex2f(x2, y1);
                c.glVertex2f(x1, y1);
                c.glVertex2f(x1, y1);
                c.glVertex2f(x1, y2);
                c.glVertex2f(x1, y2);
                c.glVertex2f(x2, y2);
            },
            'D', 'd' => {
                c.glVertex2f(x1, y1);
                c.glVertex2f(x1, y2);
                c.glVertex2f(x1, y1);
                c.glVertex2f(mid_x, y1);
                c.glVertex2f(mid_x, y1);
                c.glVertex2f(x2, mid_y);
                c.glVertex2f(x2, mid_y);
                c.glVertex2f(mid_x, y2);
                c.glVertex2f(mid_x, y2);
                c.glVertex2f(x1, y2);
            },
            'E', 'e' => {
                c.glVertex2f(x2, y1);
                c.glVertex2f(x1, y1);
                c.glVertex2f(x1, y1);
                c.glVertex2f(x1, y2);
                c.glVertex2f(x1, y2);
                c.glVertex2f(x2, y2);
                c.glVertex2f(x1, mid_y);
                c.glVertex2f(x2 - (x2 - x1) * 0.3, mid_y);
            },
            'F', 'f' => {
                c.glVertex2f(x1, y1);
                c.glVertex2f(x2, y1);
                c.glVertex2f(x1, y1);
                c.glVertex2f(x1, y2);
                c.glVertex2f(x1, mid_y);
                c.glVertex2f(x2 - (x2 - x1) * 0.3, mid_y);
            },
            'G', 'g' => {
                c.glVertex2f(x2, y1);
                c.glVertex2f(x1, y1);
                c.glVertex2f(x1, y1);
                c.glVertex2f(x1, y2);
                c.glVertex2f(x1, y2);
                c.glVertex2f(x2, y2);
                c.glVertex2f(x2, y2);
                c.glVertex2f(x2, mid_y);
                c.glVertex2f(x2, mid_y);
                c.glVertex2f(mid_x, mid_y);
            },
            'H', 'h' => {
                c.glVertex2f(x1, y1);
                c.glVertex2f(x1, y2);
                c.glVertex2f(x2, y1);
                c.glVertex2f(x2, y2);
                c.glVertex2f(x1, mid_y);
                c.glVertex2f(x2, mid_y);
            },
            'I', 'i' => {
                c.glVertex2f(mid_x, y1);
                c.glVertex2f(mid_x, y2);
                c.glVertex2f(x1, y1);
                c.glVertex2f(x2, y1);
                c.glVertex2f(x1, y2);
                c.glVertex2f(x2, y2);
            },
            'J', 'j' => {
                c.glVertex2f(x2, y1);
                c.glVertex2f(x2, y2);
                c.glVertex2f(x2, y2);
                c.glVertex2f(x1, y2);
                c.glVertex2f(x1, y2);
                c.glVertex2f(x1, mid_y);
            },
            'K', 'k' => {
                c.glVertex2f(x1, y1);
                c.glVertex2f(x1, y2);
                c.glVertex2f(x1, mid_y);
                c.glVertex2f(x2, y1);
                c.glVertex2f(x1, mid_y);
                c.glVertex2f(x2, y2);
            },
            'L', 'l' => {
                c.glVertex2f(x1, y1);
                c.glVertex2f(x1, y2);
                c.glVertex2f(x1, y2);
                c.glVertex2f(x2, y2);
            },
            'M', 'm' => {
                c.glVertex2f(x1, y2);
                c.glVertex2f(x1, y1);
                c.glVertex2f(x1, y1);
                c.glVertex2f(mid_x, mid_y);
                c.glVertex2f(mid_x, mid_y);
                c.glVertex2f(x2, y1);
                c.glVertex2f(x2, y1);
                c.glVertex2f(x2, y2);
            },
            'N', 'n' => {
                c.glVertex2f(x1, y2);
                c.glVertex2f(x1, y1);
                c.glVertex2f(x1, y1);
                c.glVertex2f(x2, y2);
                c.glVertex2f(x2, y2);
                c.glVertex2f(x2, y1);
            },
            'O', 'o', '0' => {
                c.glVertex2f(x1, y1);
                c.glVertex2f(x2, y1);
                c.glVertex2f(x2, y1);
                c.glVertex2f(x2, y2);
                c.glVertex2f(x2, y2);
                c.glVertex2f(x1, y2);
                c.glVertex2f(x1, y2);
                c.glVertex2f(x1, y1);
            },
            'P', 'p' => {
                c.glVertex2f(x1, y2);
                c.glVertex2f(x1, y1);
                c.glVertex2f(x1, y1);
                c.glVertex2f(x2, y1);
                c.glVertex2f(x2, y1);
                c.glVertex2f(x2, mid_y);
                c.glVertex2f(x2, mid_y);
                c.glVertex2f(x1, mid_y);
            },
            'Q', 'q' => {
                c.glVertex2f(x1, y1);
                c.glVertex2f(x2, y1);
                c.glVertex2f(x2, y1);
                c.glVertex2f(x2, y2);
                c.glVertex2f(x2, y2);
                c.glVertex2f(x1, y2);
                c.glVertex2f(x1, y2);
                c.glVertex2f(x1, y1);
                c.glVertex2f(mid_x, mid_y);
                c.glVertex2f(x2, y2);
            },
            'R', 'r' => {
                c.glVertex2f(x1, y2);
                c.glVertex2f(x1, y1);
                c.glVertex2f(x1, y1);
                c.glVertex2f(x2, y1);
                c.glVertex2f(x2, y1);
                c.glVertex2f(x2, mid_y);
                c.glVertex2f(x2, mid_y);
                c.glVertex2f(x1, mid_y);
                c.glVertex2f(x1, mid_y);
                c.glVertex2f(x2, y2);
            },
            'S', 's' => {
                c.glVertex2f(x2, y1);
                c.glVertex2f(x1, y1);
                c.glVertex2f(x1, y1);
                c.glVertex2f(x1, mid_y);
                c.glVertex2f(x1, mid_y);
                c.glVertex2f(x2, mid_y);
                c.glVertex2f(x2, mid_y);
                c.glVertex2f(x2, y2);
                c.glVertex2f(x2, y2);
                c.glVertex2f(x1, y2);
            },
            'T', 't' => {
                c.glVertex2f(x1, y1);
                c.glVertex2f(x2, y1);
                c.glVertex2f(mid_x, y1);
                c.glVertex2f(mid_x, y2);
            },
            'U', 'u' => {
                c.glVertex2f(x1, y1);
                c.glVertex2f(x1, y2);
                c.glVertex2f(x1, y2);
                c.glVertex2f(x2, y2);
                c.glVertex2f(x2, y2);
                c.glVertex2f(x2, y1);
            },
            'V', 'v' => {
                c.glVertex2f(x1, y1);
                c.glVertex2f(mid_x, y2);
                c.glVertex2f(mid_x, y2);
                c.glVertex2f(x2, y1);
            },
            'W', 'w' => {
                c.glVertex2f(x1, y1);
                c.glVertex2f(x1, y2);
                c.glVertex2f(x1, y2);
                c.glVertex2f(mid_x, mid_y);
                c.glVertex2f(mid_x, mid_y);
                c.glVertex2f(x2, y2);
                c.glVertex2f(x2, y2);
                c.glVertex2f(x2, y1);
            },
            'X', 'x' => {
                c.glVertex2f(x1, y1);
                c.glVertex2f(x2, y2);
                c.glVertex2f(x2, y1);
                c.glVertex2f(x1, y2);
            },
            'Y', 'y' => {
                c.glVertex2f(x1, y1);
                c.glVertex2f(mid_x, mid_y);
                c.glVertex2f(x2, y1);
                c.glVertex2f(mid_x, mid_y);
                c.glVertex2f(mid_x, mid_y);
                c.glVertex2f(mid_x, y2);
            },
            'Z', 'z' => {
                c.glVertex2f(x1, y1);
                c.glVertex2f(x2, y1);
                c.glVertex2f(x2, y1);
                c.glVertex2f(x1, y2);
                c.glVertex2f(x1, y2);
                c.glVertex2f(x2, y2);
            },
            '1' => {
                c.glVertex2f(mid_x, y1);
                c.glVertex2f(mid_x, y2);
                c.glVertex2f(mid_x, y1);
                c.glVertex2f(x1, y1 + (y2 - y1) * 0.3);
            },
            '2' => {
                c.glVertex2f(x1, y1);
                c.glVertex2f(x2, y1);
                c.glVertex2f(x2, y1);
                c.glVertex2f(x2, mid_y);
                c.glVertex2f(x2, mid_y);
                c.glVertex2f(x1, mid_y);
                c.glVertex2f(x1, mid_y);
                c.glVertex2f(x1, y2);
                c.glVertex2f(x1, y2);
                c.glVertex2f(x2, y2);
            },
            '3' => {
                c.glVertex2f(x1, y1);
                c.glVertex2f(x2, y1);
                c.glVertex2f(x2, y1);
                c.glVertex2f(x2, y2);
                c.glVertex2f(x2, y2);
                c.glVertex2f(x1, y2);
                c.glVertex2f(x1, mid_y);
                c.glVertex2f(x2, mid_y);
            },
            '4' => {
                c.glVertex2f(x1, y1);
                c.glVertex2f(x1, mid_y);
                c.glVertex2f(x1, mid_y);
                c.glVertex2f(x2, mid_y);
                c.glVertex2f(x2, y1);
                c.glVertex2f(x2, y2);
            },
            '5' => {
                c.glVertex2f(x2, y1);
                c.glVertex2f(x1, y1);
                c.glVertex2f(x1, y1);
                c.glVertex2f(x1, mid_y);
                c.glVertex2f(x1, mid_y);
                c.glVertex2f(x2, mid_y);
                c.glVertex2f(x2, mid_y);
                c.glVertex2f(x2, y2);
                c.glVertex2f(x2, y2);
                c.glVertex2f(x1, y2);
            },
            '6' => {
                c.glVertex2f(x2, y1);
                c.glVertex2f(x1, y1);
                c.glVertex2f(x1, y1);
                c.glVertex2f(x1, y2);
                c.glVertex2f(x1, y2);
                c.glVertex2f(x2, y2);
                c.glVertex2f(x2, y2);
                c.glVertex2f(x2, mid_y);
                c.glVertex2f(x2, mid_y);
                c.glVertex2f(x1, mid_y);
            },
            '7' => {
                c.glVertex2f(x1, y1);
                c.glVertex2f(x2, y1);
                c.glVertex2f(x2, y1);
                c.glVertex2f(x2, y2);
            },
            '8' => {
                c.glVertex2f(x1, y1);
                c.glVertex2f(x2, y1);
                c.glVertex2f(x2, y1);
                c.glVertex2f(x2, y2);
                c.glVertex2f(x2, y2);
                c.glVertex2f(x1, y2);
                c.glVertex2f(x1, y2);
                c.glVertex2f(x1, y1);
                c.glVertex2f(x1, mid_y);
                c.glVertex2f(x2, mid_y);
            },
            '9' => {
                c.glVertex2f(x2, y1);
                c.glVertex2f(x1, y1);
                c.glVertex2f(x1, y1);
                c.glVertex2f(x1, mid_y);
                c.glVertex2f(x1, mid_y);
                c.glVertex2f(x2, mid_y);
                c.glVertex2f(x2, mid_y);
                c.glVertex2f(x2, y2);
            },
            ':' => {
                c.glVertex2f(mid_x, y1 + (y2 - y1) * 0.3);
                c.glVertex2f(mid_x, y1 + (y2 - y1) * 0.3);
                c.glVertex2f(mid_x, y1 + (y2 - y1) * 0.7);
                c.glVertex2f(mid_x, y1 + (y2 - y1) * 0.7);
            },
            '.' => {
                c.glVertex2f(mid_x, y2);
                c.glVertex2f(mid_x, y2);
            },
            ',' => {
                c.glVertex2f(mid_x, y2);
                c.glVertex2f(mid_x, y2);
                c.glVertex2f(mid_x, y2);
                c.glVertex2f(x1, y2 + (y2 - y1) * 0.1);
            },
            '-', '_' => {
                c.glVertex2f(x1, mid_y);
                c.glVertex2f(x2, mid_y);
            },
            '+' => {
                c.glVertex2f(mid_x, y1);
                c.glVertex2f(mid_x, y2);
                c.glVertex2f(x1, mid_y);
                c.glVertex2f(x2, mid_y);
            },
            '=' => {
                c.glVertex2f(x1, y1 + (y2 - y1) * 0.35);
                c.glVertex2f(x2, y1 + (y2 - y1) * 0.35);
                c.glVertex2f(x1, y1 + (y2 - y1) * 0.65);
                c.glVertex2f(x2, y1 + (y2 - y1) * 0.65);
            },
            '/' => {
                c.glVertex2f(x1, y2);
                c.glVertex2f(x2, y1);
            },
            '\\' => {
                c.glVertex2f(x1, y1);
                c.glVertex2f(x2, y2);
            },
            '(' => {
                c.glVertex2f(x2, y1);
                c.glVertex2f(x1, mid_y);
                c.glVertex2f(x1, mid_y);
                c.glVertex2f(x2, y2);
            },
            ')' => {
                c.glVertex2f(x1, y1);
                c.glVertex2f(x2, mid_y);
                c.glVertex2f(x2, mid_y);
                c.glVertex2f(x1, y2);
            },
            '[' => {
                c.glVertex2f(x2, y1);
                c.glVertex2f(x1, y1);
                c.glVertex2f(x1, y1);
                c.glVertex2f(x1, y2);
                c.glVertex2f(x1, y2);
                c.glVertex2f(x2, y2);
            },
            ']' => {
                c.glVertex2f(x1, y1);
                c.glVertex2f(x2, y1);
                c.glVertex2f(x2, y1);
                c.glVertex2f(x2, y2);
                c.glVertex2f(x2, y2);
                c.glVertex2f(x1, y2);
            },
            else => {
                // Default: draw a rectangle outline for unknown characters
                c.glVertex2f(x1, y1);
                c.glVertex2f(x2, y1);
                c.glVertex2f(x2, y1);
                c.glVertex2f(x2, y2);
                c.glVertex2f(x2, y2);
                c.glVertex2f(x1, y2);
                c.glVertex2f(x1, y2);
                c.glVertex2f(x1, y1);
            },
        }

        c.glEnd();
    }
};

// Helper for layout management
pub const Layout = struct {
    x: f32,
    y: f32,
    width: f32,
    spacing: f32 = 10,
    current_y: f32,

    pub fn init(x: f32, y: f32, width: f32) Layout {
        return .{
            .x = x,
            .y = y,
            .width = width,
            .current_y = y,
        };
    }

    pub fn nextRect(self: *Layout, height: f32) Rect {
        const rect = Rect{
            .x = self.x,
            .y = self.current_y,
            .width = self.width,
            .height = height,
        };
        self.current_y += height + self.spacing;
        return rect;
    }

    pub fn space(self: *Layout, amount: f32) void {
        self.current_y += amount;
    }
};
