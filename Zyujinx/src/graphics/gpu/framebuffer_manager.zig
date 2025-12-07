// Framebuffer and Render Target Manager
// Manages color buffers, depth/stencil attachments for Maxwell GPU
// Tier 2 Component - Critical for rendering output

const std = @import("std");
const Allocator = std.mem.Allocator;

// Import texture format types
pub const PixelFormat = enum(u32) {
    R8_UNORM = 0x00,
    R8G8_UNORM = 0x01,
    R8G8B8A8_UNORM = 0x02,
    R8G8B8X8_UNORM = 0x03,
    B8G8R8A8_UNORM = 0x04,
    B8G8R8X8_UNORM = 0x05,
    R16G16B16A16_FLOAT = 0x10,
    R32G32B32A32_FLOAT = 0x11,
    BC1 = 0x20,
    BC2 = 0x21,
    BC3 = 0x22,
    BC4 = 0x23,
    BC5 = 0x24,
    BC6H = 0x25,
    BC7 = 0x26,
    ASTC_4x4 = 0x30,
    ASTC_5x5 = 0x31,
    ASTC_6x6 = 0x32,
    ASTC_8x8 = 0x33,
    ASTC_10x10 = 0x34,
    ASTC_12x12 = 0x35,
};

// Alias for compatibility
pub const RGBA8_UNORM = PixelFormat.R8G8B8A8_UNORM;

/// Render target descriptor
pub const RenderTargetDescriptor = struct {
    address: u64,
    width: u32,
    height: u32,
    format: PixelFormat,
    is_block_linear: bool,
    gob_blocks_in_y: u32,
    layer_stride: u32, // For layered rendering
    array_mode: ArrayMode,
};

/// Array rendering mode
pub const ArrayMode = enum(u8) {
    None = 0,
    FirstLayer = 1,
    AllLayers = 2,
};

/// Depth/stencil descriptor
pub const DepthStencilDescriptor = struct {
    address: u64,
    width: u32,
    height: u32,
    format: DepthStencilFormat,
    is_block_linear: bool,
    gob_blocks_in_y: u32,
};

/// Depth/stencil formats
pub const DepthStencilFormat = enum(u8) {
    D16_UNORM = 0,
    D24_UNORM_S8_UINT = 1,
    D32_FLOAT = 2,
    D32_FLOAT_S8_UINT = 3,
    S8_UINT = 4,
};

/// Framebuffer configuration (Maxwell GPU has 8 color targets)
pub const FramebufferConfig = struct {
    color_targets: [8]?RenderTargetDescriptor = [_]?RenderTargetDescriptor{null} ** 8,
    depth_stencil: ?DepthStencilDescriptor = null,
    width: u32,
    height: u32,
    samples: u32 = 1, // MSAA sample count
};

/// Cached framebuffer
const CachedFramebuffer = struct {
    config: FramebufferConfig,
    host_fbo_id: u32, // OpenGL FBO or Vulkan framebuffer
    generation: u64,
    last_used_frame: u64,

    pub fn matches(self: *const CachedFramebuffer, other: *const FramebufferConfig) bool {
        if (self.config.width != other.width or
            self.config.height != other.height or
            self.config.samples != other.samples)
        {
            return false;
        }

        // Check color targets
        for (self.config.color_targets, other.color_targets) |a, b| {
            if ((a == null) != (b == null)) return false;
            if (a) |desc_a| {
                const desc_b = b.?;
                if (desc_a.address != desc_b.address or
                    desc_a.format != desc_b.format)
                {
                    return false;
                }
            }
        }

        // Check depth/stencil
        if ((self.config.depth_stencil == null) != (other.depth_stencil == null)) {
            return false;
        }
        if (self.config.depth_stencil) |ds_a| {
            const ds_b = other.depth_stencil.?;
            if (ds_a.address != ds_b.address or ds_a.format != ds_b.format) {
                return false;
            }
        }

        return true;
    }
};

