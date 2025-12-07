/// Terminal User Interface (TUI) Framework
/// Provides a terminal-based UI using ANSI escape codes
/// Inspired by ncurses, but pure Zig with no C dependencies
const std = @import("std");
const builtin = @import("builtin");
const posix = std.posix;

pub const Color = enum(u8) {
    black = 0,
    red = 1,
    green = 2,
    yellow = 3,
    blue = 4,
    magenta = 5,
    cyan = 6,
    white = 7,
    bright_black = 8,
    bright_red = 9,
    bright_green = 10,
    bright_yellow = 11,
    bright_blue = 12,
    bright_magenta = 13,
    bright_cyan = 14,
    bright_white = 15,
    default = 255,

    pub fn toAnsiCode(self: Color, background: bool) u8 {
        return switch (self) {
            .default => if (background) 49 else 39,
            else => {
                const base: u8 = if (background) 40 else 30;
                const offset = @intFromEnum(self);
                if (offset < 8) {
                    return base + offset;
                } else {
                    // Bright colors use 90-97 for foreground, 100-107 for background
                    const bright_base: u8 = if (background) 100 else 90;
                    return bright_base + (offset - 8);
                }
            },
        };
    }
};

pub const Style = packed struct {
    bold: bool = false,
    dim: bool = false,
    italic: bool = false,
    underline: bool = false,
    blink: bool = false,
    reverse: bool = false,
    hidden: bool = false,
    strikethrough: bool = false,

    pub fn toAnsiCodes(self: Style, writer: anytype) !void {
        if (self.bold) try writer.writeAll(";1");
        if (self.dim) try writer.writeAll(";2");
        if (self.italic) try writer.writeAll(";3");
        if (self.underline) try writer.writeAll(";4");
        if (self.blink) try writer.writeAll(";5");
        if (self.reverse) try writer.writeAll(";7");
        if (self.hidden) try writer.writeAll(";8");
        if (self.strikethrough) try writer.writeAll(";9");
    }
};

pub const Cell = struct {
    char: u21 = ' ',
    fg: Color = .default,
    bg: Color = .default,
    style: Style = .{},

    pub fn eql(self: Cell, other: Cell) bool {
        return self.char == other.char and
            self.fg == other.fg and
            self.bg == other.bg and
            @as(u8, @bitCast(self.style)) == @as(u8, @bitCast(other.style));
    }
};

pub const Rect = struct {
    x: u16,
    y: u16,
    width: u16,
    height: u16,

    pub fn contains(self: Rect, x: u16, y: u16) bool {
        return x >= self.x and x < self.x + self.width and
            y >= self.y and y < self.y + self.height;
    }

    pub fn intersects(self: Rect, other: Rect) bool {
        return self.x < other.x + other.width and
            self.x + self.width > other.x and
            self.y < other.y + other.height and
            self.y + self.height > other.y;
    }
};

/// Box drawing characters (Unicode)
pub const Box = struct {
    pub const single = struct {
        pub const horizontal = "─";
        pub const vertical = "│";
        pub const top_left = "┌";
        pub const top_right = "┐";
        pub const bottom_left = "└";
        pub const bottom_right = "┘";
        pub const vertical_right = "├";
        pub const vertical_left = "┤";
        pub const horizontal_down = "┬";
        pub const horizontal_up = "┴";
        pub const cross = "┼";
    };

    pub const double = struct {
        pub const horizontal = "═";
        pub const vertical = "║";
        pub const top_left = "╔";
        pub const top_right = "╗";
        pub const bottom_left = "╚";
        pub const bottom_right = "╝";
        pub const vertical_right = "╠";
        pub const vertical_left = "╣";
        pub const horizontal_down = "╦";
        pub const horizontal_up = "╩";
        pub const cross = "╬";
    };

    pub const rounded = struct {
        pub const horizontal = "─";
        pub const vertical = "│";
        pub const top_left = "╭";
        pub const top_right = "╮";
        pub const bottom_left = "╰";
        pub const bottom_right = "╯";
    };
};

