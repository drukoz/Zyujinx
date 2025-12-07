const std = @import("std");
const device = @import("../device.zig");
const common = @import("../../common.zig");
const Allocator = std.mem.Allocator;

/// Tegra Host1x device for command buffer submission and synchronization
pub const Host1xDevice = struct {
    allocator: Allocator,

    // Device registry and command processing
    devices: Devices,
    class: *Host1xClass,
    syncpt_incr_manager: *SyncptIncrManager,
    command_queue: *AsyncWorkQueue(Command),

    // Current command state
    current_device: ?*device.IDeviceState,
    count: i32,
    offset: i32,
    mask: i32,
    incrementing: bool,

    const Self = @This();

    pub fn init(allocator: Allocator, sync_manager: *device.ISynchronizationManager) !*Self {
        var self = try allocator.create(Self);
        errdefer allocator.destroy(self);

        self.* = .{
            .allocator = allocator,
            .devices = try Devices.init(allocator),
            .class = try Host1xClass.init(allocator, sync_manager),
            .syncpt_incr_manager = try SyncptIncrManager.init(allocator, sync_manager),
            .command_queue = try AsyncWorkQueue(Command).init(allocator, processCommand),
            .current_device = null,
            .count = 0,
            .offset = 0,
            .mask = 0,
            .incrementing = false,
        };

        try self.devices.registerDevice(.Host1x, self.class);

        return self;
    }

    pub fn deinit(self: *Self) void {
        self.command_queue.deinit();
        self.devices.deinit();
        self.syncpt_incr_manager.deinit();
        self.class.deinit();
        self.allocator.destroy(self);
    }

    /// Register a device to handle commands for a specific class ID
    pub fn registerDevice(self: *Self, class_id: ClassId, dev: *device.IDeviceState) !void {
        const thi = try ThiDevice.init(self.allocator, class_id, dev, self.syncpt_incr_manager);
        try self.devices.registerDevice(class_id, thi);
    }

    /// Create a context for NVDEC (or other context-aware devices)
    pub fn createContext(self: *Self) i64 {
        if (self.devices.getDevice(.Nvdec)) |nvdec| {
            if (nvdec.asContextDevice()) |ctx_device| {
                return ctx_device.createContext();
            }
        }
        return -1;
    }

    /// Destroy a previously created context
    pub fn destroyContext(self: *Self, context_id: i64) void {
        if (context_id == -1) return;

        if (self.devices.getDevice(.Nvdec)) |nvdec| {
            if (nvdec.asContextDevice()) |ctx_device| {
                ctx_device.destroyContext(context_id);
            }
        }
    }

    /// Set the active NVDEC context
    fn setNvdecContext(self: *Self, context_id: i64) void {
        if (context_id == -1) return;

        if (self.devices.getDevice(.Nvdec)) |nvdec| {
            if (nvdec.asContextDevice()) |ctx_device| {
                ctx_device.bindContext(context_id);
            }
        }
    }

    /// Submit a command buffer for asynchronous processing
    pub fn submit(self: *Self, command_buffer: []const i32, context_id: i64) !void {
        const cmd = Command{
            .buffer = try self.allocator.dupe(i32, command_buffer),
            .context_id = context_id,
        };
        try self.command_queue.add(cmd);
    }

    /// Process a command from the queue
    fn processCommand(self: *Self, cmd: Command) void {
        defer self.allocator.free(cmd.buffer);

        self.setNvdecContext(cmd.context_id);

        for (cmd.buffer) |value| {
            self.step(value);
        }
    }

    /// Execute one command word
    fn step(self: *Self, value: i32) void {
        if (self.mask != 0) {
            // Mask mode: write to specific offset bits
            const lbs = @ctz(@as(u32, @bitCast(self.mask)));
            self.mask &= ~(@as(i32, 1) << @intCast(lbs));
            self.deviceWrite(self.offset + @as(i32, @intCast(lbs)), value);
            return;
        } else if (self.count != 0) {
            // Count mode: write count words
            self.count -= 1;
            self.deviceWrite(self.offset, value);
            if (self.incrementing) {
                self.offset += 1;
            }
            return;
        }

        // Parse opcode
        const opcode: OpCode = @enumFromInt((value >> 28) & 0xf);

        switch (opcode) {
            .SetClass => {
                self.mask = value & 0x3f;
                const class_id: ClassId = @enumFromInt((value >> 6) & 0x3ff);
                self.offset = (value >> 16) & 0xfff;
                self.current_device = self.devices.getDevice(class_id);
            },
            .Incr, .NonIncr => {
                self.count = value & 0xffff;
                self.offset = (value >> 16) & 0xfff;
                self.incrementing = (opcode == .Incr);
            },
            .Mask => {
                self.mask = value & 0xffff;
                self.offset = (value >> 16) & 0xfff;
            },
            .Imm => {
                const data = value & 0xfff;
                self.offset = (value >> 16) & 0xfff;
                self.deviceWrite(self.offset, data);
            },
            else => {
                common.log.err("Host1x: Unsupported opcode {}", .{opcode});
            },
        }
    }

    /// Write data to the current device
    fn deviceWrite(self: *Self, offset: i32, data: i32) void {
        if (self.current_device) |dev| {
            dev.write(@intCast(offset * 4), data);
        }
    }
};

