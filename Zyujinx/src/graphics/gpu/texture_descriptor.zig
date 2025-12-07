// GPU Texture Descriptor Parser
// Parses texture information from GPU memory structures
// Supports TIC (Texture Image Control) and TSC (Texture Sampler Control)

const std = @import("std");
const graphics = @import("../graphics.zig");
const format = graphics.texture.format;

/// Simplified texture descriptor (matches texture_cache.zig TextureDescriptor)
pub const TextureDescriptor = struct {
    address: u64,
    width: u32,
    height: u32,
    depth: u32,
    format: format.PixelFormat,
    is_block_linear: bool,
    gob_blocks_in_y: u32,
    gob_blocks_in_z: u32,
    mip_levels: u32,
    array_layers: u32,
    samples: u32,
};

/// Texture Image Control (TIC) - describes texture layout
pub const TIC = packed struct {
    // Word 0
    address_low: u32,

    // Word 1
    address_high: u16,
    format_raw: u7,
    r_type: u3,
    g_type: u3,
    b_type: u3,

    // Word 2
    a_type: u3,
    layout: u3, // 0=Pitch, 1=BlockLinear
    target: u4, // 1D, 2D, 3D, Cube, Array, etc
    gob_height: u3,
    depth_minus_1: u13,
    _pad2: u6,

    // Word 3
    width_minus_1: u16,
    height_minus_1: u16,

    // Word 4
    array_size_minus_1: u13,
    mipmap_levels_minus_1: u4,
    msaa_mode: u4,
    _pad4: u11,

    // Word 5
    view_coherency_hash: u32,

    // Word 6-7
    _reserved: u64,

    pub fn getAddress(self: TIC) u64 {
        return (@as(u64, self.address_high) << 32) | self.address_low;
    }

    pub fn getWidth(self: TIC) u32 {
        return @as(u32, self.width_minus_1) + 1;
    }

    pub fn getHeight(self: TIC) u32 {
        return @as(u32, self.height_minus_1) + 1;
    }

    pub fn getDepth(self: TIC) u32 {
        return @as(u32, self.depth_minus_1) + 1;
    }

    pub fn getArraySize(self: TIC) u32 {
        return @as(u32, self.array_size_minus_1) + 1;
    }

    pub fn getMipLevels(self: TIC) u32 {
        return @as(u32, self.mipmap_levels_minus_1) + 1;
    }

    pub fn isBlockLinear(self: TIC) bool {
        return self.layout == 1;
    }

    pub fn getGobBlocksInY(self: TIC) u32 {
        return @as(u32, 1) << self.gob_height;
    }

    pub fn getFormat(self: TIC) format.PixelFormat {
        return convertMaxwellFormat(self.format_raw);
    }
};

/// Texture Sampler Control (TSC) - describes sampling parameters
pub const TSC = packed struct {
    // Word 0
    address_u: u3,
    address_v: u3,
    address_p: u3,
    _pad0: u1,
    mag_filter: u2,
    min_filter: u2,
    mipmap_filter: u2,
    _pad1: u16,

    // Word 1
    lod_bias: i16,
    _pad2: u16,

    // Word 2-3
    border_color: u64,

    // Word 4
    max_anisotropy: u4,
    _pad4: u28,

    // Word 5
    min_lod_clamp: u16,
    max_lod_clamp: u16,

    // Word 6-7
    _reserved: u64,

    pub const AddressMode = enum(u3) {
        repeat = 0,
        mirrored_repeat = 1,
        clamp_to_edge = 2,
        clamp_to_border = 3,
        clamp = 4,
    };

    pub const FilterMode = enum(u2) {
        nearest = 0,
        linear = 1,
    };
};

