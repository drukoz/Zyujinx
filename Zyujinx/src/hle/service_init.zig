//! Service Initialization Module
//! Automatically registers all HLE services with the service manager on emulator startup
//! This ensures games can discover and connect to required system services

const std = @import("std");
const ServiceManager = @import("services/sm/service_manager.zig").ServiceManager;

/// Initialize all core HLE services
/// This must be called after ServiceManager is created but before any game code runs
pub fn initializeServices(service_manager: *ServiceManager) !void {
    std.log.info("[ServiceInit] Registering HLE services...", .{});

    // Service Manager itself ("sm:" service)
    try registerService(service_manager, "sm:", 50, false);

    // Filesystem services
    try registerService(service_manager, "fsp-srv", 61, false); // Filesystem service
    try registerService(service_manager, "fsp-ldr", 1, false); // Filesystem loader
    try registerService(service_manager, "fsp-pr", 1, false); // Filesystem proxy

    // HID (Human Interface Device) services
    try registerService(service_manager, "hid", 6, false); // Controller input
    try registerService(service_manager, "hid:dbg", 1, false); // HID debugging
    try registerService(service_manager, "hid:sys", 2, false); // HID system
    try registerService(service_manager, "irs", 3, false); // IR sensor
    try registerService(service_manager, "irs:sys", 1, false); // IR system

    // Display/Video services
    try registerService(service_manager, "vi:m", 2, false); // Visual interface manager
    try registerService(service_manager, "vi:s", 3, false); // Visual interface system
    try registerService(service_manager, "vi:u", 6, false); // Visual interface user

    // Audio services
    try registerService(service_manager, "audren:u", 2, false); // Audio renderer
    try registerService(service_manager, "audout:u", 4, false); // Audio output
    try registerService(service_manager, "audin:u", 4, false); // Audio input
    try registerService(service_manager, "audrec:u", 2, false); // Audio recording
    try registerService(service_manager, "audctl", 1, false); // Audio control

    // NVIDIA GPU driver services
    try registerService(service_manager, "nvdrv", 4, false); // NVIDIA driver
    try registerService(service_manager, "nvdrv:a", 8, false); // NVIDIA driver applet
    try registerService(service_manager, "nvdrv:s", 3, false); // NVIDIA driver system
    try registerService(service_manager, "nvdrv:t", 3, false); // NVIDIA driver tracing

    // Time services
    try registerService(service_manager, "time:a", 2, false); // Time applet
    try registerService(service_manager, "time:s", 3, false); // Time system
    try registerService(service_manager, "time:u", 4, false); // Time user

    // Applet/Application management
    try registerService(service_manager, "appletOE", 2, false); // Applet open environment
    try registerService(service_manager, "appletAE", 3, false); // Applet auto environment
    try registerService(service_manager, "am:sys", 3, false); // Application manager system
    try registerService(service_manager, "am", 3, false); // Application manager

    // Account services
    try registerService(service_manager, "acc:u0", 5, false); // Account user
    try registerService(service_manager, "acc:u1", 5, false); // Account user alt
    try registerService(service_manager, "acc:aa", 1, false); // Account admin
    try registerService(service_manager, "acc:su", 1, false); // Account super-user

    // Network services
    try registerService(service_manager, "nifm:u", 5, false); // Network interface manager
    try registerService(service_manager, "nifm:s", 2, false); // Network interface system
    try registerService(service_manager, "sfdnsres", 4, false); // DNS resolver
    try registerService(service_manager, "sockets:u", 16, false); // BSD sockets

    // Settings/Configuration
    try registerService(service_manager, "set", 2, false); // Settings
    try registerService(service_manager, "set:cal", 1, false); // Settings calibration
    try registerService(service_manager, "set:fd", 1, false); // Settings factory
    try registerService(service_manager, "set:sys", 3, false); // Settings system

    // Power management
    try registerService(service_manager, "psm", 1, false); // Power state manager
    try registerService(service_manager, "pcv", 1, false); // Performance/clock/voltage
    try registerService(service_manager, "tc", 1, false); // Temperature control
    try registerService(service_manager, "fan", 1, false); // Fan control

    // Debug/Development
    try registerService(service_manager, "ldr:ro", 2, false); // Loader (RO - relocatable objects)
    try registerService(service_manager, "ldr:dmnt", 1, false); // Loader debug monitor
    try registerService(service_manager, "ldr:shel", 1, false); // Loader shell
    try registerService(service_manager, "pm:dmnt", 1, false); // Process manager debug
    try registerService(service_manager, "pm:shell", 1, false); // Process manager shell
    try registerService(service_manager, "pm:info", 1, false); // Process manager info

    // Friends/Social
    try registerService(service_manager, "friend:u", 2, false); // Friends user
    try registerService(service_manager, "friend:v", 1, false); // Friends viewer
    try registerService(service_manager, "friend:a", 1, false); // Friends admin

    // Save data/Profile
    try registerService(service_manager, "pdm:ntfy", 1, false); // Play data notification
    try registerService(service_manager, "pdm:qry", 2, false); // Play data query

    // Miscellaneous essential services
    try registerService(service_manager, "pl:u", 4, false); // Shared fonts
    try registerService(service_manager, "ns:vm", 2, false); // Nintendo shell VM
    try registerService(service_manager, "ns:dev", 1, false); // Nintendo shell dev
    try registerService(service_manager, "pctl", 1, false); // Parental control
    try registerService(service_manager, "btm", 2, false); // Bluetooth manager
    try registerService(service_manager, "btm:sys", 1, false); // Bluetooth system
    try registerService(service_manager, "capsrv", 3, false); // Capture service
    try registerService(service_manager, "ssl", 2, false); // SSL/TLS
    try registerService(service_manager, "nim", 1, false); // Network install manager
    try registerService(service_manager, "nim:shp", 1, false); // NIM shopping
    try registerService(service_manager, "eupld:c", 1, false); // Error upload client
    try registerService(service_manager, "eupld:r", 1, false); // Error upload  report

    std.log.info("[ServiceInit] Successfully registered {} services", .{getRegisteredCount(service_manager)});
}

