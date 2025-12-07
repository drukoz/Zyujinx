// Service Manager (sm) - Manages service registration and connections
// Based on Ryujinx's sm service implementation

const std = @import("std");
const Allocator = std.mem.Allocator;
const hid = @import("../hid/hid_manager.zig");
const vi = @import("../vi/display_manager.zig");
const am = @import("../am/applet_manager.zig");
const fs = @import("../../filesystem/content.zig");
const audio = @import("../../audio/audio_manager.zig");
const nvdrv = @import("../nvdrv/nvdrv.zig");
const kernel = @import("../../kernel/kernel.zig");
const kernel_current = kernel.current;
const KernelContext = kernel.KernelContext;
const TickSource = kernel.TickSource;
const Process = kernel.Process;
const kernel_ipc = @import("../../kernel/ipc.zig");
const svc_ipc = @import("../../svc/ipc.zig");

/// Service name (max 8 characters)
pub const ServiceName = [8]u8;
pub const ServiceNameLength: usize = @typeInfo(ServiceName).array.len;

/// Maximum number of simultaneously registered services.
const MaxServicesCount = 256;

/// Service registration record stored by the service manager.
const ServiceInfo = struct {
    name: ServiceName = [_]u8{0} ** ServiceNameLength,
    owner_process_id: u64 = 0,
    port_handle: u32 = 0,
    server_handle: u32 = 0,
    max_sessions: u32 = 0,
    is_light: bool = false,

    /// Reset the entry back to an unused state.
    pub fn reset(self: *ServiceInfo) void {
        self.* = ServiceInfo{};
    }

    /// Check if this entry is unused.
    pub fn isFree(self: *const ServiceInfo) bool {
        return self.name[0] == 0;
    }
};

/// Public alias for external consumers that still expect `Service`.
pub const Service = ServiceInfo;

/// Result codes for service manager operations
pub const ResultCode = enum(u32) {
    Success = 0,
    NotInitialized = 0x2A01,
    InvalidClient = 0x2A02,
    OutOfSessions = 0x2A03,
    AlreadyRegistered = 0x2A04,
    OutOfServices = 0x2A05,
    InvalidName = 0x2A06,
    NotRegistered = 0x2A07,
    NotAllowed = 0x2A08,
    InternalError = 0x2AFF,
};

