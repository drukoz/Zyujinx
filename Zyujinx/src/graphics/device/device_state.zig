// Graphics Device - GPU Register Abstraction
// Represents GPU device state and register access

const std = @import("std");

/// Device state interface
pub const IDeviceState = struct {
    ptr: *anyopaque,
    vtable: *const VTable,

    pub const VTable = struct {
        read: *const fn (ptr: *anyopaque, offset: i32) u32,
        write: *const fn (ptr: *anyopaque, offset: i32, data: u32) void,
    };

    pub fn read(self: IDeviceState, offset: i32) u32 {
        return self.vtable.read(self.ptr, offset);
    }

    pub fn write(self: IDeviceState, offset: i32, data: u32) void {
        self.vtable.write(self.ptr, offset, data);
    }
};

/// Read/write callback pair for GPU registers
pub const RwCallback = struct {
    read: ?*const fn () u32 = null,
    write: ?*const fn (u32) void = null,
};

/// Generic device state manager
/// Manages GPU register state with optional read/write callbacks
pub fn DeviceState(comptime TState: type) type {
    return struct {
        const Self = @This();
        const register_size: usize = @sizeOf(i32);

        state: TState,
        read_callbacks: []?*const fn () u32,
        write_callbacks: []?*const fn (u32) void,
        allocator: std.mem.Allocator,
        field_names: ?std.StringHashMap(usize),
        debug_log_callback: ?*const fn ([]const u8) void,

        pub fn init(
            allocator: std.mem.Allocator,
            callbacks: ?std.StringHashMap(RwCallback),
            debug_log_callback: ?*const fn ([]const u8) void,
        ) !Self {
            const size = (@sizeOf(TState) + register_size - 1) / register_size;

            const read_callbacks = try allocator.alloc(?*const fn () u32, size);
            @memset(read_callbacks, null);

            const write_callbacks = try allocator.alloc(?*const fn (u32) void, size);
            @memset(write_callbacks, null);

            var field_names: ?std.StringHashMap(usize) = null;
            if (debug_log_callback != null) {
                field_names = std.StringHashMap(usize).init(allocator);
            }

            var self = Self{
                .state = std.mem.zeroes(TState),
                .read_callbacks = read_callbacks,
                .write_callbacks = write_callbacks,
                .allocator = allocator,
                .field_names = field_names,
                .debug_log_callback = debug_log_callback,
            };

            // Set up callbacks based on field names
            if (callbacks) |cb_map| {
                inline for (std.meta.fields(TState)) |field| {
                    const offset = @offsetOf(TState, field.name);
                    const index = offset / register_size;

                    if (cb_map.get(field.name)) |cb| {
                        if (cb.read) |read_fn| {
                            self.read_callbacks[index] = read_fn;
                        }
                        if (cb.write) |write_fn| {
                            self.write_callbacks[index] = write_fn;
                        }
                    }

                    if (self.field_names) |*names| {
                        try names.put(field.name, offset);
                    }
                }
            }

            return self;
        }

        pub fn deinit(self: *Self) void {
            self.allocator.free(self.read_callbacks);
            self.allocator.free(self.write_callbacks);
            if (self.field_names) |*names| {
                names.deinit();
            }
        }

        pub fn read(self: *Self, offset: i32) u32 {
            const index: usize = @intCast(@divTrunc(offset, @as(i32, @intCast(register_size))));
            const size = (@sizeOf(TState) + register_size - 1) / register_size;

            if (index < size) {
                const aligned_offset: usize = index * register_size;

                if (self.read_callbacks[index]) |callback| {
                    return callback();
                } else {
                    return self.getRefUnchecked(u32, aligned_offset).*;
                }
            }

            return 0;
        }

        pub fn write(self: *Self, offset: i32, data: u32) void {
            const index: usize = @intCast(@divTrunc(offset, @as(i32, @intCast(register_size))));
            const size = (@sizeOf(TState) + register_size - 1) / register_size;

            if (index < size) {
                const aligned_offset: usize = index * register_size;

                self.debugWrite(aligned_offset, data);
                self.setIntAlignedUnchecked(index, data);

                if (self.write_callbacks[index]) |callback| {
                    callback(data);
                }
            }
        }

        pub fn writeWithRedundancyCheck(self: *Self, offset: i32, data: u32) bool {
            const index: usize = @intCast(@divTrunc(offset, @as(i32, @intCast(register_size))));
            const size = (@sizeOf(TState) + register_size - 1) / register_size;

            if (index < size) {
                const aligned_offset: usize = index * register_size;

                self.debugWrite(aligned_offset, data);
                const changed = self.setIntAlignedUncheckedChanged(index, data);

                if (self.write_callbacks[index]) |callback| {
                    callback(data);
                }

                return changed;
            }

            return false;
        }

        fn debugWrite(self: *Self, aligned_offset: usize, data: u32) void {
            if (self.debug_log_callback) |log_fn| {
                if (self.field_names) |names| {
                    var iter = names.iterator();
                    while (iter.next()) |entry| {
                        if (entry.value_ptr.* == aligned_offset) {
                            var buf: [256]u8 = undefined;
                            const msg = std.fmt.bufPrint(&buf, "{s}.{s} = 0x{X}", .{ @typeName(TState), entry.key_ptr.*, data }) catch return;
                            log_fn(msg);
                            return;
                        }
                    }
                }
            }
        }

        pub fn getRef(self: *Self, comptime T: type, offset: usize) *T {
            if (offset + @sizeOf(T) > @sizeOf(TState)) {
                @panic("DeviceState: offset out of range");
            }
            return self.getRefUnchecked(T, offset);
        }

        fn getRefUnchecked(self: *Self, comptime T: type, offset: usize) *T {
            const state_ptr: [*]u8 = @ptrCast(&self.state);
            const field_ptr: *T = @ptrCast(@alignCast(state_ptr + offset));
            return field_ptr;
        }

        fn setIntAlignedUnchecked(self: *Self, index: usize, data: u32) void {
            const state_ptr: [*]u32 = @ptrCast(@alignCast(&self.state));
            state_ptr[index] = data;
        }

        fn setIntAlignedUncheckedChanged(self: *Self, index: usize, data: u32) bool {
            const state_ptr: [*]u32 = @ptrCast(@alignCast(&self.state));
            if (state_ptr[index] == data) {
                return false;
            }
            state_ptr[index] = data;
            return true;
        }

        pub fn asInterface(self: *Self) IDeviceState {
            return IDeviceState{
                .ptr = self,
                .vtable = &.{
                    .read = readImpl,
                    .write = writeImpl,
                },
            };
        }

        fn readImpl(ptr: *anyopaque, offset: i32) i32 {
            const self: *Self = @ptrCast(@alignCast(ptr));
            return self.read(offset);
        }

        fn writeImpl(ptr: *anyopaque, offset: i32, data: i32) void {
            const self: *Self = @ptrCast(@alignCast(ptr));
            self.write(offset, data);
        }
    };
}

