// SDL2 Input Backend - SDL2-based input implementation
// Port of Ryujinx.Input.SDL2

const std = @import("std");
const c = @cImport({
    @cInclude("SDL2/SDL.h");
});

const input = @import("../input.zig");
const sdl2_common = @import("sdl2_common.zig");

const SDLInputError = error{
    InitFailed,
    DeviceNotFound,
    InvalidDevice,
    ControllerOpenFailed,
    HapticOpenFailed,
};

/// SDL2 Controller device wrapper
const SDLController = struct {
    controller: *c.SDL_GameController,
    joystick_id: c.SDL_JoystickID,
    haptic: ?*c.SDL_Haptic,
    device_id: input.DeviceId,
    name: []const u8,
    allocator: std.mem.Allocator,
    has_rumble: bool,

    pub fn init(allocator: std.mem.Allocator, device_index: i32) !SDLController {
        const controller = c.SDL_GameControllerOpen(device_index) orelse {
            std.log.err("Failed to open controller {d}: {s}", .{ device_index, sdl2_common.getError() });
            return SDLInputError.ControllerOpenFailed;
        };

        const joystick = c.SDL_GameControllerGetJoystick(controller);
        const joystick_id = c.SDL_JoystickInstanceID(joystick);

        const name_cstr = c.SDL_GameControllerName(controller);
        const name = try allocator.dupe(u8, std.mem.span(name_cstr orelse "Unknown Controller"));

        // Try to open haptic for rumble
        var haptic: ?*c.SDL_Haptic = null;
        var has_rumble = false;

        if (c.SDL_JoystickIsHaptic(joystick) == 1) {
            haptic = c.SDL_HapticOpenFromJoystick(joystick);
            if (haptic) |h| {
                if (c.SDL_HapticRumbleInit(h) == 0) {
                    has_rumble = true;
                }
            }
        }

        return .{
            .controller = controller,
            .joystick_id = joystick_id,
            .haptic = haptic,
            .device_id = .{
                .backend = "sdl2",
                .instance_id = joystick_id,
            },
            .name = name,
            .allocator = allocator,
            .has_rumble = has_rumble,
        };
    }

    pub fn deinit(self: *SDLController) void {
        if (self.haptic) |h| {
            c.SDL_HapticClose(h);
        }
        c.SDL_GameControllerClose(self.controller);
        self.allocator.free(self.name);
    }

    pub fn getInfo(self: *SDLController) input.DeviceInfo {
        return .{
            .id = self.device_id,
            .name = self.name,
            .device_type = .controller,
            .controller_type = .pro_controller, // Default to pro controller
            .capabilities = .{
                .has_buttons = true,
                .has_analog_sticks = true,
                .has_triggers = true,
                .has_motion = false, // SDL2 doesn't expose motion easily
                .has_rumble = self.has_rumble,
                .has_battery = false,
            },
            .is_connected = true,
        };
    }

    pub fn getState(self: *SDLController, state: *input.InputState) !void {
        state.timestamp_ns = @intCast(std.time.nanoTimestamp());

        // Read buttons
        const button_map = [_]struct { sdl: c_int, zyujinx: input.Button }{
            .{ .sdl = sdl2_common.ControllerButton.a, .zyujinx = .a },
            .{ .sdl = sdl2_common.ControllerButton.b, .zyujinx = .b },
            .{ .sdl = sdl2_common.ControllerButton.x, .zyujinx = .x },
            .{ .sdl = sdl2_common.ControllerButton.y, .zyujinx = .y },
            .{ .sdl = sdl2_common.ControllerButton.dpad_up, .zyujinx = .dpad_up },
            .{ .sdl = sdl2_common.ControllerButton.dpad_down, .zyujinx = .dpad_down },
            .{ .sdl = sdl2_common.ControllerButton.dpad_left, .zyujinx = .dpad_left },
            .{ .sdl = sdl2_common.ControllerButton.dpad_right, .zyujinx = .dpad_right },
            .{ .sdl = sdl2_common.ControllerButton.leftshoulder, .zyujinx = .l },
            .{ .sdl = sdl2_common.ControllerButton.rightshoulder, .zyujinx = .r },
            .{ .sdl = sdl2_common.ControllerButton.leftstick, .zyujinx = .lstick },
            .{ .sdl = sdl2_common.ControllerButton.rightstick, .zyujinx = .rstick },
            .{ .sdl = sdl2_common.ControllerButton.start, .zyujinx = .plus },
            .{ .sdl = sdl2_common.ControllerButton.back, .zyujinx = .minus },
            .{ .sdl = sdl2_common.ControllerButton.guide, .zyujinx = .home },
            .{ .sdl = sdl2_common.ControllerButton.misc1, .zyujinx = .capture },
        };

        for (button_map) |mapping| {
            const pressed = c.SDL_GameControllerGetButton(self.controller, mapping.sdl) != 0;
            state.setPressed(mapping.zyujinx, pressed);
        }

        // Read analog sticks
        const left_x = c.SDL_GameControllerGetAxis(self.controller, sdl2_common.ControllerAxis.leftx);
        const left_y = c.SDL_GameControllerGetAxis(self.controller, sdl2_common.ControllerAxis.lefty);
        state.left_stick.x = sdl2_common.normalizeAxis(left_x);
        state.left_stick.y = -sdl2_common.normalizeAxis(left_y); // Invert Y

        const right_x = c.SDL_GameControllerGetAxis(self.controller, sdl2_common.ControllerAxis.rightx);
        const right_y = c.SDL_GameControllerGetAxis(self.controller, sdl2_common.ControllerAxis.righty);
        state.right_stick.x = sdl2_common.normalizeAxis(right_x);
        state.right_stick.y = -sdl2_common.normalizeAxis(right_y); // Invert Y

        // Read triggers
        const left_trigger = c.SDL_GameControllerGetAxis(self.controller, sdl2_common.ControllerAxis.triggerleft);
        const right_trigger = c.SDL_GameControllerGetAxis(self.controller, sdl2_common.ControllerAxis.triggerright);
        state.left_trigger = sdl2_common.normalizeTrigger(left_trigger);
        state.right_trigger = sdl2_common.normalizeTrigger(right_trigger);

        // Map ZL/ZR from triggers
        state.setPressed(.zl, state.left_trigger > 0.5);
        state.setPressed(.zr, state.right_trigger > 0.5);
    }

    pub fn setRumble(self: *SDLController, rumble: input.RumbleValue) !void {
        if (self.haptic) |h| {
            const strength = (rumble.low_amplitude + rumble.high_amplitude) * 0.5;
            _ = c.SDL_HapticRumblePlay(h, strength, 100); // 100ms duration
        }
    }

    pub fn getBatteryLevel(_: *SDLController) input.BatteryLevel {
        return .unknown;
    }
};

