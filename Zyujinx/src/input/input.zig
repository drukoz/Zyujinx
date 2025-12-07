// Zyujinx Input Module
// Port of Ryujinx.Input - Input abstraction and management system

pub const input_types = @import("input_types.zig");
pub const device = @import("device.zig");
pub const input_manager = @import("input_manager.zig");
pub const config = @import("config.zig");
pub const sdl2_input_handler = @import("sdl2_input_handler.zig");

// Re-export commonly used types
pub const Button = input_types.Button;
pub const Stick = input_types.Stick;
pub const Trigger = input_types.Trigger;
pub const Key = input_types.Key;
pub const MouseButton = input_types.MouseButton;
pub const MotionAxis = input_types.MotionAxis;
pub const StickPosition = input_types.StickPosition;
pub const MotionData = input_types.MotionData;
pub const RumbleValue = input_types.RumbleValue;
pub const DeviceType = input_types.DeviceType;
pub const ControllerType = input_types.ControllerType;
pub const DeviceCapabilities = input_types.DeviceCapabilities;
pub const BatteryLevel = input_types.BatteryLevel;
pub const InputState = input_types.InputState;
pub const KeyboardState = input_types.KeyboardState;
pub const MouseState = input_types.MouseState;

pub const DeviceId = device.DeviceId;
pub const DeviceInfo = device.DeviceInfo;
pub const InputDevice = device.InputDevice;
pub const KeyboardDevice = device.KeyboardDevice;
pub const MouseDevice = device.MouseDevice;
pub const DeviceEvent = device.DeviceEvent;
pub const DeviceEventCallback = device.DeviceEventCallback;

pub const InputBackend = input_manager.InputBackend;
pub const InputManager = input_manager.InputManager;

pub const ButtonMapping = config.ButtonMapping;
pub const StickMapping = config.StickMapping;
pub const TriggerMapping = config.TriggerMapping;
pub const InputSource = config.InputSource;
pub const DeadZoneConfig = config.DeadZoneConfig;
pub const MotionConfig = config.MotionConfig;
pub const RumbleConfig = config.RumbleConfig;
pub const InputProfile = config.InputProfile;
pub const ConfigManager = config.ConfigManager;

test {
    @import("std").testing.refAllDecls(@This());
}
