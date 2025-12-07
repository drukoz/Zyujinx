// SDL2 Common Utilities - Shared SDL2 initialization and management
// Port of Ryujinx.SDL2.Common

const std = @import("std");
const c = @cImport({
    @cInclude("SDL2/SDL.h");
});

pub const SDLError = error{
    InitFailed,
    SubsystemInitFailed,
    AlreadyInitialized,
    NotInitialized,
};

var sdl_init_count: std.atomic.Value(u32) = std.atomic.Value(u32).init(0);
var sdl_mutex: std.Thread.Mutex = .{};

/// Initialize SDL2 with specific subsystems
pub fn init(subsystems: u32) !void {
    sdl_mutex.lock();
    defer sdl_mutex.unlock();

    const count = sdl_init_count.load(.acquire);
    
    if (count == 0) {
        if (c.SDL_Init(subsystems) < 0) {
            std.log.err("SDL_Init failed: {s}", .{c.SDL_GetError()});
            return SDLError.InitFailed;
        }
    } else {
        // Initialize additional subsystems
        if (c.SDL_InitSubSystem(subsystems) < 0) {
            std.log.err("SDL_InitSubSystem failed: {s}", .{c.SDL_GetError()});
            return SDLError.SubsystemInitFailed;
        }
    }

    _ = sdl_init_count.fetchAdd(1, .acq_rel);
}

/// Quit SDL2 subsystems
pub fn quit(subsystems: u32) void {
    sdl_mutex.lock();
    defer sdl_mutex.unlock();

    const count = sdl_init_count.load(.acquire);
    if (count == 0) return;

    c.SDL_QuitSubSystem(subsystems);

    const new_count = sdl_init_count.fetchSub(1, .acq_rel) - 1;
    if (new_count == 0) {
        c.SDL_Quit();
    }
}

/// Check if SDL2 is initialized
pub fn isInitialized() bool {
    return sdl_init_count.load(.acquire) > 0;
}

/// Get SDL error string
pub fn getError() []const u8 {
    const err = c.SDL_GetError();
    return std.mem.span(err);
}

/// Clear SDL error
pub fn clearError() void {
    c.SDL_ClearError();
}

/// SDL2 subsystem flags
pub const Subsystem = struct {
    pub const timer: u32 = c.SDL_INIT_TIMER;
    pub const audio: u32 = c.SDL_INIT_AUDIO;
    pub const video: u32 = c.SDL_INIT_VIDEO;
    pub const joystick: u32 = c.SDL_INIT_JOYSTICK;
    pub const haptic: u32 = c.SDL_INIT_HAPTIC;
    pub const gamecontroller: u32 = c.SDL_INIT_GAMECONTROLLER;
    pub const events: u32 = c.SDL_INIT_EVENTS;
    pub const sensor: u32 = c.SDL_INIT_SENSOR;
    pub const everything: u32 = c.SDL_INIT_EVERYTHING;
};

/// SDL2 event types
pub const EventType = struct {
    pub const quit: u32 = c.SDL_QUIT;
    pub const key_down: u32 = c.SDL_KEYDOWN;
    pub const key_up: u32 = c.SDL_KEYUP;
    pub const mouse_motion: u32 = c.SDL_MOUSEMOTION;
    pub const mouse_button_down: u32 = c.SDL_MOUSEBUTTONDOWN;
    pub const mouse_button_up: u32 = c.SDL_MOUSEBUTTONUP;
    pub const mouse_wheel: u32 = c.SDL_MOUSEWHEEL;
    pub const controller_axis_motion: u32 = c.SDL_CONTROLLERAXISMOTION;
    pub const controller_button_down: u32 = c.SDL_CONTROLLERBUTTONDOWN;
    pub const controller_button_up: u32 = c.SDL_CONTROLLERBUTTONUP;
    pub const controller_device_added: u32 = c.SDL_CONTROLLERDEVICEADDED;
    pub const controller_device_removed: u32 = c.SDL_CONTROLLERDEVICEREMOVED;
    pub const controller_device_remapped: u32 = c.SDL_CONTROLLERDEVICEREMAPPED;
    pub const joystick_device_added: u32 = c.SDL_JOYDEVICEADDED;
    pub const joystick_device_removed: u32 = c.SDL_JOYDEVICEREMOVED;
};