pub const Screen = struct {
    allocator: std.mem.Allocator,
    width: u16,
    height: u16,
    cells: []Cell,
    prev_cells: []Cell,
    stdout: std.fs.File,
    stdin: std.fs.File,
    buffer: std.ArrayList(u8),
    orig_termios: if (builtin.os.tag != .windows) posix.termios else void,
    raw_mode: bool,

    pub fn init(allocator: std.mem.Allocator) !*Screen {
        const stdout = std.io.getStdOut();
        const stdin = std.io.getStdIn();

        // Get terminal size
        const size = try getTerminalSize(stdout);

        // Allocate screen buffers
        const cells = try allocator.alloc(Cell, @as(usize, size.width) * size.height);
        const prev_cells = try allocator.alloc(Cell, @as(usize, size.width) * size.height);

        // Initialize all cells to default
        @memset(cells, Cell{});
        @memset(prev_cells, Cell{});

        const screen = try allocator.create(Screen);
        screen.* = Screen{
            .allocator = allocator,
            .width = size.width,
            .height = size.height,
            .cells = cells,
            .prev_cells = prev_cells,
            .stdout = stdout,
            .stdin = stdin,
            .buffer = std.ArrayList(u8).init(allocator),
            .orig_termios = undefined,
            .raw_mode = false,
        };

        return screen;
    }

    pub fn deinit(self: *Screen) void {
        if (self.raw_mode) {
            // Force terminal cleanup - ensure it always happens
            self.disableRawMode() catch {
                // If normal disable fails, try manual cleanup as last resort
                const stderr = std.io.getStdErr();
                stderr.writeAll("\x1b[?1000l") catch {}; // Disable mouse
                stderr.writeAll("\x1b[?25h") catch {}; // Show cursor
                stderr.writeAll("\x1b[?1049l") catch {}; // Exit alt screen
                stderr.writeAll("\x1b[0m") catch {}; // Reset colors
                stderr.writeAll("\x1b[2J") catch {}; // Clear screen
                stderr.writeAll("\x1b[H") catch {}; // Move cursor to home

                // Try to restore termios directly
                if (builtin.os.tag != .windows) {
                    posix.tcsetattr(self.stdin.handle, .FLUSH, self.orig_termios) catch {};
                }
            };
        }
        self.buffer.deinit();
        self.allocator.free(self.cells);
        self.allocator.free(self.prev_cells);
        self.allocator.destroy(self);
    }

    pub fn enableRawMode(self: *Screen) !void {
        if (builtin.os.tag == .windows) {
            // Windows terminal handling would go here
            // For now, we'll skip it
            return error.WindowsNotSupported;
        }

        // Save original terminal settings
        self.orig_termios = try posix.tcgetattr(self.stdin.handle);

        var raw = self.orig_termios;

        // Disable canonical mode and echo
        raw.lflag.ECHO = false;
        raw.lflag.ICANON = false;
        raw.lflag.ISIG = false;
        raw.lflag.IEXTEN = false;

        // Disable input processing
        raw.iflag.IXON = false;
        raw.iflag.ICRNL = false;
        raw.iflag.BRKINT = false;
        raw.iflag.INPCK = false;
        raw.iflag.ISTRIP = false;

        // Disable output processing
        raw.oflag.OPOST = false;

        // Set character size to 8 bits
        raw.cflag.CSIZE = .CS8;

        // Minimum bytes for read
        raw.cc[@intFromEnum(posix.V.MIN)] = 0;
        raw.cc[@intFromEnum(posix.V.TIME)] = 1;

        try posix.tcsetattr(self.stdin.handle, .FLUSH, raw);
        self.raw_mode = true;

        // Enter alternate screen buffer
        try self.stdout.writeAll("\x1b[?1049h");

        // Hide cursor
        try self.stdout.writeAll("\x1b[?25l");

        // Enable mouse tracking (optional)
        try self.stdout.writeAll("\x1b[?1000h");
    }

    pub fn disableRawMode(self: *Screen) !void {
        if (builtin.os.tag == .windows) {
            return;
        }

        if (!self.raw_mode) return;

        // Disable mouse tracking
        try self.stdout.writeAll("\x1b[?1000l");

        // Show cursor
        try self.stdout.writeAll("\x1b[?25h");

        // Exit alternate screen buffer
        try self.stdout.writeAll("\x1b[?1049l");

        // Restore original terminal settings
        try posix.tcsetattr(self.stdin.handle, .FLUSH, self.orig_termios);
        self.raw_mode = false;
    }

    pub fn clear(self: *Screen) void {
        @memset(self.cells, Cell{});
    }

    pub fn set(self: *Screen, x: u16, y: u16, cell: Cell) void {
        if (x >= self.width or y >= self.height) return;
        const index = @as(usize, y) * self.width + x;
        self.cells[index] = cell;
    }

    pub fn get(self: *Screen, x: u16, y: u16) Cell {
        if (x >= self.width or y >= self.height) return Cell{};
        const index = @as(usize, y) * self.width + x;
        return self.cells[index];
    }

    pub fn writeText(self: *Screen, x: u16, y: u16, text: []const u8, fg: Color, bg: Color, style: Style) void {
        var col = x;
        var iter = std.unicode.Utf8View.initUnchecked(text).iterator();
        while (iter.nextCodepoint()) |codepoint| {
            if (col >= self.width) break;
            self.set(col, y, .{
                .char = codepoint,
                .fg = fg,
                .bg = bg,
                .style = style,
            });
            col += 1;
        }
    }

    pub inline fn drawBox(self: *Screen, rect: Rect, fg: Color, bg: Color, double: bool) void {
        const box_chars = if (double) Box.double else Box.single;

        // Top border
        self.writeText(rect.x, rect.y, box_chars.top_left, fg, bg, .{});
        var x: u16 = rect.x + 1;
        while (x < rect.x + rect.width - 1) : (x += 1) {
            self.writeText(x, rect.y, box_chars.horizontal, fg, bg, .{});
        }
        self.writeText(rect.x + rect.width - 1, rect.y, box_chars.top_right, fg, bg, .{});

        // Side borders
        var y: u16 = rect.y + 1;
        while (y < rect.y + rect.height - 1) : (y += 1) {
            self.writeText(rect.x, y, box_chars.vertical, fg, bg, .{});
            self.writeText(rect.x + rect.width - 1, y, box_chars.vertical, fg, bg, .{});
        }

        // Bottom border
        self.writeText(rect.x, rect.y + rect.height - 1, box_chars.bottom_left, fg, bg, .{});
        x = rect.x + 1;
        while (x < rect.x + rect.width - 1) : (x += 1) {
            self.writeText(x, rect.y + rect.height - 1, box_chars.horizontal, fg, bg, .{});
        }
        self.writeText(rect.x + rect.width - 1, rect.y + rect.height - 1, box_chars.bottom_right, fg, bg, .{});
    }

    pub fn fillRect(self: *Screen, rect: Rect, char: u21, fg: Color, bg: Color, style: Style) void {
        const cell = Cell{
            .char = char,
            .fg = fg,
            .bg = bg,
            .style = style,
        };

        var y: u16 = rect.y;
        while (y < rect.y + rect.height and y < self.height) : (y += 1) {
            var x: u16 = rect.x;
            while (x < rect.x + rect.width and x < self.width) : (x += 1) {
                self.set(x, y, cell);
            }
        }
    }

    pub fn render(self: *Screen) !void {
        self.buffer.clearRetainingCapacity();
        const writer = self.buffer.writer();

        // Move cursor to home position
        try writer.writeAll("\x1b[H");

        var y: u16 = 0;
        while (y < self.height) : (y += 1) {
            var x: u16 = 0;
            while (x < self.width) : (x += 1) {
                const index = @as(usize, y) * self.width + x;
                const cell = self.cells[index];
                const prev_cell = self.prev_cells[index];

                // Only render cells that changed
                if (!cell.eql(prev_cell)) {
                    // Move cursor to position
                    try writer.print("\x1b[{};{}H", .{ y + 1, x + 1 });

                    // Set colors and style
                    try writer.writeAll("\x1b[0"); // Reset
                    try writer.print(";{}", .{cell.fg.toAnsiCode(false)});
                    try writer.print(";{}", .{cell.bg.toAnsiCode(true)});
                    try cell.style.toAnsiCodes(writer);
                    try writer.writeAll("m");

                    // Write character
                    var buf: [4]u8 = undefined;
                    const len = std.unicode.utf8Encode(cell.char, &buf) catch 1;
                    try writer.writeAll(buf[0..len]);

                    self.prev_cells[index] = cell;
                }
            }
        }

        // Write entire buffer to stdout
        try self.stdout.writeAll(self.buffer.items);
    }

    pub fn flush(self: *Screen) !void {
        try self.render();
    }

    pub fn resize(self: *Screen) !void {
        const size = try getTerminalSize(self.stdout);

        if (size.width == self.width and size.height == self.height) {
            return;
        }

        // Reallocate buffers
        self.allocator.free(self.cells);
        self.allocator.free(self.prev_cells);

        self.width = size.width;
        self.height = size.height;

        self.cells = try self.allocator.alloc(Cell, @as(usize, size.width) * size.height);
        self.prev_cells = try self.allocator.alloc(Cell, @as(usize, size.width) * size.height);

        @memset(self.cells, Cell{});
        @memset(self.prev_cells, Cell{});
    }
};

