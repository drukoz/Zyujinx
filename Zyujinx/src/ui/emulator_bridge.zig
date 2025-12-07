/// Emulator Core Bridge
/// Interface between UI and emulator core modules
/// This provides a clean separation allowing UI to control emulation
/// Integrates CPU, HLE, Graphics, Audio, and Input subsystems
const std = @import("std");
const common = @import("common");
const emulator_core = @import("emulator");

pub const EmulatorState = enum {
    stopped,
    running,
    paused,
};

pub const GameInfo = struct {
    title_id: u64,
    name: [256]u8,
    path: [512]u8,

    pub fn init(title_id: u64, name: []const u8, path: []const u8) GameInfo {
        var info = GameInfo{
            .title_id = title_id,
            .name = [_]u8{0} ** 256,
            .path = [_]u8{0} ** 512,
        };

        const name_len = @min(name.len, 255);
        @memcpy(info.name[0..name_len], name[0..name_len]);

        const path_len = @min(path.len, 511);
        @memcpy(info.path[0..path_len], path[0..path_len]);

        return info;
    }

    pub fn getName(self: *const GameInfo) []const u8 {
        return std.mem.sliceTo(&self.name, 0);
    }

    pub fn getPath(self: *const GameInfo) []const u8 {
        return std.mem.sliceTo(&self.path, 0);
    }
};

/// Emulator core interface
/// Connects to actual CPU, HLE, Graphics modules
pub const Emulator = struct {
    allocator: std.mem.Allocator,
    logger: ?*common.Logger = null,
    core: ?*emulator_core.Emulator = null,
    state: EmulatorState = .stopped,
    current_game: ?GameInfo = null,
    frame_count: u64 = 0,

    pub fn init(allocator: std.mem.Allocator) !*Emulator {
        const emu = try allocator.create(Emulator);
        emu.* = .{
            .allocator = allocator,
        };
        return emu;
    }

    pub fn initWithLogger(allocator: std.mem.Allocator, logger: *common.Logger) !*Emulator {
        const emu = try allocator.create(Emulator);
        emu.* = .{
            .allocator = allocator,
            .logger = logger,
        };
        logger.info(.ui, "Emulator bridge initialized", .{});

        // Initialize real emulator core
        var config = common.Config.default();
        config.graphics_backend = .opengl; // Enable graphics for SDL2 window display
        config.enable_jit = false; // Disable JIT for now (interpreter mode - slower but more stable)
        emu.core = try emulator_core.Emulator.initWithConfig(allocator, logger, config);
        logger.info(.ui, "Real emulator core initialized", .{});

        return emu;
    }

    pub fn deinit(self: *Emulator) void {
        if (self.state == .running) {
            self.stop();
        }
        if (self.core) |core| {
            core.deinit();
        }
        self.allocator.destroy(self);
    }

    pub fn loadGame(self: *Emulator, game_path: []const u8) !void {
        if (self.state != .stopped) {
            return error.EmulatorBusy;
        }

        if (self.logger) |logger| {
            logger.info(.ui, "Loading game: {s}", .{game_path});
        }

        // Initialize the emulator core if not done
        if (self.core) |core| {
            try core.initialize();

            if (self.logger) |logger| {
                logger.info(.ui, "Emulator subsystems initialized", .{});
            }

            // Load the game through the real emulator
            try core.loadGame(game_path);

            if (self.logger) |logger| {
                logger.info(.ui, "Game loaded successfully: {s}", .{game_path});
            }

            // Store game info
            const name = std.fs.path.basename(game_path);
            self.current_game = GameInfo.init(0, name, game_path);
        } else {
            return error.EmulatorNotInitialized;
        }
    }

    pub fn start(self: *Emulator) !void {
        if (self.state != .stopped) {
            return error.InvalidState;
        }

        if (self.core) |core| {
            try core.start();
            self.state = .running;

            if (self.logger) |logger| {
                logger.info(.ui, "Emulator started", .{});
            }
        } else {
            return error.EmulatorNotInitialized;
        }
    }

    pub fn pause(self: *Emulator) void {
        if (self.state == .running) {
            if (self.core) |core| {
                core.pause();
            }
            self.state = .paused;
            if (self.logger) |logger| {
                logger.info(.ui, "Emulator paused", .{});
            }
        }
    }

    pub fn resumeEmulation(self: *Emulator) void {
        if (self.state == .paused) {
            if (self.core) |core| {
                core.resumeEmulation();
            }
            self.state = .running;
            if (self.logger) |logger| {
                logger.info(.ui, "Emulator resumed", .{});
            }
        }
    }

    pub fn stop(self: *Emulator) void {
        if (self.state != .stopped) {
            if (self.core) |core| {
                core.stop();
            }
            self.state = .stopped;
            self.current_game = null;
            self.frame_count = 0;
            if (self.logger) |logger| {
                logger.info(.ui, "Emulator stopped", .{});
            }
        }
    }

    pub fn getState(self: *const Emulator) EmulatorState {
        return self.state;
    }

    pub fn getCurrentGame(self: *const Emulator) ?GameInfo {
        return self.current_game;
    }

    pub fn getFrameCount(self: *const Emulator) u64 {
        return self.frame_count;
    }

    /// Execute one frame of emulation
    pub fn runFrame(self: *Emulator) !void {
        if (self.state != .running) {
            return;
        }

        if (self.core) |core| {
            try core.runFrame();
            self.frame_count += 1;
        }
    }

    /// Get emulator statistics
    pub fn getStats(self: *const Emulator) EmulatorStats {
        if (self.core) |core| {
            return core.getStats();
        }
        return .{
            .state = self.state,
            .frame_count = self.frame_count,
            .memory_usage = 0,
        };
    }
};

pub const EmulatorStats = struct {
    state: EmulatorState,
    frame_count: u64,
    memory_usage: u64,
};