/// SDL2 controller button mapping
pub const ControllerButton = struct {
    pub const invalid: c_int = c.SDL_CONTROLLER_BUTTON_INVALID;
    pub const a: c_int = c.SDL_CONTROLLER_BUTTON_A;
    pub const b: c_int = c.SDL_CONTROLLER_BUTTON_B;
    pub const x: c_int = c.SDL_CONTROLLER_BUTTON_X;
    pub const y: c_int = c.SDL_CONTROLLER_BUTTON_Y;
    pub const back: c_int = c.SDL_CONTROLLER_BUTTON_BACK;
    pub const guide: c_int = c.SDL_CONTROLLER_BUTTON_GUIDE;
    pub const start: c_int = c.SDL_CONTROLLER_BUTTON_START;
    pub const leftstick: c_int = c.SDL_CONTROLLER_BUTTON_LEFTSTICK;
    pub const rightstick: c_int = c.SDL_CONTROLLER_BUTTON_RIGHTSTICK;
    pub const leftshoulder: c_int = c.SDL_CONTROLLER_BUTTON_LEFTSHOULDER;
    pub const rightshoulder: c_int = c.SDL_CONTROLLER_BUTTON_RIGHTSHOULDER;
    pub const dpad_up: c_int = c.SDL_CONTROLLER_BUTTON_DPAD_UP;
    pub const dpad_down: c_int = c.SDL_CONTROLLER_BUTTON_DPAD_DOWN;
    pub const dpad_left: c_int = c.SDL_CONTROLLER_BUTTON_DPAD_LEFT;
    pub const dpad_right: c_int = c.SDL_CONTROLLER_BUTTON_DPAD_RIGHT;
    pub const misc1: c_int = c.SDL_CONTROLLER_BUTTON_MISC1;
    pub const paddle1: c_int = c.SDL_CONTROLLER_BUTTON_PADDLE1;
    pub const paddle2: c_int = c.SDL_CONTROLLER_BUTTON_PADDLE2;
    pub const paddle3: c_int = c.SDL_CONTROLLER_BUTTON_PADDLE3;
    pub const paddle4: c_int = c.SDL_CONTROLLER_BUTTON_PADDLE4;
    pub const touchpad: c_int = c.SDL_CONTROLLER_BUTTON_TOUCHPAD;
};

/// SDL2 controller axis mapping
pub const ControllerAxis = struct {
    pub const invalid: c_int = c.SDL_CONTROLLER_AXIS_INVALID;
    pub const leftx: c_int = c.SDL_CONTROLLER_AXIS_LEFTX;
    pub const lefty: c_int = c.SDL_CONTROLLER_AXIS_LEFTY;
    pub const rightx: c_int = c.SDL_CONTROLLER_AXIS_RIGHTX;
    pub const righty: c_int = c.SDL_CONTROLLER_AXIS_RIGHTY;
    pub const triggerleft: c_int = c.SDL_CONTROLLER_AXIS_TRIGGERLEFT;
    pub const triggerright: c_int = c.SDL_CONTROLLER_AXIS_TRIGGERRIGHT;
};

/// Normalize SDL2 axis value (-32768 to 32767) to -1.0 to 1.0
pub fn normalizeAxis(value: i16) f32 {
    return @as(f32, @floatFromInt(value)) / 32768.0;
}

/// Normalize SDL2 trigger value (0 to 32767) to 0.0 to 1.0
pub fn normalizeTrigger(value: i16) f32 {
    return @as(f32, @floatFromInt(value)) / 32767.0;
}

/// Denormalize float value to SDL2 axis range
pub fn denormalizeAxis(value: f32) i16 {
    const clamped = @max(-1.0, @min(1.0, value));
    return @intFromFloat(clamped * 32767.0);
}

/// Convert SDL keycode to scancode
pub fn getScancodeFromKey(key: c_int) c_int {
    return c.SDL_GetScancodeFromKey(key);
}

/// Convert scancode to keycode
pub fn getKeyFromScancode(scancode: c_int) c_int {
    return c.SDL_GetKeyFromScancode(scancode);
}
