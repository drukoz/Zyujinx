//! SDL2 Input Handler
//! Maps SDL2 controller/keyboard events to Switch HID format

const std = @import("std");
const ui = @import("ui");
const sdl = ui.sdl2;
const c = sdl.c;
const hle = @import("hle");
const HidManager = hle.HidManager;
const ControllerState = hle.services.hid.ControllerState;

/// Button mapping from SDL to Switch
pub const ButtonMap = struct {
    sdl_button: c_int,
    switch_bit: u64,
};

// Switch button bits (matches HID specification)
pub const SwitchButton = struct {
    pub const A: u64 = 1 << 0;
    pub const B: u64 = 1 << 1;
    pub const X: u64 = 1 << 2;
    pub const Y: u64 = 1 << 3;
    pub const L_STICK: u64 = 1 << 4;
    pub const R_STICK: u64 = 1 << 5;
    pub const L: u64 = 1 << 6;
    pub const R: u64 = 1 << 7;
    pub const ZL: u64 = 1 << 8;
    pub const ZR: u64 = 1 << 9;
    pub const PLUS: u64 = 1 << 10;
    pub const MINUS: u64 = 1 << 11;
    pub const DLEFT: u64 = 1 << 12;
    pub const DUP: u64 = 1 << 13;
    pub const DRIGHT: u64 = 1 << 14;
    pub const DDOWN: u64 = 1 << 15;
    pub const L_STICK_LEFT: u64 = 1 << 16;
    pub const L_STICK_UP: u64 = 1 << 17;
    pub const L_STICK_RIGHT: u64 = 1 << 18;
    pub const L_STICK_DOWN: u64 = 1 << 19;
    pub const R_STICK_LEFT: u64 = 1 << 20;
    pub const R_STICK_UP: u64 = 1 << 21;
    pub const R_STICK_RIGHT: u64 = 1 << 22;
    pub const R_STICK_DOWN: u64 = 1 << 23;
};

// Button mapping table
const button_mappings = [_]ButtonMap{
    .{ .sdl_button = c.SDL_CONTROLLER_BUTTON_A, .switch_bit = SwitchButton.A },
    .{ .sdl_button = c.SDL_CONTROLLER_BUTTON_B, .switch_bit = SwitchButton.B },
    .{ .sdl_button = c.SDL_CONTROLLER_BUTTON_X, .switch_bit = SwitchButton.X },
    .{ .sdl_button = c.SDL_CONTROLLER_BUTTON_Y, .switch_bit = SwitchButton.Y },
    .{ .sdl_button = c.SDL_CONTROLLER_BUTTON_LEFTSTICK, .switch_bit = SwitchButton.L_STICK },
    .{ .sdl_button = c.SDL_CONTROLLER_BUTTON_RIGHTSTICK, .switch_bit = SwitchButton.R_STICK },
    .{ .sdl_button = c.SDL_CONTROLLER_BUTTON_LEFTSHOULDER, .switch_bit = SwitchButton.L },
    .{ .sdl_button = c.SDL_CONTROLLER_BUTTON_RIGHTSHOULDER, .switch_bit = SwitchButton.R },
    .{ .sdl_button = c.SDL_CONTROLLER_BUTTON_START, .switch_bit = SwitchButton.PLUS },
    .{ .sdl_button = c.SDL_CONTROLLER_BUTTON_BACK, .switch_bit = SwitchButton.MINUS },
    .{ .sdl_button = c.SDL_CONTROLLER_BUTTON_DPAD_LEFT, .switch_bit = SwitchButton.DLEFT },
    .{ .sdl_button = c.SDL_CONTROLLER_BUTTON_DPAD_UP, .switch_bit = SwitchButton.DUP },
    .{ .sdl_button = c.SDL_CONTROLLER_BUTTON_DPAD_RIGHT, .switch_bit = SwitchButton.DRIGHT },
    .{ .sdl_button = c.SDL_CONTROLLER_BUTTON_DPAD_DOWN, .switch_bit = SwitchButton.DDOWN },
};

