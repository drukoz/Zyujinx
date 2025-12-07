// GPU General Purpose FIFO Command Processor
// Processes command buffers and dispatches to appropriate engines
// Based on Ryujinx.Graphics.Gpu.Engine.GPFifo.GPFifoProcessor

const std = @import("std");
const Allocator = std.mem.Allocator;

/// Compressed method format (GPFIFO command word)
pub const CompressedMethod = packed struct(u32) {
    /// Method address (register offset / 4)
    method_address: u13,

    /// Subchannel (0-7)
    method_subchannel: u3,

    /// Secondary operation or immediate data
    sec_op_or_immd: u13,

    /// Method count
    method_count: u3,

    pub fn getSecOp(self: CompressedMethod) SecOp {
        return @enumFromInt((self.sec_op_or_immd >> 11) & 0x3);
    }

    pub fn getImmdData(self: CompressedMethod) u13 {
        return self.sec_op_or_immd;
    }
};

/// Secondary operation type
pub const SecOp = enum(u2) {
    IncMethod = 0, // Increment method after each argument
    NonIncMethod = 1, // Don't increment method
    OneInc = 2, // Increment once then stop
    ImmdDataMethod = 3, // Immediate data in compressed method
};

/// Engine class IDs
pub const ClassId = enum(u16) {
    GPFifo = 0xB06F,
    Twod = 0x902D,
    Threed = 0xB197,
    Compute = 0xB1C0,
    InlineToMemory = 0xA140,
    Dma = 0xB0B5,
};

/// DMA state for method submission
const DmaState = struct {
    method: u32,
    subchannel: u3,
    method_count: u32,
    non_incrementing: bool,
    increment_once: bool,
};