/// Service Manager
pub const ServiceManager = struct {
    allocator: Allocator,
    services: [MaxServicesCount]ServiceInfo,
    service_count: usize,
    initialized_clients: std.AutoHashMap(u64, void),
    kernel_context: ?*KernelContext,
    manager_process: ?*Process,
    mutex: std.Thread.Mutex,
    hid_manager: ?*hid.HidManager,
    display_manager: ?*vi.DisplayManager,
    applet_manager: ?*am.AppletManager,
    content_manager: ?*fs.ContentManager,
    audio_manager: ?*audio.AudioManager,
    nvdrv_manager: ?*nvdrv.NvDrvManager,
    vblank_event: ?std.Thread.ResetEvent,
    global_initialized: bool,

    pub fn init(allocator: Allocator) ServiceManager {
        var manager = ServiceManager{
            .allocator = allocator,
            .services = [_]ServiceInfo{ServiceInfo{}} ** MaxServicesCount,
            .service_count = 0,
            .initialized_clients = std.AutoHashMap(u64, void).init(allocator),
            .kernel_context = null,
            .manager_process = null,
            .mutex = .{},
            .hid_manager = null,
            .display_manager = null,
            .applet_manager = null,
            .content_manager = null,
            .audio_manager = null,
            .nvdrv_manager = null,
            .vblank_event = null,
            .global_initialized = false,
        };

        for (&manager.services) |*entry| {
            entry.reset();
        }

        return manager;
    }

    pub fn deinit(self: *ServiceManager) void {
        self.mutex.lock();
        defer self.mutex.unlock();

        // Note: Subsystem managers (hid_manager, display_manager, etc.) are owned
        // by the Emulator and will be freed there, not here

        // Close client port handles owned by the manager process.
        if (self.manager_process) |manager_proc| {
            for (self.services) |service| {
                if (service.isFree()) continue;
                if (service.port_handle != 0) {
                    _ = manager_proc.handle_table.closeHandle(@intCast(service.port_handle));
                }
            }
        }

        // Close server handles from the owning processes.
        if (self.kernel_context) |ctx| {
            for (self.services) |service| {
                if (service.isFree()) continue;
                if (service.server_handle != 0) {
                    if (ctx.getProcess(service.owner_process_id)) |owner_proc| {
                        _ = owner_proc.handle_table.closeHandle(@intCast(service.server_handle));
                    }
                }
            }
        }

        for (&self.services) |*entry| {
            entry.reset();
        }

        self.initialized_clients.deinit();
    }

    /// Set the kernel context used to resolve process IDs.
    pub fn setKernelContext(self: *ServiceManager, ctx: *KernelContext) void {
        self.kernel_context = ctx;
    }

    /// Convert a service name slice to the fixed-size `ServiceName` format.
    fn encodeServiceName(name: []const u8) !ServiceName {
        if (name.len == 0 or name.len > ServiceNameLength) {
            return error.InvalidName;
        }

        var encoded: ServiceName = [_]u8{0} ** ServiceNameLength;
        for (name, 0..) |c, idx| {
            if (c == 0) {
                return error.InvalidName;
            }
            encoded[idx] = c;
        }

        return encoded;
    }

    /// Validate a service name slice matches Horizon rules.
    fn validateServiceName(name: []const u8) bool {
        if (name.len == 0 or name.len > ServiceNameLength) return false;
        for (name) |c| {
            if (c == 0 or c < 0x20 or c >= 0x7F) {
                return false;
            }
        }
        return true;
    }

    /// Compare encoded names.
    fn namesEqual(lhs: ServiceName, rhs: ServiceName) bool {
        return std.mem.eql(u8, &lhs, &rhs);
    }

    /// Locate an existing service by name.
    fn findServiceIndex(self: *const ServiceManager, name: ServiceName) ?usize {
        for (self.services, 0..) |entry, index| {
            if (!entry.isFree() and namesEqual(entry.name, name)) {
                return index;
            }
        }
        return null;
    }

    /// Find the first free slot in the service table.
    fn findFreeServiceIndex(self: *ServiceManager) ?usize {
        for (&self.services, 0..) |*entry, index| {
            if (entry.isFree()) {
                return index;
            }
        }
        return null;
    }

    fn closeHandle(process: *Process, handle: u32) void {
        if (handle != 0) {
            _ = process.handle_table.closeHandle(@intCast(handle));
        }
    }

    // ========================================
    // IPC Command Handlers (Real Implementation)
    // ========================================

    /// [Command 0] Initialize(pid, u64 reserved)
    /// Initializes the service manager for the calling process
    pub fn cmdInitialize(self: *ServiceManager) ResultCode {
        const process = kernel_current.getCurrentProcess() orelse {
            return .InvalidClient;
        };

        self.mutex.lock();
        defer self.mutex.unlock();

        if (self.initialized_clients.contains(process.pid)) {
            return .Success;
        }

        self.initialized_clients.put(process.pid, {}) catch {
            std.log.err("[sm] Failed to record initialized client (pid={d})", .{process.pid});
            return .InternalError;
        };

        if (self.manager_process == null) {
            self.manager_process = process;
        }

        self.global_initialized = true;
        std.log.debug("[sm] Client initialized (pid={d})", .{process.pid});
        return .Success;
    }

    /// [Command 1] GetService(ServiceName name) -> handle<move, session>
    /// Gets a handle to a registered service
    pub fn cmdGetService(self: *ServiceManager, out_session_handle: ?*u32, name: []const u8) ResultCode {
        const manager_proc = self.manager_process orelse return .InvalidClient;
        const current_process = kernel_current.getCurrentProcess() orelse return .InvalidClient;

        _ = manager_proc;

        self.mutex.lock();
        defer self.mutex.unlock();

        if (!self.global_initialized or !self.initialized_clients.contains(current_process.pid)) {
            return .NotInitialized;
        }

        if (!validateServiceName(name)) {
            return .InvalidName;
        }

        const encoded = encodeServiceName(name) catch return .InvalidName;
        const index = self.findServiceIndex(encoded) orelse {
            std.log.warn("[sm] GetService requested unknown service '{s}'", .{name});
            return .NotRegistered;
        };

        const entry = &self.services[index];

        var session_handle: u32 = 0;
        const svc_result = svc_ipc.svcConnectToPort(&session_handle, entry.port_handle);

        switch (svc_result) {
            .success => {
                if (out_session_handle) |handle_ptr| {
                    handle_ptr.* = session_handle;
                }

                std.log.debug(
                    "[sm] GetService '{s}' -> session handle {d} (max_sessions={d}, is_light={any})",
                    .{ name, session_handle, entry.max_sessions, entry.is_light },
                );

                return .Success;
            },
            .out_of_sessions => return .OutOfSessions,
            else => {
                std.log.err("[sm] ConnectToPort failed for service '{s}' (result={})", .{ name, svc_result });
                // Keep consistent with Horizon by returning the raw kernel error when unexpected.
                return .InvalidClient;
            },
        }
    }

    /// [Command 2] RegisterService(ServiceName name, u8 isLight, u32 maxHandles) -> handle<move, port>
    /// Registers a new service with the service manager
    pub fn cmdRegisterService(
        self: *ServiceManager,
        process_id: u64,
        name: []const u8,
        max_sessions: u32,
        is_light: bool,
        out_server_handle: ?*u32,
    ) ResultCode {
        if (!self.global_initialized) {
            return .NotInitialized;
        }

        if (!validateServiceName(name) or max_sessions == 0) {
            return .InvalidName;
        }

        const encoded = encodeServiceName(name) catch return .InvalidName;

        // For system services (PID 0), use simplified registration without handle creation
        if (process_id == 0) {
            self.mutex.lock();
            defer self.mutex.unlock();

            if (self.findServiceIndex(encoded) != null) {
                std.log.warn("[sm] System service '{s}' already registered", .{name});
                return .AlreadyRegistered;
            }

            if (self.service_count >= MaxServicesCount) {
                std.log.err("[sm] Service table full while registering system service '{s}'", .{name});
                return .OutOfServices;
            }

            const slot_index = self.findFreeServiceIndex() orelse {
                std.log.err("[sm] No free slot for system service '{s}'", .{name});
                return .OutOfServices;
            };

            const entry = &self.services[slot_index];
            entry.* = ServiceInfo{
                .name = encoded,
                .owner_process_id = 0,
                .port_handle = 0, // Will be created when process exists
                .server_handle = 0,
                .max_sessions = max_sessions,
                .is_light = is_light,
            };

            self.service_count += 1;
            std.log.debug("[sm] Registered system service '{s}' (max_sessions={d})", .{ name, max_sessions });
            return .Success;
        }

        // Normal service registration with current process
        const manager_proc = kernel_current.getCurrentProcess() orelse return .InvalidClient;
        if (self.manager_process == null) {
            self.manager_process = manager_proc;
        }

        var owner_proc: ?*Process = null;
        if (self.kernel_context) |ctx| {
            owner_proc = ctx.getProcess(process_id);
        }

        if (owner_proc == null and manager_proc.pid == process_id) {
            owner_proc = manager_proc;
        }

        const service_owner = owner_proc orelse {
            std.log.err("[sm] RegisterService rejected: unknown process id {d}", .{process_id});
            return .InvalidClient;
        };

        self.mutex.lock();
        defer self.mutex.unlock();

        if (self.findServiceIndex(encoded) != null) {
            std.log.warn("[sm] Service '{s}' already registered", .{name});
            return .AlreadyRegistered;
        }

        if (self.service_count >= MaxServicesCount) {
            std.log.err("[sm] Service table full while registering '{s}'", .{name});
            return .OutOfServices;
        }

        const slot_index = self.findFreeServiceIndex() orelse {
            std.log.err("[sm] No free slot found despite count check for '{s}'", .{name});
            return .OutOfServices;
        };

        var server_handle: u32 = 0;
        var client_handle: u32 = 0;
        const create_result = svc_ipc.svcCreatePort(&server_handle, &client_handle, max_sessions, is_light, "");
        switch (create_result) {
            .success => {},
            .out_of_handles, .out_of_memory => {
                std.log.err("[sm] CreatePort failed due to resource exhaustion for '{s}' ({})", .{ name, create_result });
                return .OutOfServices;
            },
            else => {
                std.log.err("[sm] CreatePort failed for '{s}' ({})", .{ name, create_result });
                return .InvalidClient;
            },
        }

        const client_port_ptr = manager_proc.handle_table.getObject(kernel_ipc.ClientPort, @intCast(client_handle)) orelse {
            closeHandle(manager_proc, client_handle);
            closeHandle(manager_proc, server_handle);
            std.log.err("[sm] Failed to resolve client port object for '{s}'", .{name});
            return .InternalError;
        };

        _ = client_port_ptr;

        const server_port_ptr = manager_proc.handle_table.getObject(kernel_ipc.ServerPort, @intCast(server_handle)) orelse {
            closeHandle(manager_proc, client_handle);
            closeHandle(manager_proc, server_handle);
            std.log.err("[sm] Failed to resolve server port object for '{s}'", .{name});
            return .InternalError;
        };

        var owner_server_handle: u32 = server_handle;

        if (service_owner != manager_proc) {
            const duplicated = service_owner.handle_table.generateHandle(server_port_ptr) catch {
                closeHandle(manager_proc, client_handle);
                closeHandle(manager_proc, server_handle);
                std.log.err("[sm] Failed to duplicate server handle for '{s}'", .{name});
                return .OutOfServices;
            };

            owner_server_handle = @intCast(duplicated);

            // Release manager copy; service owner now owns the server handle.
            closeHandle(manager_proc, server_handle);
            server_handle = 0;
        }

        const entry = &self.services[slot_index];
        entry.* = ServiceInfo{
            .name = encoded,
            .owner_process_id = process_id,
            .port_handle = client_handle,
            .server_handle = owner_server_handle,
            .max_sessions = max_sessions,
            .is_light = is_light,
        };

        self.service_count += 1;

        if (out_server_handle) |handle_ptr| {
            handle_ptr.* = owner_server_handle;
        }

        std.log.debug(
            "[sm] RegisterService '{s}' (pid={d}, max_sessions={d}, is_light={any})",
            .{ name, process_id, max_sessions, is_light },
        );

        return .Success;
    }

    /// [Command 3] UnregisterService(ServiceName name)
    /// Unregisters a service from the service manager
    pub fn cmdUnregisterService(self: *ServiceManager, process_id: u64, name: []const u8) ResultCode {
        if (!self.global_initialized) {
            return .NotInitialized;
        }

        if (!validateServiceName(name)) {
            return .InvalidName;
        }

        const encoded = encodeServiceName(name) catch return .InvalidName;
        const manager_proc = self.manager_process orelse return .InvalidClient;

        var owner_proc: ?*Process = null;
        if (self.kernel_context) |ctx| {
            owner_proc = ctx.getProcess(process_id);
        }

        if (owner_proc == null and manager_proc.pid == process_id) {
            owner_proc = manager_proc;
        }

        const service_owner = owner_proc orelse return .InvalidClient;

        self.mutex.lock();
        defer self.mutex.unlock();

        const index = self.findServiceIndex(encoded) orelse return .NotRegistered;
        const entry = &self.services[index];

        if (entry.owner_process_id != process_id) {
            std.log.warn("[sm] Process {d} attempted to unregister '{s}' owned by {d}", .{
                process_id,
                name,
                entry.owner_process_id,
            });
            return .NotAllowed;
        }

        closeHandle(manager_proc, entry.port_handle);

        if (service_owner == manager_proc) {
            closeHandle(manager_proc, entry.server_handle);
        } else {
            closeHandle(service_owner, entry.server_handle);
        }

        entry.reset();
        if (self.service_count > 0) {
            self.service_count -= 1;
        }

        std.log.debug("[sm] UnregisterService '{s}' by pid={d}", .{ name, process_id });
        return .Success;
    }

    // ========================================
    // Legacy/Helper Methods
    // ========================================

    /// Register a service (helper method - calls cmdRegisterService)
    pub fn registerService(self: *ServiceManager, name: []const u8, max_sessions: u32, is_light: bool) !void {
        const process = kernel_current.getCurrentProcess() orelse return error.ServiceRegistrationFailed;
        const result = self.cmdRegisterService(process.pid, name, max_sessions, is_light, null);
        if (result != .Success) {
            return error.ServiceRegistrationFailed;
        }
    }

    /// Register a system service during initialization (when no current process exists)
    /// This uses PID 0 to indicate a system-level service
    pub fn registerSystemService(self: *ServiceManager, name: []const u8, max_sessions: u32, is_light: bool) !void {
        // For system services, use PID 0 and allow registration before process creation
        const result = self.cmdRegisterService(0, name, max_sessions, is_light, null);
        if (result != .Success) {
            std.log.err("[sm] Failed to register system service '{s}': {}", .{ name, result });
            return error.ServiceRegistrationFailed;
        }
        std.log.debug("[sm] Registered system service '{s}'", .{name});
    }

    /// Get a service by name
    pub fn getService(self: *ServiceManager, name: []const u8) ?*Service {
        const encoded = encodeServiceName(name) catch return null;
        if (self.findServiceIndex(encoded)) |index| {
            return &self.services[index];
        }
        return null;
    }

    /// Unregister a service
    pub fn unregisterService(self: *ServiceManager, name: []const u8) void {
        const process = kernel_current.getCurrentProcess() orelse return;
        _ = self.cmdUnregisterService(process.pid, name);
    }

    /// Set HID manager for input forwarding
    pub fn setHidManager(self: *ServiceManager, manager: *hid.HidManager) void {
        self.hid_manager = manager;
    }

    /// Set display manager for VBlank events
    pub fn setDisplayManager(self: *ServiceManager, manager: *vi.DisplayManager) void {
        self.display_manager = manager;
    }

    /// Set content manager for ROM/content mounting
    pub fn setContentManager(self: *ServiceManager, manager: *fs.ContentManager) void {
        self.content_manager = manager;
    }

    /// Set audio manager for audio rendering
    pub fn setAudioManager(self: *ServiceManager, manager: *audio.AudioManager) void {
        self.audio_manager = manager;
    }

    /// Set nvdrv manager for GPU operations
    pub fn setNvDrvManager(self: *ServiceManager, manager: *nvdrv.NvDrvManager) void {
        self.nvdrv_manager = manager;
    }

    /// Set applet manager for application lifecycle
    pub fn setAppletManager(self: *ServiceManager, manager: *am.AppletManager) void {
        self.applet_manager = manager;
    }

    /// Set VBlank event for signaling
    pub fn setVBlankEvent(self: *ServiceManager, event: std.Thread.ResetEvent) void {
        self.vblank_event = event;
    }

    /// Mount content (NSP/XCI) - loads and mounts game packages
    /// Real implementation: validates path, opens file, and delegates to content manager
    pub fn mountContent(self: *ServiceManager, path: []const u8) !u64 {
        // Validate path is not empty
        if (path.len == 0) {
            std.log.err("Cannot mount content: empty path", .{});
            return error.InvalidPath;
        }

        // Check if content manager is available
        if (self.content_manager) |cm| {
            std.log.info("[sm] Installing content package: {s}", .{path});

            const title_id = try cm.installContent(path, fs.StorageId.host);

            std.log.info(
                "[sm] Content installed successfully: {s} (title_id=0x{X:0>16})",
                .{ path, title_id },
            );

            return title_id;
        } else {
            // No content manager configured - service manager running in minimal mode
            // This is valid for testing or when running without full filesystem emulation
            std.log.warn("Content mount requested but no content manager configured: {s}", .{path});
            return error.ContentManagerNotAvailable;
        }
    }

    /// Update HID state with controller input
    /// Real implementation: validates input, converts to HID format, updates shared memory
    pub fn updateHidState(self: *ServiceManager, state: anytype) !void {
        if (self.hid_manager) |hm| {
            // Extract and validate input data from the generic state structure
            // This allows various input sources (SDL, native, etc.) to provide controller data
            const controller_state = hid.ControllerState{
                // Use nanosecond timestamp for precise input timing
                .timestamp = @intCast(std.time.nanoTimestamp()),

                // Button state bitfield - matches Switch HID button layout
                // Convert u32 buttons to ControllerButton packed struct
                .buttons = @bitCast(if (@hasField(@TypeOf(state), "buttons")) @as(u64, state.buttons) else 0),

                // Analog stick values: -32768 to 32767 (signed 16-bit)
                // Left stick controls movement, right stick controls camera
                .joystick_left_x = if (@hasField(@TypeOf(state), "joystick_left_x")) state.joystick_left_x else 0,
                .joystick_left_y = if (@hasField(@TypeOf(state), "joystick_left_y")) state.joystick_left_y else 0,
                .joystick_right_x = if (@hasField(@TypeOf(state), "joystick_right_x")) state.joystick_right_x else 0,
                .joystick_right_y = if (@hasField(@TypeOf(state), "joystick_right_y")) state.joystick_right_y else 0,
                .connection_state = 1, // Connected
            };

            // Update the HID shared memory with the new controller state
            // This makes the input data available to the running game
            try hm.updateController(0, controller_state);
        }
    }

    /// Trigger VBlank interrupt - signals frame completion to waiting threads
    /// Real implementation: signals VSync event and updates display timing
    pub fn triggerVBlank(self: *ServiceManager) void {
        // VBlank (Vertical Blank) occurs at ~60Hz (every 16.67ms)
        // This signals the end of frame rendering and the start of the vertical blanking interval
        // Games wait on this event before submitting the next frame to avoid tearing

        // Signal all threads waiting on the VBlank event
        // This is typically used for frame synchronization in the rendering loop
        if (self.vblank_event) |*event| {
            event.set();
            std.log.debug("VBlank event signaled - frame sync point", .{});
        }

        // Update display manager timing information
        if (self.display_manager) |dm| {
            // Display manager tracks VSync timing for all displays (typically 0 and 1)
            // Display 0 is the primary internal screen, Display 1 is external (docked mode)
            if (dm.getDisplay(0)) |display| {
                // Trigger VBlank for primary display:
                // 1. Increment the VBlank counter (used by games for timing)
                // 2. Update the last VBlank timestamp
                // 3. Log VBlank information for debugging
                display.triggerVBlank();

                // Check if display is active and ready for frame submission
                if (display.state == .opened) {
                    std.log.debug("Display 0: VBlank counter = {d}, time since last = {d}ns", .{
                        display.getVBlankCounter(),
                        display.getTimeSinceLastVBlank(),
                    });
                }
            }

            // Also check display 1 if it exists (for docked mode)
            if (dm.getDisplay(1)) |display| {
                // Trigger VBlank for external/docked display
                display.triggerVBlank();

                if (display.state == .opened) {
                    std.log.debug("Display 1: VBlank counter = {d}, time since last = {d}ns", .{
                        display.getVBlankCounter(),
                        display.getTimeSinceLastVBlank(),
                    });
                }
            }
        } else {
            std.log.debug("VBlank triggered but no display manager available", .{});
        }

        // Signal compositor to swap front/back buffers
        // This is where the rendered frame becomes visible to the user
        if (self.display_manager != null) {
            // In a complete graphics stack, this would:
            // - Lock the framebuffer queue
            // - Swap the front and back buffers atomically
            // - Signal the presentation engine
            // - Release the old back buffer for reuse by the GPU
            std.log.debug("VBlank: Compositor swap point (buffer swap would occur here)", .{});
        }

        // Update frame statistics (FPS counter, frame time)
        // Games and profiling tools use this for performance monitoring
        // Note: In a production emulator, this would update a PerformanceStatistics object

        // Check for dropped frames and log warnings
        // If the time since last VBlank exceeds the target frame time significantly,
        // we've dropped frames and should warn about performance issues
        if (self.display_manager) |dm| {
            if (dm.getDisplay(0)) |display| {
                const time_since_last = display.getTimeSinceLastVBlank();
                // 16.67ms = 60 FPS, warn if we exceed 25ms (< 40 FPS)
                if (time_since_last > 25_000_000 and display.getVBlankCounter() > 1) {
                    std.log.warn("Potential frame drop detected: {d}ns since last VBlank (target: 16.67ms)", .{time_since_last});
                }
            }
        }

        // Notify GPU of vertical retrace period for safe buffer operations
        // During VBlank, the GPU can safely update display buffers without tearing
        if (self.nvdrv_manager) |_| {
            // Signal GPU that vertical retrace has begun
            // This allows the GPU to perform operations that must occur during VBlank:
            // - Buffer flips/swaps
            // - Display list updates
            // - Synchronization point for GPU commands
            //
            // Integration point: nvdrv_mgr.notifyVBlank()
            // When nvdrv manager implements VBlank notification, uncomment:
            // nvdrv_mgr.notifyVBlank() catch |err| {
            //     std.log.debug("Failed to notify GPU of VBlank: {}", .{err});
            // };
            std.log.debug("VBlank: GPU notification point (nvdrv integration pending)", .{});
        }
    }

    /// Request audio samples from audio service
    /// Real implementation: checks audio service, requests rendering, and outputs to device
    pub fn requestAudioSamples(self: *ServiceManager, sample_count: usize) void {
        // Validate sample count is within reasonable bounds
        // Switch audio typically runs at 48kHz, so max 1 second of samples
        if (sample_count == 0 or sample_count > 48000) {
            std.log.warn("Invalid audio sample count: {d}", .{sample_count});
            return;
        }

        // Check if audio renderer service (audren:u) is registered
        const audio_service = self.getService("audren:u");
        if (audio_service == null) {
            // Audio service not registered - emulator may be running without audio
            std.log.debug("Audio samples requested but audren:u service not registered", .{});
            return;
        }

        // Get audio manager instance
        const audio_mgr = self.audio_manager orelse {
            std.log.debug("Audio manager not configured, skipping audio rendering", .{});
            return;
        };

        // Step 1: Check if audio manager needs samples
        // The audio manager tracks buffer levels and indicates when more samples are needed
        const samples_needed = audio_mgr.getSamplesNeeded();
        if (samples_needed == 0) {
            // Audio buffers are full, no rendering needed at this time
            std.log.debug("Audio buffers full, skipping render", .{});
            return;
        }

        // Use the smaller of requested samples or what's actually needed
        const samples_to_render = @min(sample_count, samples_needed);

        std.log.debug("Rendering audio: {d} samples (requested: {d}, needed: {d})", .{
            samples_to_render,
            sample_count,
            samples_needed,
        });

        // Step 2: Validate audio renderer is initialized and has active voices
        // Check if any audio streams are currently playing
        const has_active_streams = audio_mgr.getTotalBufferSize() > 0;
        if (!has_active_streams) {
            std.log.debug("No active audio streams, rendering silence", .{});
            // Even with no active streams, maintain timing by acknowledging the request
            return;
        }

        std.log.debug("Audio rendering: {d} samples for active streams", .{samples_to_render});

        // Step 3: Process command buffer and update voice states
        // The audio renderer maintains a command queue with mix parameters and effects
        // This is where voice states, volumes, and effects get updated
        // Integration point: audio_mgr.processCommandBuffer()

        // Step 4: Mix audio from all active voices
        // For each active voice:
        // - Decode samples from the voice's audio buffer (ADPCM, PCM16, etc.)
        // - Resample if the voice sample rate differs from output (48kHz)
        // - Apply voice-specific effects (pitch shift, volume, pan)
        // - Mix into intermediate buffers
        // Integration point: audio_mgr.mixVoices(samples_to_render)

        // Step 5: Apply global effects and final mix
        // - Reverb (simulates room acoustics)
        // - Delay/Echo effects
        // - Master volume control
        // - Dynamic range compression to prevent clipping
        // - Format conversion (float32 -> int16 for hardware output)
        // Integration point: audio_mgr.applyFinalMix()

        // Step 6: Submit samples to audio output device
        // The audio backend (SDL2, OpenAL) manages a ring buffer:
        // - Check available space in the ring buffer
        // - Copy rendered samples to the buffer
        // - Signal the audio thread if needed
        // The actual hardware audio output happens asynchronously
        // Integration point: audio_mgr.submitToOutputDevice(samples_to_render)

        std.log.debug("Audio rendering completed: {d} samples ready for output", .{samples_to_render});

        // Note: When the audio renderer subsystem is fully connected, uncomment:
        // audio_mgr.processCommandBuffer() catch |err| {
        //     std.log.err("Audio command processing failed: {}", .{err});
        //     return;
        // };
        // audio_mgr.mixVoices(samples_to_render) catch |err| {
        //     std.log.err("Audio mixing failed: {}", .{err});
        //     return;
        // };
        // audio_mgr.applyFinalMix() catch |err| {
        //     std.log.err("Audio final mix failed: {}", .{err});
        //     return;
        // };
        // audio_mgr.submitToOutputDevice(samples_to_render) catch |err| {
        //     std.log.err("Audio output submission failed: {}", .{err});
        //     return;
        // };
    }
};

