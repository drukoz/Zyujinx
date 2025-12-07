// Kepler Compute Engine (Class 0xB1C0)
// Handles compute shader dispatch for GPU compute operations
// Used for GPGPU workloads and compute shaders

const std = @import("std");
const Allocator = std.mem.Allocator;

/// Kepler Compute class ID
pub const CLASS_ID: u16 = 0xB1C0;

/// Compute method register offsets
pub const Method = struct {
    // Shader program
    pub const SHADER_PROGRAM_ADDRESS_HIGH = 0x00;
    pub const SHADER_PROGRAM_ADDRESS_LOW = 0x01;
    pub const SHADER_ENTRY_POINT = 0x02;

    // Constant buffer binding
    pub const CONSTANT_BUFFER_ADDRESS_HIGH = 0x10;
    pub const CONSTANT_BUFFER_ADDRESS_LOW = 0x11;
    pub const CONSTANT_BUFFER_SIZE = 0x12;
    pub const CONSTANT_BUFFER_BIND = 0x13;

    // Shared memory configuration
    pub const SHARED_MEMORY_SIZE = 0x20;
    pub const LOCAL_MEMORY_SIZE = 0x21;

    // Thread group configuration
    pub const THREAD_GROUP_X = 0x30;
    pub const THREAD_GROUP_Y = 0x31;
    pub const THREAD_GROUP_Z = 0x32;

    // Thread dimensions
    pub const THREAD_BLOCK_X = 0x40;
    pub const THREAD_BLOCK_Y = 0x41;
    pub const THREAD_BLOCK_Z = 0x42;

    // Dispatch control
    pub const DISPATCH_CONTROL = 0x50;
    pub const DISPATCH_TRIGGER = 0x51; // Write to launch compute
};

/// Constant buffer binding
pub const ConstantBuffer = struct {
    address: u64 = 0,
    size: u32 = 0,
};

/// Compute dispatch parameters
pub const ComputeDispatch = struct {
    program_address: u64,
    entry_point: u32,

    // Thread configuration
    thread_groups_x: u32,
    thread_groups_y: u32,
    thread_groups_z: u32,

    threads_per_group_x: u32,
    threads_per_group_y: u32,
    threads_per_group_z: u32,

    // Memory configuration
    shared_memory_size: u32,
    local_memory_size: u32,

    // Constant buffers
    constant_buffers: [8]ConstantBuffer,

    pub fn getTotalThreads(self: ComputeDispatch) u64 {
        return @as(u64, self.thread_groups_x) * self.thread_groups_y * self.thread_groups_z *
            self.threads_per_group_x * self.threads_per_group_y * self.threads_per_group_z;
    }
};

/// Kepler Compute Engine State
pub const KeplerComputeState = struct {
    program_address: u64,
    entry_point: u32,

    thread_groups_x: u32,
    thread_groups_y: u32,
    thread_groups_z: u32,

    threads_per_group_x: u32,
    threads_per_group_y: u32,
    threads_per_group_z: u32,

    shared_memory_size: u32,
    local_memory_size: u32,

    constant_buffers: [8]ConstantBuffer,

    current_constant_buffer: u8,

    // Statistics
    dispatches_executed: u64,
    threads_executed: u64,
};

