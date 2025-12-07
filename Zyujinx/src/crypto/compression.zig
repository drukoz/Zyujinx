const std = @import("std");
const Allocator = std.mem.Allocator;
const IStorage = @import("storage.zig").IStorage;
const BucketTree = @import("bucket_tree.zig").BucketTree;

/// CompressedStorage - handles LZ4 compressed data
pub const CompressedStorage = struct {
    allocator: Allocator,
    data_storage: IStorage,
    bucket_tree: BucketTree,
    block_size_max: u64,

    const Self = @This();
    const CompressionType = enum(u8) {
        none = 0,
        zero = 1,
        lz4 = 3,
        _,
    };

    pub const Entry = extern struct {
        virtual_offset: u64,
        physical_offset: u64,
        compression_type: u8,
        physical_size: u8,
        reserved: [6]u8,
    };

    pub const NodeSize = BucketTree.NodeSize;

    pub fn init(
        allocator: Allocator,
        data_storage: IStorage,
        node_storage: IStorage,
        entry_storage: IStorage,
        entry_count: u32,
        block_size_max: u64,
    ) !*CompressedStorage {
        const self = try allocator.create(CompressedStorage);

        self.* = .{
            .allocator = allocator,
            .data_storage = data_storage,
            .bucket_tree = try BucketTree.init(allocator, node_storage, entry_storage, entry_count),
            .block_size_max = block_size_max,
        };

        return self;
    }

    pub fn deinit(self: *Self) void {
        self.bucket_tree.deinit();
        self.data_storage.deinit();
        self.allocator.destroy(self);
    }

    pub fn asStorage(self: *Self) IStorage {
        return .{
            .ptr = self,
            .vtable = &.{
                .read = readImpl,
                .write = writeImpl,
                .getSize = getSizeImpl,
                .flush = flushImpl,
                .deinit = deinitImpl,
            },
        };
    }

    fn readImpl(ptr: *anyopaque, offset: u64, buffer: []u8) !void {
        const self: *Self = @ptrCast(@alignCast(ptr));

        var remaining = buffer;
        var current_offset = offset;

        while (remaining.len > 0) {
            var entry_data: [@sizeOf(Entry)]u8 = undefined;
            _ = try self.bucket_tree.findEntry(current_offset, &entry_data);

            const entry = std.mem.bytesToValue(Entry, &entry_data);
            const compression_type: CompressionType = @enumFromInt(entry.compression_type);

            const offset_in_block = current_offset - entry.virtual_offset;
            const bytes_in_block = @min(remaining.len, @as(usize, @intCast(self.block_size_max - offset_in_block)));

            switch (compression_type) {
                .none => {
                    // Uncompressed data
                    try self.data_storage.read(
                        entry.physical_offset + offset_in_block,
                        remaining[0..bytes_in_block],
                    );
                },
                .zero => {
                    // Zero-filled block
                    @memset(remaining[0..bytes_in_block], 0);
                },
                .lz4 => {
                    // LZ4 compressed data
                    try self.readCompressedBlock(entry, offset_in_block, remaining[0..bytes_in_block]);
                },
                else => return error.UnsupportedCompressionType,
            }

            remaining = remaining[bytes_in_block..];
            current_offset += bytes_in_block;
        }
    }

    fn readCompressedBlock(self: *Self, entry: Entry, offset_in_block: u64, buffer: []u8) !void {
        // Read compressed data
        const compressed_size = entry.physical_size;
        const compressed_data = try self.allocator.alloc(u8, compressed_size);
        defer self.allocator.free(compressed_data);

        try self.data_storage.read(entry.physical_offset, compressed_data);

        // Decompress entire block
        var decompressed = try self.allocator.alloc(u8, self.block_size_max);
        defer self.allocator.free(decompressed);

        const decompressed_size = try decompressLz4(compressed_data, decompressed);

        // Copy requested portion
        const copy_size = @min(buffer.len, decompressed_size - @as(usize, @intCast(offset_in_block)));
        @memcpy(buffer[0..copy_size], decompressed[@intCast(offset_in_block)..][0..copy_size]);
    }

    fn writeImpl(_: *anyopaque, _: u64, _: []const u8) !void {
        return error.ReadOnly;
    }

    fn getSizeImpl(ptr: *anyopaque) !u64 {
        const self: *Self = @ptrCast(@alignCast(ptr));
        return self.data_storage.getSize();
    }

    fn flushImpl(_: *anyopaque) !void {}

    fn deinitImpl(ptr: *anyopaque) void {
        const self: *Self = @ptrCast(@alignCast(ptr));
        self.deinit();
    }

    pub fn queryNodeStorageSize(entry_count: u32) u64 {
        return @import("bucket_tree.zig").queryNodeStorageSize(entry_count);
    }

    pub fn queryEntryStorageSize(entry_count: u32) u64 {
        return queryEntryStorageSize(entry_count);
    }
};

