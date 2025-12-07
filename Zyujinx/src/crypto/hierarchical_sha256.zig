const std = @import("std");
const crypto = std.crypto;
const common = @import("common");

/// HierarchicalSha256Storage provides hash-verified access to NCA section data
/// This is used for ExeFS/Code sections that use HierarchicalSha256Hash protection
pub const HierarchicalSha256Storage = struct {
    const hex_digits = [_]u8{
        '0', '1', '2', '3', '4', '5', '6', '7',
        '8', '9', 'A', 'B', 'C', 'D', 'E', 'F',
    };

    /// Master hash from FS header (verifies Layer 1 hash table)
    master_hash: [32]u8,
    /// Hash table data (Layer 1) - contains SHA256 hashes for each data block
    hash_table: []const u8,
    /// Actual data (Layer 2) - the PFS0 or other content
    data: []const u8,
    /// Size of each data block that has one hash
    block_size: u32,
    /// Log2 of (block_size / 32) - used to calculate hash index
    log2_size_ratio: u5,
    /// Optional logger for structured diagnostics
    logger: ?*common.Logger,

    fn formatHexUpper(buf: []u8, bytes: []const u8) []const u8 {
        std.debug.assert(buf.len >= bytes.len * 2);
        var i: usize = 0;
        for (bytes) |b| {
            const hi: usize = @intCast((b >> 4) & 0xF);
            const lo: usize = @intCast(b & 0xF);
            buf[i] = hex_digits[hi];
            buf[i + 1] = hex_digits[lo];
            i += 2;
        }
        return buf[0 .. bytes.len * 2];
    }

    pub fn init(
        master_hash: [32]u8,
        hash_table: []const u8,
        data: []const u8,
        block_size: u32,
        logger: ?*common.Logger,
    ) !HierarchicalSha256Storage {
        // Calculate log2(block_size / 32)
        // For block_size=0x8000: 0x8000/32 = 0x400 = 1024, log2(1024) = 10
        const ratio = block_size / 32;
        const log2_ratio = std.math.log2_int(u32, ratio);

        // Verify master hash against hash table
        var computed_master: [32]u8 = undefined;
        crypto.hash.sha2.Sha256.hash(hash_table, &computed_master, .{});

        if (logger) |log| {
            var expected_buf: [64]u8 = undefined;
            var computed_buf: [64]u8 = undefined;
            const expected_hex = formatHexUpper(expected_buf[0..], master_hash[0..]);
            const computed_hex = formatHexUpper(computed_buf[0..], computed_master[0..]);
            log.debug(.application, "Expected master hash: {s}", .{expected_hex});
            log.debug(.application, "Computed master hash: {s}", .{computed_hex});
            log.debug(.application, "Hash table size: 0x{X}", .{hash_table.len});

            if (hash_table.len >= 32) {
                var tail_buf: [64]u8 = undefined;
                const tail = hash_table[(hash_table.len - 32)..];
                const tail_hex = formatHexUpper(tail_buf[0..], tail);
                log.debug(.application, "Hash table last 32 bytes: {s}", .{tail_hex});
            } else {
                log.debug(.application, "Hash table shorter than 32 bytes ({d})", .{hash_table.len});
            }
        }

        if (!std.mem.eql(u8, &master_hash, &computed_master)) {
            if (logger) |log| {
                log.err(.application, "Master hash mismatch detected during HierarchicalSha256Storage init", .{});

                const block_size_usize: usize = @intCast(block_size);
                const aligned_table_len = std.mem.alignForward(usize, hash_table.len, block_size_usize);

                if (aligned_table_len != hash_table.len) {
                    var padded_master: [32]u8 = undefined;
                    var hasher = crypto.hash.sha2.Sha256.init(.{});
                    hasher.update(hash_table);
                    var zero_block: [256]u8 = undefined;
                    @memset(zero_block[0..], 0);
                    var remaining = aligned_table_len - hash_table.len;
                    while (remaining > 0) {
                        const chunk = @min(zero_block.len, remaining);
                        hasher.update(zero_block[0..chunk]);
                        remaining -= chunk;
                    }
                    hasher.final(&padded_master);

                    var padded_buf: [64]u8 = undefined;
                    const padded_hex = formatHexUpper(padded_buf[0..], padded_master[0..]);
                    log.debug(.application, "Computed master hash with block-aligned padding (0x{X} bytes): {s}", .{ aligned_table_len, padded_hex });
                }

                const total_blocks = (data.len + block_size_usize - 1) / block_size_usize;
                const available_entries = hash_table.len / 32;
                if (total_blocks > 0 and available_entries > 0) {
                    var block_hash: [32]u8 = undefined;
                    var expected_buf: [64]u8 = undefined;
                    var computed_buf: [64]u8 = undefined;
                    var mismatch_reported = false;
                    const compare_blocks = @min(total_blocks, available_entries);

                    var block_index: usize = 0;
                    while (block_index < compare_blocks) : (block_index += 1) {
                        const data_offset = block_index * block_size_usize;
                        const remaining = data.len - data_offset;
                        const chunk = @min(block_size_usize, remaining);
                        const block_slice = data[data_offset .. data_offset + chunk];

                        crypto.hash.sha2.Sha256.hash(block_slice, &block_hash, .{});

                        const expected = hash_table[block_index * 32 ..][0..32];
                        if (!std.mem.eql(u8, expected, &block_hash)) {
                            const expected_hex = formatHexUpper(expected_buf[0..], expected);
                            const computed_hex = formatHexUpper(computed_buf[0..], block_hash[0..]);
                            log.err(
                                .application,
                                "Mismatch in hash table entry {d} (data offset 0x{X}): expected {s}, computed {s}",
                                .{ block_index, data_offset, expected_hex, computed_hex },
                            );

                            const preview_cap: usize = 32;
                            const preview_len = @min(chunk, preview_cap);
                            if (preview_len > 0) {
                                var data_buf: [64]u8 = undefined;
                                const data_hex = formatHexUpper(data_buf[0..], block_slice[0..preview_len]);
                                log.debug(
                                    .application,
                                    "Data preview for mismatched block (first {d} bytes): {s}",
                                    .{ preview_len, data_hex },
                                );
                            }

                            mismatch_reported = true;
                            break;
                        }
                    }

                    if (!mismatch_reported and compare_blocks > 0) {
                        log.debug(
                            .application,
                            "All {d} hash table entries match data blocks; mismatch likely in padded bytes or extra entries",
                            .{compare_blocks},
                        );
                    }

                    if (available_entries != total_blocks) {
                        log.debug(
                            .application,
                            "Hash table entries ({d}) do not equal expected block count ({d})",
                            .{ available_entries, total_blocks },
                        );
                    }
                }
            }
            return error.MasterHashMismatch;
        }

        return .{
            .master_hash = master_hash,
            .hash_table = hash_table,
            .data = data,
            .block_size = block_size,
            .log2_size_ratio = @intCast(log2_ratio),
            .logger = logger,
        };
    }

    /// Read data with hash verification
    /// offset and length must be aligned to block_size
    pub fn read(self: *const HierarchicalSha256Storage, offset: u64, dest: []u8) !void {
        if (dest.len == 0) return;

        // Verify alignment
        if (offset % self.block_size != 0) {
            return error.UnalignedOffset;
        }
        if (dest.len % self.block_size != 0) {
            return error.UnalignedLength;
        }

        var current_offset = offset;
        var bytes_read: usize = 0;

        while (bytes_read < dest.len) {
            const remaining = dest.len - bytes_read;
            const chunk_size = @min(self.block_size, remaining);

            // Calculate which hash to use
            const hash_index = current_offset >> self.log2_size_ratio;
            const hash_offset = @as(usize, @intCast(hash_index));

            if (hash_offset + 32 > self.hash_table.len) {
                return error.HashIndexOutOfBounds;
            }

            // Get expected hash from table
            const expected_hash = self.hash_table[hash_offset..][0..32];

            // Read data block
            const data_offset = @as(usize, @intCast(current_offset));
            if (data_offset + chunk_size > self.data.len) {
                return error.DataOffsetOutOfBounds;
            }

            const block_data = self.data[data_offset..][0..chunk_size];
            @memcpy(dest[bytes_read..][0..chunk_size], block_data);

            // Verify hash
            var computed_hash: [32]u8 = undefined;
            crypto.hash.sha2.Sha256.hash(block_data, &computed_hash, .{});

            if (!std.mem.eql(u8, expected_hash, &computed_hash)) {
                if (self.logger) |log| {
                    var expected_buf: [64]u8 = undefined;
                    var computed_buf: [64]u8 = undefined;
                    const expected_hex = formatHexUpper(expected_buf[0..], expected_hash);
                    const computed_hex = formatHexUpper(computed_buf[0..], computed_hash[0..]);
                    log.err(
                        .application,
                        "Hash mismatch at block offset 0x{X}: expected {s}, computed {s}",
                        .{ current_offset, expected_hex, computed_hex },
                    );
                }
                @memset(dest, 0); // Clear output on hash failure
                return error.HashVerificationFailed;
            }

            current_offset += chunk_size;
            bytes_read += chunk_size;
        }
    }

    /// Read the entire data with automatic alignment
    /// Returns a newly allocated buffer with the verified data
    pub fn readAll(self: *const HierarchicalSha256Storage, allocator: std.mem.Allocator) ![]u8 {
        // Align size up to block boundary
        const aligned_size = std.mem.alignForward(usize, self.data.len, self.block_size);
        const buffer = try allocator.alloc(u8, aligned_size);
        errdefer allocator.free(buffer);

        // Read in block-aligned chunks
        var offset: u64 = 0;
        while (offset < self.data.len) {
            const remaining = self.data.len - @as(usize, @intCast(offset));
            const chunk_size = @min(self.block_size, std.mem.alignForward(usize, remaining, self.block_size));
            const dest_offset = @as(usize, @intCast(offset));

            try self.read(offset, buffer[dest_offset..][0..chunk_size]);
            offset += chunk_size;
        }

        // Return only the actual data size (not aligned)
        return try allocator.realloc(buffer, self.data.len);
    }
};
