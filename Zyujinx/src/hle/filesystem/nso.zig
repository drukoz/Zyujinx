/// NSO (Nintendo Shared Object) Loader
/// NSO files are the executable format used in Switch ExeFS
/// They contain compressed segments (.text, .rodata, .data) with optional BSS

const std = @import("std");

/// NSO header structure
pub const NsoHeader = extern struct {
    magic: [4]u8, // "NSO0"
    version: u32,
    reserved: u32,
    flags: u32,
    
    // Segment info (.text, .rodata, .data)
    text_segment_header: SegmentHeader,
    rodata_segment_header: SegmentHeader,
    data_segment_header: SegmentHeader,
    
    // Build ID
    build_id: [32]u8,
    
    // Compressed sizes
    text_compressed_size: u32,
    rodata_compressed_size: u32,
    data_compressed_size: u32,
    
    // Reserved
    padding: [28]u8,
    
    // Embedded data info (API info, dynamic symbols, etc.)
    rodata_api_info: EmbeddedDataInfo,
    rodata_dynstr: EmbeddedDataInfo,
    rodata_dynsym: EmbeddedDataInfo,
    
    // Segment hashes (SHA256)
    text_hash: [32]u8,
    rodata_hash: [32]u8,
    data_hash: [32]u8,
    
    pub const MAGIC: u32 = 0x304F534E; // "NSO0"
    
    pub fn validate(self: *const NsoHeader) bool {
        return std.mem.eql(u8, &self.magic, "NSO0");
    }
    
    pub fn isTextCompressed(self: *const NsoHeader) bool {
        return (self.flags & 1) != 0;
    }
    
    pub fn isRodataCompressed(self: *const NsoHeader) bool {
        return (self.flags & 2) != 0;
    }
    
    pub fn isDataCompressed(self: *const NsoHeader) bool {
        return (self.flags & 4) != 0;
    }
    
    pub fn hasTextHash(self: *const NsoHeader) bool {
        return (self.flags & 8) != 0;
    }
    
    pub fn hasRodataHash(self: *const NsoHeader) bool {
        return (self.flags & 16) != 0;
    }
    
    pub fn hasDataHash(self: *const NsoHeader) bool {
        return (self.flags & 32) != 0;
    }
};

/// Segment header within NSO
pub const SegmentHeader = extern struct {
    file_offset: u32, // Offset in NSO file
    memory_offset: u32, // Offset in memory (relative to base)
    size: u32, // Decompressed size
};

/// Embedded data info (API info, dynamic symbols, etc.)
pub const EmbeddedDataInfo = extern struct {
    offset: u32, // Offset in rodata
    size: u32,
};

/// Loaded NSO executable
pub const LoadedNso = struct {
    allocator: std.mem.Allocator,
    
    // Decompressed segments
    text_segment: []u8,
    rodata_segment: []u8,
    data_segment: []u8,
    bss_size: u32,
    
    // Memory layout info
    text_offset: u32,
    rodata_offset: u32,
    data_offset: u32,
    bss_offset: u32,
    
    // Build ID
    build_id: [32]u8,
    
    pub fn deinit(self: *LoadedNso) void {
        self.allocator.free(self.text_segment);
        self.allocator.free(self.rodata_segment);
        self.allocator.free(self.data_segment);
    }
    
    pub fn getTotalSize(self: *const LoadedNso) usize {
        return @as(usize, self.data_offset) + self.data_segment.len + self.bss_size;
    }
};