/// Framebuffer manager
pub const FramebufferManager = struct {
    const Self = @This();

    allocator: Allocator,
    framebuffers: std.ArrayList(CachedFramebuffer),
    current_config: FramebufferConfig,
    current_fbo: ?u32 = null,
    generation: u64 = 0,
    current_frame: u64 = 0,

    // Statistics
    cache_hits: u64 = 0,
    cache_misses: u64 = 0,
    fbo_creates: u64 = 0,

    pub fn init(allocator: Allocator) !Self {
        return .{
            .allocator = allocator,
            .framebuffers = std.ArrayList(CachedFramebuffer).init(allocator),
            .current_config = .{
                .width = 0,
                .height = 0,
            },
        };
    }

    pub fn deinit(self: *Self) void {
        self.framebuffers.deinit();
    }

    /// Set color render target
    pub fn setColorTarget(self: *Self, index: u3, descriptor: ?RenderTargetDescriptor) void {
        self.current_config.color_targets[index] = descriptor;
        self.current_fbo = null; // Invalidate current FBO
    }

    /// Set depth/stencil target
    pub fn setDepthStencil(self: *Self, descriptor: ?DepthStencilDescriptor) void {
        self.current_config.depth_stencil = descriptor;
        self.current_fbo = null; // Invalidate current FBO
    }

    /// Set framebuffer dimensions
    pub fn setDimensions(self: *Self, width: u32, height: u32) void {
        self.current_config.width = width;
        self.current_config.height = height;
        self.current_fbo = null;
    }

    /// Set MSAA sample count
    pub fn setSampleCount(self: *Self, samples: u32) void {
        self.current_config.samples = samples;
        self.current_fbo = null;
    }

    /// Get or create framebuffer for current configuration
    pub fn getFramebuffer(
        self: *Self,
        create_fbo_fn: *const fn (config: *const FramebufferConfig) u32,
    ) !u32 {
        // Check if current FBO is still valid
        if (self.current_fbo) |fbo| {
            return fbo;
        }

        // Search cache
        for (self.framebuffers.items) |*cached| {
            if (cached.matches(&self.current_config)) {
                self.cache_hits += 1;
                cached.last_used_frame = self.current_frame;
                self.current_fbo = cached.host_fbo_id;
                return cached.host_fbo_id;
            }
        }

        // Cache miss - create new framebuffer
        self.cache_misses += 1;
        self.fbo_creates += 1;

        const fbo_id = create_fbo_fn(&self.current_config);

        try self.framebuffers.append(.{
            .config = self.current_config,
            .host_fbo_id = fbo_id,
            .generation = self.generation,
            .last_used_frame = self.current_frame,
        });

        self.generation += 1;
        self.current_fbo = fbo_id;
        return fbo_id;
    }

    /// Bind framebuffer for rendering
    pub fn bind(
        self: *Self,
        create_fbo_fn: *const fn (config: *const FramebufferConfig) u32,
        bind_fbo_fn: *const fn (fbo_id: u32) void,
    ) !void {
        const fbo = try self.getFramebuffer(create_fbo_fn);
        bind_fbo_fn(fbo);
    }

    /// Clear color target
    pub fn clearColor(
        self: *Self,
        index: u3,
        color: [4]f32,
        clear_fn: *const fn (target_index: u3, color: [4]f32) void,
    ) void {
        if (self.current_config.color_targets[index] != null) {
            clear_fn(index, color);
        }
    }

    /// Clear depth/stencil
    pub fn clearDepthStencil(
        self: *Self,
        depth: f32,
        stencil: u8,
        clear_fn: *const fn (depth: f32, stencil: u8) void,
    ) void {
        if (self.current_config.depth_stencil != null) {
            clear_fn(depth, stencil);
        }
    }

    /// Resolve MSAA to single sample
    pub fn resolve(
        self: *Self,
        src_index: u3,
        dst_address: u64,
        resolve_fn: *const fn (src_fbo: u32, src_index: u3, dst_address: u64) void,
    ) !void {
        if (self.current_config.samples <= 1) return; // No MSAA

        const fbo = self.current_fbo orelse return error.NoFramebuffer;
        resolve_fn(fbo, src_index, dst_address);
    }

    /// Blit between render targets
    pub fn blit(
        self: *Self,
        src_fbo: u32,
        dst_fbo: u32,
        src_x0: u32,
        src_y0: u32,
        src_x1: u32,
        src_y1: u32,
        dst_x0: u32,
        dst_y0: u32,
        dst_x1: u32,
        dst_y1: u32,
        filter_linear: bool,
        blit_fn: *const fn (
            src_fbo: u32,
            dst_fbo: u32,
            src_x0: u32,
            src_y0: u32,
            src_x1: u32,
            src_y1: u32,
            dst_x0: u32,
            dst_y0: u32,
            dst_x1: u32,
            dst_y1: u32,
            filter_linear: bool,
        ) void,
    ) void {
        _ = self;
        blit_fn(src_fbo, dst_fbo, src_x0, src_y0, src_x1, src_y1, dst_x0, dst_y0, dst_x1, dst_y1, filter_linear);
    }

    /// Get enabled color target mask
    pub fn getColorMask(self: *const Self) u8 {
        var mask: u8 = 0;
        for (self.current_config.color_targets, 0..) |target, i| {
            if (target != null) {
                mask |= @as(u8, 1) << @intCast(i);
            }
        }
        return mask;
    }

    /// Check if depth testing is enabled
    pub fn hasDepthStencil(self: *const Self) bool {
        return self.current_config.depth_stencil != null;
    }

    /// Get current viewport dimensions
    pub fn getViewport(self: *const Self) struct { width: u32, height: u32 } {
        return .{
            .width = self.current_config.width,
            .height = self.current_config.height,
        };
    }

    /// Invalidate specific framebuffer
    pub fn invalidate(self: *Self, address: u64) void {
        var i: usize = 0;
        while (i < self.framebuffers.items.len) {
            const cached = &self.framebuffers.items[i];
            var should_remove = false;

            // Check if any target matches address
            for (cached.config.color_targets) |target| {
                if (target) |desc| {
                    if (desc.address == address) {
                        should_remove = true;
                        break;
                    }
                }
            }

            if (cached.config.depth_stencil) |ds| {
                if (ds.address == address) {
                    should_remove = true;
                }
            }

            if (should_remove) {
                _ = self.framebuffers.swapRemove(i);
            } else {
                i += 1;
            }
        }

        // Invalidate current if it uses this address
        for (self.current_config.color_targets) |target| {
            if (target) |desc| {
                if (desc.address == address) {
                    self.current_fbo = null;
                    break;
                }
            }
        }
        if (self.current_config.depth_stencil) |ds| {
            if (ds.address == address) {
                self.current_fbo = null;
            }
        }
    }

    /// Mark frame boundary for LRU
    pub fn nextFrame(self: *Self) void {
        self.current_frame += 1;
    }

    /// Evict old framebuffers
    pub fn evictOld(self: *Self, max_age_frames: u64) void {
        var i: usize = 0;
        while (i < self.framebuffers.items.len) {
            const cached = &self.framebuffers.items[i];
            if (self.current_frame - cached.last_used_frame > max_age_frames) {
                _ = self.framebuffers.swapRemove(i);
            } else {
                i += 1;
            }
        }
    }

    /// Get statistics
    pub fn getStats(self: *const Self) struct {
        cache_hits: u64,
        cache_misses: u64,
        fbo_creates: u64,
        cached_count: usize,
    } {
        return .{
            .cache_hits = self.cache_hits,
            .cache_misses = self.cache_misses,
            .fbo_creates = self.fbo_creates,
            .cached_count = self.framebuffers.items.len,
        };
    }

    /// Clear all cached framebuffers
    pub fn clear(self: *Self) void {
        self.framebuffers.clearRetainingCapacity();
        self.current_fbo = null;
        self.generation = 0;
    }
};

