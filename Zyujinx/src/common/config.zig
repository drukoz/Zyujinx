const std = @import("std");

/// Configuration for Zyujinx emulator
pub const Config = struct {
    /// Graphics backend (Vulkan or OpenGL)
    graphics_backend: GraphicsBackend,

    /// Audio backend
    audio_backend: AudioBackend,

    /// Enable JIT compilation
    enable_jit: bool,

    /// Enable PPTC (Profiled Persistent Translation Cache)
    enable_pptc: bool,

    /// Number of CPU threads
    cpu_threads: u32,

    /// Graphics settings
    graphics: GraphicsConfig,

    /// Audio settings
    audio: AudioConfig,

    /// Path to directory containing ROM files (NSP, XCI, NCA, etc.)
    /// Default: "~/Documents/Zyujinx/games"
    roms_path: ?[]const u8,

    /// Path to firmware directory
    /// Default: "~/Documents/Zyujinx/system/firmware"
    firmware_path: ?[]const u8,

    /// Path to prod.keys file
    /// Default: "~/Documents/Zyujinx/system/prod.keys"
    keys_path: ?[]const u8,

    pub const GraphicsBackend = enum {
        vulkan,
        opengl,
        headless, // No graphics output, for testing
    };

    pub const AudioBackend = enum {
        openal,
        sdl2,
        soundio,
    };

    pub const GraphicsConfig = struct {
        enable_vsync: bool,
        max_anisotropy: f32,
        resolution_scale: f32,
    };

    pub const AudioConfig = struct {
        volume: f32,
        enable_audio: bool,
    };

    pub fn default() Config {
        return Config{
            .graphics_backend = .vulkan,
            .audio_backend = .openal,
            .enable_jit = true,
            .enable_pptc = true,
            .cpu_threads = 4,
            .roms_path = null, // Will be set to default path on first use
            .firmware_path = null,
            .keys_path = null,
            .graphics = .{
                .enable_vsync = true,
                .max_anisotropy = 16.0,
                .resolution_scale = 1.0,
            },
            .audio = .{
                .volume = 1.0,
                .enable_audio = true,
            },
        };
    }

    pub fn loadFromFile(allocator: std.mem.Allocator, path: []const u8) !Config {
        // Try to open the config file
        const file = std.fs.cwd().openFile(path, .{}) catch |err| {
            // If file doesn't exist, return default config
            if (err == error.FileNotFound) {
                std.debug.print("Config file not found, using defaults\n", .{});
                return default();
            }
            return err;
        };
        defer file.close();

        // Read entire file into memory
        const max_size = 1024 * 1024; // 1MB max config file
        const contents = try file.readToEndAlloc(allocator, max_size);
        defer allocator.free(contents);

        // Parse JSON
        const parsed = try std.json.parseFromSlice(
            std.json.Value,
            allocator,
            contents,
            .{},
        );
        defer parsed.deinit();

        const root = parsed.value.object;

        // Create config with defaults, then override from JSON
        var config = default();

        // Graphics backend
        if (root.get("graphics_backend")) |backend| {
            if (backend == .string) {
                if (std.mem.eql(u8, backend.string, "vulkan")) {
                    config.graphics_backend = .vulkan;
                } else if (std.mem.eql(u8, backend.string, "opengl")) {
                    config.graphics_backend = .opengl;
                }
            }
        }

        // Audio backend
        if (root.get("audio_backend")) |backend| {
            if (backend == .string) {
                if (std.mem.eql(u8, backend.string, "openal")) {
                    config.audio_backend = .openal;
                } else if (std.mem.eql(u8, backend.string, "sdl2")) {
                    config.audio_backend = .sdl2;
                } else if (std.mem.eql(u8, backend.string, "soundio")) {
                    config.audio_backend = .soundio;
                }
            }
        }

        // JIT settings
        if (root.get("enable_jit")) |jit| {
            if (jit == .bool) config.enable_jit = jit.bool;
        }

        if (root.get("enable_pptc")) |pptc| {
            if (pptc == .bool) config.enable_pptc = pptc.bool;
        }

        if (root.get("cpu_threads")) |threads| {
            if (threads == .integer) {
                const value = threads.integer;
                if (value > 0 and value <= 64) {
                    config.cpu_threads = @intCast(value);
                }
            }
        }

        // Graphics settings
        if (root.get("graphics")) |graphics| {
            if (graphics == .object) {
                const g = graphics.object;

                if (g.get("enable_vsync")) |vsync| {
                    if (vsync == .bool) config.graphics.enable_vsync = vsync.bool;
                }

                if (g.get("max_anisotropy")) |aniso| {
                    if (aniso == .float) {
                        config.graphics.max_anisotropy = @floatCast(aniso.float);
                    } else if (aniso == .integer) {
                        config.graphics.max_anisotropy = @floatFromInt(aniso.integer);
                    }
                }

                if (g.get("resolution_scale")) |scale| {
                    if (scale == .float) {
                        config.graphics.resolution_scale = @floatCast(scale.float);
                    } else if (scale == .integer) {
                        config.graphics.resolution_scale = @floatFromInt(scale.integer);
                    }
                }
            }
        }

        // Audio settings
        if (root.get("audio")) |audio| {
            if (audio == .object) {
                const a = audio.object;

                if (a.get("volume")) |volume| {
                    if (volume == .float) {
                        config.audio.volume = @floatCast(volume.float);
                    } else if (volume == .integer) {
                        config.audio.volume = @floatFromInt(volume.integer);
                    }
                }

                if (a.get("enable_audio")) |enable| {
                    if (enable == .bool) config.audio.enable_audio = enable.bool;
                }
            }
        }

        // ROMs path
        if (root.get("roms_path")) |roms_path| {
            if (roms_path == .string) {
                config.roms_path = try allocator.dupe(u8, roms_path.string);
            }
        }

        return config;
    }

    pub fn saveToFile(self: *const Config, allocator: std.mem.Allocator, path: []const u8) !void {
        // Create the file (or truncate if it exists)
        const file = try std.fs.cwd().createFile(path, .{});
        defer file.close();

        // Build JSON object
        var string = std.ArrayList(u8).init(allocator);
        defer string.deinit();

        const writer = string.writer();

        // Write JSON manually for better formatting control
        try writer.writeAll("{\n");

        // Graphics backend
        try writer.writeAll("  \"graphics_backend\": \"");
        try writer.writeAll(@tagName(self.graphics_backend));
        try writer.writeAll("\",\n");

        // Audio backend
        try writer.writeAll("  \"audio_backend\": \"");
        try writer.writeAll(@tagName(self.audio_backend));
        try writer.writeAll("\",\n");

        // JIT settings
        try writer.print("  \"enable_jit\": {},\n", .{self.enable_jit});
        try writer.print("  \"enable_pptc\": {},\n", .{self.enable_pptc});
        try writer.print("  \"cpu_threads\": {},\n", .{self.cpu_threads});

        // ROMs path
        if (self.roms_path) |roms_path| {
            try writer.writeAll("  \"roms_path\": \"");
            try writer.writeAll(roms_path);
            try writer.writeAll("\",\n");
        }

        // Graphics settings
        try writer.writeAll("  \"graphics\": {\n");
        try writer.print("    \"enable_vsync\": {},\n", .{self.graphics.enable_vsync});
        try writer.print("    \"max_anisotropy\": {d:.1},\n", .{self.graphics.max_anisotropy});
        try writer.print("    \"resolution_scale\": {d:.1}\n", .{self.graphics.resolution_scale});
        try writer.writeAll("  },\n");

        // Audio settings
        try writer.writeAll("  \"audio\": {\n");
        try writer.print("    \"volume\": {d:.2},\n", .{self.audio.volume});
        try writer.print("    \"enable_audio\": {}\n", .{self.audio.enable_audio});
        try writer.writeAll("  }\n");

        try writer.writeAll("}\n");

        // Write to file
        try file.writeAll(string.items);
    }
};