/// NSO loader
pub const NsoLoader = struct {
    allocator: std.mem.Allocator,
    
    pub fn init(allocator: std.mem.Allocator) NsoLoader {
        return .{ .allocator = allocator };
    }
    
    /// Load and decompress NSO file
    pub fn load(self: *NsoLoader, data: []const u8) !LoadedNso {
        if (data.len < @sizeOf(NsoHeader)) {
            return error.InvalidNso;
        }
        
        const header = @as(*const NsoHeader, @ptrCast(@alignCast(data.ptr))).*;
        
        if (!header.validate()) {
            std.log.err("[NSO] Invalid magic: expected NSO0, got {s}", .{header.magic});
            return error.InvalidNsoMagic;
        }
        
        std.log.info("[NSO] Loading NSO executable", .{});
        std.log.debug("[NSO]   .text:   file_offset=0x{X:0>8}, mem_offset=0x{X:0>8}, size=0x{X:0>8} (compressed={})", .{
            header.text_segment_header.file_offset,
            header.text_segment_header.memory_offset,
            header.text_segment_header.size,
            header.isTextCompressed(),
        });
        std.log.debug("[NSO]   .rodata: file_offset=0x{X:0>8}, mem_offset=0x{X:0>8}, size=0x{X:0>8} (compressed={})", .{
            header.rodata_segment_header.file_offset,
            header.rodata_segment_header.memory_offset,
            header.rodata_segment_header.size,
            header.isRodataCompressed(),
        });
        std.log.debug("[NSO]   .data:   file_offset=0x{X:0>8}, mem_offset=0x{X:0>8}, size=0x{X:0>8} (compressed={})", .{
            header.data_segment_header.file_offset,
            header.data_segment_header.memory_offset,
            header.data_segment_header.size,
            header.isDataCompressed(),
        });
        
        // Load and decompress text segment
        const text_segment = try self.loadSegment(
            data,
            header.text_segment_header,
            header.text_compressed_size,
            header.isTextCompressed(),
        );
        errdefer self.allocator.free(text_segment);
        
        // Load and decompress rodata segment
        const rodata_segment = try self.loadSegment(
            data,
            header.rodata_segment_header,
            header.rodata_compressed_size,
            header.isRodataCompressed(),
        );
        errdefer self.allocator.free(rodata_segment);
        
        // Load and decompress data segment
        const data_segment = try self.loadSegment(
            data,
            header.data_segment_header,
            header.data_compressed_size,
            header.isDataCompressed(),
        );
        errdefer self.allocator.free(data_segment);
        
        // BSS comes after data segment
        const bss_size = if (header.data_segment_header.memory_offset + header.data_segment_header.size > 
                             header.data_segment_header.memory_offset + @as(u32, @intCast(data_segment.len)))
            header.data_segment_header.size - @as(u32, @intCast(data_segment.len))
        else
            0;
        
        std.log.info("[NSO] Loaded: text={} bytes, rodata={} bytes, data={} bytes, bss={} bytes", .{
            text_segment.len,
            rodata_segment.len,
            data_segment.len,
            bss_size,
        });
        
        return LoadedNso{
            .allocator = self.allocator,
            .text_segment = text_segment,
            .rodata_segment = rodata_segment,
            .data_segment = data_segment,
            .bss_size = bss_size,
            .text_offset = header.text_segment_header.memory_offset,
            .rodata_offset = header.rodata_segment_header.memory_offset,
            .data_offset = header.data_segment_header.memory_offset,
            .bss_offset = header.data_segment_header.memory_offset + @as(u32, @intCast(data_segment.len)),
            .build_id = header.build_id,
        };
    }
    
    /// Load a single segment (with optional decompression)
    fn loadSegment(
        self: *NsoLoader,
        file_data: []const u8,
        segment_header: SegmentHeader,
        compressed_size: u32,
        is_compressed: bool,
    ) ![]u8 {
        const file_offset = segment_header.file_offset;
        const decompressed_size = segment_header.size;
        
        if (file_offset >= file_data.len) {
            return error.InvalidSegmentOffset;
        }
        
        if (is_compressed) {
            // Compressed with LZ4
            const compressed_data = file_data[file_offset..][0..compressed_size];
            return try self.decompressLZ4(compressed_data, decompressed_size);
        } else {
            // Not compressed - just copy
            if (file_offset + decompressed_size > file_data.len) {
                return error.SegmentTooLarge;
            }
            
            const segment = try self.allocator.alloc(u8, decompressed_size);
            @memcpy(segment, file_data[file_offset..][0..decompressed_size]);
            return segment;
        }
    }
    
    /// Decompress LZ4 data
    fn decompressLZ4(self: *NsoLoader, compressed: []const u8, decompressed_size: u32) ![]u8 {
        const output = try self.allocator.alloc(u8, decompressed_size);
        errdefer self.allocator.free(output);
        
        // Simple LZ4 decompression (Switch uses LZ4 block format)
        var src_pos: usize = 0;
        var dst_pos: usize = 0;
        
        while (src_pos < compressed.len and dst_pos < output.len) {
            // Read token
            const token = compressed[src_pos];
            src_pos += 1;
            
            // Literal length
            var literal_length = @as(usize, token >> 4);
            if (literal_length == 15) {
                // Extended length
                while (src_pos < compressed.len) {
                    const extra = compressed[src_pos];
                    src_pos += 1;
                    literal_length += extra;
                    if (extra != 255) break;
                }
            }
            
            // Copy literals
            if (literal_length > 0) {
                if (src_pos + literal_length > compressed.len or dst_pos + literal_length > output.len) {
                    return error.DecompressionError;
                }
                @memcpy(output[dst_pos..][0..literal_length], compressed[src_pos..][0..literal_length]);
                src_pos += literal_length;
                dst_pos += literal_length;
            }
            
            // Check if we're done
            if (src_pos >= compressed.len) break;
            
            // Read offset (16-bit little-endian)
            if (src_pos + 2 > compressed.len) break;
            const offset = @as(u16, compressed[src_pos]) | (@as(u16, compressed[src_pos + 1]) << 8);
            src_pos += 2;
            
            if (offset == 0) {
                return error.InvalidOffset;
            }
            
            // Match length
            var match_length = @as(usize, token & 0xF) + 4;
            if ((token & 0xF) == 15) {
                // Extended length
                while (src_pos < compressed.len) {
                    const extra = compressed[src_pos];
                    src_pos += 1;
                    match_length += extra;
                    if (extra != 255) break;
                }
            }
            
            // Copy match
            if (offset > dst_pos) {
                return error.InvalidMatchOffset;
            }
            
            var match_src = dst_pos - offset;
            var remaining = match_length;
            
            while (remaining > 0 and dst_pos < output.len) {
                const copy_len = @min(remaining, offset);
                const actual_copy = @min(copy_len, output.len - dst_pos);
                
                @memcpy(output[dst_pos..][0..actual_copy], output[match_src..][0..actual_copy]);
                
                dst_pos += actual_copy;
                match_src += actual_copy;
                remaining -= actual_copy;
            }
        }
        
        if (dst_pos != decompressed_size) {
            std.log.warn("[NSO] LZ4 decompression size mismatch: expected {}, got {}", .{ decompressed_size, dst_pos });
        }
        
        return output;
    }
};

test "NSO header validation" {
    var header: NsoHeader = std.mem.zeroes(NsoHeader);
    try std.testing.expect(!header.validate());
    
    @memcpy(&header.magic, "NSO0");
    try std.testing.expect(header.validate());
}

test "NSO flags" {
    var header: NsoHeader = std.mem.zeroes(NsoHeader);
    @memcpy(&header.magic, "NSO0");
    
    // Test compression flags
    header.flags = 0b111; // All segments compressed
    try std.testing.expect(header.isTextCompressed());
    try std.testing.expect(header.isRodataCompressed());
    try std.testing.expect(header.isDataCompressed());
    
    header.flags = 0b000; // No compression
    try std.testing.expect(!header.isTextCompressed());
    try std.testing.expect(!header.isRodataCompressed());
    try std.testing.expect(!header.isDataCompressed());
    
    // Test hash flags
    header.flags = 0b111000; // All hashes present
    try std.testing.expect(header.hasTextHash());
    try std.testing.expect(header.hasRodataHash());
    try std.testing.expect(header.hasDataHash());
}
