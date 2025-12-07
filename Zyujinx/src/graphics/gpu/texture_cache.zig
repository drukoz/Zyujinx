// GPU Texture Cache
// Manages texture uploads, downloads, and synchronization with our swizzling code
// Tier 2 Component - Critical for rendering

const std = @import("std");
const Allocator = std.mem.Allocator;
const graphics = @import("../graphics.zig");
const swizzle = graphics.texture.swizzle;
const compression = graphics.texture.compression;
const format = graphics.texture.format;
const decoder = graphics.texture.decoder;

/// Texture descriptor from GPU memory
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
    samples: u32, // For multisampled textures
};

/// Cached texture entry
const CachedTexture = struct {
    descriptor: TextureDescriptor,
    host_texture_id: u32, // OpenGL/Vulkan texture ID
    guest_data: []u8, // Copy of guest memory for tracking changes
    generation: u64, // For LRU eviction
    is_dirty: bool, // Needs re-upload
    last_used_frame: u64,

    pub fn deinit(self: *CachedTexture, allocator: Allocator) void {
        allocator.free(self.guest_data);
    }
};

/// Texture cache statistics
pub const CacheStats = struct {
    total_textures: usize,
    cache_hits: u64,
    cache_misses: u64,
    uploads: u64,
    downloads: u64,
    evictions: u64,
    decompression_count: u64,
    bytes_uploaded: u64,
    bytes_downloaded: u64,
};

