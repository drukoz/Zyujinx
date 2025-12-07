// Input Types - Core input abstraction types for Zyujinx
// Port of Ryujinx.Input

const std = @import("std");

/// Button identifiers for standard gamepad layout (Nintendo Switch style)
pub const Button = enum(u32) {
    // Face buttons
    a = 0,
    b = 1,
    x = 2,
    y = 3,

    // D-pad
    dpad_up = 4,
    dpad_down = 5,
    dpad_left = 6,
    dpad_right = 7,

    // Shoulder buttons
    l = 8,
    r = 9,
    zl = 10,
    zr = 11,

    // Analog stick buttons
    lstick = 12,
    rstick = 13,

    // System buttons
    plus = 14,
    minus = 15,
    home = 16,
    capture = 17,

    // Special
    sl = 18, // Side left (Joy-Con)
    sr = 19, // Side right (Joy-Con)

    _,
};

/// Analog stick identifiers
pub const Stick = enum(u8) {
    left = 0,
    right = 1,

    _,
};

/// Trigger identifiers
pub const Trigger = enum(u8) {
    left = 0,
    right = 1,

    _,
};

/// Keyboard key codes (subset of common keys)
pub const Key = enum(u32) {
    // Letters
    a = 4,
    b = 5,
    c = 6,
    d = 7,
    e = 8,
    f = 9,
    g = 10,
    h = 11,
    i = 12,
    j = 13,
    k = 14,
    l = 15,
    m = 16,
    n = 17,
    o = 18,
    p = 19,
    q = 20,
    r = 21,
    s = 22,
    t = 23,
    u = 24,
    v = 25,
    w = 26,
    x = 27,
    y = 28,
    z = 29,

    // Numbers
    key_1 = 30,
    key_2 = 31,
    key_3 = 32,
    key_4 = 33,
    key_5 = 34,
    key_6 = 35,
    key_7 = 36,
    key_8 = 37,
    key_9 = 38,
    key_0 = 39,

    // Function keys
    f1 = 58,
    f2 = 59,
    f3 = 60,
    f4 = 61,
    f5 = 62,
    f6 = 63,
    f7 = 64,
    f8 = 65,
    f9 = 66,
    f10 = 67,
    f11 = 68,
    f12 = 69,

    // Control keys
    enter = 40,
    escape = 41,
    backspace = 42,
    tab = 43,
    space = 44,
    left_shift = 225,
    right_shift = 229,
    left_ctrl = 224,
    right_ctrl = 228,
    left_alt = 226,
    right_alt = 230,

    // Arrow keys
    right = 79,
    left = 80,
    down = 81,
    up = 82,

    _,
};

/// Mouse button identifiers
pub const MouseButton = enum(u8) {
    left = 0,
    middle = 1,
    right = 2,
    button_4 = 3,
    button_5 = 4,

    _,
};

/// Motion sensor axis
pub const MotionAxis = enum(u8) {
    gyro_pitch = 0,
    gyro_yaw = 1,
    gyro_roll = 2,
    accel_x = 3,
    accel_y = 4,
    accel_z = 5,

    _,
};

/// Two-dimensional analog stick state
pub const StickPosition = struct {
    x: f32, // -1.0 to 1.0
    y: f32, // -1.0 to 1.0

    pub fn zero() StickPosition {
        return .{ .x = 0.0, .y = 0.0 };
    }

    pub fn magnitude(self: StickPosition) f32 {
        return @sqrt(self.x * self.x + self.y * self.y);
    }

    pub fn clamp(self: *StickPosition) void {
        self.x = @max(-1.0, @min(1.0, self.x));
        self.y = @max(-1.0, @min(1.0, self.y));
    }
};

/// Three-axis motion sensor data
pub const MotionData = struct {
    gyro: [3]f32, // Pitch, Yaw, Roll in degrees/second
    accel: [3]f32, // X, Y, Z in G-forces
    timestamp_us: u64,

    pub fn zero() MotionData {
        return .{
            .gyro = [_]f32{ 0.0, 0.0, 0.0 },
            .accel = [_]f32{ 0.0, 0.0, 0.0 },
            .timestamp_us = 0,
        };
    }
};

/// Rumble/haptic feedback parameters
pub const RumbleValue = struct {
    low_frequency: f32, // 0.0 to 1.0
    high_frequency: f32, // 0.0 to 1.0
    low_amplitude: f32, // 0.0 to 1.0
    high_amplitude: f32, // 0.0 to 1.0

    pub fn zero() RumbleValue {
        return .{
            .low_frequency = 0.0,
            .high_frequency = 0.0,
            .low_amplitude = 0.0,
            .high_amplitude = 0.0,
        };
    }

    pub fn simple(amplitude: f32) RumbleValue {
        return .{
            .low_frequency = 160.0,
            .high_frequency = 320.0,
            .low_amplitude = amplitude,
            .high_amplitude = amplitude,
        };
    }
};

