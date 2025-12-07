// Settings service (set) - System settings management
// Based on Ryujinx's set service implementation

const std = @import("std");
const Allocator = std.mem.Allocator;

/// Language code (ISO 639-1)
pub const LanguageCode = enum(u64) {
    japanese = 0x616A,
    american_english = 0x6E65_2D_7375,
    french = 0x7266,
    german = 0x6564,
    italian = 0x7469,
    spanish = 0x7365,
    chinese = 0x687A,
    korean = 0x6F6B,
    dutch = 0x6C6E,
    portuguese = 0x7470,
    russian = 0x7572,
    
    pub fn toString(self: LanguageCode) []const u8 {
        return switch (self) {
            .japanese => "ja",
            .american_english => "en-US",
            .french => "fr",
            .german => "de",
            .italian => "it",
            .spanish => "es",
            .chinese => "zh",
            .korean => "ko",
            .dutch => "nl",
            .portuguese => "pt",
            .russian => "ru",
        };
    }
};

/// Region code
pub const RegionCode = enum(u32) {
    japan = 0,
    usa = 1,
    europe = 2,
    australia = 3,
    china = 4,
    korea = 5,
    taiwan = 6,
};

/// Color set (UI theme)
pub const ColorSet = enum(u32) {
    basic_white = 0,
    basic_black = 1,
};

/// TV resolution
pub const TvResolution = enum(u32) {
    auto = 0,
    resolution_1080p = 1,
    resolution_720p = 2,
    resolution_480p = 3,
};

/// RGB color
pub const RgbColor = struct {
    r: f32,
    g: f32,
    b: f32,
    
    pub fn init(r: f32, g: f32, b: f32) RgbColor {
        return RgbColor{ .r = r, .g = g, .b = b };
    }
};

/// Notification settings
pub const NotificationSettings = struct {
    volume: u8,
    start_time_hour: u8,
    start_time_minute: u8,
    end_time_hour: u8,
    end_time_minute: u8,
    
    pub fn init() NotificationSettings {
        return NotificationSettings{
            .volume = 100,
            .start_time_hour = 0,
            .start_time_minute = 0,
            .end_time_hour = 23,
            .end_time_minute = 59,
        };
    }
};

/// Settings Manager
pub const SettingsManager = struct {
    allocator: Allocator,
    language_code: LanguageCode,
    region_code: RegionCode,
    color_set: ColorSet,
    tv_resolution: TvResolution,
    notification_settings: NotificationSettings,
    backlight_level: u8,
    vibration_enabled: bool,
    
    pub fn init(allocator: Allocator) SettingsManager {
        return SettingsManager{
            .allocator = allocator,
            .language_code = .american_english,
            .region_code = .usa,
            .color_set = .basic_white,
            .tv_resolution = .resolution_1080p,
            .notification_settings = NotificationSettings.init(),
            .backlight_level = 100,
            .vibration_enabled = true,
        };
    }
    
    pub fn deinit(self: *SettingsManager) void {
        _ = self;
    }
    
    /// Get system language
    pub fn getLanguageCode(self: *SettingsManager) LanguageCode {
        return self.language_code;
    }
    
    /// Set system language
    pub fn setLanguageCode(self: *SettingsManager, language: LanguageCode) void {
        self.language_code = language;
    }
    
    /// Get region code
    pub fn getRegionCode(self: *SettingsManager) RegionCode {
        return self.region_code;
    }
    
    /// Set region code
    pub fn setRegionCode(self: *SettingsManager, region: RegionCode) void {
        self.region_code = region;
    }
    
    /// Get color set
    pub fn getColorSet(self: *SettingsManager) ColorSet {
        return self.color_set;
    }
    
    /// Set color set
    pub fn setColorSet(self: *SettingsManager, color_set: ColorSet) void {
        self.color_set = color_set;
    }
    
    /// Get TV resolution
    pub fn getTvResolution(self: *SettingsManager) TvResolution {
        return self.tv_resolution;
    }
    
    /// Set TV resolution
    pub fn setTvResolution(self: *SettingsManager, resolution: TvResolution) void {
        self.tv_resolution = resolution;
    }
    
    /// Get backlight level (0-100)
    pub fn getBacklightLevel(self: *SettingsManager) u8 {
        return self.backlight_level;
    }
    
    /// Set backlight level (0-100)
    pub fn setBacklightLevel(self: *SettingsManager, level: u8) !void {
        if (level > 100) return error.InvalidLevel;
        self.backlight_level = level;
    }
    
    /// Check if vibration is enabled
    pub fn isVibrationEnabled(self: *SettingsManager) bool {
        return self.vibration_enabled;
    }
    
    /// Set vibration enabled
    pub fn setVibrationEnabled(self: *SettingsManager, enabled: bool) void {
        self.vibration_enabled = enabled;
    }
};

test "SettingsManager language" {
    const allocator = std.testing.allocator;
    var settings = SettingsManager.init(allocator);
    defer settings.deinit();
    
    settings.setLanguageCode(.japanese);
    try std.testing.expectEqual(LanguageCode.japanese, settings.getLanguageCode());
}

test "SettingsManager backlight" {
    const allocator = std.testing.allocator;
    var settings = SettingsManager.init(allocator);
    defer settings.deinit();
    
    try settings.setBacklightLevel(50);
    try std.testing.expectEqual(@as(u8, 50), settings.getBacklightLevel());
    
    // Should error on invalid level
    const result = settings.setBacklightLevel(150);
    try std.testing.expectError(error.InvalidLevel, result);
}
