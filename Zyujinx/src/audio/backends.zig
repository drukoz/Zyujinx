//! Audio backends module for Zyujinx
//! Provides audio output via OpenAL, SDL2, or SoundIo

const std = @import("std");

pub const backend = @import("backend.zig");
pub const openal = @import("openal/openal.zig");
pub const sdl2 = @import("sdl2/sdl2.zig");
pub const soundio = @import("soundio/soundio.zig");

// Re-export common types
pub const IHardwareDeviceDriver = backend.IHardwareDeviceDriver;
pub const IHardwareDeviceSession = backend.IHardwareDeviceSession;
pub const Direction = backend.Direction;
pub const SampleFormat = backend.SampleFormat;
pub const AudioBuffer = backend.AudioBuffer;

/// Audio backend selection enum
pub const BackendType = enum {
    openal,
    sdl2,
    soundio,
    auto, // Automatically select best available

    pub fn toString(self: BackendType) []const u8 {
        return switch (self) {
            .openal => "OpenAL",
            .sdl2 => "SDL2",
            .soundio => "SoundIo",
            .auto => "Auto",
        };
    }
};

/// Audio backend configuration
pub const BackendConfig = struct {
    backend_type: BackendType = .auto,
    preferred_backend: ?BackendType = null,
    enable_openal: bool = true,
    enable_sdl2: bool = true,
    enable_soundio: bool = true,
};

/// Audio backend manager
pub const BackendManager = struct {
    allocator: std.mem.Allocator,
    config: BackendConfig,
    active_driver: ?IHardwareDeviceDriver,
    active_backend_type: ?BackendType,

    const Self = @This();

    pub fn init(allocator: std.mem.Allocator, config: BackendConfig) Self {
        return .{
            .allocator = allocator,
            .config = config,
            .active_driver = null,
            .active_backend_type = null,
        };
    }

    /// Initialize the audio backend based on configuration
    pub fn initializeBackend(self: *Self) !void {
        if (self.active_driver != null) {
            return error.BackendAlreadyInitialized;
        }

        const backend_type = if (self.config.backend_type == .auto)
            try self.selectBestBackend()
        else
            self.config.backend_type;

        const driver = try self.createDriver(backend_type);
        self.active_driver = driver;
        self.active_backend_type = backend_type;
    }

    /// Select the best available backend automatically
    fn selectBestBackend(self: *Self) !BackendType {
        // Priority order: SoundIo (lowest latency) -> OpenAL (good compatibility) -> SDL2 (fallback)
        
        if (self.config.preferred_backend) |preferred| {
            if (try self.isBackendAvailable(preferred)) {
                return preferred;
            }
        }

        if (self.config.enable_soundio and try self.isBackendAvailable(.soundio)) {
            return .soundio;
        }

        if (self.config.enable_openal and try self.isBackendAvailable(.openal)) {
            return .openal;
        }

        if (self.config.enable_sdl2 and try self.isBackendAvailable(.sdl2)) {
            return .sdl2;
        }

        return error.NoAvailableBackend;
    }

    /// Check if a backend is available
    fn isBackendAvailable(self: *Self, backend_type: BackendType) !bool {
        _ = self;
        return switch (backend_type) {
            .openal => openal.OpenALHardwareDeviceDriver.isSupported(),
            .sdl2 => sdl2.SDL2HardwareDeviceDriver.isSupported(),
            .soundio => soundio.SoundIoHardwareDeviceDriver.isSupported(),
            .auto => false,
        };
    }

    /// Create a driver for the specified backend type
    fn createDriver(self: *Self, backend_type: BackendType) !IHardwareDeviceDriver {
        return switch (backend_type) {
            .openal => blk: {
                const driver = try openal.OpenALHardwareDeviceDriver.init(self.allocator);
                break :blk driver.asInterface();
            },
            .sdl2 => blk: {
                const driver = try sdl2.SDL2HardwareDeviceDriver.init(self.allocator);
                break :blk driver.asInterface();
            },
            .soundio => blk: {
                const driver = try soundio.SoundIoHardwareDeviceDriver.init(self.allocator);
                break :blk driver.asInterface();
            },
            .auto => error.AutoBackendNotSupported,
        };
    }

    /// Get the active driver interface
    pub fn getDriver(self: *Self) !IHardwareDeviceDriver {
        return self.active_driver orelse error.BackendNotInitialized;
    }

    /// Get the active backend type
    pub fn getActiveBackendType(self: *Self) ?BackendType {
        return self.active_backend_type;
    }

    /// Open a device session
    pub fn openDeviceSession(
        self: *Self,
        direction: Direction,
        sample_format: SampleFormat,
        sample_rate: u32,
        channel_count: u32,
    ) !IHardwareDeviceSession {
        const driver = try self.getDriver();
        return driver.openDeviceSession(direction, sample_format, sample_rate, channel_count);
    }

    /// Set master volume
    pub fn setVolume(self: *Self, volume: f32) !void {
        const driver = try self.getDriver();
        driver.setVolume(volume);
    }

    /// Get master volume
    pub fn getVolume(self: *Self) !f32 {
        const driver = try self.getDriver();
        return driver.getVolume();
    }

    /// Shutdown the backend
    pub fn deinit(self: *Self) void {
        if (self.active_driver) |driver| {
            driver.dispose();
            self.active_driver = null;
            self.active_backend_type = null;
        }
    }
};

/// Detect all available backends
pub fn detectAvailableBackends(allocator: std.mem.Allocator) ![]const BackendType {
    var backends = std.ArrayList(BackendType).init(allocator);
    errdefer backends.deinit();

    if (openal.OpenALHardwareDeviceDriver.isSupported()) {
        try backends.append(.openal);
    }

    if (sdl2.SDL2HardwareDeviceDriver.isSupported()) {
        try backends.append(.sdl2);
    }

    if (soundio.SoundIoHardwareDeviceDriver.isSupported()) {
        try backends.append(.soundio);
    }

    return backends.toOwnedSlice();
}

test {
    std.testing.refAllDecls(@This());
}
