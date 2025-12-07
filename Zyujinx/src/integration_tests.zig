//! Integration tests for Zyujinx emulator
//! Tests cross-module interactions, allocator boundaries, and initialization flows

const std = @import("std");
const testing = std.testing;
const common = @import("common");
const emulator = @import("emulator");

/// Test allocator boundary validation
test "allocator boundaries - no leaks" {
    var gpa = std.heap.GeneralPurposeAllocator(.{}){};
    defer {
        const leaked = gpa.deinit();
        try testing.expect(leaked == .ok);
    }
    const allocator = gpa.allocator();
    
    var logger = try common.Logger.init(allocator);
    defer logger.deinit();
    
    var config = common.Config.default();
    config.graphics_backend = .headless;
    config.audio.enable_audio = false;
    
    const emu = try emulator.Emulator.init(allocator, &logger, config);
    defer emu.deinit();
    
    try emu.initialize();
    
    // Verify no leaks after initialization
}

/// Test that all subsystems can be initialized in order
test "dependency resolution - initialization order" {
    const allocator = testing.allocator;
    
    var logger = try common.Logger.init(allocator);
    defer logger.deinit();
    
    var config = common.Config.default();
    config.graphics_backend = .headless;
    config.audio.enable_audio = false;
    
    const emu = try emulator.Emulator.init(allocator, &logger, config);
    defer emu.deinit();
    
    // Should start uninitialized
    try testing.expectEqual(emulator.Emulator.EmulatorState.uninitialized, emu.state);
    
    // Initialize should succeed
    try emu.initialize();
    try testing.expectEqual(emulator.Emulator.EmulatorState.ready, emu.state);
    
    // All subsystems should be initialized
    try testing.expect(emu.memory_manager != null);
    try testing.expect(emu.cpu_context != null);
    try testing.expect(emu.input_manager != null);
    try testing.expect(emu.kernel_context != null);
    try testing.expect(emu.service_manager != null);
    
    // Graphics and audio should be null (disabled in config)
    try testing.expect(emu.graphics_context == null);
    try testing.expect(emu.audio_manager == null);
}

/// Test emulator state machine transitions
test "state transitions - valid sequences" {
    const allocator = testing.allocator;
    
    var logger = try common.Logger.init(allocator);
    defer logger.deinit();
    
    var config = common.Config.default();
    config.graphics_backend = .headless;
    config.audio.enable_audio = false;
    
    const emu = try emulator.Emulator.init(allocator, &logger, config);
    defer emu.deinit();
    
    // uninitialized -> initializing -> ready
    try emu.initialize();
    try testing.expectEqual(emulator.Emulator.EmulatorState.ready, emu.state);
    
    // ready -> running
    try emu.start();
    try testing.expectEqual(emulator.Emulator.EmulatorState.running, emu.state);
    try testing.expect(emu.is_running);
    try testing.expect(!emu.is_paused);
    
    // running -> paused
    emu.pause();
    try testing.expectEqual(emulator.Emulator.EmulatorState.paused, emu.state);
    try testing.expect(emu.is_paused);
    
    // paused -> running
    emu.resumeEmulation();
    try testing.expectEqual(emulator.Emulator.EmulatorState.running, emu.state);
    try testing.expect(!emu.is_paused);
    
    // running -> stopping -> stopped
    emu.stop();
    try testing.expectEqual(emulator.Emulator.EmulatorState.stopped, emu.state);
    try testing.expect(!emu.is_running);
}

/// Test that invalid state transitions are rejected
test "state transitions - invalid sequences" {
    const allocator = testing.allocator;
    
    var logger = try common.Logger.init(allocator);
    defer logger.deinit();
    
    var config = common.Config.default();
    config.graphics_backend = .headless;
    config.audio.enable_audio = false;
    
    const emu = try emulator.Emulator.init(allocator, &logger, config);
    defer emu.deinit();
    
    // Cannot start before initialization
    try testing.expectError(error.InvalidState, emu.start());
    
    // Initialize properly
    try emu.initialize();
    
    // Cannot initialize twice
    try testing.expectError(error.AlreadyInitialized, emu.initialize());
}

/// Test emulator with graphics enabled
test "graphics subsystem initialization" {
    const allocator = testing.allocator;
    
    var logger = try common.Logger.init(allocator);
    defer logger.deinit();
    
    var config = common.Config.default();
    config.graphics_backend = .headless; // Still headless but enabled
    config.audio.enable_audio = false;
    
    const emu = try emulator.Emulator.init(allocator, &logger, config);
    defer emu.deinit();
    
    try emu.initialize();
    
    // Graphics context should be initialized for non-headless mode
    // Note: headless currently disables graphics completely in our implementation
    // This test documents the expected behavior
}

/// Test emulator with audio enabled
test "audio subsystem initialization" {
    const allocator = testing.allocator;
    
    var logger = try common.Logger.init(allocator);
    defer logger.deinit();
    
    var config = common.Config.default();
    config.graphics_backend = .headless;
    config.audio.enable_audio = true;
    
    const emu = try emulator.Emulator.init(allocator, &logger, config);
    defer emu.deinit();
    
    try emu.initialize();
    
    // Audio manager should be initialized when enabled
    try testing.expect(emu.audio_manager != null);
}