/// Command structure for async queue
const Command = struct {
    buffer: []const i32,
    context_id: i64,
};

/// Host1x command opcodes
pub const OpCode = enum(u4) {
    SetClass = 0,
    Incr = 1,
    NonIncr = 2,
    Mask = 3,
    Imm = 4,
    Restart = 5,
    Gather = 6,
    Setstrmid = 7,
    SetAppId = 8,
    SetPredicate = 9,
    _,
};

/// Device class identifiers
pub const ClassId = enum(u16) {
    Host1x = 0x01,
    Vic = 0x5d,
    Nvdec = 0xf0,
    _,
};

/// Host1x class implementation
pub const Host1xClass = struct {
    allocator: Allocator,
    sync_manager: *device.ISynchronizationManager,

    pub fn init(allocator: Allocator, sync_manager: *device.ISynchronizationManager) !*Host1xClass {
        const self = try allocator.create(Host1xClass);
        self.* = .{
            .allocator = allocator,
            .sync_manager = sync_manager,
        };
        return self;
    }

    pub fn deinit(self: *Host1xClass) void {
        self.allocator.destroy(self);
    }
};

/// Syncpoint increment manager
pub const SyncptIncrManager = struct {
    allocator: Allocator,
    sync_manager: *device.ISynchronizationManager,

    pub fn init(allocator: Allocator, sync_manager: *device.ISynchronizationManager) !*SyncptIncrManager {
        const self = try allocator.create(SyncptIncrManager);
        self.* = .{
            .allocator = allocator,
            .sync_manager = sync_manager,
        };
        return self;
    }

    pub fn deinit(self: *SyncptIncrManager) void {
        self.allocator.destroy(self);
    }
};

/// THI (Tegra Host Interface) device wrapper
pub const ThiDevice = struct {
    allocator: Allocator,
    class_id: ClassId,
    device_state: *device.IDeviceState,
    syncpt_manager: *SyncptIncrManager,

    pub fn init(allocator: Allocator, class_id: ClassId, device_state: *device.IDeviceState, syncpt_manager: *SyncptIncrManager) !*ThiDevice {
        const self = try allocator.create(ThiDevice);
        self.* = .{
            .allocator = allocator,
            .class_id = class_id,
            .device_state = device_state,
            .syncpt_manager = syncpt_manager,
        };
        return self;
    }

    pub fn deinit(self: *ThiDevice) void {
        self.allocator.destroy(self);
    }
};

/// Device registry
pub const Devices = struct {
    allocator: Allocator,
    registry: std.AutoHashMap(ClassId, *device.IDeviceState),

    pub fn init(allocator: Allocator) !Devices {
        return Devices{
            .allocator = allocator,
            .registry = std.AutoHashMap(ClassId, *device.IDeviceState).init(allocator),
        };
    }

    pub fn deinit(self: *Devices) void {
        self.registry.deinit();
    }

    pub fn registerDevice(self: *Devices, class_id: ClassId, dev: anytype) !void {
        const dev_ptr = @as(*device.IDeviceState, @ptrCast(dev));
        try self.registry.put(class_id, dev_ptr);
    }

    pub fn getDevice(self: *Devices, class_id: ClassId) ?*device.IDeviceState {
        return self.registry.get(class_id);
    }
};

/// Async work queue for command processing
pub fn AsyncWorkQueue(comptime T: type) type {
    return struct {
        allocator: Allocator,
        queue: std.ArrayList(T),
        mutex: std.Thread.Mutex,
        thread: std.Thread,
        running: std.atomic.Value(bool),
        process_fn: *const fn (*anyopaque, T) void,
        context: *anyopaque,

        const Queue = @This();

        pub fn init(allocator: Allocator, process_fn: *const fn (*anyopaque, T) void) !*Queue {
            var self = try allocator.create(Queue);
            self.* = .{
                .allocator = allocator,
                .queue = std.ArrayList(T).init(allocator),
                .mutex = .{},
                .thread = undefined,
                .running = std.atomic.Value(bool).init(true),
                .process_fn = process_fn,
                .context = undefined,
            };

            // Spawn worker thread to process queue items
            self.thread = try std.Thread.spawn(.{}, workerThreadFn, .{self});

            return self;
        }

        pub fn deinit(self: *Queue) void {
            self.running.store(false, .seq_cst);

            // Join worker thread and wait for it to finish
            self.thread.join();

            self.queue.deinit();
            self.allocator.destroy(self);
        }

        pub fn add(self: *Queue, item: T) !void {
            self.mutex.lock();
            defer self.mutex.unlock();
            try self.queue.append(item);
        }

        fn workerThreadFn(self: *Queue) void {
            while (self.running.load(.seq_cst)) {
                self.mutex.lock();
                const item = if (self.queue.items.len > 0)
                    self.queue.orderedRemove(0)
                else
                    null;
                self.mutex.unlock();

                if (item) |work_item| {
                    self.process_fn(self.context, work_item);
                } else {
                    // Sleep briefly to avoid spinning
                    std.time.sleep(1 * std.time.ns_per_ms);
                }
            }
        }
    };
}
