// Enhanced logging system - equivalent to Ryujinx.Common.Logging
// Provides log levels, log classes, targets, and structured logging

const std = @import("std");

/// Log levels (equivalent to C# LogLevel enum)
pub const LogLevel = enum(u8) {
    debug = 0,
    stub = 1,
    info = 2,
    warning = 3,
    @"error" = 4,
    guest = 5,
    access_log = 6,
    notice = 7,
    trace = 8,

    pub fn toString(self: LogLevel) []const u8 {
        return switch (self) {
            .debug => "Debug",
            .stub => "Stub",
            .info => "Info",
            .warning => "Warning",
            .@"error" => "Error",
            .guest => "Guest",
            .access_log => "AccessLog",
            .notice => "Notice",
            .trace => "Trace",
        };
    }
};

/// Log classes (subsystems)
pub const LogClass = enum(u32) {
    application,
    audio,
    cpu,
    gpu,
    hle,
    kernel,
    service,
    ui,
    // Add more as needed

    pub fn toString(self: LogClass) []const u8 {
        return switch (self) {
            .application => "Application",
            .audio => "Audio",
            .cpu => "Cpu",
            .gpu => "Gpu",
            .hle => "Hle",
            .kernel => "Kernel",
            .service => "Service",
            .ui => "Ui",
        };
    }
};

/// Log event data
pub const LogEvent = struct {
    level: LogLevel,
    class: LogClass,
    timestamp: i64,
    thread_name: []const u8,
    message: []const u8,
};

/// Log target interface
pub const LogTarget = struct {
    const Self = @This();

    ptr: *anyopaque,
    vtable: *const VTable,

    pub const VTable = struct {
        log: *const fn (ptr: *anyopaque, event: LogEvent) void,
        deinit: *const fn (ptr: *anyopaque) void,
    };

    pub fn log(self: Self, event: LogEvent) void {
        self.vtable.log(self.ptr, event);
    }

    pub fn deinit(self: Self) void {
        self.vtable.deinit(self.ptr);
    }
};

/// File log target
pub const FileLogTarget = struct {
    file: std.fs.File,
    mutex: std.Thread.Mutex = .{},

    pub fn init(file_path: []const u8) !FileLogTarget {
        const file = try std.fs.cwd().createFile(file_path, .{ .truncate = false });
        // Seek to end for appending
        try file.seekFromEnd(0);
        return .{ .file = file };
    }

    pub fn logTarget(self: *FileLogTarget) LogTarget {
        return .{
            .ptr = self,
            .vtable = &.{
                .log = log,
                .deinit = deinit,
            },
        };
    }

    fn log(ptr: *anyopaque, event: LogEvent) void {
        const self: *FileLogTarget = @ptrCast(@alignCast(ptr));
        self.mutex.lock();
        defer self.mutex.unlock();

        const writer = self.file.writer();

        // Format: [timestamp] [level] class: message
        writer.print("[{d}] [{s}] {s}: {s}\n", .{
            event.timestamp,
            event.level.toString(),
            event.class.toString(),
            event.message,
        }) catch return;
    }

    fn deinit(ptr: *anyopaque) void {
        const self: *FileLogTarget = @ptrCast(@alignCast(ptr));
        self.file.close();
    }
};

/// Console log target
pub const ConsoleLogTarget = struct {
    mutex: std.Thread.Mutex = .{},

    pub fn init() ConsoleLogTarget {
        return .{};
    }

    pub fn logTarget(self: *ConsoleLogTarget) LogTarget {
        return .{
            .ptr = self,
            .vtable = &.{
                .log = log,
                .deinit = deinit,
            },
        };
    }

    fn log(ptr: *anyopaque, event: LogEvent) void {
        const self: *ConsoleLogTarget = @ptrCast(@alignCast(ptr));
        self.mutex.lock();
        defer self.mutex.unlock();

        const stderr = std.io.getStdErr().writer();

        // Format: [timestamp] [level] class: message
        stderr.print("[{d}] [{s}] {s}: {s}\n", .{
            event.timestamp,
            event.level.toString(),
            event.class.toString(),
            event.message,
        }) catch return;
    }

    fn deinit(ptr: *anyopaque) void {
        _ = ptr;
        // Nothing to clean up for console target
    }
};