/// GPU FIFO Processor
pub const GPFifoProcessor = struct {
    const Self = @This();

    allocator: Allocator,
    channel: *GpuChannel,
    state: DmaState,

    // Engine instances
    threed_class: *ThreedClass,
    compute_class: *ComputeClass,
    i2m_class: *InlineToMemoryClass,
    twod_class: *TwodClass,
    dma_class: *DmaClass,
    fifo_class: *GPFifoClass,

    // Special method offsets
    const LOAD_INLINE_DATA_METHOD_OFFSET = 0x6D;
    const UNIFORM_BUFFER_UPDATE_DATA_METHOD_OFFSET = 0x8E4;
    const MACROS_COUNT = 0x80;
    const MACRO_INDEX_MASK = MACROS_COUNT - 1;

    pub fn init(allocator: Allocator, context: *GpuContext, channel: *GpuChannel) !*Self {
        var self = try allocator.create(Self);
        errdefer allocator.destroy(self);

        self.allocator = allocator;
        self.channel = channel;
        self.state = .{
            .method = 0,
            .subchannel = 0,
            .method_count = 0,
            .non_incrementing = false,
            .increment_once = false,
        };

        // Initialize engines (order matters due to dependencies)
        self.fifo_class = try GPFifoClass.init(allocator, context, self);
        errdefer self.fifo_class.deinit();

        self.threed_class = try ThreedClass.init(allocator, context, channel, self.fifo_class);
        errdefer self.threed_class.deinit();

        self.compute_class = try ComputeClass.init(allocator, context, channel, self.threed_class);
        errdefer self.compute_class.deinit();

        self.i2m_class = try InlineToMemoryClass.init(allocator, context, channel);
        errdefer self.i2m_class.deinit();

        self.twod_class = try TwodClass.init(allocator, channel);
        errdefer self.twod_class.deinit();

        self.dma_class = try DmaClass.init(allocator, context, channel, self.threed_class);
        errdefer self.dma_class.deinit();

        return self;
    }

    pub fn deinit(self: *Self) void {
        self.dma_class.deinit();
        self.twod_class.deinit();
        self.i2m_class.deinit();
        self.compute_class.deinit();
        self.threed_class.deinit();
        self.fifo_class.deinit();
        self.allocator.destroy(self);
    }

    /// Process a command buffer
    pub fn process(self: *Self, base_gpu_va: u64, command_buffer: []const u32) !void {
        // Safety check for empty command buffers
        if (command_buffer.len == 0) {
            return;
        }

        var index: usize = 0;

        while (index < command_buffer.len) {
            const command = command_buffer[index];
            const gpu_va = base_gpu_va + index * 4;

            if (self.state.method_count != 0) {
                // Try fast path for inline data updates
                if (self.tryFastI2mBufferUpdate(command_buffer, &index)) {
                    index += 1;
                    continue;
                }

                // Send the argument
                try self.send(
                    gpu_va,
                    self.state.method,
                    command,
                    self.state.subchannel,
                    self.state.method_count <= 1,
                );

                // Update method address
                if (!self.state.non_incrementing) {
                    self.state.method += 1;
                }

                if (self.state.increment_once) {
                    self.state.non_incrementing = true;
                }

                self.state.method_count -= 1;
            } else {
                // Parse compressed method
                const meth: CompressedMethod = @bitCast(command);

                // Try fast path for uniform buffer updates
                if (self.tryFastUniformBufferUpdate(meth, command_buffer, index)) {
                    index += meth.method_count + 1;
                    continue;
                }

                const sec_op = meth.getSecOp();
                switch (sec_op) {
                    .IncMethod, .NonIncMethod, .OneInc => {
                        self.state.method = meth.method_address;
                        self.state.subchannel = meth.method_subchannel;
                        self.state.method_count = meth.method_count;
                        self.state.increment_once = (sec_op == .OneInc);
                        self.state.non_incrementing = (sec_op == .NonIncMethod);
                    },
                    .ImmdDataMethod => {
                        try self.send(
                            gpu_va,
                            meth.method_address,
                            meth.getImmdData(),
                            meth.method_subchannel,
                            true,
                        );
                    },
                }
            }

            index += 1;
        }

        // Flush any pending uniform buffer updates
        try self.threed_class.flushUboDirty();
    }

    /// Fast path for inline-to-memory data updates
    fn tryFastI2mBufferUpdate(self: *Self, command_buffer: []const u32, index: *usize) bool {
        if (self.state.method == LOAD_INLINE_DATA_METHOD_OFFSET and
            self.state.non_incrementing and
            self.state.subchannel <= 2)
        {
            const available_count = command_buffer.len - index.*;
            const consume_count = @min(self.state.method_count, available_count);
            const data = command_buffer[index.*..][0..consume_count];

            switch (self.state.subchannel) {
                0 => self.threed_class.loadInlineData(data) catch return false,
                1 => self.compute_class.loadInlineData(data) catch return false,
                2 => self.i2m_class.loadInlineData(data) catch return false,
                else => return false,
            }

            index.* += consume_count - 1;
            self.state.method_count -= consume_count;
            return true;
        }
        return false;
    }

    /// Fast path for uniform buffer updates
    fn tryFastUniformBufferUpdate(
        self: *Self,
        meth: CompressedMethod,
        command_buffer: []const u32,
        offset: usize,
    ) bool {
        const available_count = command_buffer.len - offset;

        if (meth.method_address == UNIFORM_BUFFER_UPDATE_DATA_METHOD_OFFSET and
            meth.method_count < available_count and
            meth.getSecOp() == .NonIncMethod)
        {
            const data = command_buffer[offset + 1 ..][0..meth.method_count];
            self.threed_class.constantBufferUpdate(data) catch return false;
            return true;
        }
        return false;
    }

    /// Send a method call to the appropriate engine
    fn send(
        self: *Self,
        gpu_va: u64,
        offset: u32,
        argument: u32,
        subchannel: u3,
        is_last_call: bool,
    ) !void {
        if (offset < 0x60) {
            // GPFIFO class methods
            try self.fifo_class.write(offset * 4, argument);
        } else if (offset < 0xE00) {
            // Regular engine methods
            const byte_offset = offset * 4;
            switch (subchannel) {
                0 => try self.threed_class.write(byte_offset, argument),
                1 => try self.compute_class.write(byte_offset, argument),
                2 => try self.i2m_class.write(byte_offset, argument),
                3 => try self.twod_class.write(byte_offset, argument),
                4 => try self.dma_class.write(byte_offset, argument),
                else => {}, // Ignore invalid subchannels
            }
        } else {
            // Macro methods (0xE00 and above)
            const macro_index = (offset >> 1) & MACRO_INDEX_MASK;

            if ((offset & 1) != 0) {
                // Odd offset: push macro argument
                try self.fifo_class.mmePushArgument(macro_index, gpu_va, argument);
            } else {
                // Even offset: start macro
                try self.fifo_class.mmeStart(macro_index, argument);
            }

            if (is_last_call) {
                // Execute the macro
                const state = switch (subchannel) {
                    0 => self.threed_class.asDeviceState(),
                    3 => self.twod_class.asDeviceState(),
                    else => null,
                };

                if (state) |s| {
                    try self.fifo_class.callMme(macro_index, s);
                    try self.threed_class.performDeferredDraws();
                }
            }
        }
    }

    /// Write directly to an engine by class ID
    pub fn writeByClass(self: *Self, class_id: ClassId, offset: u32, value: u32) !void {
        switch (class_id) {
            .Threed => try self.threed_class.write(offset, value),
            .Compute => try self.compute_class.write(offset, value),
            .InlineToMemory => try self.i2m_class.write(offset, value),
            .Twod => try self.twod_class.write(offset, value),
            .Dma => try self.dma_class.write(offset, value),
            .GPFifo => try self.fifo_class.write(offset, value),
        }
    }

    /// Force all GPU state dirty for rebinding
    pub fn forceAllDirty(self: *Self) !void {
        try self.threed_class.forceStateDirty();
        try self.channel.buffer_manager.rebind();
        try self.channel.texture_manager.rebind();
    }
};

