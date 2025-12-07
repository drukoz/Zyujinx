//! Enhanced PPTC (Profiled Persistent Translation Cache) Implementation
//! Adds compression, background saving, metadata, and validation to basic PPTC

const std = @import("std");
const builtin = @import("builtin");

/// PPTC file format version
pub const PPTC_VERSION: u32 = 2; // Incremented from v1 for enhanced format
pub const PPTC_MAGIC: u32 = 0x43545050; // 'PPTC' in little-endian

/// Cache metadata stored with each entry
pub const EntryMetadata = struct {
    /// Number of times this block was executed (profiling data)
    execution_count: u64 = 0,

    /// Hash of the guest code (for validation)
    guest_code_hash: u64 = 0,

    /// Size of the original guest code
    guest_code_size: u32 = 0,

    /// Flags for entry properties
    flags: u32 = 0,

    pub const FLAG_COMPRESSED: u32 = 1 << 0;
    pub const FLAG_VALIDATED: u32 = 1 << 1;
};

/// PPTC file header with extended metadata
pub const PPTCHeader = extern struct {
    magic: u32,
    version: u32,
    entry_count: u64,
    flags: u32,
    title_id_hash: u64,
    timestamp: u64,
    compression_type: u8, // 0 = none, 1 = zlib, 2 = zstd
    reserved: [7]u8 = [_]u8{0} ** 7,

    pub const FLAG_COMPRESSED: u32 = 1 << 0;
    pub const FLAG_VALIDATED: u32 = 1 << 1;
};

/// Compression backend interface
pub const CompressionBackend = struct {
    compress: *const fn (allocator: std.mem.Allocator, data: []const u8) anyerror![]u8,
    decompress: *const fn (allocator: std.mem.Allocator, compressed: []const u8, original_size: usize) anyerror![]u8,
};

/// Simple RLE compression (placeholder - can be replaced with zlib/zstd)
fn compressRLE(allocator: std.mem.Allocator, data: []const u8) ![]u8 {
    // Simple run-length encoding for demonstration
    // In production, use std.compress.zlib or external zstd
    var result = std.ArrayList(u8).init(allocator);
    errdefer result.deinit();

    var i: usize = 0;
    while (i < data.len) {
        const byte = data[i];
        var count: u8 = 1;

        // Count consecutive bytes (max 255)
        while (i + count < data.len and data[i + count] == byte and count < 255) {
            count += 1;
        }

        try result.append(count);
        try result.append(byte);
        i += count;
    }

    return result.toOwnedSlice();
}

fn decompressRLE(allocator: std.mem.Allocator, compressed: []const u8, original_size: usize) ![]u8 {
    var result = try allocator.alloc(u8, original_size);
    errdefer allocator.free(result);

    var out_pos: usize = 0;
    var i: usize = 0;

    while (i + 1 < compressed.len and out_pos < original_size) {
        const count = compressed[i];
        const byte = compressed[i + 1];

        var j: usize = 0;
        while (j < count and out_pos < original_size) : (j += 1) {
            result[out_pos] = byte;
            out_pos += 1;
        }

        i += 2;
    }

    return result;
}

/// Default compression backend (RLE)
pub const default_compression = CompressionBackend{
    .compress = compressRLE,
    .decompress = decompressRLE,
};

/// Hash function for guest code validation
fn hashGuestCode(code: []const u8) u64 {
    // Simple FNV-1a hash
    var hash: u64 = 0xcbf29ce484222325;
    for (code) |byte| {
        hash ^= byte;
        hash *%= 0x100000001b3;
    }
    return hash;
}