/// SDL2 keyboard wrapper
const SDLKeyboard = struct {
    allocator: std.mem.Allocator,

    pub fn init(allocator: std.mem.Allocator) SDLKeyboard {
        return .{ .allocator = allocator };
    }

    pub fn getState(_: *SDLKeyboard, state: *input.KeyboardState) !void {
        var num_keys: c_int = 0;
        const keys_ptr = c.SDL_GetKeyboardState(&num_keys);
        if (keys_ptr == null) return;

        const keys = keys_ptr[0..@intCast(num_keys)];

        // Map SDL scancodes to our key codes
        // Note: This is a simplified mapping
        state.reset();

        // Check modifier keys
        const mod_state = c.SDL_GetModState();
        state.modifier_shift = (mod_state & c.KMOD_SHIFT) != 0;
        state.modifier_ctrl = (mod_state & c.KMOD_CTRL) != 0;
        state.modifier_alt = (mod_state & c.KMOD_ALT) != 0;
        state.modifier_super = (mod_state & c.KMOD_GUI) != 0;

        // Map common keys
        inline for (@typeInfo(input.Key).Enum.fields) |field| {
            const key = @field(input.Key, field.name);
            const scancode = @intFromEnum(key);
            if (scancode < keys.len and keys[scancode] != 0) {
                state.setPressed(key, true);
            }
        }
    }

    pub fn deinit(_: *SDLKeyboard) void {}
};

/// SDL2 mouse wrapper
const SDLMouse = struct {
    allocator: std.mem.Allocator,
    relative_mode: bool,

    pub fn init(allocator: std.mem.Allocator) SDLMouse {
        return .{
            .allocator = allocator,
            .relative_mode = false,
        };
    }

    pub fn getState(self: *SDLMouse, state: *input.MouseState) !void {
        var x: c_int = 0;
        var y: c_int = 0;

        const buttons = if (self.relative_mode)
            c.SDL_GetRelativeMouseState(&x, &y)
        else
            c.SDL_GetMouseState(&x, &y);

        state.position_x = x;
        state.position_y = y;

        // Map buttons
        state.setPressed(.left, (buttons & c.SDL_BUTTON(c.SDL_BUTTON_LEFT)) != 0);
        state.setPressed(.middle, (buttons & c.SDL_BUTTON(c.SDL_BUTTON_MIDDLE)) != 0);
        state.setPressed(.right, (buttons & c.SDL_BUTTON(c.SDL_BUTTON_RIGHT)) != 0);
        state.setPressed(.button_4, (buttons & c.SDL_BUTTON(c.SDL_BUTTON_X1)) != 0);
        state.setPressed(.button_5, (buttons & c.SDL_BUTTON(c.SDL_BUTTON_X2)) != 0);
    }

    pub fn setRelativeMode(self: *SDLMouse, enabled: bool) !void {
        const result = c.SDL_SetRelativeMouseMode(if (enabled) c.SDL_TRUE else c.SDL_FALSE);
        if (result == 0) {
            self.relative_mode = enabled;
        } else {
            return error.SetRelativeModeFailed;
        }
    }

    pub fn deinit(_: *SDLMouse) void {}
};