/// Helper to register a service with error handling
fn registerService(sm: *ServiceManager, name: []const u8, max_sessions: u32, is_light: bool) !void {
    sm.registerSystemService(name, max_sessions, is_light) catch |err| {
        std.log.warn("[ServiceInit] Failed to register '{s}': {}", .{ name, err });
        return; // Continue with other services even if one fails
    };
    std.log.debug("[ServiceInit]   Registered: {s} (max_sessions={})", .{ name, max_sessions });
}

/// Count registered services for reporting
fn getRegisteredCount(sm: *ServiceManager) usize {
    var count: usize = 0;
    for (0..sm.services.len) |i| {
        if (!sm.services[i].isFree()) {
            count += 1;
        }
    }
    return count;
}

/// Initialize service managers (HID, Display, Audio, etc.)
/// Call this after hardware/subsystem initialization
pub fn initializeManagers(
    service_manager: *ServiceManager,
    hid_manager: anytype,
    display_manager: anytype,
    audio_manager: anytype,
    nvdrv_manager: anytype,
    applet_manager: anytype,
    content_manager: anytype,
) void {
    if (hid_manager) |hm| {
        service_manager.setHidManager(hm);
        std.log.info("[ServiceInit] HID manager attached", .{});
    }

    if (display_manager) |dm| {
        service_manager.setDisplayManager(dm);
        std.log.info("[ServiceInit] Display manager attached", .{});
    }

    if (audio_manager) |am| {
        service_manager.setAudioManager(am);
        std.log.info("[ServiceInit] Audio manager attached", .{});
    }

    if (nvdrv_manager) |nm| {
        service_manager.setNvDrvManager(nm);
        std.log.info("[ServiceInit] NVDRV manager attached", .{});
    }

    if (applet_manager) |apm| {
        service_manager.setAppletManager(apm);
        std.log.info("[ServiceInit] Applet manager attached", .{});
    }

    if (content_manager) |cm| {
        service_manager.setContentManager(cm);
        std.log.info("[ServiceInit] Content manager attached", .{});
    }
}