/// Convert Maxwell texture format to our PixelFormat
fn convertMaxwellFormat(maxwell_format: u7) format.PixelFormat {
    return switch (maxwell_format) {
        0x00 => .r8_unorm,
        0x01 => .r8_snorm,
        0x02 => .r8_uint,
        0x03 => .r8_sint,
        0x04 => .r16_unorm,
        0x05 => .r16_snorm,
        0x06 => .r16_uint,
        0x07 => .r16_sint,
        0x08 => .r16_float,
        0x0C => .r32_uint,
        0x0D => .r32_sint,
        0x0E => .r32_float,

        0x18 => .r8g8_unorm,
        0x19 => .r8g8_snorm,
        0x1A => .r8g8_uint,
        0x1B => .r8g8_sint,
        0x1C => .r16g16_unorm,
        0x1D => .r16g16_snorm,
        0x1E => .r16g16_uint,
        0x1F => .r16g16_sint,
        0x20 => .r16g16_float,
        0x24 => .r32g32_uint,
        0x25 => .r32g32_sint,
        0x26 => .r32g32_float,

        0x28 => .r8g8b8a8_unorm,
        0x29 => .r8g8b8a8_snorm,
        0x2A => .r8g8b8a8_uint,
        0x2B => .r8g8b8a8_sint,
        0x2C => .r8g8b8a8_srgb,
        0x30 => .r16g16b16a16_unorm,
        0x31 => .r16g16b16a16_snorm,
        0x32 => .r16g16b16a16_uint,
        0x33 => .r16g16b16a16_sint,
        0x34 => .r16g16b16a16_float,
        0x38 => .r32g32b32a32_uint,
        0x39 => .r32g32b32a32_sint,
        0x3A => .r32g32b32a32_float,

        0x40 => .b8g8r8a8_unorm,
        0x41 => .b8g8r8a8_srgb,

        // Compressed formats
        0x50 => .bc1_rgba_unorm,
        0x51 => .bc1_rgba_srgb,
        0x52 => .bc2_rgba_unorm,
        0x53 => .bc2_rgba_srgb,
        0x54 => .bc3_rgba_unorm,
        0x55 => .bc3_rgba_srgb,
        0x56 => .bc4_r_unorm,
        0x57 => .bc4_r_snorm,
        0x58 => .bc5_rg_unorm,
        0x59 => .bc5_rg_snorm,
        0x5A => .bc6h_rgb_ufloat,
        0x5B => .bc6h_rgb_sfloat,
        0x5C => .bc7_rgba_unorm,
        0x5D => .bc7_rgba_srgb,

        // ASTC formats
        0x60 => .astc_4x4_unorm,
        0x61 => .astc_4x4_srgb,
        0x62 => .astc_5x4_unorm,
        0x63 => .astc_5x4_srgb,
        0x64 => .astc_5x5_unorm,
        0x65 => .astc_5x5_srgb,
        0x66 => .astc_6x5_unorm,
        0x67 => .astc_6x5_srgb,
        0x68 => .astc_6x6_unorm,
        0x69 => .astc_6x6_srgb,
        0x6A => .astc_8x5_unorm,
        0x6B => .astc_8x5_srgb,
        0x6C => .astc_8x6_unorm,
        0x6D => .astc_8x6_srgb,
        0x6E => .astc_8x8_unorm,
        0x6F => .astc_8x8_srgb,
        0x70 => .astc_10x5_unorm,
        0x71 => .astc_10x5_srgb,
        0x72 => .astc_10x6_unorm,
        0x73 => .astc_10x6_srgb,
        0x74 => .astc_10x8_unorm,
        0x75 => .astc_10x8_srgb,
        0x76 => .astc_10x10_unorm,
        0x77 => .astc_10x10_srgb,
        0x78 => .astc_12x10_unorm,
        0x79 => .astc_12x10_srgb,
        0x7A => .astc_12x12_unorm,
        0x7B => .astc_12x12_srgb,

        // Depth/stencil
        0x48 => .d16_unorm,
        0x49 => .d24_unorm_s8_uint,
        0x4A => .d32_float,
        0x4B => .d32_float_s8_uint,

        else => .r8g8b8a8_unorm, // Fallback
    };
}

