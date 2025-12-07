const std = @import("std");
const types = @import("types.zig");

pub const DescriptorSet = struct {
    set_number: u32,
    bindings: std.ArrayList(Binding),

    pub const Binding = struct {
        binding: u32,
        descriptor_type: DescriptorType,
        count: u32,
        stage_flags: StageFlags,
    };

    pub const DescriptorType = enum {
        uniform_buffer,
        storage_buffer,
        combined_image_sampler,
        storage_image,
        sampled_image,
        sampler,
    };

    pub const StageFlags = packed struct {
        vertex: bool = false,
        tessellation_control: bool = false,
        tessellation_evaluation: bool = false,
        geometry: bool = false,
        fragment: bool = false,
        compute: bool = false,

        pub fn fromShaderStage(stage: types.ShaderStage) StageFlags {
            return switch (stage) {
                .vertex => .{ .vertex = true },
                .tessellation_control => .{ .tessellation_control = true },
                .tessellation_evaluation => .{ .tessellation_evaluation = true },
                .geometry => .{ .geometry = true },
                .fragment => .{ .fragment = true },
                .compute => .{ .compute = true },
            };
        }

        pub fn all() StageFlags {
            return .{
                .vertex = true,
                .tessellation_control = true,
                .tessellation_evaluation = true,
                .geometry = true,
                .fragment = true,
                .compute = true,
            };
        }
    };

    pub fn init(allocator: std.mem.Allocator, set: u32) DescriptorSet {
        return .{
            .set_number = set,
            .bindings = std.ArrayList(Binding).init(allocator),
        };
    }

    pub fn deinit(self: *DescriptorSet) void {
        self.bindings.deinit();
    }

    pub fn addBinding(self: *DescriptorSet, binding: Binding) !void {
        try self.bindings.append(binding);
    }
};

pub const UniformBuffer = struct {
    binding: u32,
    size: usize,
    data: []u8,
    dirty: bool,

    pub fn init(allocator: std.mem.Allocator, bind: u32, buffer_size: usize) !UniformBuffer {
        return .{
            .binding = bind,
            .size = buffer_size,
            .data = try allocator.alloc(u8, buffer_size),
            .dirty = true,
        };
    }

    pub fn deinit(self: *UniformBuffer, allocator: std.mem.Allocator) void {
        allocator.free(self.data);
    }

    pub fn write(self: *UniformBuffer, offset: usize, data: []const u8) !void {
        if (offset + data.len > self.size) return error.BufferOverflow;
        @memcpy(self.data[offset .. offset + data.len], data);
        self.dirty = true;
    }

    pub fn writeValue(self: *UniformBuffer, offset: usize, comptime T: type, value: T) !void {
        if (offset + @sizeOf(T) > self.size) return error.BufferOverflow;
        const bytes = std.mem.asBytes(&value);
        @memcpy(self.data[offset .. offset + @sizeOf(T)], bytes);
        self.dirty = true;
    }

    pub fn markClean(self: *UniformBuffer) void {
        self.dirty = false;
    }
};

pub const StorageBuffer = struct {
    binding: u32,
    size: usize,
    data: []u8,
    read_only: bool,
    dirty: bool,

    pub fn init(allocator: std.mem.Allocator, bind: u32, buffer_size: usize, readonly: bool) !StorageBuffer {
        return .{
            .binding = bind,
            .size = buffer_size,
            .data = try allocator.alloc(u8, buffer_size),
            .read_only = readonly,
            .dirty = true,
        };
    }

    pub fn deinit(self: *StorageBuffer, allocator: std.mem.Allocator) void {
        allocator.free(self.data);
    }

    pub fn write(self: *StorageBuffer, offset: usize, data: []const u8) !void {
        if (self.read_only) return error.ReadOnlyBuffer;
        if (offset + data.len > self.size) return error.BufferOverflow;
        @memcpy(self.data[offset .. offset + data.len], data);
        self.dirty = true;
    }

    pub fn read(self: *const StorageBuffer, offset: usize, len: usize) ![]const u8 {
        if (offset + len > self.size) return error.BufferOverflow;
        return self.data[offset .. offset + len];
    }

    pub fn markClean(self: *StorageBuffer) void {
        self.dirty = false;
    }
};

