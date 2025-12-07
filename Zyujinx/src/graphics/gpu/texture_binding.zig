// GPU Texture Binding Manager
// Manages texture bindings between GPU engines and texture cache
// Handles TIC/TSC pool management and texture descriptor updates

const std = @import("std");
const Allocator = std.mem.Allocator;
const TextureCache = @import("texture_cache.zig").TextureCache;
const TextureDescriptor = @import("texture_descriptor.zig").TextureDescriptor;
const TIC = @import("texture_descriptor.zig").TIC;
const TSC = @import("texture_descriptor.zig").TSC;
const TextureDescriptorParser = @import("texture_descriptor.zig").TextureDescriptorParser;

/// Texture binding state for a shader stage
pub const TextureBindingState = struct {
    tic_pool_address: u64 = 0,
    tsc_pool_address: u64 = 0,
    bound_textures: [32]?BoundTexture = [_]?BoundTexture{null} ** 32,

    pub const BoundTexture = struct {
        tic_index: u32,
        tsc_index: u32,
        host_texture_id: u32,
        generation: u64,
    };

    /// Bind texture at given slot
    pub fn bindTexture(
        self: *TextureBindingState,
        slot: u8,
        tic_index: u32,
        tsc_index: u32,
        host_id: u32,
        generation: u64,
    ) void {
        if (slot >= 32) return;
        
        self.bound_textures[slot] = BoundTexture{
            .tic_index = tic_index,
            .tsc_index = tsc_index,
            .host_texture_id = host_id,
            .generation = generation,
        };
    }

    /// Unbind texture at given slot
    pub fn unbindTexture(self: *TextureBindingState, slot: u8) void {
        if (slot >= 32) return;
        self.bound_textures[slot] = null;
    }

    /// Get bound texture at slot
    pub fn getBoundTexture(self: *const TextureBindingState, slot: u8) ?BoundTexture {
        if (slot >= 32) return null;
        return self.bound_textures[slot];
    }
};

/// Texture binding manager
pub const TextureBindingManager = struct {
    allocator: Allocator,
    texture_cache: *TextureCache,
    
    // Per-stage binding state
    vertex_bindings: TextureBindingState,
    fragment_bindings: TextureBindingState,
    geometry_bindings: TextureBindingState,
    compute_bindings: TextureBindingState,

    generation: u64,

    pub fn init(allocator: Allocator, texture_cache: *TextureCache) TextureBindingManager {
        return .{
            .allocator = allocator,
            .texture_cache = texture_cache,
            .vertex_bindings = .{},
            .fragment_bindings = .{},
            .geometry_bindings = .{},
            .compute_bindings = .{},
            .generation = 0,
        };
    }

    pub fn deinit(self: *TextureBindingManager) void {
        _ = self;
    }

    /// Set TIC pool address for stage
    pub fn setTICPoolAddress(self: *TextureBindingManager, stage: ShaderStage, address: u64) void {
        switch (stage) {
            .vertex => self.vertex_bindings.tic_pool_address = address,
            .fragment => self.fragment_bindings.tic_pool_address = address,
            .geometry => self.geometry_bindings.tic_pool_address = address,
            .compute => self.compute_bindings.tic_pool_address = address,
        }
    }

    /// Set TSC pool address for stage
    pub fn setTSCPoolAddress(self: *TextureBindingManager, stage: ShaderStage, address: u64) void {
        switch (stage) {
            .vertex => self.vertex_bindings.tsc_pool_address = address,
            .fragment => self.fragment_bindings.tsc_pool_address = address,
            .geometry => self.geometry_bindings.tsc_pool_address = address,
            .compute => self.compute_bindings.tsc_pool_address = address,
        }
    }

    /// Bind texture to shader stage
    pub fn bindTexture(
        self: *TextureBindingManager,
        stage: ShaderStage,
        slot: u8,
        tic_index: u32,
        tsc_index: u32,
        gpu_memory: []const u8,
    ) !void {
        const bindings = switch (stage) {
            .vertex => &self.vertex_bindings,
            .fragment => &self.fragment_bindings,
            .geometry => &self.geometry_bindings,
            .compute => &self.compute_bindings,
        };

        // Read TIC from GPU memory
        const tic_offset = bindings.tic_pool_address + (tic_index * @sizeOf(TIC));
        if (tic_offset >= gpu_memory.len) return error.InvalidTICAddress;

        const tic = try TextureDescriptorParser.parseTICFromMemory(gpu_memory, @intCast(tic_offset));
        const desc = TextureDescriptorParser.ticToDescriptor(tic);

        // TODO: Read texture data from guest memory and upload to cache
        // For now, just bind with placeholder
        _ = desc;

        const host_id: u32 = 0; // Placeholder
        bindings.bindTexture(slot, tic_index, tsc_index, host_id, self.generation);
        self.generation += 1;
    }

    /// Get binding state for stage
    pub fn getBindingState(self: *const TextureBindingManager, stage: ShaderStage) *const TextureBindingState {
        return switch (stage) {
            .vertex => &self.vertex_bindings,
            .fragment => &self.fragment_bindings,
            .geometry => &self.geometry_bindings,
            .compute => &self.compute_bindings,
        };
    }

    /// Flush all bindings (for debugging)
    pub fn flushAll(self: *TextureBindingManager) void {
        self.vertex_bindings = .{};
        self.fragment_bindings = .{};
        self.geometry_bindings = .{};
        self.compute_bindings = .{};
    }
};

pub const ShaderStage = enum {
    vertex,
    fragment,
    geometry,
    compute,
};

// Tests
test "Texture binding state" {
    var state = TextureBindingState{};
    
    state.bindTexture(0, 1, 2, 100, 1);
    const bound = state.getBoundTexture(0);
    
    try std.testing.expect(bound != null);
    try std.testing.expect(bound.?.tic_index == 1);
    try std.testing.expect(bound.?.tsc_index == 2);
    try std.testing.expect(bound.?.host_texture_id == 100);
    
    state.unbindTexture(0);
    try std.testing.expect(state.getBoundTexture(0) == null);
}

test "Texture binding manager - pool addresses" {
    const allocator = std.testing.allocator;
    
    var texture_cache = try TextureCache.init(allocator);
    defer texture_cache.deinit();
    
    var manager = TextureBindingManager.init(allocator, texture_cache);
    defer manager.deinit();
    
    manager.setTICPoolAddress(.fragment, 0x1000);
    manager.setTSCPoolAddress(.fragment, 0x2000);
    
    const bindings = manager.getBindingState(.fragment);
    try std.testing.expect(bindings.tic_pool_address == 0x1000);
    try std.testing.expect(bindings.tsc_pool_address == 0x2000);
}
