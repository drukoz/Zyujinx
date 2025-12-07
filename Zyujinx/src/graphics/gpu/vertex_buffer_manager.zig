// GPU Vertex Buffer Manager
// Manages vertex buffer uploads and caching for GPU rendering
// Tier 3 Component - Critical for vertex data management

const std = @import("std");
const Allocator = std.mem.Allocator;
const graphics = @import("../../graphics.zig");
const gl = graphics.gl;

/// Vertex buffer descriptor
pub const VertexBufferDescriptor = struct {
    guest_address: u64,
    size: u32,
    stride: u32,
    divisor: u32,
};

/// Cached vertex buffer entry
const CachedVertexBuffer = struct {
    descriptor: VertexBufferDescriptor,
    vbo_id: u32, // OpenGL VBO handle
    guest_data_hash: u64, // Hash of guest data for change detection
    last_used_frame: u64,

    pub fn deinit(self: *CachedVertexBuffer) void {
        if (self.vbo_id != 0) {
            gl.glDeleteBuffers(1, &self.vbo_id);
        }
    }
};

/// Vertex buffer manager statistics
pub const VBOStats = struct {
    total_vbos: usize,
    cache_hits: u64,
    cache_misses: u64,
    uploads: u64,
    bytes_uploaded: u64,
    evictions: u64,
};

/// Vertex Buffer Manager
pub const VertexBufferManager = struct {
    const Self = @This();

    allocator: Allocator,
    vbo_cache: std.AutoHashMap(u64, CachedVertexBuffer), // key = guest_address
    current_frame: u64,
    stats: VBOStats,

    // Cache configuration
    max_vbos: usize = 512,
    max_memory_bytes: usize = 256 * 1024 * 1024, // 256MB
    current_memory_usage: usize = 0,

    pub fn init(allocator: Allocator) !Self {
        return .{
            .allocator = allocator,
            .vbo_cache = std.AutoHashMap(u64, CachedVertexBuffer).init(allocator),
            .current_frame = 0,
            .stats = std.mem.zeroes(VBOStats),
            .current_memory_usage = 0,
        };
    }

    pub fn deinit(self: *Self) void {
        var it = self.vbo_cache.valueIterator();
        while (it.next()) |vbo| {
            vbo.deinit();
        }
        self.vbo_cache.deinit();
    }

    /// Upload vertex buffer from guest memory to GPU
    pub fn uploadVertexBuffer(
        self: *Self,
        descriptor: VertexBufferDescriptor,
        guest_memory: []const u8,
    ) !u32 {
        const address = descriptor.guest_address;

        // Validate address range
        if (address + descriptor.size > guest_memory.len) {
            return error.VertexBufferOutOfBounds;
        }

        // Get vertex data from guest memory
        const vertex_data = guest_memory[address..][0..descriptor.size];
        const data_hash = std.hash.Wyhash.hash(0, vertex_data);

        // Check if VBO is already cached
        if (self.vbo_cache.get(address)) |cached| {
            // Check if data has changed
            if (cached.guest_data_hash == data_hash and
                cached.descriptor.size == descriptor.size and
                cached.descriptor.stride == descriptor.stride)
            {
                self.stats.cache_hits += 1;
                return cached.vbo_id;
            }

            // Data changed, need to re-upload
            self.updateVertexBuffer(cached.vbo_id, vertex_data);

            // Update cache entry
            var updated = cached;
            updated.descriptor = descriptor;
            updated.guest_data_hash = data_hash;
            updated.last_used_frame = self.current_frame;
            try self.vbo_cache.put(address, updated);

            self.stats.uploads += 1;
            self.stats.bytes_uploaded += descriptor.size;
            return cached.vbo_id;
        }

        self.stats.cache_misses += 1;
        self.stats.uploads += 1;

        // Create new VBO
        var vbo_id: u32 = 0;
        gl.glGenBuffers(1, &vbo_id);
        gl.glBindBuffer(gl.GL_ARRAY_BUFFER, vbo_id);
        gl.glBufferData(
            gl.GL_ARRAY_BUFFER,
            @intCast(descriptor.size),
            vertex_data.ptr,
            gl.GL_DYNAMIC_DRAW,
        );

        // Cache the VBO
        const cached = CachedVertexBuffer{
            .descriptor = descriptor,
            .vbo_id = vbo_id,
            .guest_data_hash = data_hash,
            .last_used_frame = self.current_frame,
        };

        // Evict if necessary
        try self.evictIfNeeded(descriptor.size);

        try self.vbo_cache.put(address, cached);
        self.current_memory_usage += descriptor.size;
        self.stats.bytes_uploaded += descriptor.size;

        return vbo_id;
    }

    /// Update existing VBO with new data
    fn updateVertexBuffer(self: *Self, vbo_id: u32, data: []const u8) void {
        _ = self;
        gl.glBindBuffer(gl.GL_ARRAY_BUFFER, vbo_id);
        gl.glBufferSubData(
            gl.GL_ARRAY_BUFFER,
            0,
            @intCast(data.len),
            data.ptr,
        );
    }

    /// Bind vertex buffer to OpenGL context
    pub fn bindVertexBuffer(self: *Self, slot: u32, vbo_id: u32) void {
        _ = self;
        gl.glBindBuffer(gl.GL_ARRAY_BUFFER, vbo_id);

        // Track binding in vertex array state
        // OpenGL ES 3.0+ supports glVertexAttribBinding for separate vertex format/binding
        // For now, we bind directly and set up attributes separately
        _ = slot; // Will use with glBindVertexBuffer in OpenGL 4.3+
    }

    /// Evict old VBOs if cache is too full
    fn evictIfNeeded(self: *Self, size_needed: usize) !void {
        if (self.vbo_cache.count() < self.max_vbos and
            self.current_memory_usage + size_needed < self.max_memory_bytes)
        {
            return; // No eviction needed
        }

        // Find oldest VBO to evict
        var oldest_address: ?u64 = null;
        var oldest_frame: u64 = std.math.maxInt(u64);

        var it = self.vbo_cache.iterator();
        while (it.next()) |entry| {
            if (entry.value_ptr.last_used_frame < oldest_frame) {
                oldest_frame = entry.value_ptr.last_used_frame;
                oldest_address = entry.key_ptr.*;
            }
        }

        if (oldest_address) |addr| {
            var cached = self.vbo_cache.get(addr).?;
            const size = cached.descriptor.size;

            cached.deinit();
            _ = self.vbo_cache.remove(addr);

            self.current_memory_usage -= size;
            self.stats.evictions += 1;
        }
    }

    /// Mark frame for LRU tracking
    pub fn advanceFrame(self: *Self) void {
        self.current_frame += 1;
    }

    /// Get statistics
    pub fn getStats(self: *const Self) VBOStats {
        return self.stats;
    }

    /// Clear all cached VBOs
    pub fn clear(self: *Self) void {
        var it = self.vbo_cache.valueIterator();
        while (it.next()) |vbo| {
            vbo.deinit();
        }
        self.vbo_cache.clearRetainingCapacity();
        self.current_memory_usage = 0;
        self.stats.total_vbos = 0;
    }
};