pub const BufferManager = struct {
    allocator: std.mem.Allocator,
    uniform_buffers: std.AutoHashMap(u32, UniformBuffer),
    storage_buffers: std.AutoHashMap(u32, StorageBuffer),
    descriptor_sets: std.ArrayList(DescriptorSet),

    pub fn init(allocator: std.mem.Allocator) BufferManager {
        return .{
            .allocator = allocator,
            .uniform_buffers = std.AutoHashMap(u32, UniformBuffer).init(allocator),
            .storage_buffers = std.AutoHashMap(u32, StorageBuffer).init(allocator),
            .descriptor_sets = std.ArrayList(DescriptorSet).init(allocator),
        };
    }

    pub fn deinit(self: *BufferManager) void {
        var ub_it = self.uniform_buffers.valueIterator();
        while (ub_it.next()) |ub| {
            var mutable = ub.*;
            mutable.deinit(self.allocator);
        }
        self.uniform_buffers.deinit();

        var sb_it = self.storage_buffers.valueIterator();
        while (sb_it.next()) |sb| {
            var mutable = sb.*;
            mutable.deinit(self.allocator);
        }
        self.storage_buffers.deinit();

        for (self.descriptor_sets.items) |*ds| {
            ds.deinit();
        }
        self.descriptor_sets.deinit();
    }

    pub fn createUniformBuffer(self: *BufferManager, binding: u32, size: usize) !void {
        const ub = try UniformBuffer.init(self.allocator, binding, size);
        try self.uniform_buffers.put(binding, ub);
    }

    pub fn createStorageBuffer(self: *BufferManager, binding: u32, size: usize, read_only: bool) !void {
        const sb = try StorageBuffer.init(self.allocator, binding, size, read_only);
        try self.storage_buffers.put(binding, sb);
    }

    pub fn getUniformBuffer(self: *BufferManager, binding: u32) ?*UniformBuffer {
        return self.uniform_buffers.getPtr(binding);
    }

    pub fn getStorageBuffer(self: *BufferManager, binding: u32) ?*StorageBuffer {
        return self.storage_buffers.getPtr(binding);
    }

    pub fn addDescriptorSet(self: *BufferManager, set: DescriptorSet) !void {
        try self.descriptor_sets.append(set);
    }

    pub fn updateUniformBuffer(self: *BufferManager, binding: u32, offset: usize, data: []const u8) !void {
        if (self.uniform_buffers.getPtr(binding)) |ub| {
            try ub.write(offset, data);
        } else {
            return error.BufferNotFound;
        }
    }

    pub fn updateStorageBuffer(self: *BufferManager, binding: u32, offset: usize, data: []const u8) !void {
        if (self.storage_buffers.getPtr(binding)) |sb| {
            try sb.write(offset, data);
        } else {
            return error.BufferNotFound;
        }
    }

    pub fn getDirtyUniformBuffers(self: *BufferManager, allocator: std.mem.Allocator) ![]u32 {
        var dirty = std.ArrayList(u32).init(allocator);
        var it = self.uniform_buffers.iterator();
        while (it.next()) |entry| {
            if (entry.value_ptr.dirty) {
                try dirty.append(entry.key_ptr.*);
            }
        }
        return dirty.toOwnedSlice();
    }

    pub fn getDirtyStorageBuffers(self: *BufferManager, allocator: std.mem.Allocator) ![]u32 {
        var dirty = std.ArrayList(u32).init(allocator);
        var it = self.storage_buffers.iterator();
        while (it.next()) |entry| {
            if (entry.value_ptr.dirty) {
                try dirty.append(entry.key_ptr.*);
            }
        }
        return dirty.toOwnedSlice();
    }
};
