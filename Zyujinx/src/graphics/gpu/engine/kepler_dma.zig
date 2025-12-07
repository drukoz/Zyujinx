// Kepler DMA Engine (Class 0xB0B5)
// Handles GPU memory copies (GPU-to-GPU and GPU-to-CPU transfers)
// Essential for efficient data movement

const std = @import("std");
const Allocator = std.mem.Allocator;

/// Kepler DMA class ID
pub const CLASS_ID: u16 = 0xB0B5;

/// DMA method register offsets
pub const Method = struct {
    // Source configuration
    pub const SRC_ADDRESS_HIGH = 0x00;
    pub const SRC_ADDRESS_LOW = 0x01;
    pub const SRC_PITCH = 0x02;
    pub const SRC_MEMORY_LAYOUT = 0x03; // 0=pitch, 1=block linear

    // Destination configuration
    pub const DST_ADDRESS_HIGH = 0x10;
    pub const DST_ADDRESS_LOW = 0x11;
    pub const DST_PITCH = 0x12;
    pub const DST_MEMORY_LAYOUT = 0x13;

    // Transfer parameters
    pub const LINE_LENGTH = 0x20; // Bytes per line
    pub const LINE_COUNT = 0x21; // Number of lines

    // DMA control
    pub const DMA_CONTROL = 0x30;
    pub const DMA_TRIGGER = 0x31; // Write to start transfer

    // Remap configuration (for const buffer remapping)
    pub const REMAP_CONST_A = 0x40;
    pub const REMAP_CONST_B = 0x41;
    pub const REMAP_COMPONENTS = 0x42;
};

/// DMA transfer direction
pub const TransferDirection = enum(u2) {
    MemoryToMemory = 0,
    MemoryToLocalMemory = 1,
    LocalMemoryToMemory = 2,
    LocalMemoryToLocalMemory = 3,
};

/// DMA control flags
pub const DmaControl = packed struct(u32) {
    direction: TransferDirection,
    _reserved1: u2,
    remap_enable: u1,
    _reserved2: u3,
    src_linear: u1, // 1 if source is linear (not swizzled)
    dst_linear: u1, // 1 if dest is linear
    _reserved3: u22,
};

/// DMA transfer descriptor
pub const DmaTransfer = struct {
    src_address: u64,
    dst_address: u64,
    src_pitch: u32,
    dst_pitch: u32,
    line_length: u32, // Bytes per line
    line_count: u32, // Number of lines
    control: DmaControl,
};

/// Kepler DMA Engine State
pub const KeplerDmaState = struct {
    src_address: u64,
    dst_address: u64,
    src_pitch: u32,
    dst_pitch: u32,
    line_length: u32,
    line_count: u32,
    control: DmaControl,

    // Statistics
    transfers_completed: u64,
    bytes_transferred: u64,
};