/// GPU Texture Cache
pub const TextureCache = struct {
    const Self = @This();

    allocator: Allocator,
    textures: std.AutoHashMap(u64, CachedTexture), // key = guest_address
    generation: u64,
    current_frame: u64,
    stats: CacheStats,

    // Cache configuration
    max_textures: usize = 1024,
    max_memory_bytes: usize = 512 * 1024 * 1024, // 512MB
    current_memory_usage: usize = 0,

    pub fn init(allocator: Allocator) !Self {
        return .{
            .allocator = allocator,
            .textures = std.AutoHashMap(u64, CachedTexture).init(allocator),
            .generation = 0,
            .current_frame = 0,
            .stats = std.mem.zeroes(CacheStats),
            .current_memory_usage = 0,
        };
    }

    pub fn deinit(self: *Self) void {
        var it = self.textures.valueIterator();
        while (it.next()) |texture| {
            texture.deinit(self.allocator);
        }
        self.textures.deinit();
    }

    /// Read texture data from guest memory based on descriptor
    pub fn readTextureData(
        self: *Self,
        descriptor: TextureDescriptor,
        guest_memory: []const u8,
    ) ![]u8 {
        const bpp = format.getBytesPerPixel(descriptor.format);
        const address = descriptor.address;

        // Calculate texture data size
        var total_size: usize = 0;
        for (0..descriptor.mip_levels) |mip| {
            const mip_width = @max(1, descriptor.width >> @intCast(mip));
            const mip_height = @max(1, descriptor.height >> @intCast(mip));
            const mip_depth = @max(1, descriptor.depth >> @intCast(mip));

            if (format.isCompressed(descriptor.format)) {
                // Compressed formats use block size
                const block_width = format.getBlockWidth(descriptor.format);
                const block_height = format.getBlockHeight(descriptor.format);
                const block_size = format.getBlockDataSize(descriptor.format);
                const blocks_x = (mip_width + block_width - 1) / block_width;
                const blocks_y = (mip_height + block_height - 1) / block_height;
                total_size += blocks_x * blocks_y * block_size * mip_depth;
            } else {
                total_size += mip_width * mip_height * mip_depth * bpp;
            }
        }

        // Validate address range
        if (address + total_size > guest_memory.len) {
            return error.TextureDataOutOfBounds;
        }

        // Read texture data from guest memory
        const texture_data = guest_memory[address..][0..total_size];

        // Deswizzle if block linear
        if (descriptor.is_block_linear) {
            const linear_data = try self.allocator.alloc(u8, total_size);
            errdefer self.allocator.free(linear_data);

            swizzle.swizzleBlockLinearToLinear2D(
                texture_data,
                linear_data,
                descriptor.width,
                descriptor.height,
                descriptor.gob_blocks_in_y,
                bpp,
            );

            return linear_data;
        }

        // Return copy of linear data
        return try self.allocator.dupe(u8, texture_data);
    }

    /// Upload texture from guest memory to host GPU
    pub fn uploadTexture(
        self: *Self,
        descriptor: TextureDescriptor,
        guest_memory: []const u8,
        create_host_texture_fn: *const fn (desc: TextureDescriptor, data: []const u8) u32,
    ) !u32 {
        const address = descriptor.address;

        // Check if texture is already cached
        if (self.textures.get(address)) |cached| {
            // Check if descriptor matches
            if (self.descriptorMatches(&cached.descriptor, &descriptor)) {
                // Check if guest data has changed
                if (std.mem.eql(u8, cached.guest_data, guest_memory)) {
                    self.stats.cache_hits += 1;
                    return cached.host_texture_id;
                }
            }
        }

        self.stats.cache_misses += 1;
        self.stats.uploads += 1;

        // Need to upload new texture
        // 1. Deswizzle if block linear
        var linear_data: []u8 = undefined;
        var should_free_linear = false;
        defer if (should_free_linear) self.allocator.free(linear_data);

        if (descriptor.is_block_linear) {
            // Calculate deswizzled size
            const bpp = format.getBytesPerPixel(descriptor.format);
            const linear_size = descriptor.width * descriptor.height * descriptor.depth * bpp;

            linear_data = try self.allocator.alloc(u8, linear_size);
            should_free_linear = true;

            // Deswizzle from block linear to pitch linear
            swizzle.swizzleBlockLinearToLinear2D(
                guest_memory,
                linear_data,
                descriptor.width,
                descriptor.height,
                descriptor.gob_blocks_in_y,
                bpp,
            );

            self.stats.bytes_uploaded += linear_size;
        } else {
            linear_data = @constCast(guest_memory);
            self.stats.bytes_uploaded += guest_memory.len;
        }

        // 2. Decompress if compressed format
        var decompressed_data: ?[]u8 = null;
        defer if (decompressed_data) |data| self.allocator.free(data);

        const final_data = blk: {
            if (format.isCompressed(descriptor.format)) {
                self.stats.decompression_count += 1;
                decompressed_data = try self.decompressTexture(
                    descriptor.format,
                    linear_data,
                    descriptor.width,
                    descriptor.height,
                );
                break :blk decompressed_data.?;
            }
            break :blk linear_data;
        };

        // 3. Create host texture
        const host_id = create_host_texture_fn(descriptor, final_data);

        // 4. Cache the texture
        const guest_data_copy = try self.allocator.dupe(u8, guest_memory);
        errdefer self.allocator.free(guest_data_copy);

        const cached = CachedTexture{
            .descriptor = descriptor,
            .host_texture_id = host_id,
            .guest_data = guest_data_copy,
            .generation = self.generation,
            .is_dirty = false,
            .last_used_frame = self.current_frame,
        };

        // Evict if necessary
        try self.evictIfNeeded(guest_data_copy.len);

        try self.textures.put(address, cached);
        self.current_memory_usage += guest_data_copy.len;
        self.generation += 1;

        return host_id;
    }

    /// Download texture from host GPU to guest memory
    pub fn downloadTexture(
        self: *Self,
        address: u64,
        read_host_texture_fn: *const fn (host_id: u32, out_buffer: []u8) void,
    ) ![]u8 {
        const cached = self.textures.get(address) orelse return error.TextureNotFound;

        self.stats.downloads += 1;

        const descriptor = cached.descriptor;
        const bpp = format.getBytesPerPixel(descriptor.format);

        // 1. Read from host GPU
        const linear_size = descriptor.width * descriptor.height * descriptor.depth * bpp;
        const linear_data = try self.allocator.alloc(u8, linear_size);
        defer self.allocator.free(linear_data);

        read_host_texture_fn(cached.host_texture_id, linear_data);

        // 2. Swizzle if needed
        if (descriptor.is_block_linear) {
            const swizzled_size = swizzle.calculateBlockLinearSize(
                descriptor.width,
                descriptor.height,
                descriptor.depth,
                descriptor.gob_blocks_in_y,
                descriptor.gob_blocks_in_z,
                bpp,
            );

            const swizzled_data = try self.allocator.alloc(u8, swizzled_size);

            swizzle.swizzleLinearToBlockLinear2D(
                linear_data,
                swizzled_data,
                descriptor.width,
                descriptor.height,
                descriptor.gob_blocks_in_y,
                bpp,
            );

            self.stats.bytes_downloaded += swizzled_data.len;
            return swizzled_data;
        } else {
            self.stats.bytes_downloaded += linear_data.len;
            return try self.allocator.dupe(u8, linear_data);
        }
    }

    /// Decompress texture data
    fn decompressTexture(
        self: *Self,
        fmt: format.PixelFormat,
        compressed_data: []const u8,
        width: u32,
        height: u32,
    ) ![]u8 {
        // Use the new comprehensive decoder
        return try decoder.decodeTexture(
            self.allocator,
            compressed_data,
            fmt,
            width,
            height,
        );
    }

    /// Check if two descriptors match
    fn descriptorMatches(_: *Self, a: *const TextureDescriptor, b: *const TextureDescriptor) bool {
        return a.address == b.address and
            a.width == b.width and
            a.height == b.height and
            a.depth == b.depth and
            a.format == b.format and
            a.is_block_linear == b.is_block_linear and
            a.gob_blocks_in_y == b.gob_blocks_in_y and
            a.mip_levels == b.mip_levels;
    }

    /// Evict old textures if cache is full
    fn evictIfNeeded(self: *Self, needed_bytes: usize) !void {
        // Check texture count limit
        if (self.textures.count() >= self.max_textures) {
            try self.evictOldest();
        }

        // Check memory limit
        while (self.current_memory_usage + needed_bytes > self.max_memory_bytes) {
            if (self.textures.count() == 0) break;
            try self.evictOldest();
        }
    }

    /// Evict oldest texture
    fn evictOldest(self: *Self) !void {
        var oldest_address: ?u64 = null;
        var oldest_generation: u64 = std.math.maxInt(u64);

        // Find oldest texture
        var it = self.textures.iterator();
        while (it.next()) |entry| {
            if (entry.value_ptr.generation < oldest_generation) {
                oldest_generation = entry.value_ptr.generation;
                oldest_address = entry.key_ptr.*;
            }
        }

        if (oldest_address) |address| {
            const entry = self.textures.getEntry(address).?;
            const texture = entry.value_ptr;

            self.current_memory_usage -= texture.guest_data.len;
            texture.deinit(self.allocator);
            _ = self.textures.remove(address);
            self.stats.evictions += 1;
        }
    }

    /// Invalidate texture at address (force re-upload on next use)
    pub fn invalidate(self: *Self, address: u64) void {
        if (self.textures.getPtr(address)) |texture| {
            texture.is_dirty = true;
        }
    }

    /// Mark frame boundary for LRU
    pub fn nextFrame(self: *Self) void {
        self.current_frame += 1;
    }

    /// Get cache statistics
    pub fn getStats(self: *const Self) CacheStats {
        var stats = self.stats;
        stats.total_textures = self.textures.count();
        return stats;
    }

    /// Clear entire cache
    pub fn clear(self: *Self) void {
        var it = self.textures.valueIterator();
        while (it.next()) |texture| {
            texture.deinit(self.allocator);
        }
        self.textures.clearRetainingCapacity();
        self.current_memory_usage = 0;
        self.generation = 0;
    }
};

