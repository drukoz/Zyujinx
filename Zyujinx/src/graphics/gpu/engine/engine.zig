// Maxwell GPU Engine Base Classes
// Provides foundation for 2D, 3D, and Compute engines

const std = @import("std");

/// Base engine interface
pub const IEngine = struct {
    const Self = @This();

    ptr: *anyopaque,
    vtable: *const VTable,

    pub const VTable = struct {
        write: *const fn (ptr: *anyopaque, offset: u32, value: u32) anyerror!void,
        read: *const fn (ptr: *anyopaque, offset: u32) u32,
        deinit: *const fn (ptr: *anyopaque) void,
    };

    pub fn write(self: Self, offset: u32, value: u32) !void {
        return self.vtable.write(self.ptr, offset, value);
    }

    pub fn read(self: Self, offset: u32) u32 {
        return self.vtable.read(self.ptr, offset);
    }

    pub fn deinit(self: Self) void {
        self.vtable.deinit(self.ptr);
    }
};

/// Engine state with shadow RAM support
pub fn EngineState(comptime TState: type) type {
    return struct {
        const Self = @This();

        state: TState,
        shadow_state: TState,
        use_shadow: bool,

        pub fn init() Self {
            return .{
                .state = std.mem.zeroes(TState),
                .shadow_state = std.mem.zeroes(TState),
                .use_shadow = false,
            };
        }

        pub fn write(self: *Self, offset: u32, value: u32) !void {
            const target = if (self.use_shadow) &self.shadow_state else &self.state;

            // Write to the appropriate field based on offset
            const state_bytes = std.mem.asBytes(target);
            if (offset + 4 <= state_bytes.len) {
                std.mem.writeInt(u32, state_bytes[offset..][0..4], value, .little);
            } else {
                return error.InvalidOffset;
            }
        }

        pub fn read(self: *Self, offset: u32) !u32 {
            const source = if (self.use_shadow) &self.shadow_state else &self.state;

            const state_bytes = std.mem.asBytes(source);
            if (offset + 4 <= state_bytes.len) {
                return std.mem.readInt(u32, state_bytes[offset..][0..4], .little);
            } else {
                return error.InvalidOffset;
            }
        }

        pub fn setShadowRamControl(self: *Self, control: u32) void {
            self.use_shadow = (control & 1) != 0;
        }

        pub fn copyShadowToState(self: *Self) void {
            self.state = self.shadow_state;
        }
    };
}

/// Command submission context
pub const CommandContext = struct {
    gpu_va: u64,
    is_last_call: bool,
};

/// Engine register callback
pub const RegisterCallback = struct {
    read_fn: ?*const fn (ctx: *anyopaque) u32 = null,
    write_fn: ?*const fn (ctx: *anyopaque, value: u32) void = null,
    context: ?*anyopaque = null,
};

// Re-export from other modules
pub const gpfifo = @import("gpfifo_processor.zig");
pub const GPFifoProcessor = gpfifo.GPFifoProcessor;
pub const CompressedMethod = gpfifo.CompressedMethod;
pub const SecOp = gpfifo.SecOp;
pub const ClassId = gpfifo.ClassId;
pub const GpuContext = gpfifo.GpuContext;
pub const GpuChannel = gpfifo.GpuChannel;
pub const GPFifoClass = gpfifo.GPFifoClass;
pub const ThreedClass = gpfifo.ThreedClass;
pub const ComputeClass = gpfifo.ComputeClass;
pub const InlineToMemoryClass = gpfifo.InlineToMemoryClass;
pub const TwodClass = gpfifo.TwodClass;
pub const DmaClass = gpfifo.DmaClass;

// GPU Engines
pub const maxwell3d = @import("maxwell3d.zig");
pub const Maxwell3D = maxwell3d.Maxwell3D;

pub const fermi2d = @import("fermi2d.zig");
pub const Fermi2D = fermi2d.Fermi2D;

pub const kepler_dma = @import("kepler_dma.zig");
pub const KeplerDma = kepler_dma.KeplerDma;

pub const kepler_compute = @import("kepler_compute.zig");
pub const KeplerCompute = kepler_compute.KeplerCompute;