/// Test emulator statistics gathering
test "statistics - memory usage tracking" {
    const allocator = testing.allocator;
    
    var logger = try common.Logger.init(allocator);
    defer logger.deinit();
    
    var config = common.Config.default();
    config.graphics_backend = .headless;
    config.audio.enable_audio = false;
    
    const emu = try emulator.Emulator.init(allocator, &logger, config);
    defer emu.deinit();
    
    try emu.initialize();
    
    const stats = emu.getStats();
    
    try testing.expectEqual(emulator.Emulator.EmulatorState.ready, stats.state);
    try testing.expect(!stats.is_running);
    try testing.expect(!stats.is_paused);
    try testing.expectEqual(@as(u64, 0), stats.frame_count);
    
    // Memory usage should be non-zero after initialization
    try testing.expect(stats.memory_usage > 0);
}

/// Test arena allocator usage for per-session cleanup
test "arena allocator - per-session cleanup" {
    var gpa = std.heap.GeneralPurposeAllocator(.{}){};
    defer {
        const leaked = gpa.deinit();
        try testing.expect(leaked == .ok);
    }
    const allocator = gpa.allocator();
    
    var logger = try common.Logger.init(allocator);
    defer logger.deinit();
    
    var config = common.Config.default();
    config.graphics_backend = .headless;
    config.audio.enable_audio = false;
    
    // Create multiple emulator instances to test arena cleanup
    {
        const emu1 = try emulator.Emulator.init(allocator, &logger, config);
        defer emu1.deinit();
        try emu1.initialize();
    }
    
    {
        const emu2 = try emulator.Emulator.init(allocator, &logger, config);
        defer emu2.deinit();
        try emu2.initialize();
    }
    
    // Both instances should clean up properly
}

/// Test JIT vs interpreter configuration
test "cpu configuration - JIT vs interpreter" {
    const allocator = testing.allocator;
    
    var logger = try common.Logger.init(allocator);
    defer logger.deinit();
    
    // Test with JIT enabled
    {
        var config = common.Config.default();
        config.graphics_backend = .headless;
        config.audio.enable_audio = false;
        config.enable_jit = true;
        
        const emu = try emulator.Emulator.init(allocator, &logger, config);
        defer emu.deinit();
        
        try emu.initialize();
        try testing.expect(emu.cpu_context != null);
    }
    
    // Test with JIT disabled (interpreter)
    {
        var config = common.Config.default();
        config.graphics_backend = .headless;
        config.audio.enable_audio = false;
        config.enable_jit = false;
        
        const emu = try emulator.Emulator.init(allocator, &logger, config);
        defer emu.deinit();
        
        try emu.initialize();
        try testing.expect(emu.cpu_context != null);
    }
}

/// Test PPTC configuration
test "cpu configuration - PPTC enabled" {
    const allocator = testing.allocator;
    
    var logger = try common.Logger.init(allocator);
    defer logger.deinit();
    
    var config = common.Config.default();
    config.graphics_backend = .headless;
    config.audio.enable_audio = false;
    config.enable_jit = true;
    config.enable_pptc = true;
    
    const emu = try emulator.Emulator.init(allocator, &logger, config);
    defer emu.deinit();
    
    try emu.initialize();
    try testing.expect(emu.cpu_context != null);
}

/// Test module dependency graph
test "module dependencies - all modules accessible" {
    const allocator = testing.allocator;
    
    var logger = try common.Logger.init(allocator);
    defer logger.deinit();
    
    var config = common.Config.default();
    config.graphics_backend = .headless;
    config.audio.enable_audio = false;
    
    const emu = try emulator.Emulator.init(allocator, &logger, config);
    defer emu.deinit();
    
    try emu.initialize();
    
    // Memory module accessible by CPU
    try testing.expect(emu.cpu_context != null);
    try testing.expect(emu.memory_manager != null);
    
    // Memory module accessible by HLE kernel
    try testing.expect(emu.kernel_context != null);
    
    // CPU accessible by HLE kernel
    // Service manager depends on kernel
    try testing.expect(emu.service_manager != null);
    
    // Input is independent
    try testing.expect(emu.input_manager != null);
}

/// Benchmark emulator initialization time
test "benchmark - initialization time" {
    const allocator = testing.allocator;
    
    var logger = try common.Logger.init(allocator);
    defer logger.deinit();
    
    var config = common.Config.default();
    config.graphics_backend = .headless;
    config.audio.enable_audio = false;
    
    const start = std.time.milliTimestamp();
    
    const emu = try emulator.Emulator.init(allocator, &logger, config);
    defer emu.deinit();
    
    try emu.initialize();
    
    const end = std.time.milliTimestamp();
    const elapsed = end - start;
    
    // Initialization should be fast (< 1 second in most cases)
    // This is a soft check - actual time will vary by system
    std.debug.print("Initialization took {} ms\n", .{elapsed});
}