pub const SDL2InputHandler = struct {
    controller: ?*c.SDL_GameController,
    button_state: u64,
    left_stick_x: i16,
    left_stick_y: i16,
    right_stick_x: i16,
    right_stick_y: i16,

    pub fn init() SDL2InputHandler {
        // Initialize game controller subsystem
        if (c.SDL_InitSubSystem(c.SDL_INIT_GAMECONTROLLER) != 0) {
            std.log.warn("SDL_InitSubSystem(GAMECONTROLLER) failed: {s}", .{c.SDL_GetError()});
        }

        // Try to open first available controller
        var controller: ?*c.SDL_GameController = null;
        var i: c_int = 0;
        while (i < c.SDL_NumJoysticks()) : (i += 1) {
            if (c.SDL_IsGameController(i) != 0) {
                controller = c.SDL_GameControllerOpen(i);
                if (controller != null) {
                    const name = c.SDL_GameControllerName(controller);
                    std.log.info("[SDL2Input] Opened controller: {s}", .{name});
                    break;
                }
            }
        }

        if (controller == null) {
            std.log.info("[SDL2Input] No game controller found, using keyboard", .{});
        }

        return .{
            .controller = controller,
            .button_state = 0,
            .left_stick_x = 0,
            .left_stick_y = 0,
            .right_stick_x = 0,
            .right_stick_y = 0,
        };
    }

    pub fn deinit(self: *SDL2InputHandler) void {
        if (self.controller) |ctrl| {
            c.SDL_GameControllerClose(ctrl);
        }
    }

    /// Process SDL events and update controller state
    pub fn processEvents(self: *SDL2InputHandler, event: *const c.SDL_Event) void {
        switch (event.type) {
            c.SDL_CONTROLLERBUTTONDOWN, c.SDL_CONTROLLERBUTTONUP => {
                const button_event: *const c.SDL_ControllerButtonEvent = @ptrCast(&event.cbutton);
                const is_pressed = event.type == c.SDL_CONTROLLERBUTTONDOWN;
                
                // Find matching button
                for (button_mappings) |mapping| {
                    if (button_event.button == mapping.sdl_button) {
                        if (is_pressed) {
                            self.button_state |= mapping.switch_bit;
                        } else {
                            self.button_state &= ~mapping.switch_bit;
                        }
                        break;
                    }
                }
            },

            c.SDL_CONTROLLERAXISMOTION => {
                const axis_event: *const c.SDL_ControllerAxisEvent = @ptrCast(&event.caxis);
                const value = axis_event.value;

                switch (axis_event.axis) {
                    c.SDL_CONTROLLER_AXIS_LEFTX => self.left_stick_x = value,
                    c.SDL_CONTROLLER_AXIS_LEFTY => self.left_stick_y = value,
                    c.SDL_CONTROLLER_AXIS_RIGHTX => self.right_stick_x = value,
                    c.SDL_CONTROLLER_AXIS_RIGHTY => self.right_stick_y = value,
                    c.SDL_CONTROLLER_AXIS_TRIGGERLEFT => {
                        // Map trigger to ZL button
                        if (value > 16384) { // > 50% pressed
                            self.button_state |= SwitchButton.ZL;
                        } else {
                            self.button_state &= ~SwitchButton.ZL;
                        }
                    },
                    c.SDL_CONTROLLER_AXIS_TRIGGERRIGHT => {
                        // Map trigger to ZR button
                        if (value > 16384) { // > 50% pressed
                            self.button_state |= SwitchButton.ZR;
                        } else {
                            self.button_state &= ~SwitchButton.ZR;
                        }
                    },
                    else => {},
                }
            },

            // Keyboard fallback
            c.SDL_KEYDOWN, c.SDL_KEYUP => {
                if (self.controller != null) return; // Only use keyboard if no controller

                const key_event: *const c.SDL_KeyboardEvent = @ptrCast(&event.key);
                const is_pressed = event.type == c.SDL_KEYDOWN;

                const button_bit: ?u64 = switch (key_event.keysym.sym) {
                    c.SDLK_a => SwitchButton.B,
                    c.SDLK_s => SwitchButton.A,
                    c.SDLK_z => SwitchButton.Y,
                    c.SDLK_x => SwitchButton.X,
                    c.SDLK_q => SwitchButton.L,
                    c.SDLK_e => SwitchButton.R,
                    c.SDLK_1 => SwitchButton.ZL,
                    c.SDLK_3 => SwitchButton.ZR,
                    c.SDLK_RETURN => SwitchButton.PLUS,
                    c.SDLK_BACKSPACE => SwitchButton.MINUS,
                    c.SDLK_UP => SwitchButton.DUP,
                    c.SDLK_DOWN => SwitchButton.DDOWN,
                    c.SDLK_LEFT => SwitchButton.DLEFT,
                    c.SDLK_RIGHT => SwitchButton.DRIGHT,
                    else => null,
                };

                if (button_bit) |bit| {
                    if (is_pressed) {
                        self.button_state |= bit;
                    } else {
                        self.button_state &= ~bit;
                    }
                }

                // WASD for left stick
                const kbd_state = c.SDL_GetKeyboardState(null);
                const stick_value: i16 = 20000; // Analog value for digital input
                
                self.left_stick_x = 0;
                self.left_stick_y = 0;
                
                if (kbd_state[c.SDL_SCANCODE_W] != 0) self.left_stick_y -= stick_value;
                if (kbd_state[c.SDL_SCANCODE_S] != 0) self.left_stick_y += stick_value;
                if (kbd_state[c.SDL_SCANCODE_A] != 0) self.left_stick_x -= stick_value;
                if (kbd_state[c.SDL_SCANCODE_D] != 0) self.left_stick_x += stick_value;
            },

            else => {},
        }
    }

    /// Get current controller state in Switch HID format
    pub fn getControllerState(self: *const SDL2InputHandler) ControllerState {
        return .{
            .timestamp = @intCast(std.time.nanoTimestamp()),
            .buttons = @bitCast(self.button_state),
            .joystick_left_x = self.left_stick_x,
            .joystick_left_y = -self.left_stick_y, // Invert Y axis
            .joystick_right_x = self.right_stick_x,
            .joystick_right_y = -self.right_stick_y, // Invert Y axis
            .connection_state = 1, // Always connected
        };
    }

    /// Update HID manager with current input state
    pub fn updateHidManager(self: *const SDL2InputHandler, hid_manager: *HidManager) !void {
        const state = self.getControllerState();
        try hid_manager.updateController(0, state); // Controller index 0
    }
};