/// SDL2 input backend implementation
pub const SDL2Backend = struct {
    allocator: std.mem.Allocator,
    controllers: std.AutoHashMap(c.SDL_JoystickID, SDLController),
    keyboard: SDLKeyboard,
    mouse: SDLMouse,
    event_callback: ?input.DeviceEventCallback,
    event_user_data: ?*anyopaque,

    pub fn init(allocator: std.mem.Allocator) SDL2Backend {
        return .{
            .allocator = allocator,
            .controllers = std.AutoHashMap(c.SDL_JoystickID, SDLController).init(allocator),
            .keyboard = SDLKeyboard.init(allocator),
            .mouse = SDLMouse.init(allocator),
            .event_callback = null,
            .event_user_data = null,
        };
    }

    pub fn deinitBackend(self: *SDL2Backend) void {
        var iter = self.controllers.valueIterator();
        while (iter.next()) |controller| {
            controller.deinit();
        }
        self.controllers.deinit();
        self.keyboard.deinit();
        self.mouse.deinit();

        sdl2_common.quit(sdl2_common.Subsystem.gamecontroller | sdl2_common.Subsystem.joystick);
    }

    pub fn initBackend(self: *SDL2Backend) !void {
        try sdl2_common.init(sdl2_common.Subsystem.gamecontroller | sdl2_common.Subsystem.joystick);

        // Open all existing controllers
        const num_joysticks = c.SDL_NumJoysticks();
        var i: i32 = 0;
        while (i < num_joysticks) : (i += 1) {
            if (c.SDL_IsGameController(i) == c.SDL_TRUE) {
                self.addController(i) catch |err| {
                    std.log.warn("Failed to open controller {d}: {}", .{ i, err });
                };
            }
        }
    }

    fn addController(self: *SDL2Backend, device_index: i32) !void {
        var controller = try SDLController.init(self.allocator, device_index);
        errdefer controller.deinit();

        try self.controllers.put(controller.joystick_id, controller);

        if (self.event_callback) |callback| {
            callback(.{ .connected = controller.device_id }, self.event_user_data);
        }
    }

    fn removeController(self: *SDL2Backend, instance_id: c.SDL_JoystickID) void {
        if (self.controllers.fetchRemove(instance_id)) |entry| {
            var controller = entry.value;

            if (self.event_callback) |callback| {
                callback(.{ .disconnected = controller.device_id }, self.event_user_data);
            }

            controller.deinit();
        }
    }

    pub fn pollEvents(self: *SDL2Backend) !void {
        var event: c.SDL_Event = undefined;
        while (c.SDL_PollEvent(&event) != 0) {
            switch (event.type) {
                sdl2_common.EventType.controller_device_added => {
                    self.addController(event.cdevice.which) catch |err| {
                        std.log.warn("Failed to add controller: {}", .{err});
                    };
                },
                sdl2_common.EventType.controller_device_removed => {
                    self.removeController(event.cdevice.which);
                },
                else => {},
            }
        }
    }

    pub fn getDevices(self: *SDL2Backend, allocator: std.mem.Allocator) ![]input.DeviceInfo {
        var devices = std.ArrayList(input.DeviceInfo).init(allocator);
        errdefer devices.deinit();

        var iter = self.controllers.valueIterator();
        while (iter.next()) |controller| {
            try devices.append(controller.getInfo());
        }

        return devices.toOwnedSlice();
    }

    pub fn getDevice(self: *SDL2Backend, id: input.DeviceId) !input.InputDevice {
        if (self.controllers.getPtr(id.instance_id)) |controller| {
            return .{
                .ptr = controller,
                .vtable = &sdl_controller_vtable,
            };
        }
        return SDLInputError.DeviceNotFound;
    }

    pub fn getKeyboard(self: *SDL2Backend) !input.KeyboardDevice {
        return .{
            .ptr = &self.keyboard,
            .vtable = &sdl_keyboard_vtable,
        };
    }

    pub fn getMouse(self: *SDL2Backend) !input.MouseDevice {
        return .{
            .ptr = &self.mouse,
            .vtable = &sdl_mouse_vtable,
        };
    }

    pub fn setEventCallback(self: *SDL2Backend, callback: input.DeviceEventCallback, user_data: ?*anyopaque) void {
        self.event_callback = callback;
        self.event_user_data = user_data;
    }

    pub fn asInputBackend(self: *SDL2Backend) input.InputBackend {
        return .{
            .ptr = self,
            .vtable = &backend_vtable,
        };
    }
};

