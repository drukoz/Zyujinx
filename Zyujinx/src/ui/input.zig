/// TUI Input Handling
/// Handles keyboard input, including special keys and sequences
const std = @import("std");
const builtin = @import("builtin");

pub const Key = union(enum) {
    char: u21,
    escape,
    enter,
    backspace,
    tab,
    delete,
    insert,
    home,
    end,
    page_up,
    page_down,
    arrow_up,
    arrow_down,
    arrow_left,
    arrow_right,
    f1,
    f2,
    f3,
    f4,
    f5,
    f6,
    f7,
    f8,
    f9,
    f10,
    f11,
    f12,
    ctrl_c,
    ctrl_d,
    ctrl_z,
    resize,
    mouse,
    unknown,

    pub fn format(self: Key, comptime _: []const u8, _: std.fmt.FormatOptions, writer: anytype) !void {
        switch (self) {
            .char => |c| {
                var buf: [4]u8 = undefined;
                const len = std.unicode.utf8Encode(c, &buf) catch return;
                try writer.writeAll(buf[0..len]);
            },
            inline else => |tag| try writer.print("{s}", .{@tagName(tag)}),
        }
    }
};

pub const MouseButton = enum {
    left,
    middle,
    right,
    wheel_up,
    wheel_down,
};

pub const MouseEvent = struct {
    button: MouseButton,
    x: u16,
    y: u16,
    pressed: bool,
};

pub const Event = union(enum) {
    key: Key,
    mouse: MouseEvent,
    resize,
    none,
};