const TerminalSize = struct {
    width: u16,
    height: u16,
};

fn getTerminalSize(file: std.fs.File) !TerminalSize {
    if (builtin.os.tag == .windows) {
        // Windows implementation would go here
        return TerminalSize{ .width = 80, .height = 24 };
    }

    const TIOCGWINSZ = if (builtin.os.tag == .linux)
        0x5413
    else if (builtin.os.tag == .macos)
        0x40087468
    else
        @compileError("Unsupported OS");

    const winsize = extern struct {
        ws_row: u16,
        ws_col: u16,
        ws_xpixel: u16,
        ws_ypixel: u16,
    };

    var ws: winsize = undefined;
    const rc = std.c.ioctl(file.handle, TIOCGWINSZ, @intFromPtr(&ws));
    if (rc != 0) {
        return error.IoctlFailed;
    }

    return TerminalSize{
        .width = ws.ws_col,
        .height = ws.ws_row,
    };
}

test "Screen initialization" {
    const allocator = std.testing.allocator;

    // Note: This test may fail in non-terminal environments
    const screen = Screen.init(allocator) catch |err| {
        if (err == error.NotATerminal or err == error.IoctlFailed) {
            return error.SkipZigTest;
        }
        return err;
    };
    defer screen.deinit();

    try std.testing.expect(screen.width > 0);
    try std.testing.expect(screen.height > 0);
}

test "Cell equality" {
    const cell1 = Cell{ .char = 'a', .fg = .red, .bg = .blue };
    const cell2 = Cell{ .char = 'a', .fg = .red, .bg = .blue };
    const cell3 = Cell{ .char = 'b', .fg = .red, .bg = .blue };

    try std.testing.expect(cell1.eql(cell2));
    try std.testing.expect(!cell1.eql(cell3));
}

test "Rect contains" {
    const rect = Rect{ .x = 10, .y = 10, .width = 20, .height = 20 };

    try std.testing.expect(rect.contains(15, 15));
    try std.testing.expect(rect.contains(10, 10));
    try std.testing.expect(!rect.contains(30, 30));
    try std.testing.expect(!rect.contains(5, 5));
}