// Placeholder types for engines and GPU components
pub const GpuContext = struct {
    // GPU context placeholder
};

pub const GpuChannel = struct {
    buffer_manager: *BufferManager,
    texture_manager: *TextureManager,

    pub const BufferManager = struct {
        pub fn rebind(self: *BufferManager) !void {
            _ = self;
        }
    };

    pub const TextureManager = struct {
        pub fn rebind(self: *TextureManager) !void {
            _ = self;
        }
    };
};

pub const ThreedClass = struct {
    pub fn init(allocator: Allocator, context: *GpuContext, channel: *GpuChannel, fifo: *GPFifoClass) !*ThreedClass {
        _ = context;
        _ = channel;
        _ = fifo;
        return allocator.create(ThreedClass);
    }
    pub fn deinit(self: *ThreedClass) void {
        _ = self;
    }
    pub fn write(self: *ThreedClass, offset: u32, value: u32) !void {
        _ = self;
        _ = offset;
        _ = value;
    }
    pub fn loadInlineData(self: *ThreedClass, data: []const u32) !void {
        _ = self;
        _ = data;
    }
    pub fn constantBufferUpdate(self: *ThreedClass, data: []const u32) !void {
        _ = self;
        _ = data;
    }
    pub fn flushUboDirty(self: *ThreedClass) !void {
        _ = self;
    }
    pub fn forceStateDirty(self: *ThreedClass) !void {
        _ = self;
    }
    pub fn performDeferredDraws(self: *ThreedClass) !void {
        _ = self;
    }
    pub fn asDeviceState(self: *ThreedClass) *anyopaque {
        return self;
    }
};

