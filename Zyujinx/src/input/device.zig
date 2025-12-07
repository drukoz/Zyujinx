// Input Device Abstraction - Abstract interface for input devices
// Port of Ryujinx.Input device interfaces

const std = @import("std");
const input_types = @import("input_types.zig");

/// Unique identifier for an input device
pub const DeviceId = struct {
    backend: []const u8, // e.g., "sdl2", "native"
    instance_id: i32,

    pub fn eql(self: DeviceId, other: DeviceId) bool {
        return self.instance_id == other.instance_id and
            std.mem.eql(u8, self.backend, other.backend);
    }

    pub fn format(
        self: DeviceId,
        comptime fmt: []const u8,
        options: std.fmt.FormatOptions,
        writer: anytype,
    ) !void {
        _ = fmt;
        _ = options;
        try writer.print("{s}:{d}", .{ self.backend, self.instance_id });
    }
};

/// Input device information
pub const DeviceInfo = struct {
    id: DeviceId,
    name: []const u8,
    device_type: input_types.DeviceType,
    controller_type: input_types.ControllerType,
    capabilities: input_types.DeviceCapabilities,
    is_connected: bool,

    pub fn deinit(self: *DeviceInfo, allocator: std.mem.Allocator) void {
        allocator.free(self.name);
    }
};

/// Abstract input device interface
pub const InputDevice = struct {
    ptr: *anyopaque,
    vtable: *const VTable,

    pub const VTable = struct {
        getInfo: *const fn (ptr: *anyopaque) DeviceInfo,
        getState: *const fn (ptr: *anyopaque, state: *input_types.InputState) anyerror!void,
        setRumble: *const fn (ptr: *anyopaque, rumble: input_types.RumbleValue) anyerror!void,
        getBatteryLevel: *const fn (ptr: *anyopaque) input_types.BatteryLevel,
        deinit: *const fn (ptr: *anyopaque) void,
    };

    pub fn getInfo(self: InputDevice) DeviceInfo {
        return self.vtable.getInfo(self.ptr);
    }

    pub fn getState(self: InputDevice, state: *input_types.InputState) !void {
        return self.vtable.getState(self.ptr, state);
    }

    pub fn setRumble(self: InputDevice, rumble: input_types.RumbleValue) !void {
        return self.vtable.setRumble(self.ptr, rumble);
    }

    pub fn getBatteryLevel(self: InputDevice) input_types.BatteryLevel {
        return self.vtable.getBatteryLevel(self.ptr);
    }

    pub fn deinit(self: InputDevice) void {
        self.vtable.deinit(self.ptr);
    }
};

/// Keyboard device interface
pub const KeyboardDevice = struct {
    ptr: *anyopaque,
    vtable: *const VTable,

    pub const VTable = struct {
        getState: *const fn (ptr: *anyopaque, state: *input_types.KeyboardState) anyerror!void,
        deinit: *const fn (ptr: *anyopaque) void,
    };

    pub fn getState(self: KeyboardDevice, state: *input_types.KeyboardState) !void {
        return self.vtable.getState(self.ptr, state);
    }

    pub fn deinit(self: KeyboardDevice) void {
        self.vtable.deinit(self.ptr);
    }
};

/// Mouse device interface
pub const MouseDevice = struct {
    ptr: *anyopaque,
    vtable: *const VTable,

    pub const VTable = struct {
        getState: *const fn (ptr: *anyopaque, state: *input_types.MouseState) anyerror!void,
        setRelativeMode: *const fn (ptr: *anyopaque, enabled: bool) anyerror!void,
        deinit: *const fn (ptr: *anyopaque) void,
    };

    pub fn getState(self: MouseDevice, state: *input_types.MouseState) !void {
        return self.vtable.getState(self.ptr, state);
    }

    pub fn setRelativeMode(self: MouseDevice, enabled: bool) !void {
        return self.vtable.setRelativeMode(self.ptr, enabled);
    }

    pub fn deinit(self: MouseDevice) void {
        self.vtable.deinit(self.ptr);
    }
};

/// Input device event types
pub const DeviceEvent = union(enum) {
    connected: DeviceId,
    disconnected: DeviceId,
    button_pressed: struct {
        device: DeviceId,
        button: input_types.Button,
    },
    button_released: struct {
        device: DeviceId,
        button: input_types.Button,
    },
    stick_moved: struct {
        device: DeviceId,
        stick: input_types.Stick,
        position: input_types.StickPosition,
    },
    trigger_moved: struct {
        device: DeviceId,
        trigger: input_types.Trigger,
        value: f32,
    },
    motion_update: struct {
        device: DeviceId,
        motion: input_types.MotionData,
    },
    key_pressed: struct {
        key: input_types.Key,
    },
    key_released: struct {
        key: input_types.Key,
    },
    mouse_button_pressed: struct {
        button: input_types.MouseButton,
    },
    mouse_button_released: struct {
        button: input_types.MouseButton,
    },
    mouse_moved: struct {
        x: i32,
        y: i32,
        delta_x: i32,
        delta_y: i32,
    },
    mouse_scrolled: struct {
        delta_x: f32,
        delta_y: f32,
    },
};

/// Callback function for device events
pub const DeviceEventCallback = *const fn (event: DeviceEvent, user_data: ?*anyopaque) void;