/// Get default firmware directory path
/// Checks for firmware in this order:
/// 1. ./system/firmware (next to executable)
/// 2. ~/Documents/Zyujinx/system/firmware
pub fn getDefaultFirmwarePath(allocator: std.mem.Allocator) ![]const u8 {
    // Try local directory first
    const local_path = "system/firmware";
    var dir = std.fs.cwd().openDir(local_path, .{}) catch |err| {
        if (err != error.FileNotFound) return err;
        // Fall back to home directory
        const home = std.posix.getenv("HOME") orelse return error.NoHomeDirectory;
        return std.fs.path.join(allocator, &[_][]const u8{
            home,
            "Documents",
            "Zyujinx",
            "system",
            "firmware",
        });
    };
    defer dir.close();

    // Return absolute path for local directory
    return try std.fs.cwd().realpathAlloc(allocator, local_path);
}

/// Get default keys file path
/// Checks for keys in this order:
/// 1. ./system/prod.keys (next to executable)
/// 2. ./system/keys/prod.keys
/// 3. ~/Documents/Zyujinx/system/prod.keys
pub fn getDefaultKeysPath(allocator: std.mem.Allocator) ![]const u8 {
    // Try local paths first
    const local_paths = [_][]const u8{
        "system/prod.keys",
        "system/keys/prod.keys",
    };

    for (local_paths) |path| {
        std.fs.cwd().access(path, .{}) catch continue;
        return try std.fs.cwd().realpathAlloc(allocator, path);
    }

    // Fall back to home directory
    const home = std.posix.getenv("HOME") orelse return error.NoHomeDirectory;
    return std.fs.path.join(allocator, &[_][]const u8{
        home,
        "Documents",
        "Zyujinx",
        "system",
        "prod.keys",
    });
}

/// Check if JIT is available on this platform
pub fn isJitAvailable() bool {
    const builtin = @import("builtin");
    return builtin.cpu.arch == .x86_64;
}

test "config default" {
    const config = Config.default();
    try std.testing.expect(config.enable_jit == true);
    try std.testing.expect(config.graphics_backend == .vulkan);
}
