// Input Manager - Central input system coordinator
// Port of Ryujinx.Input manager

const std = @import("std");
const input_types = @import("input_types.zig");
const device = @import("device.zig");

const InputError = error{
    DeviceNotFound,
    BackendNotInitialized,
    InvalidDeviceId,
};

/// Input backend interface for different input libraries (SDL2, native, etc.)
pub const InputBackend = struct {
    ptr: *anyopaque,
    vtable: *const VTable,

    pub const VTable = struct {
        getName: *const fn (ptr: *anyopaque) []const u8,
        init: *const fn (ptr: *anyopaque) anyerror!void,
        deinit: *const fn (ptr: *anyopaque) void,
        pollEvents: *const fn (ptr: *anyopaque) anyerror!void,
        getDevices: *const fn (ptr: *anyopaque, allocator: std.mem.Allocator) anyerror![]device.DeviceInfo,
        getDevice: *const fn (ptr: *anyopaque, id: device.DeviceId) anyerror!device.InputDevice,
        getKeyboard: *const fn (ptr: *anyopaque) anyerror!device.KeyboardDevice,
        getMouse: *const fn (ptr: *anyopaque) anyerror!device.MouseDevice,
    };

    pub fn getName(self: InputBackend) []const u8 {
        return self.vtable.getName(self.ptr);
    }

    pub fn init(self: InputBackend) !void {
        return self.vtable.init(self.ptr);
    }

    pub fn deinit(self: InputBackend) void {
        self.vtable.deinit(self.ptr);
    }

    pub fn pollEvents(self: InputBackend) !void {
        return self.vtable.pollEvents(self.ptr);
    }

    pub fn getDevices(self: InputBackend, allocator: std.mem.Allocator) ![]device.DeviceInfo {
        return self.vtable.getDevices(self.ptr, allocator);
    }

    pub fn getDevice(self: InputBackend, id: device.DeviceId) !device.InputDevice {
        return self.vtable.getDevice(self.ptr, id);
    }

    pub fn getKeyboard(self: InputBackend) !device.KeyboardDevice {
        return self.vtable.getKeyboard(self.ptr);
    }

    pub fn getMouse(self: InputBackend) !device.MouseDevice {
        return self.vtable.getMouse(self.ptr);
    }
};

/// Central input manager
pub const InputManager = struct {
    allocator: std.mem.Allocator,
    backends: std.ArrayList(InputBackend),
    event_callback: ?device.DeviceEventCallback,
    event_user_data: ?*anyopaque,
    mutex: std.Thread.Mutex,

    pub fn init(allocator: std.mem.Allocator) InputManager {
        return .{
            .allocator = allocator,
            .backends = std.ArrayList(InputBackend).init(allocator),
            .event_callback = null,
            .event_user_data = null,
            .mutex = std.Thread.Mutex{},
        };
    }

    pub fn deinit(self: *InputManager) void {
        self.mutex.lock();
        defer self.mutex.unlock();

        for (self.backends.items) |backend| {
            backend.deinit();
        }
        self.backends.deinit();
    }

    /// Register an input backend (e.g., SDL2)
    pub fn registerBackend(self: *InputManager, backend: InputBackend) !void {
        self.mutex.lock();
        defer self.mutex.unlock();

        try backend.init();
        try self.backends.append(backend);
    }

    /// Set event callback for input events
    pub fn setEventCallback(
        self: *InputManager,
        callback: device.DeviceEventCallback,
        user_data: ?*anyopaque,
    ) void {
        self.mutex.lock();
        defer self.mutex.unlock();

        self.event_callback = callback;
        self.event_user_data = user_data;
    }

    /// Poll all registered backends for new events
    pub fn pollEvents(self: *InputManager) !void {
        self.mutex.lock();
        defer self.mutex.unlock();

        for (self.backends.items) |backend| {
            try backend.pollEvents();
        }
    }

    /// Get all available input devices from all backends
    pub fn getDevices(self: *InputManager) ![]device.DeviceInfo {
        self.mutex.lock();
        defer self.mutex.unlock();

        var all_devices = std.ArrayList(device.DeviceInfo).init(self.allocator);
        errdefer all_devices.deinit();

        for (self.backends.items) |backend| {
            const devices = try backend.getDevices(self.allocator);
            defer self.allocator.free(devices);

            try all_devices.appendSlice(devices);
        }

        return all_devices.toOwnedSlice();
    }

    /// Get a specific input device by ID
    pub fn getDevice(self: *InputManager, id: device.DeviceId) !device.InputDevice {
        self.mutex.lock();
        defer self.mutex.unlock();

        for (self.backends.items) |backend| {
            if (std.mem.eql(u8, backend.getName(), id.backend)) {
                return backend.getDevice(id);
            }
        }

        return InputError.DeviceNotFound;
    }

    /// Get the keyboard device from the first available backend
    pub fn getKeyboard(self: *InputManager) !device.KeyboardDevice {
        self.mutex.lock();
        defer self.mutex.unlock();

        if (self.backends.items.len == 0) {
            return InputError.BackendNotInitialized;
        }

        return self.backends.items[0].getKeyboard();
    }

    /// Get the mouse device from the first available backend
    pub fn getMouse(self: *InputManager) !device.MouseDevice {
        self.mutex.lock();
        defer self.mutex.unlock();

        if (self.backends.items.len == 0) {
            return InputError.BackendNotInitialized;
        }

        return self.backends.items[0].getMouse();
    }

    /// Emit a device event to the registered callback
    pub fn emitEvent(self: *InputManager, event: device.DeviceEvent) void {
        self.mutex.lock();
        defer self.mutex.unlock();

        if (self.event_callback) |callback| {
            callback(event, self.event_user_data);
        }
    }

    /// Get controller state for a specific player (stub - returns from HID service)
    pub fn getControllerState(self: *InputManager, player_index: u8) ControllerState {
        _ = self;
        _ = player_index;
        return ControllerState{
            .buttons = 0,
            .left_stick_x = 0,
            .left_stick_y = 0,
            .right_stick_x = 0,
            .right_stick_y = 0,
        };
    }

    /// Clear all input state
    pub fn clearState(self: *InputManager) void {
        _ = self;
        // Nothing to clear in the manager itself
        // Backends manage their own state
    }

    pub const ControllerState = struct {
        buttons: u32,
        left_stick_x: i16,
        left_stick_y: i16,
        right_stick_x: i16,
        right_stick_y: i16,
    };
};