// Tests
const testing = std.testing;

test "TextureCache: basic upload and cache hit" {
    const allocator = testing.allocator;

    var cache = try TextureCache.init(allocator);
    defer cache.deinit();

    const descriptor = TextureDescriptor{
        .address = 0x80000000,
        .width = 64,
        .height = 64,
        .depth = 1,
        .format = .RGBA8_UNORM,
        .is_block_linear = false,
        .gob_blocks_in_y = 1,
        .gob_blocks_in_z = 1,
        .mip_levels = 1,
        .array_layers = 1,
        .samples = 1,
    };

    const test_data = try allocator.alloc(u8, 64 * 64 * 4);
    defer allocator.free(test_data);
    @memset(test_data, 0x42);

    const MockHostTexture = struct {
        fn create(_: TextureDescriptor, _: []const u8) u32 {
            return 123; // Mock texture ID
        }
    };

    const id1 = try cache.uploadTexture(descriptor, test_data, MockHostTexture.create);
    try testing.expectEqual(@as(u32, 123), id1);
    try testing.expectEqual(@as(u64, 1), cache.stats.uploads);

    // Second upload with same data should hit cache
    const id2 = try cache.uploadTexture(descriptor, test_data, MockHostTexture.create);
    try testing.expectEqual(id1, id2);
    try testing.expectEqual(@as(u64, 1), cache.stats.cache_hits);
    try testing.expectEqual(@as(u64, 1), cache.stats.uploads);
}

test "TextureCache: cache eviction" {
    const allocator = testing.allocator;

    var cache = try TextureCache.init(allocator);
    defer cache.deinit();

    cache.max_textures = 2; // Only allow 2 textures

    const MockHostTexture = struct {
        var next_id: u32 = 1;
        fn create(_: TextureDescriptor, _: []const u8) u32 {
            defer next_id += 1;
            return next_id;
        }
    };

    // Upload 3 textures - should evict oldest
    var i: u8 = 0;
    while (i < 3) : (i += 1) {
        const descriptor = TextureDescriptor{
            .address = 0x80000000 + @as(u64, i) * 0x10000,
            .width = 64,
            .height = 64,
            .depth = 1,
            .format = .RGBA8_UNORM,
            .is_block_linear = false,
            .gob_blocks_in_y = 1,
            .gob_blocks_in_z = 1,
            .mip_levels = 1,
            .array_layers = 1,
            .samples = 1,
        };

        const test_data = try allocator.alloc(u8, 64 * 64 * 4);
        defer allocator.free(test_data);

        _ = try cache.uploadTexture(descriptor, test_data, MockHostTexture.create);
    }

    try testing.expectEqual(@as(usize, 2), cache.textures.count());
    try testing.expectEqual(@as(u64, 1), cache.stats.evictions);
}