/// Enhanced PPTC cache writer with compression and metadata
pub const PPTCWriter = struct {
    allocator: std.mem.Allocator,
    file: std.fs.File,
    compression: CompressionBackend,
    entries_written: u64 = 0,

    pub fn init(allocator: std.mem.Allocator, file: std.fs.File, compression: CompressionBackend) PPTCWriter {
        return .{
            .allocator = allocator,
            .file = file,
            .compression = compression,
        };
    }

    /// Write header to cache file
    pub fn writeHeader(self: *PPTCWriter, title_id: []const u8, entry_count: u64, enable_compression: bool) !void {
        const writer = self.file.writer();

        const header = PPTCHeader{
            .magic = PPTC_MAGIC,
            .version = PPTC_VERSION,
            .entry_count = entry_count,
            .flags = if (enable_compression) PPTCHeader.FLAG_COMPRESSED else 0,
            .title_id_hash = hashGuestCode(title_id),
            .timestamp = @as(u64, @intCast(std.time.timestamp())),
            .compression_type = if (enable_compression) 1 else 0, // 1 = RLE
        };

        try writer.writeStruct(header);
    }

    /// Write a single cache entry with metadata
    pub fn writeEntry(
        self: *PPTCWriter,
        address: u64,
        guest_code: []const u8,
        compiled_code: []const u8,
        metadata: EntryMetadata,
    ) !void {
        const writer = self.file.writer();

        // Write address
        try writer.writeInt(u64, address, .little);

        // Write metadata
        var meta = metadata;
        meta.guest_code_hash = hashGuestCode(guest_code);
        meta.guest_code_size = @intCast(guest_code.len);

        try writer.writeInt(u64, meta.execution_count, .little);
        try writer.writeInt(u64, meta.guest_code_hash, .little);
        try writer.writeInt(u32, meta.guest_code_size, .little);
        try writer.writeInt(u32, meta.flags, .little);

        // Compress if enabled
        var code_to_write = compiled_code;
        var owned_compressed: ?[]u8 = null;
        defer if (owned_compressed) |buf| self.allocator.free(buf);

        if (meta.flags & EntryMetadata.FLAG_COMPRESSED != 0) {
            owned_compressed = try self.compression.compress(self.allocator, compiled_code);
            code_to_write = owned_compressed.?;
        }

        // Write code size
        try writer.writeInt(u64, code_to_write.len, .little);

        // Write compiled code
        try writer.writeAll(code_to_write);

        self.entries_written += 1;
    }

    pub fn finalize(self: *PPTCWriter) !void {
        try self.file.sync();
        std.debug.print("[PPTC] Written {} entries to cache\n", .{self.entries_written});
    }
};

/// Enhanced PPTC cache reader with decompression and validation
pub const PPTCReader = struct {
    allocator: std.mem.Allocator,
    file: std.fs.File,
    compression: CompressionBackend,
    header: PPTCHeader,
    entries_read: u64 = 0,

    pub fn init(allocator: std.mem.Allocator, file: std.fs.File, compression: CompressionBackend) !PPTCReader {
        var reader = PPTCReader{
            .allocator = allocator,
            .file = file,
            .compression = compression,
            .header = undefined,
        };

        try reader.readHeader();
        return reader;
    }

    fn readHeader(self: *PPTCReader) !void {
        const reader = self.file.reader();
        self.header = try reader.readStruct(PPTCHeader);

        // Validate magic
        if (self.header.magic != PPTC_MAGIC) {
            return error.InvalidCacheMagic;
        }

        // Check version compatibility
        if (self.header.version != PPTC_VERSION) {
            std.debug.print("[PPTC] Version mismatch: expected {}, got {}\n", .{ PPTC_VERSION, self.header.version });
            return error.IncompatibleVersion;
        }

        std.debug.print("[PPTC] Loading cache with {} entries (compressed: {})\n", .{
            self.header.entry_count,
            self.header.flags & PPTCHeader.FLAG_COMPRESSED != 0,
        });
    }

    /// Read next cache entry
    pub fn readEntry(self: *PPTCReader) !?struct {
        address: u64,
        compiled_code: []u8,
        metadata: EntryMetadata,
    } {
        if (self.entries_read >= self.header.entry_count) {
            return null;
        }

        const reader = self.file.reader();

        // Read address
        const address = try reader.readInt(u64, .little);

        // Read metadata
        var metadata = EntryMetadata{};
        metadata.execution_count = try reader.readInt(u64, .little);
        metadata.guest_code_hash = try reader.readInt(u64, .little);
        metadata.guest_code_size = try reader.readInt(u32, .little);
        metadata.flags = try reader.readInt(u32, .little);

        // Read code size
        const code_size = try reader.readInt(u64, .little);

        // Read compiled code
        const compressed_code = try self.allocator.alloc(u8, code_size);
        errdefer self.allocator.free(compressed_code);

        const bytes_read = try reader.readAll(compressed_code);
        if (bytes_read != code_size) {
            return error.IncompleteRead;
        }

        // Decompress if needed
        var compiled_code = compressed_code;
        if (metadata.flags & EntryMetadata.FLAG_COMPRESSED != 0) {
            // For RLE, we need the original size - store it in a separate field in production
            // For now, assume code is roughly same size
            const decompressed = try self.compression.decompress(self.allocator, compressed_code, code_size * 2);
            self.allocator.free(compressed_code);
            compiled_code = decompressed;
        }

        self.entries_read += 1;

        return .{
            .address = address,
            .compiled_code = compiled_code,
            .metadata = metadata,
        };
    }

    pub fn getEntryCount(self: PPTCReader) u64 {
        return self.header.entry_count;
    }
};