/// Main logger
pub const Logger = struct {
    const Self = @This();

    allocator: std.mem.Allocator,
    mutex: std.Thread.Mutex = .{},
    targets: std.ArrayList(LogTarget),
    enabled_levels: [9]bool = .{true} ** 9,
    enabled_classes: [8]bool = .{true} ** 8,
    start_time: i64,

    pub fn init(allocator: std.mem.Allocator) !Self {
        var targets = std.ArrayList(LogTarget).init(allocator);

        // Add console target by default
        var console = try allocator.create(ConsoleLogTarget);
        console.* = ConsoleLogTarget.init();
        try targets.append(console.logTarget());

        return .{
            .allocator = allocator,
            .targets = targets,
            .start_time = std.time.milliTimestamp(),
        };
    }

    pub fn deinit(self: *Self) void {
        // Deinit targets first, which will clean up their allocations
        for (self.targets.items) |target| {
            target.deinit();
            // Free the console target we allocated
            const ptr: *ConsoleLogTarget = @ptrCast(@alignCast(target.ptr));
            self.allocator.destroy(ptr);
        }
        self.targets.deinit();
    }

    pub fn addTarget(self: *Self, target: LogTarget) !void {
        self.mutex.lock();
        defer self.mutex.unlock();
        try self.targets.append(target);
    }

    pub fn setLevelEnabled(self: *Self, level: LogLevel, enabled: bool) void {
        self.mutex.lock();
        defer self.mutex.unlock();
        self.enabled_levels[@intFromEnum(level)] = enabled;
    }

    pub fn setClassEnabled(self: *Self, class: LogClass, enabled: bool) void {
        self.mutex.lock();
        defer self.mutex.unlock();
        self.enabled_classes[@intFromEnum(class)] = enabled;
    }

    pub fn log(
        self: *Self,
        level: LogLevel,
        class: LogClass,
        comptime fmt: []const u8,
        args: anytype,
    ) void {
        if (!self.enabled_levels[@intFromEnum(level)]) return;
        if (!self.enabled_classes[@intFromEnum(class)]) return;

        // Format message
        var buf: [4096]u8 = undefined;
        const message = std.fmt.bufPrint(&buf, fmt, args) catch return;

        const event = LogEvent{
            .level = level,
            .class = class,
            .timestamp = std.time.milliTimestamp() - self.start_time,
            .thread_name = "",
            .message = message,
        };

        self.mutex.lock();
        defer self.mutex.unlock();

        for (self.targets.items) |target| {
            target.log(event);
        }
    }

    // Convenience methods
    pub fn debug(self: *Self, class: LogClass, comptime fmt: []const u8, args: anytype) void {
        self.log(.debug, class, fmt, args);
    }

    pub fn info(self: *Self, class: LogClass, comptime fmt: []const u8, args: anytype) void {
        self.log(.info, class, fmt, args);
    }

    pub fn warn(self: *Self, class: LogClass, comptime fmt: []const u8, args: anytype) void {
        self.log(.warning, class, fmt, args);
    }

    pub fn err(self: *Self, class: LogClass, comptime fmt: []const u8, args: anytype) void {
        self.log(.@"error", class, fmt, args);
    }

    pub fn stub(self: *Self, class: LogClass, comptime fmt: []const u8, args: anytype) void {
        self.log(.stub, class, fmt, args);
    }

    pub fn trace(self: *Self, class: LogClass, comptime fmt: []const u8, args: anytype) void {
        self.log(.trace, class, fmt, args);
    }

    pub fn notice(self: *Self, class: LogClass, comptime fmt: []const u8, args: anytype) void {
        self.log(.notice, class, fmt, args);
    }
};

// Global logger instance
var global_logger: ?*Logger = null;
var global_logger_mutex: std.Thread.Mutex = .{};

pub fn getGlobalLogger() ?*Logger {
    global_logger_mutex.lock();
    defer global_logger_mutex.unlock();
    return global_logger;
}

pub fn setGlobalLogger(logger: *Logger) void {
    global_logger_mutex.lock();
    defer global_logger_mutex.unlock();
    global_logger = logger;
}

test "logger basic" {
    var logger = try Logger.init(std.testing.allocator);
    defer logger.deinit();

    logger.info(.application, "Test log message: {}", .{42});
    logger.debug(.cpu, "Debug message", .{});
    logger.err(.gpu, "Error occurred", .{});
}