/// Texture descriptor parser
pub const TextureDescriptorParser = struct {
    pub fn parseTIC(data: []const u8) !TIC {
        if (data.len < @sizeOf(TIC)) return error.InvalidTICSize;
        return @as(*const TIC, @ptrCast(@alignCast(data.ptr))).*;
    }

    pub fn parseTSC(data: []const u8) !TSC {
        if (data.len < @sizeOf(TSC)) return error.InvalidTSCSize;
        return @as(*const TSC, @ptrCast(@alignCast(data.ptr))).*;
    }

    /// Parse TIC from GPU memory at given offset
    pub fn parseTICFromMemory(memory: []const u8, offset: usize) !TIC {
        const end = offset + @sizeOf(TIC);
        if (end > memory.len) return error.MemoryOutOfBounds;
        return try parseTIC(memory[offset..end]);
    }

    /// Parse TSC from GPU memory at given offset
    pub fn parseTSCFromMemory(memory: []const u8, offset: usize) !TSC {
        const end = offset + @sizeOf(TSC);
        if (end > memory.len) return error.MemoryOutOfBounds;
        return try parseTSC(memory[offset..end]);
    }

    /// Convert TIC to TextureDescriptor for texture cache
    pub fn ticToDescriptor(tic: TIC) TextureDescriptor {
        return .{
            .address = tic.getAddress(),
            .width = tic.getWidth(),
            .height = tic.getHeight(),
            .depth = tic.getDepth(),
            .format = tic.getFormat(),
            .is_block_linear = tic.isBlockLinear(),
            .gob_blocks_in_y = tic.getGobBlocksInY(),
            .gob_blocks_in_z = 1, // Default for 2D textures
            .mip_levels = tic.getMipLevels(),
            .array_layers = tic.getArraySize(),
            .samples = 1, // TODO: parse from msaa_mode
        };
    }
};

// Tests
test "TIC parsing - basic 2D texture" {
    const allocator = std.testing.allocator;
    _ = allocator;

    // Create a simple TIC for a 256x256 RGBA8 texture
    var tic_data: [32]u8 = [_]u8{0} ** 32;

    // Set width-1 = 255 (word 3, low 16 bits)
    tic_data[12] = 0xFF;
    tic_data[13] = 0x00;
    // Set height-1 = 255 (word 3, high 16 bits)
    tic_data[14] = 0xFF;
    tic_data[15] = 0x00;

    // Set format to R8G8B8A8_UNORM (0x28) in word 1
    tic_data[6] = 0x28;

    const tic = try TextureDescriptorParser.parseTIC(&tic_data);

    try std.testing.expect(tic.getWidth() == 256);
    try std.testing.expect(tic.getHeight() == 256);
}

test "TIC to descriptor conversion" {
    var tic_data: [32]u8 = [_]u8{0} ** 32;

    // 512x512 texture
    tic_data[12] = 0xFF;
    tic_data[13] = 0x01; // 511
    tic_data[14] = 0xFF;
    tic_data[15] = 0x01; // 511

    // Block linear layout
    tic_data[8] = 0x08; // layout = 1 (bit 3-5)

    const tic = try TextureDescriptorParser.parseTIC(&tic_data);
    const desc = TextureDescriptorParser.ticToDescriptor(tic);

    try std.testing.expect(desc.width == 512);
    try std.testing.expect(desc.height == 512);
    try std.testing.expect(desc.is_block_linear == true);
}

test "Format conversion" {
    const rgba8_format = convertMaxwellFormat(0x28);
    try std.testing.expect(rgba8_format == .LR8G8B8A8_LUNORM);

    const bc1_format = convertMaxwellFormat(0x50);
    try std.testing.expect(bc1_format == .LLBC1_LRGBA_LLUNORM);

    const d24s8_format = convertMaxwellFormat(0x49);
    try std.testing.expect(d24s8_format == .LLLD24_LUNORM_LLS8_LLLUINT);
}
