// Shared Font (pl) service - System font management
// Based on Ryujinx's pl service implementation

const std = @import("std");
const Allocator = std.mem.Allocator;

/// Shared font type
pub const SharedFontType = enum(u32) {
    japanese_ext = 0,
    simplified_chinese_ext = 1,
    traditional_chinese_ext = 2,
    korean_ext = 3,
    standard = 4,
    nintendo_ext = 5,
};

/// Font information
pub const FontInfo = struct {
    font_type: SharedFontType,
    offset: u32,
    size: u32,
    
    pub fn init(font_type: SharedFontType, offset: u32, size: u32) FontInfo {
        return FontInfo{
            .font_type = font_type,
            .offset = offset,
            .size = size,
        };
    }
};

/// Shared font data
pub const SharedFont = struct {
    font_type: SharedFontType,
    data: []u8,
    allocator: Allocator,
    
    pub fn init(allocator: Allocator, font_type: SharedFontType, size: usize) !SharedFont {
        const data = try allocator.alloc(u8, size);
        @memset(data, 0);
        
        return SharedFont{
            .font_type = font_type,
            .data = data,
            .allocator = allocator,
        };
    }
    
    pub fn deinit(self: *SharedFont) void {
        self.allocator.free(self.data);
    }
};

/// Font Manager
pub const FontManager = struct {
    allocator: Allocator,
    fonts: [6]?SharedFont,
    shared_memory_size: u32,
    
    pub fn init(allocator: Allocator) FontManager {
        return FontManager{
            .allocator = allocator,
            .fonts = [_]?SharedFont{null} ** 6,
            .shared_memory_size = 0x1100000, // Default 17 MB
        };
    }
    
    pub fn deinit(self: *FontManager) void {
        for (&self.fonts) |*font_opt| {
            if (font_opt.*) |*font| {
                font.deinit();
            }
        }
    }
    
    /// Load a font
    pub fn loadFont(self: *FontManager, font_type: SharedFontType, size: usize) !void {
        const idx: usize = @intFromEnum(font_type);
        
        // Clean up existing font if present
        if (self.fonts[idx]) |*existing| {
            existing.deinit();
        }
        
        const font = try SharedFont.init(self.allocator, font_type, size);
        self.fonts[idx] = font;
    }
    
    /// Get font by type
    pub fn getFont(self: *FontManager, font_type: SharedFontType) ?*SharedFont {
        const idx: usize = @intFromEnum(font_type);
        if (self.fonts[idx]) |*font| {
            return font;
        }
        return null;
    }
    
    /// Get font info
    pub fn getFontInfo(self: *FontManager, font_type: SharedFontType) ?FontInfo {
        const idx: usize = @intFromEnum(font_type);
        if (self.fonts[idx]) |font| {
            // Calculate offset based on previous fonts
            var offset: u32 = 0;
            var i: usize = 0;
            while (i < idx) : (i += 1) {
                if (self.fonts[i]) |prev_font| {
                    offset += @intCast(prev_font.data.len);
                }
            }
            
            return FontInfo.init(font_type, offset, @intCast(font.data.len));
        }
        return null;
    }
    
    /// Get shared memory size
    pub fn getSharedMemorySize(self: *FontManager) u32 {
        return self.shared_memory_size;
    }
    
    /// Load all standard fonts
    pub fn loadStandardFonts(self: *FontManager) !void {
        // Standard font sizes (approximate)
        try self.loadFont(.standard, 0x1100000);
        try self.loadFont(.simplified_chinese_ext, 0x800000);
        try self.loadFont(.traditional_chinese_ext, 0x800000);
        try self.loadFont(.korean_ext, 0x800000);
        try self.loadFont(.japanese_ext, 0x800000);
        try self.loadFont(.nintendo_ext, 0x200000);
    }
};

test "FontManager load font" {
    const allocator = std.testing.allocator;
    var fm = FontManager.init(allocator);
    defer fm.deinit();
    
    try fm.loadFont(.standard, 1024);
    const font = fm.getFont(.standard);
    try std.testing.expect(font != null);
    try std.testing.expectEqual(@as(usize, 1024), font.?.data.len);
}

test "FontManager font info" {
    const allocator = std.testing.allocator;
    var fm = FontManager.init(allocator);
    defer fm.deinit();
    
    try fm.loadFont(.standard, 1024);
    const info = fm.getFontInfo(.standard);
    try std.testing.expect(info != null);
    try std.testing.expectEqual(@as(u32, 1024), info.?.size);
}