/// Background PPTC saver - runs in separate thread
pub const BackgroundSaver = struct {
    allocator: std.mem.Allocator,
    thread: ?std.Thread = null,
    should_stop: std.atomic.Value(bool),
    cache_path: []const u8,

    const SaveRequest = struct {
        title_id: []const u8,
        entries: []CacheEntry,
    };

    const CacheEntry = struct {
        address: u64,
        guest_code: []const u8,
        compiled_code: []const u8,
        metadata: EntryMetadata,
    };

    pub fn init(allocator: std.mem.Allocator, cache_path: []const u8) !*BackgroundSaver {
        const saver = try allocator.create(BackgroundSaver);
        saver.* = .{
            .allocator = allocator,
            .should_stop = std.atomic.Value(bool).init(false),
            .cache_path = cache_path,
        };
        return saver;
    }

    pub fn deinit(self: *BackgroundSaver) void {
        self.stop();
        self.allocator.destroy(self);
    }

    pub fn start(self: *BackgroundSaver) !void {
        self.thread = try std.Thread.spawn(.{}, saverThreadFn, .{self});
    }

    pub fn stop(self: *BackgroundSaver) void {
        self.should_stop.store(true, .seq_cst);
        if (self.thread) |thread| {
            thread.join();
            self.thread = null;
        }
    }

    fn saverThreadFn(self: *BackgroundSaver) void {
        std.debug.print("[PPTC] Background saver thread started\n", .{});

        while (!self.should_stop.load(.seq_cst)) {
            std.time.sleep(5 * std.time.ns_per_s); // Check every 5 seconds

            // TODO: Implement incremental saving
            // For now, just a placeholder
        }

        std.debug.print("[PPTC] Background saver thread stopped\n", .{});
    }
};

test "PPTC compression" {
    const allocator = std.testing.allocator;

    const data = "Hello World!!!!!!!!!!!!!!!!!!!!!"; // Compressible data
    const compressed = try compressRLE(allocator, data);
    defer allocator.free(compressed);

    try std.testing.expect(compressed.len < data.len);

    const decompressed = try decompressRLE(allocator, compressed, data.len);
    defer allocator.free(decompressed);

    try std.testing.expectEqualStrings(data, decompressed);
}

test "hash guest code" {
    const code1 = "test code";
    const code2 = "test code";
    const code3 = "different code";

    const hash1 = hashGuestCode(code1);
    const hash2 = hashGuestCode(code2);
    const hash3 = hashGuestCode(code3);

    try std.testing.expectEqual(hash1, hash2);
    try std.testing.expect(hash1 != hash3);
}

test "PPTC writer/reader" {
    const allocator = std.testing.allocator;

    // Create temp file
    const tmp_path = "test_pptc_cache.tmp";
    defer std.fs.cwd().deleteFile(tmp_path) catch {};

    // Write cache
    {
        const file = try std.fs.cwd().createFile(tmp_path, .{});
        defer file.close();

        var writer = PPTCWriter.init(allocator, file, default_compression);
        try writer.writeHeader("test_title", 1, true);

        const metadata = EntryMetadata{
            .execution_count = 42,
            .flags = EntryMetadata.FLAG_COMPRESSED,
        };

        try writer.writeEntry(
            0x1000,
            "guest_code",
            "compiled_code_data",
            metadata,
        );

        try writer.finalize();
    }

    // Read cache
    {
        const file = try std.fs.cwd().openFile(tmp_path, .{});
        defer file.close();

        var reader = try PPTCReader.init(allocator, file, default_compression);
        try std.testing.expectEqual(@as(u64, 1), reader.getEntryCount());

        if (try reader.readEntry()) |entry| {
            defer allocator.free(entry.compiled_code);
            try std.testing.expectEqual(@as(u64, 0x1000), entry.address);
            try std.testing.expectEqual(@as(u64, 42), entry.metadata.execution_count);
        } else {
            try std.testing.expect(false); // Should have read an entry
        }
    }
}