/// Synchronization manager interface for GPU sync primitives
pub const ISynchronizationManager = struct {
    ptr: *anyopaque,
    vtable: *const VTable,

    pub const VTable = struct {
        incrementSyncpoint: *const fn (ptr: *anyopaque, syncpoint_id: u32) void,
        waitOnSyncpoint: *const fn (ptr: *anyopaque, syncpoint_id: u32, value: u32, timeout_ns: i64) bool,
    };

    pub fn incrementSyncpoint(self: ISynchronizationManager, syncpoint_id: u32) void {
        self.vtable.incrementSyncpoint(self.ptr, syncpoint_id);
    }

    pub fn waitOnSyncpoint(self: ISynchronizationManager, syncpoint_id: u32, value: u32, timeout_ns: i64) bool {
        return self.vtable.waitOnSyncpoint(self.ptr, syncpoint_id, value, timeout_ns);
    }
};

/// Device memory manager
/// Handles GPU memory address translation and management
pub const DeviceMemoryManager = struct {
    const Self = @This();

    allocator: std.mem.Allocator,
    // Maps GPU virtual addresses to host memory
    address_map: std.AutoHashMap(u64, []u8),

    pub fn init(allocator: std.mem.Allocator) Self {
        return .{
            .allocator = allocator,
            .address_map = std.AutoHashMap(u64, []u8).init(allocator),
        };
    }

    pub fn deinit(self: *Self) void {
        var iter = self.address_map.valueIterator();
        while (iter.next()) |mem| {
            self.allocator.free(mem.*);
        }
        self.address_map.deinit();
    }

    pub fn map(self: *Self, gpu_address: u64, size: usize) ![]u8 {
        const memory = try self.allocator.alloc(u8, size);
        try self.address_map.put(gpu_address, memory);
        return memory;
    }

    pub fn unmap(self: *Self, gpu_address: u64) void {
        if (self.address_map.fetchRemove(gpu_address)) |entry| {
            self.allocator.free(entry.value);
        }
    }

    pub fn translate(self: *Self, gpu_address: u64) ?[]u8 {
        return self.address_map.get(gpu_address);
    }
};

test "DeviceState basic functionality" {
    const TestState = extern struct {
        register0: i32,
        register1: i32,
        register2: i32,
    };

    var device_state = try DeviceState(TestState).init(std.testing.allocator, null, null);
    defer device_state.deinit();

    device_state.write(0, 0x12345678);
    try std.testing.expectEqual(@as(u32, 0x12345678), device_state.read(0));

    device_state.write(4, 0xABCDEF00);
    try std.testing.expectEqual(@as(u32, 0xABCDEF00), device_state.read(4));
}