// Tests
const testing = std.testing;

test "FramebufferManager: basic setup and caching" {
    const allocator = testing.allocator;

    var manager = try FramebufferManager.init(allocator);
    defer manager.deinit();

    // Set up a simple framebuffer
    manager.setDimensions(1280, 720);
    manager.setColorTarget(0, .{
        .address = 0x80000000,
        .width = 1280,
        .height = 720,
        .format = .R8G8B8A8_UNORM,
        .is_block_linear = true,
        .gob_blocks_in_y = 2,
        .layer_stride = 0,
        .array_mode = .None,
    });

    const MockFBO = struct {
        var next_id: u32 = 1;
        fn create(_: *const FramebufferConfig) u32 {
            defer next_id += 1;
            return next_id;
        }
    };

    const fbo1 = try manager.getFramebuffer(MockFBO.create);
    try testing.expectEqual(@as(u32, 1), fbo1);
    try testing.expectEqual(@as(u64, 1), manager.fbo_creates);

    // Invalidate current to force cache lookup
    manager.current_fbo = null;

    // Same config should hit cache
    const fbo2 = try manager.getFramebuffer(MockFBO.create);
    try testing.expectEqual(fbo1, fbo2);
    try testing.expectEqual(@as(u64, 1), manager.cache_hits);
    try testing.expectEqual(@as(u64, 1), manager.fbo_creates);
}

test "FramebufferManager: color mask calculation" {
    const allocator = testing.allocator;

    var manager = try FramebufferManager.init(allocator);
    defer manager.deinit();

    // Enable RT0 and RT2
    manager.setColorTarget(0, .{
        .address = 0x80000000,
        .width = 1280,
        .height = 720,
        .format = .R8G8B8A8_UNORM,
        .is_block_linear = false,
        .gob_blocks_in_y = 0,
        .layer_stride = 0,
        .array_mode = .None,
    });

    manager.setColorTarget(2, .{
        .address = 0x80100000,
        .width = 1280,
        .height = 720,
        .format = .R8G8B8A8_UNORM,
        .is_block_linear = false,
        .gob_blocks_in_y = 0,
        .layer_stride = 0,
        .array_mode = .None,
    });

    const mask = manager.getColorMask();
    try testing.expectEqual(@as(u8, 0b00000101), mask); // Bits 0 and 2 set
}