/// Kepler Compute Engine
pub const KeplerCompute = struct {
    const Self = @This();

    allocator: Allocator,
    state: KeplerComputeState,

    // Callback for executing compute shader
    execute_compute_fn: ?*const fn (dispatch: *const ComputeDispatch) anyerror!void = null,

    pub fn init(allocator: Allocator) !*Self {
        const self = try allocator.create(Self);
        self.* = .{
            .allocator = allocator,
            .state = initState(),
        };
        return self;
    }

    pub fn deinit(self: *Self) void {
        self.allocator.destroy(self);
    }

    fn initState() KeplerComputeState {
        var state: KeplerComputeState = undefined;

        state.program_address = 0;
        state.entry_point = 0;

        // Default thread configuration (1x1x1 groups, 1x1x1 threads)
        state.thread_groups_x = 1;
        state.thread_groups_y = 1;
        state.thread_groups_z = 1;
        state.threads_per_group_x = 1;
        state.threads_per_group_y = 1;
        state.threads_per_group_z = 1;

        state.shared_memory_size = 0;
        state.local_memory_size = 0;

        state.constant_buffers = [_]ConstantBuffer{.{}} ** 8;
        state.current_constant_buffer = 0;

        state.dispatches_executed = 0;
        state.threads_executed = 0;

        return state;
    }

    /// Call a method (write to register)
    pub fn callMethod(self: *Self, method: u32, argument: u32, is_last: bool) !void {
        _ = is_last;

        switch (method) {
            // Shader program
            Method.SHADER_PROGRAM_ADDRESS_HIGH => {
                self.state.program_address = (@as(u64, argument) << 32) | (self.state.program_address & 0xFFFFFFFF);
            },
            Method.SHADER_PROGRAM_ADDRESS_LOW => {
                self.state.program_address = (self.state.program_address & 0xFFFFFFFF00000000) | argument;
            },
            Method.SHADER_ENTRY_POINT => {
                self.state.entry_point = argument;
            },

            // Constant buffer
            Method.CONSTANT_BUFFER_ADDRESS_HIGH => {
                const idx = self.state.current_constant_buffer;
                self.state.constant_buffers[idx].address =
                    (@as(u64, argument) << 32) | (self.state.constant_buffers[idx].address & 0xFFFFFFFF);
            },
            Method.CONSTANT_BUFFER_ADDRESS_LOW => {
                const idx = self.state.current_constant_buffer;
                self.state.constant_buffers[idx].address =
                    (self.state.constant_buffers[idx].address & 0xFFFFFFFF00000000) | argument;
            },
            Method.CONSTANT_BUFFER_SIZE => {
                const idx = self.state.current_constant_buffer;
                self.state.constant_buffers[idx].size = argument;
            },
            Method.CONSTANT_BUFFER_BIND => {
                self.state.current_constant_buffer = @intCast(argument & 0x7);
            },

            // Memory configuration
            Method.SHARED_MEMORY_SIZE => {
                self.state.shared_memory_size = argument;
            },
            Method.LOCAL_MEMORY_SIZE => {
                self.state.local_memory_size = argument;
            },

            // Thread group dimensions
            Method.THREAD_GROUP_X => {
                self.state.thread_groups_x = argument;
            },
            Method.THREAD_GROUP_Y => {
                self.state.thread_groups_y = argument;
            },
            Method.THREAD_GROUP_Z => {
                self.state.thread_groups_z = argument;
            },

            // Thread block dimensions
            Method.THREAD_BLOCK_X => {
                self.state.threads_per_group_x = argument;
            },
            Method.THREAD_BLOCK_Y => {
                self.state.threads_per_group_y = argument;
            },
            Method.THREAD_BLOCK_Z => {
                self.state.threads_per_group_z = argument;
            },

            // Dispatch
            Method.DISPATCH_TRIGGER => {
                try self.executeDispatch();
            },

            else => {
                // Unhandled method
            },
        }
    }

    /// Execute a compute dispatch
    fn executeDispatch(self: *Self) !void {
        const dispatch = ComputeDispatch{
            .program_address = self.state.program_address,
            .entry_point = self.state.entry_point,
            .thread_groups_x = self.state.thread_groups_x,
            .thread_groups_y = self.state.thread_groups_y,
            .thread_groups_z = self.state.thread_groups_z,
            .threads_per_group_x = self.state.threads_per_group_x,
            .threads_per_group_y = self.state.threads_per_group_y,
            .threads_per_group_z = self.state.threads_per_group_z,
            .shared_memory_size = self.state.shared_memory_size,
            .local_memory_size = self.state.local_memory_size,
            .constant_buffers = self.state.constant_buffers,
        };

        // Execute via callback if available
        if (self.execute_compute_fn) |func| {
            try func(&dispatch);
        }

        self.state.dispatches_executed += 1;
        self.state.threads_executed += dispatch.getTotalThreads();
    }

    /// Get class ID
    pub fn getClassId(_: *const Self) u16 {
        return CLASS_ID;
    }

    /// Get statistics
    pub fn getStats(self: *const Self) struct {
        dispatches_executed: u64,
        threads_executed: u64,
    } {
        return .{
            .dispatches_executed = self.state.dispatches_executed,
            .threads_executed = self.state.threads_executed,
        };
    }

    /// Reset statistics
    pub fn resetStats(self: *Self) void {
        self.state.dispatches_executed = 0;
        self.state.threads_executed = 0;
    }
};

// Tests
const testing = std.testing;

test "KeplerCompute: init and deinit" {
    const allocator = testing.allocator;

    var engine = try KeplerCompute.init(allocator);
    defer engine.deinit();

    try testing.expectEqual(@as(u16, CLASS_ID), engine.getClassId());
    try testing.expectEqual(@as(u64, 0), engine.state.dispatches_executed);
}

test "KeplerCompute: thread configuration" {
    const allocator = testing.allocator;

    var engine = try KeplerCompute.init(allocator);
    defer engine.deinit();

    // Set thread group dimensions (10x10x1 groups)
    try engine.callMethod(Method.THREAD_GROUP_X, 10, false);
    try engine.callMethod(Method.THREAD_GROUP_Y, 10, false);
    try engine.callMethod(Method.THREAD_GROUP_Z, 1, false);

    try testing.expectEqual(@as(u32, 10), engine.state.thread_groups_x);
    try testing.expectEqual(@as(u32, 10), engine.state.thread_groups_y);

    // Set thread block dimensions (256 threads per group)
    try engine.callMethod(Method.THREAD_BLOCK_X, 256, false);
    try engine.callMethod(Method.THREAD_BLOCK_Y, 1, false);
    try engine.callMethod(Method.THREAD_BLOCK_Z, 1, false);

    try testing.expectEqual(@as(u32, 256), engine.state.threads_per_group_x);
}

test "KeplerCompute: compute dispatch" {
    const allocator = testing.allocator;

    var engine = try KeplerCompute.init(allocator);
    defer engine.deinit();

    // Configure dispatch
    try engine.callMethod(Method.SHADER_PROGRAM_ADDRESS_HIGH, 0x8000, false);
    try engine.callMethod(Method.SHADER_PROGRAM_ADDRESS_LOW, 0x0000, false);
    try engine.callMethod(Method.THREAD_GROUP_X, 4, false);
    try engine.callMethod(Method.THREAD_GROUP_Y, 4, false);
    try engine.callMethod(Method.THREAD_BLOCK_X, 64, false);

    // Note: Without execute callback, this will just update stats
    // Trigger dispatch
    try engine.callMethod(Method.DISPATCH_TRIGGER, 0, true);

    try testing.expectEqual(@as(u64, 1), engine.state.dispatches_executed);
    // 4*4*1 groups * 64*1*1 threads = 1024 threads
    try testing.expectEqual(@as(u64, 1024), engine.state.threads_executed);
}