/// Input device type
pub const DeviceType = enum {
    controller,
    keyboard,
    mouse,
    motion,
};

/// Controller type categorization
pub const ControllerType = enum {
    handheld, // Undocked mode with all controls
    joy_con_pair, // Paired left + right Joy-Cons
    joy_con_left,
    joy_con_right,
    pro_controller,
    generic, // Generic gamepad

    pub fn hasLeftStick(self: ControllerType) bool {
        return self != .joy_con_right;
    }

    pub fn hasRightStick(self: ControllerType) bool {
        return self != .joy_con_left;
    }
};

/// Input device capabilities flags
pub const DeviceCapabilities = packed struct {
    has_buttons: bool = false,
    has_analog_sticks: bool = false,
    has_triggers: bool = false,
    has_motion: bool = false,
    has_rumble: bool = false,
    has_battery: bool = false,
    _padding: u26 = 0,
};

/// Battery status for wireless controllers
pub const BatteryLevel = enum(u8) {
    unknown = 0,
    empty = 1,
    low = 2,
    medium = 3,
    full = 4,
    charging = 5,
};

/// Input state snapshot for a single device
pub const InputState = struct {
    buttons: std.bit_set.IntegerBitSet(32) = std.bit_set.IntegerBitSet(32).initEmpty(),
    left_stick: StickPosition = StickPosition.zero(),
    right_stick: StickPosition = StickPosition.zero(),
    left_trigger: f32 = 0.0,
    right_trigger: f32 = 0.0,
    motion: MotionData = MotionData.zero(),
    timestamp_ns: u64 = 0,

    pub fn isPressed(self: *const InputState, button: Button) bool {
        return self.buttons.isSet(@intFromEnum(button));
    }

    pub fn setPressed(self: *InputState, button: Button, pressed: bool) void {
        if (pressed) {
            self.buttons.set(@intFromEnum(button));
        } else {
            self.buttons.unset(@intFromEnum(button));
        }
    }

    pub fn reset(self: *InputState) void {
        self.buttons = std.bit_set.IntegerBitSet(32).initEmpty();
        self.left_stick = StickPosition.zero();
        self.right_stick = StickPosition.zero();
        self.left_trigger = 0.0;
        self.right_trigger = 0.0;
        self.motion = MotionData.zero();
    }
};

/// Keyboard state snapshot
pub const KeyboardState = struct {
    keys: std.bit_set.DynamicBitSet,
    modifier_shift: bool = false,
    modifier_ctrl: bool = false,
    modifier_alt: bool = false,
    modifier_super: bool = false,

    pub fn init(allocator: std.mem.Allocator) !KeyboardState {
        return .{ .keys = try std.bit_set.DynamicBitSet.initEmpty(allocator, 256) };
    }

    pub fn deinit(self: *KeyboardState) void {
        self.keys.deinit();
    }

    pub fn isPressed(self: *const KeyboardState, key: Key) bool {
        const key_code = @intFromEnum(key);
        if (key_code >= 256) return false;
        return self.keys.isSet(key_code);
    }

    pub fn setPressed(self: *KeyboardState, key: Key, pressed: bool) void {
        const key_code = @intFromEnum(key);
        if (key_code >= 256) return;
        if (pressed) {
            self.keys.set(key_code);
        } else {
            self.keys.unset(key_code);
        }
    }

    pub fn reset(self: *KeyboardState) void {
        self.keys.setRangeValue(.{ .start = 0, .end = 256 }, false);
        self.modifier_shift = false;
        self.modifier_ctrl = false;
        self.modifier_alt = false;
        self.modifier_super = false;
    }
};

/// Mouse state snapshot
pub const MouseState = struct {
    buttons: std.bit_set.IntegerBitSet(8) = std.bit_set.IntegerBitSet(8).initEmpty(),
    position_x: i32 = 0,
    position_y: i32 = 0,
    scroll_x: f32 = 0.0,
    scroll_y: f32 = 0.0,
    delta_x: i32 = 0,
    delta_y: i32 = 0,

    pub fn isPressed(self: *const MouseState, button: MouseButton) bool {
        return self.buttons.isSet(@intFromEnum(button));
    }

    pub fn setPressed(self: *MouseState, button: MouseButton, pressed: bool) void {
        if (pressed) {
            self.buttons.set(@intFromEnum(button));
        } else {
            self.buttons.unset(@intFromEnum(button));
        }
    }

    pub fn reset(self: *MouseState) void {
        self.buttons = std.bit_set.IntegerBitSet(8).initEmpty();
        self.scroll_x = 0.0;
        self.scroll_y = 0.0;
        self.delta_x = 0;
        self.delta_y = 0;
    }
};