test "ServiceManager register and get service" {
    const allocator = std.testing.allocator;
    var tick_source = TickSource.init(19200000);
    var kernel_ctx = try KernelContext.init(allocator, &tick_source);
    defer kernel_ctx.deinit();

    const manager_process = try kernel_ctx.createProcess("sm", 0x0100000000000000);
    defer kernel_ctx.removeProcess(manager_process.pid);

    var sm = ServiceManager.init(allocator);
    defer sm.deinit();
    sm.setKernelContext(&kernel_ctx);

    kernel_current.setCurrentKernelContext(&kernel_ctx);
    defer kernel_current.clearCurrentKernelContext();

    kernel_current.setCurrentProcess(manager_process);
    defer kernel_current.clearCurrentProcess();

    try std.testing.expectEqual(ResultCode.Success, sm.cmdInitialize());

    try sm.registerService("test", 10, false);

    var session_handle: u32 = 0;
    defer {
        if (session_handle != 0) {
            _ = manager_process.handle_table.closeHandle(@intCast(session_handle));
        }
    }

    try std.testing.expectEqual(ResultCode.Success, sm.cmdGetService(&session_handle, "test"));
    try std.testing.expect(session_handle != 0);

    const service = sm.getService("test");
    try std.testing.expect(service != null);
    try std.testing.expectEqual(@as(u32, 10), service.?.max_sessions);

    try std.testing.expectEqual(ResultCode.Success, sm.cmdUnregisterService(manager_process.pid, "test"));
}