/// Kepler DMA Engine
pub const KeplerDma = struct {
    const Self = @This();

    allocator: Allocator,
    state: KeplerDmaState,

    // Memory access callbacks
    read_memory_fn: ?*const fn (address: u64, size: usize) anyerror![]const u8 = null,
    write_memory_fn: ?*const fn (address: u64, data: []const u8) anyerror!void = null,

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

    fn initState() KeplerDmaState {
        return .{
            .src_address = 0,
            .dst_address = 0,
            .src_pitch = 0,
            .dst_pitch = 0,
            .line_length = 0,
            .line_count = 0,
            .control = @bitCast(@as(u32, 0)),
            .transfers_completed = 0,
            .bytes_transferred = 0,
        };
    }

    /// Call a method (write to register)
    pub fn callMethod(self: *Self, method: u32, argument: u32, is_last: bool) !void {
        _ = is_last;

        switch (method) {
            Method.SRC_ADDRESS_HIGH => {
                self.state.src_address = (@as(u64, argument) << 32) | (self.state.src_address & 0xFFFFFFFF);
            },
            Method.SRC_ADDRESS_LOW => {
                self.state.src_address = (self.state.src_address & 0xFFFFFFFF00000000) | argument;
            },
            Method.SRC_PITCH => {
                self.state.src_pitch = argument;
            },

            Method.DST_ADDRESS_HIGH => {
                self.state.dst_address = (@as(u64, argument) << 32) | (self.state.dst_address & 0xFFFFFFFF);
            },
            Method.DST_ADDRESS_LOW => {
                self.state.dst_address = (self.state.dst_address & 0xFFFFFFFF00000000) | argument;
            },
            Method.DST_PITCH => {
                self.state.dst_pitch = argument;
            },

            Method.LINE_LENGTH => {
                self.state.line_length = argument;
            },
            Method.LINE_COUNT => {
                self.state.line_count = argument;
            },

            Method.DMA_CONTROL => {
                self.state.control = @bitCast(argument);
            },

            Method.DMA_TRIGGER => {
                try self.executeTransfer();
            },

            else => {
                // Unhandled method
            },
        }
    }

    /// Execute a DMA transfer
    fn executeTransfer(self: *Self) !void {
        const read_fn = self.read_memory_fn orelse return error.NoMemoryCallback;
        const write_fn = self.write_memory_fn orelse return error.NoMemoryCallback;

        // Simple linear copy
        if (self.state.src_pitch == 0 and self.state.dst_pitch == 0) {
            // 1D transfer
            const size = self.state.line_length * self.state.line_count;
            const src_data = try read_fn(self.state.src_address, size);
            defer self.allocator.free(@constCast(src_data));

            try write_fn(self.state.dst_address, src_data);

            self.state.bytes_transferred += size;
        } else {
            // 2D transfer (line-by-line)
            var line: u32 = 0;
            while (line < self.state.line_count) : (line += 1) {
                const src_offset = self.state.src_address + line * self.state.src_pitch;
                const dst_offset = self.state.dst_address + line * self.state.dst_pitch;

                const line_data = try read_fn(src_offset, self.state.line_length);
                defer self.allocator.free(@constCast(line_data));

                try write_fn(dst_offset, line_data);

                self.state.bytes_transferred += self.state.line_length;
            }
        }

        self.state.transfers_completed += 1;
    }

    /// Get class ID
    pub fn getClassId(_: *const Self) u16 {
        return CLASS_ID;
    }

    /// Get statistics
    pub fn getStats(self: *const Self) struct {
        transfers_completed: u64,
        bytes_transferred: u64,
    } {
        return .{
            .transfers_completed = self.state.transfers_completed,
            .bytes_transferred = self.state.bytes_transferred,
        };
    }

    /// Reset statistics
    pub fn resetStats(self: *Self) void {
        self.state.transfers_completed = 0;
        self.state.bytes_transferred = 0;
    }
};

// Tests
const testing = std.testing;

test "KeplerDma: init and deinit" {
    const allocator = testing.allocator;

    var engine = try KeplerDma.init(allocator);
    defer engine.deinit();

    try testing.expectEqual(@as(u16, CLASS_ID), engine.getClassId());
    try testing.expectEqual(@as(u64, 0), engine.state.transfers_completed);
}

test "KeplerDma: transfer configuration" {
    const allocator = testing.allocator;

    var engine = try KeplerDma.init(allocator);
    defer engine.deinit();

    // Configure source
    try engine.callMethod(Method.SRC_ADDRESS_HIGH, 0x8000, false);
    try engine.callMethod(Method.SRC_ADDRESS_LOW, 0x0000, false);
    try testing.expectEqual(@as(u64, 0x800000000000), engine.state.src_address);

    // Configure destination
    try engine.callMethod(Method.DST_ADDRESS_HIGH, 0x9000, false);
    try engine.callMethod(Method.DST_ADDRESS_LOW, 0x0000, false);
    try testing.expectEqual(@as(u64, 0x900000000000), engine.state.dst_address);

    // Set transfer size
    try engine.callMethod(Method.LINE_LENGTH, 1024, false);
    try engine.callMethod(Method.LINE_COUNT, 256, false);
    try testing.expectEqual(@as(u32, 1024), engine.state.line_length);
    try testing.expectEqual(@as(u32, 256), engine.state.line_count);
}

test "KeplerDma: 1D transfer" {
    const allocator = testing.allocator;

    var engine = try KeplerDma.init(allocator);
    defer engine.deinit();

    // Setup transfer parameters
    engine.state.src_address = 0x1000;
    engine.state.dst_address = 0x2000;
    engine.state.line_length = 1024;
    engine.state.line_count = 1;
    engine.state.src_pitch = 0;
    engine.state.dst_pitch = 0;

    // Note: Without memory callbacks, executeTransfer will error
    // This just tests the configuration
    try testing.expectEqual(@as(u64, 0x1000), engine.state.src_address);
    try testing.expectEqual(@as(u64, 0x2000), engine.state.dst_address);
    try testing.expectEqual(@as(u32, 1024), engine.state.line_length);
}