// VTable implementations
const backend_vtable = input.InputBackend.VTable{
    .getName = getName,
    .init = initWrapper,
    .deinit = deinitWrapper,
    .pollEvents = pollEventsWrapper,
    .getDevices = getDevicesWrapper,
    .getDevice = getDeviceWrapper,
    .getKeyboard = getKeyboardWrapper,
    .getMouse = getMouseWrapper,
};

fn getName(_: *anyopaque) []const u8 {
    return "sdl2";
}

fn initWrapper(ptr: *anyopaque) !void {
    const self: *SDL2Backend = @ptrCast(@alignCast(ptr));
    return self.initBackend();
}

fn deinitWrapper(ptr: *anyopaque) void {
    const self: *SDL2Backend = @ptrCast(@alignCast(ptr));
    self.deinitBackend();
}

fn pollEventsWrapper(ptr: *anyopaque) !void {
    const self: *SDL2Backend = @ptrCast(@alignCast(ptr));
    return self.pollEvents();
}

fn getDevicesWrapper(ptr: *anyopaque, allocator: std.mem.Allocator) ![]input.DeviceInfo {
    const self: *SDL2Backend = @ptrCast(@alignCast(ptr));
    return self.getDevices(allocator);
}

fn getDeviceWrapper(ptr: *anyopaque, id: input.DeviceId) !input.InputDevice {
    const self: *SDL2Backend = @ptrCast(@alignCast(ptr));
    return self.getDevice(id);
}

fn getKeyboardWrapper(ptr: *anyopaque) !input.KeyboardDevice {
    const self: *SDL2Backend = @ptrCast(@alignCast(ptr));
    return self.getKeyboard();
}

fn getMouseWrapper(ptr: *anyopaque) !input.MouseDevice {
    const self: *SDL2Backend = @ptrCast(@alignCast(ptr));
    return self.getMouse();
}

// Controller VTable
const sdl_controller_vtable = input.InputDevice.VTable{
    .getInfo = controllerGetInfo,
    .getState = controllerGetState,
    .setRumble = controllerSetRumble,
    .getBatteryLevel = controllerGetBattery,
    .deinit = controllerDeinit,
};

fn controllerGetInfo(ptr: *anyopaque) input.DeviceInfo {
    const self: *SDLController = @ptrCast(@alignCast(ptr));
    return self.getInfo();
}

fn controllerGetState(ptr: *anyopaque, state: *input.InputState) !void {
    const self: *SDLController = @ptrCast(@alignCast(ptr));
    return self.getState(state);
}

fn controllerSetRumble(ptr: *anyopaque, rumble: input.RumbleValue) !void {
    const self: *SDLController = @ptrCast(@alignCast(ptr));
    return self.setRumble(rumble);
}

fn controllerGetBattery(ptr: *anyopaque) input.BatteryLevel {
    const self: *SDLController = @ptrCast(@alignCast(ptr));
    return self.getBatteryLevel();
}

fn controllerDeinit(ptr: *anyopaque) void {
    const self: *SDLController = @ptrCast(@alignCast(ptr));
    self.deinit();
}

// Keyboard VTable
const sdl_keyboard_vtable = input.KeyboardDevice.VTable{
    .getState = keyboardGetState,
    .deinit = keyboardDeinit,
};

fn keyboardGetState(ptr: *anyopaque, state: *input.KeyboardState) !void {
    const self: *SDLKeyboard = @ptrCast(@alignCast(ptr));
    return self.getState(state);
}

fn keyboardDeinit(ptr: *anyopaque) void {
    const self: *SDLKeyboard = @ptrCast(@alignCast(ptr));
    self.deinit();
}

// Mouse VTable
const sdl_mouse_vtable = input.MouseDevice.VTable{
    .getState = mouseGetState,
    .setRelativeMode = mouseSetRelativeMode,
    .deinit = mouseDeinit,
};

fn mouseGetState(ptr: *anyopaque, state: *input.MouseState) !void {
    const self: *SDLMouse = @ptrCast(@alignCast(ptr));
    return self.getState(state);
}

fn mouseSetRelativeMode(ptr: *anyopaque, enabled: bool) !void {
    const self: *SDLMouse = @ptrCast(@alignCast(ptr));
    return self.setRelativeMode(enabled);
}

fn mouseDeinit(ptr: *anyopaque) void {
    const self: *SDLMouse = @ptrCast(@alignCast(ptr));
    self.deinit();
}