pub const ComputeClass = struct {
    pub fn init(allocator: Allocator, context: *GpuContext, channel: *GpuChannel, threed: *ThreedClass) !*ComputeClass {
        _ = context;
        _ = channel;
        _ = threed;
        return allocator.create(ComputeClass);
    }
    pub fn deinit(self: *ComputeClass) void {
        _ = self;
    }
    pub fn write(self: *ComputeClass, offset: u32, value: u32) !void {
        _ = self;
        _ = offset;
        _ = value;
    }
    pub fn loadInlineData(self: *ComputeClass, data: []const u32) !void {
        _ = self;
        _ = data;
    }
};

pub const InlineToMemoryClass = struct {
    pub fn init(allocator: Allocator, context: *GpuContext, channel: *GpuChannel) !*InlineToMemoryClass {
        _ = context;
        _ = channel;
        return allocator.create(InlineToMemoryClass);
    }
    pub fn deinit(self: *InlineToMemoryClass) void {
        _ = self;
    }
    pub fn write(self: *InlineToMemoryClass, offset: u32, value: u32) !void {
        _ = self;
        _ = offset;
        _ = value;
    }
    pub fn loadInlineData(self: *InlineToMemoryClass, data: []const u32) !void {
        _ = self;
        _ = data;
    }
};

pub const TwodClass = struct {
    pub fn init(allocator: Allocator, channel: *GpuChannel) !*TwodClass {
        _ = channel;
        return allocator.create(TwodClass);
    }
    pub fn deinit(self: *TwodClass) void {
        _ = self;
    }
    pub fn write(self: *TwodClass, offset: u32, value: u32) !void {
        _ = self;
        _ = offset;
        _ = value;
    }
    pub fn asDeviceState(self: *TwodClass) *anyopaque {
        return self;
    }
};

pub const DmaClass = struct {
    pub fn init(allocator: Allocator, context: *GpuContext, channel: *GpuChannel, threed: *ThreedClass) !*DmaClass {
        _ = context;
        _ = channel;
        _ = threed;
        return allocator.create(DmaClass);
    }
    pub fn deinit(self: *DmaClass) void {
        _ = self;
    }
    pub fn write(self: *DmaClass, offset: u32, value: u32) !void {
        _ = self;
        _ = offset;
        _ = value;
    }
};

pub const GPFifoClass = struct {
    pub fn init(allocator: Allocator, context: *GpuContext, processor: *GPFifoProcessor) !*GPFifoClass {
        _ = context;
        _ = processor;
        return allocator.create(GPFifoClass);
    }
    pub fn deinit(self: *GPFifoClass) void {
        _ = self;
    }
    pub fn write(self: *GPFifoClass, offset: u32, value: u32) !void {
        _ = self;
        _ = offset;
        _ = value;
    }
    pub fn mmePushArgument(self: *GPFifoClass, macro_index: u32, gpu_va: u64, argument: u32) !void {
        _ = self;
        _ = macro_index;
        _ = gpu_va;
        _ = argument;
    }
    pub fn mmeStart(self: *GPFifoClass, macro_index: u32, argument: u32) !void {
        _ = self;
        _ = macro_index;
        _ = argument;
    }
    pub fn callMme(self: *GPFifoClass, macro_index: u32, state: *anyopaque) !void {
        _ = self;
        _ = macro_index;
        _ = state;
    }
};

// Tests
test "CompressedMethod parsing" {
    const testing = std.testing;

    // Test increment method
    const inc_method: CompressedMethod = .{
        .method_address = 0x100,
        .method_subchannel = 0,
        .sec_op_or_immd = 0, // SecOp.IncMethod
        .method_count = 4,
    };

    try testing.expectEqual(@as(u13, 0x100), inc_method.method_address);
    try testing.expectEqual(@as(u3, 0), inc_method.method_subchannel);
    try testing.expectEqual(SecOp.IncMethod, inc_method.getSecOp());
    try testing.expectEqual(@as(u3, 4), inc_method.method_count);
}
