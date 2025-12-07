// Input Configuration - Button mapping and controller profiles
// Port of Ryujinx.Input configuration

const std = @import("std");
const input_types = @import("input_types.zig");

/// Button mapping entry - maps a source input to a target button
pub const ButtonMapping = struct {
    source: InputSource,
    target: input_types.Button,
    invert: bool = false,
};

/// Analog stick mapping entry
pub const StickMapping = struct {
    source_x: InputSource,
    source_y: InputSource,
    target: input_types.Stick,
    deadzone: f32 = 0.1,
    range: f32 = 1.0,
    invert_x: bool = false,
    invert_y: bool = false,
};

/// Trigger mapping entry
pub const TriggerMapping = struct {
    source: InputSource,
    target: input_types.Trigger,
    threshold: f32 = 0.0,
};

/// Input source union - where an input comes from
pub const InputSource = union(enum) {
    button: input_types.Button,
    key: input_types.Key,
    mouse_button: input_types.MouseButton,
    stick_axis: struct {
        stick: input_types.Stick,
        axis: Axis,
        threshold: f32,
    },
    trigger: input_types.Trigger,

    pub const Axis = enum {
        x,
        y,
    };
};

/// Dead zone configuration for analog inputs
pub const DeadZoneConfig = struct {
    inner: f32 = 0.1, // Inner dead zone (0.0 to 1.0)
    outer: f32 = 0.95, // Outer dead zone (0.0 to 1.0)

    pub fn apply(self: DeadZoneConfig, value: f32) f32 {
        const abs_val = @abs(value);
        const sign: f32 = if (value >= 0.0) 1.0 else -1.0;

        if (abs_val < self.inner) {
            return 0.0;
        }

        if (abs_val > self.outer) {
            return sign;
        }

        // Map to range [0, 1]
        const normalized = (abs_val - self.inner) / (self.outer - self.inner);
        return sign * normalized;
    }

    pub fn applyToStick(self: DeadZoneConfig, stick: *input_types.StickPosition) void {
        const magnitude = stick.magnitude();

        if (magnitude < self.inner) {
            stick.x = 0.0;
            stick.y = 0.0;
            return;
        }

        if (magnitude > self.outer) {
            const scale = 1.0 / magnitude;
            stick.x *= scale;
            stick.y *= scale;
            return;
        }

        const scale = (magnitude - self.inner) / (self.outer - self.inner) / magnitude;
        stick.x *= scale;
        stick.y *= scale;
    }
};

/// Motion control configuration
pub const MotionConfig = struct {
    enabled: bool = true,
    gyro_sensitivity: f32 = 1.0,
    accel_sensitivity: f32 = 1.0,
    gyro_deadzone: f32 = 0.01,
    accel_deadzone: f32 = 0.01,
};

/// Rumble configuration
pub const RumbleConfig = struct {
    enabled: bool = true,
    strength: f32 = 1.0, // 0.0 to 1.0
};