pub const InputReader = struct {
    stdin: std.fs.File,
    buffer: [256]u8,
    pos: usize,
    len: usize,

    pub fn init(stdin: std.fs.File) InputReader {
        return .{
            .stdin = stdin,
            .buffer = undefined,
            .pos = 0,
            .len = 0,
        };
    }

    /// Read the next event from stdin (non-blocking)
    pub fn readEvent(self: *InputReader) !Event {
        // Try to read from stdin if buffer is empty
        if (self.pos >= self.len) {
            self.pos = 0;
            self.len = self.stdin.read(&self.buffer) catch |err| {
                if (err == error.WouldBlock) {
                    return Event.none;
                }
                return err;
            };

            if (self.len == 0) {
                return Event.none;
            }
        }

        const first_byte = self.buffer[self.pos];

        // ESC sequences
        if (first_byte == 0x1b) {
            return try self.parseEscapeSequence();
        }

        // Control characters
        if (first_byte < 32) {
            return self.parseControlChar(first_byte);
        }

        // UTF-8 character
        const codepoint_len = try std.unicode.utf8ByteSequenceLength(first_byte);
        if (self.pos + codepoint_len > self.len) {
            // Incomplete UTF-8 sequence
            return Event.none;
        }

        const codepoint = try std.unicode.utf8Decode(self.buffer[self.pos..][0..codepoint_len]);
        self.pos += codepoint_len;

        return Event{ .key = .{ .char = codepoint } };
    }

    fn parseControlChar(self: *InputReader, byte: u8) Event {
        self.pos += 1;

        return Event{
            .key = switch (byte) {
                0x03 => .ctrl_c, // Ctrl+C
                0x04 => .ctrl_d, // Ctrl+D
                0x08 => .backspace, // Backspace
                0x09 => .tab, // Tab
                0x0A, 0x0D => .enter, // Enter/Return
                0x1A => .ctrl_z, // Ctrl+Z
                0x7F => .backspace, // DEL (often backspace)
                else => .unknown,
            },
        };
    }

    fn parseEscapeSequence(self: *InputReader) !Event {
        if (self.pos + 1 >= self.len) {
            // Just ESC key
            self.pos += 1;
            return Event{ .key = .escape };
        }

        const second = self.buffer[self.pos + 1];

        // CSI sequences: ESC [ ...
        if (second == '[') {
            return try self.parseCSI();
        }

        // OSC sequences: ESC ] ...
        if (second == ']') {
            // Skip OSC sequences for now
            self.pos += 2;
            return Event{ .key = .unknown };
        }

        // Alt+key: ESC followed by character
        if (second >= 32 and second < 127) {
            const codepoint = second;
            self.pos += 2;
            return Event{ .key = .{ .char = codepoint } };
        }

        // Unknown escape sequence
        self.pos += 2;
        return Event{ .key = .unknown };
    }

    fn parseCSI(self: *InputReader) !Event {
        // ESC [ already consumed
        var pos = self.pos + 2;

        if (pos >= self.len) {
            return Event{ .key = .unknown };
        }

        // Simple single-character CSI sequences
        const final = self.buffer[pos];
        self.pos = pos + 1;

        const key: Key = switch (final) {
            'A' => .arrow_up,
            'B' => .arrow_down,
            'C' => .arrow_right,
            'D' => .arrow_left,
            'H' => .home,
            'F' => .end,
            'Z' => .tab, // Shift+Tab
            'M' => return try self.parseMouseEvent(),
            '<' => return try self.parseSGRMouse(),
            else => blk: {
                // Might be a multi-parameter sequence
                // Try to parse numeric parameters
                pos = self.pos - 1; // Back up
                var num: u32 = 0;
                var has_num = false;

                while (pos < self.len) : (pos += 1) {
                    const byte = self.buffer[pos];
                    if (byte >= '0' and byte <= '9') {
                        num = num * 10 + (byte - '0');
                        has_num = true;
                    } else if (byte == '~') {
                        self.pos = pos + 1;
                        break :blk switch (num) {
                            1 => .home,
                            2 => .insert,
                            3 => .delete,
                            4 => .end,
                            5 => .page_up,
                            6 => .page_down,
                            11 => .f1,
                            12 => .f2,
                            13 => .f3,
                            14 => .f4,
                            15 => .f5,
                            17 => .f6,
                            18 => .f7,
                            19 => .f8,
                            20 => .f9,
                            21 => .f10,
                            23 => .f11,
                            24 => .f12,
                            else => .unknown,
                        };
                    } else {
                        break;
                    }
                }

                break :blk .unknown;
            },
        };

        return Event{ .key = key };
    }

    fn parseMouseEvent(self: *InputReader) !Event {
        // X10 mouse encoding: ESC [ M Cb Cx Cy
        // Need 3 more bytes
        if (self.pos + 2 >= self.len) {
            return Event{ .key = .unknown };
        }

        const cb = self.buffer[self.pos];
        const cx = self.buffer[self.pos + 1];
        const cy = self.buffer[self.pos + 2];
        self.pos += 3;

        const button_code = cb - 32;
        const x = cx - 33;
        const y = cy - 33;

        const button: MouseButton = switch (button_code & 0x03) {
            0 => .left,
            1 => .middle,
            2 => .right,
            3 => return Event{ .key = .unknown }, // Release
            else => unreachable,
        };

        const pressed = (button_code & 0x03) != 3;

        return Event{
            .mouse = .{
                .button = button,
                .x = @intCast(x),
                .y = @intCast(y),
                .pressed = pressed,
            },
        };
    }

    fn parseSGRMouse(self: *InputReader) !Event {
        // SGR mouse encoding: ESC [ < Cb ; Cx ; Cy M/m
        // This is more robust than X10
        var pos = self.pos;
        var params: [3]u32 = .{ 0, 0, 0 };
        var param_idx: usize = 0;

        while (pos < self.len and param_idx < 3) : (pos += 1) {
            const byte = self.buffer[pos];
            if (byte >= '0' and byte <= '9') {
                params[param_idx] = params[param_idx] * 10 + (byte - '0');
            } else if (byte == ';') {
                param_idx += 1;
            } else if (byte == 'M' or byte == 'm') {
                self.pos = pos + 1;

                const button_code = params[0];
                const x: u16 = @intCast(params[1]);
                const y: u16 = @intCast(params[2]);
                const pressed = byte == 'M';

                const button: MouseButton = switch (button_code & 0x03) {
                    0 => .left,
                    1 => .middle,
                    2 => .right,
                    else => .left,
                };

                return Event{
                    .mouse = .{
                        .button = button,
                        .x = x,
                        .y = y,
                        .pressed = pressed,
                    },
                };
            } else {
                break;
            }
        }

        self.pos = pos;
        return Event{ .key = .unknown };
    }
};

test "Parse simple characters" {
    var reader = InputReader.init(std.io.getStdIn());
    reader.buffer[0] = 'a';
    reader.len = 1;
    reader.pos = 0;

    const event = try reader.readEvent();
    try std.testing.expectEqual(Event{ .key = .{ .char = 'a' } }, event);
}

test "Parse control characters" {
    var reader = InputReader.init(std.io.getStdIn());

    // Ctrl+C
    reader.buffer[0] = 0x03;
    reader.len = 1;
    reader.pos = 0;
    const event1 = try reader.readEvent();
    try std.testing.expectEqual(Event{ .key = .ctrl_c }, event1);

    // Enter
    reader.buffer[0] = 0x0A;
    reader.len = 1;
    reader.pos = 0;
    const event2 = try reader.readEvent();
    try std.testing.expectEqual(Event{ .key = .enter }, event2);
}

test "Parse arrow keys" {
    var reader = InputReader.init(std.io.getStdIn());

    // Up arrow: ESC [ A
    reader.buffer[0] = 0x1B;
    reader.buffer[1] = '[';
    reader.buffer[2] = 'A';
    reader.len = 3;
    reader.pos = 0;
    const event = try reader.readEvent();
    try std.testing.expectEqual(Event{ .key = .arrow_up }, event);
}
