// Utility functions - equivalent to various C# utilities
// Hex formatting, string helpers, and other common utilities

const std = @import("std");

/// Hex formatting utilities (equivalent to HexUtils)
pub const HexUtils = struct {
    const hex_chars = "0123456789ABCDEF";

    /// Format bytes as a hex table similar to C# HexTable
    pub fn hexTable(
        bytes: []const u8,
        writer: anytype,
        bytes_per_line: usize,
    ) !void {
        const hex_column_width = 8;
        const hex_column_space = 3;

        const first_hex_column = hex_column_width + hex_column_space;
        _ = first_hex_column;

        var i: usize = 0;
        while (i < bytes.len) : (i += bytes_per_line) {
            // Write offset
            try writer.print("{x:0>8}   ", .{i});

            // Write hex bytes
            var j: usize = 0;
            while (j < bytes_per_line) : (j += 1) {
                if (j > 0 and (j & 7) == 0) {
                    try writer.writeAll(" ");
                }

                if (i + j >= bytes.len) {
                    try writer.writeAll("   ");
                } else {
                    const b = bytes[i + j];
                    try writer.print("{c}{c} ", .{
                        hex_chars[b >> 4],
                        hex_chars[b & 0xF],
                    });
                }
            }

            try writer.writeAll("  ");

            // Write ASCII representation
            j = 0;
            while (j < bytes_per_line) : (j += 1) {
                if (i + j >= bytes.len) {
                    try writer.writeAll(" ");
                } else {
                    const b = bytes[i + j];
                    const c: u8 = if (b < 32) '.' else b;
                    try writer.writeByte(c);
                }
            }

            try writer.writeAll("\n");
        }
    }

    /// Format bytes as a simple hex string
    pub fn toHexString(bytes: []const u8, allocator: std.mem.Allocator) ![]u8 {
        var result = try allocator.alloc(u8, bytes.len * 2);
        for (bytes, 0..) |b, i| {
            result[i * 2] = hex_chars[b >> 4];
            result[i * 2 + 1] = hex_chars[b & 0xF];
        }
        return result;
    }

    /// Parse hex string to bytes
    pub fn fromHexString(hex: []const u8, allocator: std.mem.Allocator) ![]u8 {
        if (hex.len % 2 != 0) return error.InvalidHexString;

        var result = try allocator.alloc(u8, hex.len / 2);
        var i: usize = 0;
        while (i < result.len) : (i += 1) {
            const high = try hexCharToNibble(hex[i * 2]);
            const low = try hexCharToNibble(hex[i * 2 + 1]);
            result[i] = (high << 4) | low;
        }
        return result;
    }

    fn hexCharToNibble(c: u8) !u8 {
        return switch (c) {
            '0'...'9' => c - '0',
            'a'...'f' => c - 'a' + 10,
            'A'...'F' => c - 'A' + 10,
            else => error.InvalidHexChar,
        };
    }
};

/// String utilities
pub const StringUtils = struct {
    /// Check if string contains substring
    pub fn contains(haystack: []const u8, needle: []const u8) bool {
        return std.mem.indexOf(u8, haystack, needle) != null;
    }

    /// Check if string starts with prefix
    pub fn startsWith(str: []const u8, prefix: []const u8) bool {
        return std.mem.startsWith(u8, str, prefix);
    }

    /// Check if string ends with suffix
    pub fn endsWith(str: []const u8, suffix: []const u8) bool {
        return std.mem.endsWith(u8, str, suffix);
    }

    /// Trim whitespace from both ends
    pub fn trim(str: []const u8) []const u8 {
        return std.mem.trim(u8, str, &std.ascii.whitespace);
    }

    /// Split string by delimiter
    pub fn split(str: []const u8, delimiter: u8) std.mem.SplitIterator(u8, .scalar) {
        return std.mem.splitScalar(u8, str, delimiter);
    }
};

/// Buffer utilities (equivalent to Buffers)
pub const BufferUtils = struct {
    /// Ensure buffer has minimum capacity
    pub fn ensureCapacity(comptime T: type, buffer: *std.ArrayList(T), min_capacity: usize) !void {
        if (buffer.capacity < min_capacity) {
            try buffer.ensureTotalCapacity(min_capacity);
        }
    }

    /// Resize buffer, filling new elements with default value
    pub fn resize(comptime T: type, buffer: *std.ArrayList(T), new_size: usize, default: T) !void {
        const old_size = buffer.items.len;
        try buffer.resize(new_size);
        if (new_size > old_size) {
            @memset(buffer.items[old_size..new_size], default);
        }
    }
};

/// Platform detection
pub const Platform = struct {
    pub const OS = enum {
        windows,
        macos,
        linux,
        other,
    };

    pub fn current() OS {
        return switch (@import("builtin").os.tag) {
            .windows => .windows,
            .macos => .macos,
            .linux => .linux,
            else => .other,
        };
    }

    pub fn isWindows() bool {
        return current() == .windows;
    }

    pub fn isMacOS() bool {
        return current() == .macos;
    }

    pub fn isLinux() bool {
        return current() == .linux;
    }
};

test "HexUtils toHexString" {
    const bytes = [_]u8{ 0x12, 0x34, 0xAB, 0xCD };
    const hex = try HexUtils.toHexString(&bytes, std.testing.allocator);
    defer std.testing.allocator.free(hex);

    try std.testing.expectEqualStrings("1234ABCD", hex);
}

test "HexUtils fromHexString" {
    const hex = "1234ABCD";
    const bytes = try HexUtils.fromHexString(hex, std.testing.allocator);
    defer std.testing.allocator.free(bytes);

    try std.testing.expectEqualSlices(u8, &[_]u8{ 0x12, 0x34, 0xAB, 0xCD }, bytes);
}

test "StringUtils" {
    try std.testing.expect(StringUtils.contains("hello world", "world"));
    try std.testing.expect(StringUtils.startsWith("hello", "hel"));
    try std.testing.expect(StringUtils.endsWith("hello", "llo"));

    const trimmed = StringUtils.trim("  hello  ");
    try std.testing.expectEqualStrings("hello", trimmed);
}