/// Input profile for a controller
pub const InputProfile = struct {
    name: []const u8,
    controller_type: input_types.ControllerType,
    button_mappings: std.ArrayList(ButtonMapping),
    stick_mappings: std.ArrayList(StickMapping),
    trigger_mappings: std.ArrayList(TriggerMapping),
    deadzone_config: DeadZoneConfig,
    motion_config: MotionConfig,
    rumble_config: RumbleConfig,
    allocator: std.mem.Allocator,

    pub fn init(allocator: std.mem.Allocator, name: []const u8, controller_type: input_types.ControllerType) !InputProfile {
        const name_copy = try allocator.dupe(u8, name);
        return .{
            .name = name_copy,
            .controller_type = controller_type,
            .button_mappings = std.ArrayList(ButtonMapping).init(allocator),
            .stick_mappings = std.ArrayList(StickMapping).init(allocator),
            .trigger_mappings = std.ArrayList(TriggerMapping).init(allocator),
            .deadzone_config = .{},
            .motion_config = .{},
            .rumble_config = .{},
            .allocator = allocator,
        };
    }

    pub fn deinit(self: *InputProfile) void {
        self.allocator.free(self.name);
        self.button_mappings.deinit();
        self.stick_mappings.deinit();
        self.trigger_mappings.deinit();
    }

    /// Add a button mapping to this profile
    pub fn addButtonMapping(self: *InputProfile, mapping: ButtonMapping) !void {
        try self.button_mappings.append(mapping);
    }

    /// Add a stick mapping to this profile
    pub fn addStickMapping(self: *InputProfile, mapping: StickMapping) !void {
        try self.stick_mappings.append(mapping);
    }

    /// Add a trigger mapping to this profile
    pub fn addTriggerMapping(self: *InputProfile, mapping: TriggerMapping) !void {
        try self.trigger_mappings.append(mapping);
    }

    /// Create a default Pro Controller profile
    pub fn createDefaultProController(allocator: std.mem.Allocator) !InputProfile {
        var profile = try InputProfile.init(allocator, "Default Pro Controller", .pro_controller);
        errdefer profile.deinit();

        // Direct button mappings (1:1)
        const buttons = [_]input_types.Button{
            .a, .b, .x, .y,
            .dpad_up, .dpad_down, .dpad_left, .dpad_right,
            .l, .r, .zl, .zr,
            .lstick, .rstick,
            .plus, .minus, .home, .capture,
        };

        for (buttons) |button| {
            try profile.addButtonMapping(.{
                .source = .{ .button = button },
                .target = button,
            });
        }

        // Stick mappings
        try profile.addStickMapping(.{
            .source_x = .{ .stick_axis = .{ .stick = .left, .axis = .x, .threshold = 0.0 } },
            .source_y = .{ .stick_axis = .{ .stick = .left, .axis = .y, .threshold = 0.0 } },
            .target = .left,
            .deadzone = 0.1,
        });

        try profile.addStickMapping(.{
            .source_x = .{ .stick_axis = .{ .stick = .right, .axis = .x, .threshold = 0.0 } },
            .source_y = .{ .stick_axis = .{ .stick = .right, .axis = .y, .threshold = 0.0 } },
            .target = .right,
            .deadzone = 0.1,
        });

        // Trigger mappings
        try profile.addTriggerMapping(.{
            .source = .{ .trigger = .left },
            .target = .left,
            .threshold = 0.0,
        });

        try profile.addTriggerMapping(.{
            .source = .{ .trigger = .right },
            .target = .right,
            .threshold = 0.0,
        });

        return profile;
    }

    /// Create a default keyboard profile
    pub fn createDefaultKeyboard(allocator: std.mem.Allocator) !InputProfile {
        var profile = try InputProfile.init(allocator, "Default Keyboard", .pro_controller);
        errdefer profile.deinit();

        // Standard WASD + arrow key mappings
        try profile.addButtonMapping(.{ .source = .{ .key = .z }, .target = .a });
        try profile.addButtonMapping(.{ .source = .{ .key = .x }, .target = .b });
        try profile.addButtonMapping(.{ .source = .{ .key = .c }, .target = .x });
        try profile.addButtonMapping(.{ .source = .{ .key = .v }, .target = .y });

        try profile.addButtonMapping(.{ .source = .{ .key = .up }, .target = .dpad_up });
        try profile.addButtonMapping(.{ .source = .{ .key = .down }, .target = .dpad_down });
        try profile.addButtonMapping(.{ .source = .{ .key = .left }, .target = .dpad_left });
        try profile.addButtonMapping(.{ .source = .{ .key = .right }, .target = .dpad_right });

        try profile.addButtonMapping(.{ .source = .{ .key = .q }, .target = .l });
        try profile.addButtonMapping(.{ .source = .{ .key = .e }, .target = .r });
        try profile.addButtonMapping(.{ .source = .{ .key = .key_1 }, .target = .zl });
        try profile.addButtonMapping(.{ .source = .{ .key = .key_3 }, .target = .zr });

        try profile.addButtonMapping(.{ .source = .{ .key = .f }, .target = .lstick });
        try profile.addButtonMapping(.{ .source = .{ .key = .h }, .target = .rstick });

        try profile.addButtonMapping(.{ .source = .{ .key = .enter }, .target = .plus });
        try profile.addButtonMapping(.{ .source = .{ .key = .backspace }, .target = .minus });
        try profile.addButtonMapping(.{ .source = .{ .key = .escape }, .target = .home });
        try profile.addButtonMapping(.{ .source = .{ .key = .f12 }, .target = .capture });

        return profile;
    }
};

/// Configuration manager for input profiles
pub const ConfigManager = struct {
    profiles: std.StringHashMap(InputProfile),
    allocator: std.mem.Allocator,
    active_profile: ?[]const u8,

    pub fn init(allocator: std.mem.Allocator) ConfigManager {
        return .{
            .profiles = std.StringHashMap(InputProfile).init(allocator),
            .allocator = allocator,
            .active_profile = null,
        };
    }

    pub fn deinit(self: *ConfigManager) void {
        var iter = self.profiles.iterator();
        while (iter.next()) |entry| {
            var profile = entry.value_ptr;
            profile.deinit();
        }
        self.profiles.deinit();

        if (self.active_profile) |name| {
            self.allocator.free(name);
        }
    }

    /// Add a profile to the manager
    pub fn addProfile(self: *ConfigManager, profile: InputProfile) !void {
        try self.profiles.put(profile.name, profile);
    }

    /// Get a profile by name
    pub fn getProfile(self: *ConfigManager, name: []const u8) ?*InputProfile {
        return self.profiles.getPtr(name);
    }

    /// Set the active profile
    pub fn setActiveProfile(self: *ConfigManager, name: []const u8) !void {
        if (!self.profiles.contains(name)) {
            return error.ProfileNotFound;
        }

        if (self.active_profile) |old_name| {
            self.allocator.free(old_name);
        }

        self.active_profile = try self.allocator.dupe(u8, name);
    }

    /// Get the currently active profile
    pub fn getActiveProfile(self: *ConfigManager) ?*InputProfile {
        if (self.active_profile) |name| {
            return self.getProfile(name);
        }
        return null;
    }

    /// Load default profiles
    pub fn loadDefaults(self: *ConfigManager) !void {
        const pro_profile = try InputProfile.createDefaultProController(self.allocator);
        try self.addProfile(pro_profile);

        const kb_profile = try InputProfile.createDefaultKeyboard(self.allocator);
        try self.addProfile(kb_profile);

        try self.setActiveProfile("Default Pro Controller");
    }
};
