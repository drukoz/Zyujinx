// Binary I/O utilities - equivalent to SpanReader/SpanWriter
// Provides efficient binary reading and writing with automatic position tracking

const std = @import("std");

/// Binary reader that tracks position in a byte slice
pub const SpanReader = struct {
    data: []const u8,
    pos: usize = 0,

    pub fn init(data: []const u8) SpanReader {
        return .{ .data = data, .pos = 0 };
    }

    /// Get remaining bytes
    pub fn remaining(self: SpanReader) usize {
        return self.data.len - self.pos;
    }

    /// Read a value of type T and advance position
    pub fn read(self: *SpanReader, comptime T: type) !T {
        const size = @sizeOf(T);
        if (self.pos + size > self.data.len) {
            return error.EndOfStream;
        }

        const bytes = self.data[self.pos..][0..size];
        self.pos += size;
        
        return std.mem.bytesToValue(T, bytes);
    }

    /// Try to read a value, returns false if not enough data
    pub fn tryRead(self: *SpanReader, comptime T: type) ?T {
        return self.read(T) catch null;
    }

    /// Read bytes into a slice
    pub fn readBytes(self: *SpanReader, buf: []u8) !void {
        if (self.pos + buf.len > self.data.len) {
            return error.EndOfStream;
        }

        @memcpy(buf, self.data[self.pos..][0..buf.len]);
        self.pos += buf.len;
    }

    /// Get a span of bytes without advancing position
    pub fn peek(self: SpanReader, size: usize) ![]const u8 {
        if (self.pos + size > self.data.len) {
            return error.EndOfStream;
        }
        return self.data[self.pos..][0..size];
    }

    /// Get a span of bytes and advance position
    pub fn getSpan(self: *SpanReader, size: usize) ![]const u8 {
        if (self.pos + size > self.data.len) {
            return error.EndOfStream;
        }
        const result = self.data[self.pos..][0..size];
        self.pos += size;
        return result;
    }

    /// Get a span of bytes safely (won't exceed buffer)
    pub fn getSpanSafe(self: *SpanReader, size: usize) []const u8 {
        const actual_size = @min(size, self.remaining());
        const result = self.data[self.pos..][0..actual_size];
        self.pos += actual_size;
        return result;
    }

    /// Read at offset without changing position
    pub fn readAt(self: SpanReader, comptime T: type, offset: usize) !T {
        const size = @sizeOf(T);
        if (offset + size > self.data.len) {
            return error.EndOfStream;
        }
        const bytes = self.data[offset..][0..size];
        return std.mem.bytesToValue(T, bytes);
    }

    /// Get span at offset
    pub fn getSpanAt(self: SpanReader, offset: usize, size: usize) ![]const u8 {
        if (offset + size > self.data.len) {
            return error.EndOfStream;
        }
        return self.data[offset..][0..size];
    }

    /// Skip bytes
    pub fn skip(self: *SpanReader, size: usize) !void {
        if (self.pos + size > self.data.len) {
            return error.EndOfStream;
        }
        self.pos += size;
    }

    /// Reset to beginning
    pub fn reset(self: *SpanReader) void {
        self.pos = 0;
    }

    /// Seek to position
    pub fn seek(self: *SpanReader, pos: usize) !void {
        if (pos > self.data.len) {
            return error.InvalidPosition;
        }
        self.pos = pos;
    }
};

/// Binary writer that tracks position in a byte slice
pub const SpanWriter = struct {
    data: []u8,
    pos: usize = 0,

    pub fn init(data: []u8) SpanWriter {
        return .{ .data = data, .pos = 0 };
    }

    /// Get remaining space
    pub fn remaining(self: SpanWriter) usize {
        return self.data.len - self.pos;
    }

    /// Write a value of type T and advance position
    pub fn write(self: *SpanWriter, comptime T: type, value: T) !void {
        const size = @sizeOf(T);
        if (self.pos + size > self.data.len) {
            return error.EndOfStream;
        }

        const bytes = self.data[self.pos..][0..size];
        std.mem.writeInt(T, bytes[0..size], value, .little);
        self.pos += size;
    }

    /// Write bytes from a slice
    pub fn writeBytes(self: *SpanWriter, bytes: []const u8) !void {
        if (self.pos + bytes.len > self.data.len) {
            return error.EndOfStream;
        }

        @memcpy(self.data[self.pos..][0..bytes.len], bytes);
        self.pos += bytes.len;
    }

    /// Write at offset without changing position
    pub fn writeAt(self: *SpanWriter, comptime T: type, offset: usize, value: T) !void {
        const size = @sizeOf(T);
        if (offset + size > self.data.len) {
            return error.EndOfStream;
        }

        const bytes = self.data[offset..][0..size];
        std.mem.writeInt(T, bytes[0..size], value, .little);
    }

    /// Write bytes at offset
    pub fn writeBytesAt(self: *SpanWriter, offset: usize, bytes: []const u8) !void {
        if (offset + bytes.len > self.data.len) {
            return error.EndOfStream;
        }

        @memcpy(self.data[offset..][0..bytes.len], bytes);
    }

    /// Skip bytes
    pub fn skip(self: *SpanWriter, size: usize) !void {
        if (self.pos + size > self.data.len) {
            return error.EndOfStream;
        }
        self.pos += size;
    }

    /// Reset to beginning
    pub fn reset(self: *SpanWriter) void {
        self.pos = 0;
    }

    /// Seek to position
    pub fn seek(self: *SpanWriter, pos: usize) !void {
        if (pos > self.data.len) {
            return error.InvalidPosition;
        }
        self.pos = pos;
    }

    /// Get written bytes
    pub fn written(self: SpanWriter) []const u8 {
        return self.data[0..self.pos];
    }
};

test "SpanReader basic operations" {
    const data = [_]u8{ 1, 2, 3, 4, 5, 6, 7, 8 };
    var reader = SpanReader.init(&data);

    try std.testing.expectEqual(@as(u8, 1), try reader.read(u8));
    try std.testing.expectEqual(@as(u8, 2), try reader.read(u8));
    try std.testing.expectEqual(@as(usize, 6), reader.remaining());

    try reader.skip(2);
    try std.testing.expectEqual(@as(u8, 5), try reader.read(u8));
}

test "SpanWriter basic operations" {
    var buf: [8]u8 = undefined;
    var writer = SpanWriter.init(&buf);

    try writer.write(u8, 42);
    try writer.write(u16, 0x1234);
    try writer.writeBytes(&[_]u8{ 9, 8, 7 });

    try std.testing.expectEqual(@as(u8, 42), buf[0]);
    try std.testing.expectEqual(@as(usize, 6), writer.pos);
}
