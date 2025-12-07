// GPU Index Buffer Manager
// Manages index buffer uploads and caching for GPU rendering
// Tier 3 Component - Critical for indexed rendering

const std = @import("std");
const Allocator = std.mem.Allocator;
const graphics = @import("../../graphics.zig");
const gl = graphics.gl;

/// Index buffer format
pub const IndexFormat = enum(u32) {
    U8 = 0,
    U16 = 1,
    U32 = 2,

    pub fn getSize(self: IndexFormat) u32 {
        return switch (self) {
            .U8 => 1,
            .U16 => 2,
            .U32 => 4,
        };
    }

    pub fn toGLType(self: IndexFormat) gl.GLenum {
        return switch (self) {
            .U8 => gl.GL_UNSIGNED_BYTE,
            .U16 => gl.GL_UNSIGNED_SHORT,
            .U32 => gl.GL_UNSIGNED_INT,
        };
    }
};

/// Index buffer descriptor
pub const IndexBufferDescriptor = struct {
    guest_address: u64,
    count: u32,
    format: IndexFormat,
};

/// Cached index buffer entry
const CachedIndexBuffer = struct {
    descriptor: IndexBufferDescriptor,
    ebo_id: u32, // OpenGL EBO handle
    guest_data_hash: u64, // Hash of guest data for change detection
    last_used_frame: u64,

    pub fn deinit(self: *CachedIndexBuffer) void {
        if (self.ebo_id != 0) {
            gl.glDeleteBuffers(1, &self.ebo_id);
        }
    }
};

/// Index buffer manager statistics
pub const IBOStats = struct {
    total_ibos: usize,
    cache_hits: u64,
    cache_misses: u64,
    uploads: u64,
    bytes_uploaded: u64,
    evictions: u64,
};

/// Index Buffer Manager
pub const IndexBufferManager = struct {
    const Self = @This();

    allocator: Allocator,
    ibo_cache: std.AutoHashMap(u64, CachedIndexBuffer), // key = guest_address
    current_frame: u64,
    stats: IBOStats,

    // Cache configuration
    max_ibos: usize = 256,
    max_memory_bytes: usize = 64 * 1024 * 1024, // 64MB
    current_memory_usage: usize = 0,

    pub fn init(allocator: Allocator) !Self {
        return .{
            .allocator = allocator,
            .ibo_cache = std.AutoHashMap(u64, CachedIndexBuffer).init(allocator),
            .current_frame = 0,
            .stats = std.mem.zeroes(IBOStats),
            .current_memory_usage = 0,
        };
    }

    pub fn deinit(self: *Self) void {
        var it = self.ibo_cache.valueIterator();
        while (it.next()) |ibo| {
            ibo.deinit();
        }
        self.ibo_cache.deinit();
    }

    /// Upload index buffer from guest memory to GPU
    pub fn uploadIndexBuffer(
        self: *Self,
        descriptor: IndexBufferDescriptor,
        guest_memory: []const u8,
    ) !u32 {
        const address = descriptor.guest_address;
        const index_size = descriptor.format.getSize();
        const buffer_size = descriptor.count * index_size;

        // Validate address range
        if (address + buffer_size > guest_memory.len) {
            return error.IndexBufferOutOfBounds;
        }

        // Get index data from guest memory
        const index_data = guest_memory[address..][0..buffer_size];
        const data_hash = std.hash.Wyhash.hash(0, index_data);

        // Check if IBO is already cached
        if (self.ibo_cache.get(address)) |cached| {
            // Check if data has changed
            if (cached.guest_data_hash == data_hash and
                cached.descriptor.count == descriptor.count and
                cached.descriptor.format == descriptor.format)
            {
                self.stats.cache_hits += 1;
                return cached.ebo_id;
            }

            // Data changed, need to re-upload
            self.updateIndexBuffer(cached.ebo_id, index_data);

            // Update cache entry
            var updated = cached;
            updated.descriptor = descriptor;
            updated.guest_data_hash = data_hash;
            updated.last_used_frame = self.current_frame;
            try self.ibo_cache.put(address, updated);

            self.stats.uploads += 1;
            self.stats.bytes_uploaded += buffer_size;
            return cached.ebo_id;
        }

        self.stats.cache_misses += 1;
        self.stats.uploads += 1;

        // Create new EBO
        var ebo_id: u32 = 0;
        gl.glGenBuffers(1, &ebo_id);
        gl.glBindBuffer(gl.GL_ELEMENT_ARRAY_BUFFER, ebo_id);
        gl.glBufferData(
            gl.GL_ELEMENT_ARRAY_BUFFER,
            @intCast(buffer_size),
            index_data.ptr,
            gl.GL_DYNAMIC_DRAW,
        );

        // Cache the IBO
        const cached = CachedIndexBuffer{
            .descriptor = descriptor,
            .ebo_id = ebo_id,
            .guest_data_hash = data_hash,
            .last_used_frame = self.current_frame,
        };

        // Evict if necessary
        try self.evictIfNeeded(buffer_size);

        try self.ibo_cache.put(address, cached);
        self.current_memory_usage += buffer_size;
        self.stats.bytes_uploaded += buffer_size;

        return ebo_id;
    }

    /// Update existing IBO with new data
    fn updateIndexBuffer(self: *Self, ebo_id: u32, data: []const u8) void {
        _ = self;
        gl.glBindBuffer(gl.GL_ELEMENT_ARRAY_BUFFER, ebo_id);
        gl.glBufferSubData(
            gl.GL_ELEMENT_ARRAY_BUFFER,
            0,
            @intCast(data.len),
            data.ptr,
        );
    }

    /// Bind index buffer to OpenGL context
    pub fn bindIndexBuffer(self: *Self, ebo_id: u32) void {
        _ = self;
        gl.glBindBuffer(gl.GL_ELEMENT_ARRAY_BUFFER, ebo_id);
    }

    /// Evict old IBOs if cache is too full
    fn evictIfNeeded(self: *Self, size_needed: usize) !void {
        if (self.ibo_cache.count() < self.max_ibos and
            self.current_memory_usage + size_needed < self.max_memory_bytes)
        {
            return; // No eviction needed
        }

        // Find oldest IBO to evict
        var oldest_address: ?u64 = null;
        var oldest_frame: u64 = std.math.maxInt(u64);

        var it = self.ibo_cache.iterator();
        while (it.next()) |entry| {
            if (entry.value_ptr.last_used_frame < oldest_frame) {
                oldest_frame = entry.value_ptr.last_used_frame;
                oldest_address = entry.key_ptr.*;
            }
        }

        if (oldest_address) |addr| {
            var cached = self.ibo_cache.get(addr).?;
            const size = cached.descriptor.count * cached.descriptor.format.getSize();

            cached.deinit();
            _ = self.ibo_cache.remove(addr);

            self.current_memory_usage -= size;
            self.stats.evictions += 1;
        }
    }

    /// Mark frame for LRU tracking
    pub fn advanceFrame(self: *Self) void {
        self.current_frame += 1;
    }

    /// Get statistics
    pub fn getStats(self: *const Self) IBOStats {
        return self.stats;
    }

    /// Clear all cached IBOs
    pub fn clear(self: *Self) void {
        var it = self.ibo_cache.valueIterator();
        while (it.next()) |ibo| {
            ibo.deinit();
        }
        self.ibo_cache.clearRetainingCapacity();
        self.current_memory_usage = 0;
        self.stats.total_ibos = 0;
    }
};
