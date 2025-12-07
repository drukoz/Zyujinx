// Graphics Device
// GPU register and device state management

pub const device_state = @import("device/device_state.zig");

pub const IDeviceState = device_state.IDeviceState;
pub const RwCallback = device_state.RwCallback;
pub const DeviceState = device_state.DeviceState;
pub const ISynchronizationManager = device_state.ISynchronizationManager;
pub const DeviceMemoryManager = device_state.DeviceMemoryManager;

test {
    @import("std").testing.refAllDecls(@This());
}