/// Simple LZ4 decompression implementation
/// Returns number of bytes decompressed
fn decompressLz4(compressed: []const u8, decompressed: []u8) !usize {
    var src_pos: usize = 0;
    var dst_pos: usize = 0;

    while (src_pos < compressed.len) {
        // Read token
        const token = compressed[src_pos];
        src_pos += 1;

        // Literal length
        var literal_length: usize = @intCast(token >> 4);
        if (literal_length == 15) {
            // Extended length
            while (src_pos < compressed.len) {
                const byte = compressed[src_pos];
                src_pos += 1;
                literal_length += byte;
                if (byte != 255) break;
            }
        }

        // Copy literals
        if (literal_length > 0) {
            if (src_pos + literal_length > compressed.len) return error.InvalidCompressedData;
            if (dst_pos + literal_length > decompressed.len) return error.DecompressedBufferTooSmall;

            @memcpy(decompressed[dst_pos..][0..literal_length], compressed[src_pos..][0..literal_length]);
            src_pos += literal_length;
            dst_pos += literal_length;
        }

        // Check for end of block
        if (src_pos >= compressed.len) break;

        // Read offset
        if (src_pos + 2 > compressed.len) return error.InvalidCompressedData;
        const offset = std.mem.readInt(u16, compressed[src_pos..][0..2], .little);
        src_pos += 2;

        if (offset == 0) return error.InvalidOffset;

        // Match length
        var match_length: usize = @intCast(token & 0xF);
        match_length += 4; // Minimum match is 4 bytes

        if ((token & 0xF) == 15) {
            // Extended match length
            while (src_pos < compressed.len) {
                const byte = compressed[src_pos];
                src_pos += 1;
                match_length += byte;
                if (byte != 255) break;
            }
        }

        // Copy match
        if (offset > dst_pos) return error.InvalidOffset;
        if (dst_pos + match_length > decompressed.len) return error.DecompressedBufferTooSmall;

        // Handle overlapping copies (offset < match_length)
        const match_src = dst_pos - offset;
        var i: usize = 0;
        while (i < match_length) : (i += 1) {
            decompressed[dst_pos + i] = decompressed[match_src + i];
        }
        dst_pos += match_length;
    }

    return dst_pos;
}

test "LZ4 decompress simple" {
    _ = std.testing.allocator;

    // Simple LZ4 compressed data: "AAAAAAA" (7 A's)
    // Token: 0x70 (7 literals, 0 match)
    // Literals: "AAAAAAA"
    const compressed = [_]u8{ 0x70, 'A', 'A', 'A', 'A', 'A', 'A', 'A' };
    var decompressed: [16]u8 = undefined;

    const size = try decompressLz4(&compressed, &decompressed);

    try std.testing.expectEqual(@as(usize, 7), size);
    try std.testing.expectEqualSlices(u8, "AAAAAAA", decompressed[0..size]);
}

test "LZ4 decompress with match" {
    const allocator = std.testing.allocator;
    _ = allocator;

    // "ABCDABCD" compressed with match
    // Token: 0x44 (4 literals, 4 match)
    // Literals: "ABCD"
    // Offset: 0x04 0x00 (4 bytes back)
    const compressed = [_]u8{ 0x44, 'A', 'B', 'C', 'D', 0x04, 0x00 };
    var decompressed: [16]u8 = undefined;

    const size = try decompressLz4(&compressed, &decompressed);

    try std.testing.expectEqual(@as(usize, 8), size);
    try std.testing.expectEqualSlices(u8, "ABCDABCD", decompressed[0..size]);
}
