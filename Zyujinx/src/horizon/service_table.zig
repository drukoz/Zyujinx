// Service table for Horizon OS services
// Uses comptime-based service registration instead of C# generators

const std = @import("std");
const common = @import("common/common.zig");
const Result = common.Result;
const SfResult = common.SfResult;
const hle = @import("hle");
const kernel_current = hle.kernel.current;
const svc_ipc = hle.svc.ipc;
const hipc = @import("ipc/ipc.zig");

/// IPC request/response command structure
pub const IpcCommand = struct {
    command_id: u32,
    data: []const u8,
};

/// IPC response structure
pub const IpcResponse = struct {
    result_code: u32,
    data: []const u8,
};

/// IPC server port for service communication
pub const IpcServerPort = struct {
    name: []const u8,
    max_sessions: u32,
    active_sessions: std.atomic.Value(u32),
    handle: u32, // Port handle (simulated)
    running: std.atomic.Value(bool),

    pub fn init(name: []const u8, max_sessions: u32) IpcServerPort {
        return .{
            .name = name,
            .max_sessions = max_sessions,
            .active_sessions = std.atomic.Value(u32).init(0),
            .handle = 0,
            .running = std.atomic.Value(bool).init(false),
        };
    }

    pub fn start(self: *IpcServerPort) !void {
        self.running.store(true, .release);
        std.log.info("IPC port '{s}' started (max sessions: {})", .{ self.name, self.max_sessions });
    }

    pub fn stop(self: *IpcServerPort) void {
        self.running.store(false, .release);
        std.log.info("IPC port '{s}' stopped", .{self.name});
    }

    pub fn acceptSession(self: *IpcServerPort) !void {
        const current = self.active_sessions.fetchAdd(1, .acquire);
        if (current >= self.max_sessions) {
            self.active_sessions.fetchSub(1, .release);
            return error.MaxSessionsReached;
        }
    }

    pub fn closeSession(self: *IpcServerPort) void {
        _ = self.active_sessions.fetchSub(1, .release);
    }
};

/// Service manager registry for tracking registered services
pub const ServiceRegistry = struct {
    allocator: std.mem.Allocator,
    services: std.StringHashMap(ServiceHandle),
    mutex: std.Thread.Mutex,
    service_manager: ?*hle.services.sm.ServiceManager,
    kernel_context: ?*hle.KernelContext,
    manager_process: ?*hle.Process,
    manager_initialized: bool,
    next_handle: u32,

    const ServiceHandle = struct {
        name: []const u8,
        handle: u32,
        max_sessions: u32,
        is_light: bool,
    };

    pub fn init(allocator: std.mem.Allocator) ServiceRegistry {
        return .{
            .allocator = allocator,
            .services = std.StringHashMap(ServiceHandle).init(allocator),
            .mutex = .{},
            .service_manager = null,
            .kernel_context = null,
            .manager_process = null,
            .manager_initialized = false,
            .next_handle = 1,
        };
    }

    pub fn deinit(self: *ServiceRegistry) void {
        self.mutex.lock();
        defer self.mutex.unlock();

        var it = self.services.iterator();
        while (it.next()) |entry| {
            self.allocator.free(entry.key_ptr.*);
        }

        self.services.deinit();
        self.detachServiceManager();
    }

    pub fn attachServiceManager(
        self: *ServiceRegistry,
        kernel_ctx: *hle.KernelContext,
        manager_proc: *hle.Process,
        service_manager: *hle.services.sm.ServiceManager,
    ) void {
        self.kernel_context = kernel_ctx;
        self.manager_process = manager_proc;
        self.service_manager = service_manager;
        self.manager_initialized = false;
    }

    pub fn detachServiceManager(self: *ServiceRegistry) void {
        self.service_manager = null;
        self.kernel_context = null;
        self.manager_process = null;
        self.manager_initialized = false;
    }

    const Error = error{
        AlreadyRegistered,
        ServiceManagerUnavailable,
        ServiceManagerInitializationFailed,
        ServiceRegistrationFailed,
        ServiceUnregistrationFailed,
    };

    const ContextGuard = struct {
        prev_ctx: ?*hle.KernelContext,
        prev_proc: ?*hle.Process,
        manager_proc: *hle.Process,

        pub fn restore(self: ContextGuard) void {
            if (self.prev_ctx) |ctx| {
                kernel_current.setCurrentKernelContext(ctx);
            } else {
                kernel_current.clearCurrentKernelContext();
            }

            if (self.prev_proc) |proc| {
                kernel_current.setCurrentProcess(proc);
            } else {
                kernel_current.clearCurrentProcess();
            }
        }
    };

    fn enterManagerContext(self: *ServiceRegistry) Error!ContextGuard {
        const ctx = self.kernel_context orelse return Error.ServiceManagerUnavailable;
        const proc = self.manager_process orelse return Error.ServiceManagerUnavailable;

        const guard = ContextGuard{
            .prev_ctx = kernel_current.getCurrentKernelContext(),
            .prev_proc = kernel_current.getCurrentProcess(),
            .manager_proc = proc,
        };

        kernel_current.setCurrentKernelContext(ctx);
        kernel_current.setCurrentProcess(proc);

        return guard;
    }

    pub fn ensureManagerInitialized(self: *ServiceRegistry) Error!void {
        if (self.service_manager == null) return;
        if (self.manager_initialized) return;

        const guard = try self.enterManagerContext();
        defer guard.restore();

        const result = self.service_manager.?.cmdInitialize();
        if (result != hle.services.sm.ResultCode.Success) {
            std.log.err("SM initialization failed with result {}", .{result});
            return Error.ServiceManagerInitializationFailed;
        }

        self.manager_initialized = true;
    }

    fn hasServiceManager(self: *const ServiceRegistry) bool {
        return self.service_manager != null;
    }

    pub fn registerService(
        self: *ServiceRegistry,
        name: []const u8,
        max_sessions: u32,
        is_light: bool,
    ) Error!u32 {
        self.mutex.lock();
        defer self.mutex.unlock();

        if (self.services.contains(name)) {
            return Error.AlreadyRegistered;
        }

        var assigned_handle: u32 = 0;

        if (self.hasServiceManager()) {
            try self.ensureManagerInitialized();

            var guard = try self.enterManagerContext();
            defer guard.restore();

            var server_handle: u32 = 0;
            const result = self.service_manager.?.cmdRegisterService(
                guard.manager_proc.pid,
                name,
                max_sessions,
                is_light,
                &server_handle,
            );

            switch (result) {
                .Success => assigned_handle = server_handle,
                .AlreadyRegistered => return Error.AlreadyRegistered,
                else => {
                    std.log.err("Failed to register service '{s}' via SM (result {})", .{ name, result });
                    return Error.ServiceRegistrationFailed;
                },
            }
        } else {
            assigned_handle = self.next_handle;
            self.next_handle += 1;
        }

        const name_copy = try self.allocator.dupe(u8, name);
        errdefer self.allocator.free(name_copy);

        try self.services.put(name_copy, .{
            .name = name_copy,
            .handle = assigned_handle,
            .max_sessions = max_sessions,
            .is_light = is_light,
        });

        std.log.info(
            "Service '{s}' registered (handle: {}, max_sessions: {}, is_light: {any})",
            .{ name, assigned_handle, max_sessions, is_light },
        );

        return assigned_handle;
    }

    pub fn getService(self: *ServiceRegistry, name: []const u8) ?ServiceHandle {
        self.mutex.lock();
        defer self.mutex.unlock();
        return self.services.get(name);
    }

    pub fn unregisterService(self: *ServiceRegistry, name: []const u8) void {
        self.mutex.lock();
        defer self.mutex.unlock();

        if (self.services.fetchRemove(name)) |kv| {
            defer self.allocator.free(kv.key);

            if (self.hasServiceManager()) {
                var guard = self.enterManagerContext() catch |err| {
                    std.log.err(
                        "Failed to set SM context for unregister of '{s}': {s}",
                        .{ kv.key, @errorName(err) },
                    );
                    return;
                };
                defer guard.restore();

                const result = self.service_manager.?.cmdUnregisterService(guard.manager_proc.pid, kv.key);
                switch (result) {
                    .Success, .NotRegistered => {},
                    else => std.log.err(
                        "Failed to unregister service '{s}' via SM (result {})",
                        .{ kv.key, result },
                    ),
                }
            }

            std.log.info("Service '{s}' unregistered", .{name});
        }
    }
};

/// Service interface
pub const IService = struct {
    name: []const u8,
    main_fn: *const fn (*ServiceTable) void,
};

/// Service entry with initialization function
pub const ServiceEntry = struct {
    service: IService,
    table: *ServiceTable,

    pub fn init(service: IService, table: *ServiceTable) ServiceEntry {
        return .{
            .service = service,
            .table = table,
        };
    }

    pub fn start(self: ServiceEntry) void {
        self.service.main_fn(self.table);
    }
};

/// Service table managing all Horizon services
pub const ServiceTable = struct {
    allocator: std.mem.Allocator,
    ready_services: std.atomic.Value(u32),
    total_services: u32,
    services_ready_event: std.Thread.ResetEvent,
    registry: ServiceRegistry,
    running: std.atomic.Value(bool),

    pub fn init(allocator: std.mem.Allocator) !ServiceTable {
        return .{
            .allocator = allocator,
            .ready_services = std.atomic.Value(u32).init(0),
            .total_services = 0,
            .services_ready_event = .{},
            .registry = ServiceRegistry.init(allocator),
            .running = std.atomic.Value(bool).init(false),
        };
    }

    pub fn deinit(self: *ServiceTable) void {
        self.registry.deinit();
    }

    /// Get all service entries using comptime registration
    pub fn getServices(self: *ServiceTable, comptime services: anytype) ![]ServiceEntry {
        const services_info = @typeInfo(@TypeOf(services)).@"struct";
        const count = services_info.fields.len;

        var entries = try self.allocator.alloc(ServiceEntry, count);
        errdefer self.allocator.free(entries);

        inline for (services_info.fields, 0..) |field, i| {
            const service = @field(services, field.name);
            entries[i] = ServiceEntry.init(service, self);
        }

        self.total_services = @intCast(count);
        return entries;
    }

    /// Signal that a service is ready
    pub fn signalServiceReady(self: *ServiceTable) void {
        const ready = self.ready_services.fetchAdd(1, .release) + 1;
        if (ready == self.total_services) {
            self.services_ready_event.set();
        }
    }

    /// Wait for all services to be ready
    pub fn waitServicesReady(self: *ServiceTable) void {
        self.services_ready_event.wait();
    }

    pub fn attachServiceManager(
        self: *ServiceTable,
        kernel_ctx: *hle.KernelContext,
        manager_proc: *hle.Process,
        service_manager: *hle.services.sm.ServiceManager,
    ) void {
        self.registry.attachServiceManager(kernel_ctx, manager_proc, service_manager);
    }
};

/// Comptime service registration macro
pub fn Service(comptime name: []const u8, comptime main_fn: anytype) IService {
    return .{
        .name = name,
        .main_fn = main_fn,
    };
}

// Service implementations
// Each service follows the pattern: Initialize -> Signal Ready -> Service Requests -> Shutdown

/// ARP (Application Resource Policy) service
/// Manages application launch properties and registration
/// Implements IReader (arp:r) and IWriter (arp:w) interfaces
fn arpMain(table: *ServiceTable) void {
    std.log.info("ARP service initializing...", .{});

    // Create IPC server ports for ARP
    // Based on Ryujinx: ArpRMaxSessionsCount = 16, ArpWMaxSessionsCount = 8
    var arp_reader = IpcServerPort.init("arp:r", 16);
    var arp_writer = IpcServerPort.init("arp:w", 8);

    // Start the IPC ports
    arp_reader.start() catch |err| {
        std.log.err("Failed to start arp:r port: {}", .{err});
        table.signalServiceReady();
        return;
    };

    arp_writer.start() catch |err| {
        std.log.err("Failed to start arp:w port: {}", .{err});
        arp_reader.stop();
        table.signalServiceReady();
        return;
    };

    // Register services with the service manager
    arp_reader.handle = table.registry.registerService("arp:r", 16, false) catch |err| {
        std.log.err("Failed to register arp:r: {}", .{err});
        0;
    };
    arp_writer.handle = table.registry.registerService("arp:w", 8, false) catch |err| {
        std.log.err("Failed to register arp:w: {}", .{err});
        0;
    };

    // Signal that this service is ready
    table.signalServiceReady();
    std.log.info("ARP service ready", .{});

    // Service request processing loop
    // IReader (arp:r) command handlers:
    // Command 0: GetApplicationLaunchProperty(u64 app_instance_id) -> ApplicationLaunchProperty
    // Command 1: GetApplicationControlProperty(u64 app_instance_id) -> buffer<ApplicationControlProperty>
    // Command 2: GetApplicationProcessProperty(u64 app_instance_id) -> ApplicationProcessProperty
    // Command 3: GetApplicationInstanceId(u64 pid) -> u64 app_instance_id
    // Command 4: GetApplicationInstanceUnregistrationNotifier() -> IUnregistrationNotifier
    // Command 5: ListApplicationInstanceId() -> array<u64> app_instance_ids
    // Command 6: GetMicroApplicationInstanceId(u64 pid) -> u64 app_instance_id
    // Command 7: GetApplicationCertificate(u64 app_instance_id) -> buffer<ApplicationCertificate>
    //
    // IWriter (arp:w) command handlers:
    // Command 0: AcquireRegistrar() -> IRegistrar
    // Command 1: UnregisterApplicationInstance(u64 app_instance_id)
    // Command 2: AcquireApplicationProcessPropertyUpdater(u64 app_instance_id) -> IUpdater
    // Command 3: AcquireApplicationCertificateUpdater(u64 app_instance_id) -> IUpdater
    //
    // IRegistrar command handlers (returned from AcquireRegistrar):
    // Command 0: Issue(u64 pid) -> u64 app_instance_id
    // Command 1: SetApplicationLaunchProperty(ApplicationLaunchProperty property)
    // Command 2: SetApplicationControlProperty(buffer<ApplicationControlProperty> property)

    while (table.running.load(.acquire)) {
        // In a real implementation, this would:
        // 1. Wait for incoming IPC requests using ServerManager.ServiceRequests()
        // 2. Parse CMIF header to extract command ID
        // 3. Dispatch to appropriate command handler based on port and command ID
        // 4. Command handler reads parameters from request buffer
        // 5. Execute business logic (manage application instance database)
        // 6. Write response data and result code
        // 7. Send IPC response back to client

        // The ARP service manages an ApplicationInstanceManager with:
        // - Entries array for application instances (typically 2 slots)
        // - Each entry contains: PID, launch property, control property, process property, certificate
        // - System event for unregistration notifications

        std.time.sleep(100 * std.time.ns_per_ms);
    }

    // Cleanup
    table.registry.unregisterService("arp:r");
    table.registry.unregisterService("arp:w");
    arp_reader.stop();
    arp_writer.stop();

    std.log.info("ARP service shutdown", .{});
}

/// Audio service
/// Handles audio rendering, input, output, and device management
/// Implements multiple audio interfaces: audren:u, audout:u, audin:u, audrec:u, auddev
const CMIF_RESPONSE_MAGIC: u32 = 0x4F434653;
const AUDIO_RENDERER_PARAMETER_SIZE: usize = 0x30;
const AUDIO_COMMAND_BUFFER_SIZE: usize = 0x4000;

const AudioPortType = enum {
    audren_u,
    audout_u,
    audin_u,
    audrec_u,
    auddev,
};

const AudioRendererParams = struct {
    sample_rate: u32,
    sample_count: u32,
    mix_buffer_count: u32,
    mix_count: u32,
    voice_count: u32,
    effect_count: u32,
    revision: u32,
};

const RendererSession = struct {
    params: AudioRendererParams,
    work_buffer_size: u64,
    rendering_time_limit: u32,
    started: bool,

    pub fn init(params: AudioRendererParams, work_buffer_size: u64) RendererSession {
        return .{
            .params = params,
            .work_buffer_size = work_buffer_size,
            .rendering_time_limit = 100,
            .started = false,
        };
    }
};

const AudioRendererStateInfo = packed struct {
    sample_rate: u32,
    sample_count: u32,
    mix_buffer_count: u32,
    mix_count: u32,
    voice_count: u32,
    effect_count: u32,
    revision: u32,
    reserved: u32 = 0,
};

const AudioServiceContext = struct {
    allocator: std.mem.Allocator,
    renderer_sessions: std.AutoHashMap(u32, RendererSession),

    pub fn init(allocator: std.mem.Allocator) AudioServiceContext {
        return .{
            .allocator = allocator,
            .renderer_sessions = std.AutoHashMap(u32, RendererSession).init(allocator),
        };
    }

    pub fn deinit(self: *AudioServiceContext) void {
        self.renderer_sessions.deinit();
    }

    fn computeWorkBufferSize(_: *const AudioServiceContext, params: AudioRendererParams) u64 {
        const base: u64 = 0x4000;
        const voice_mem = @as(u64, params.voice_count) * 0x300;
        const effect_mem = @as(u64, params.effect_count) * 0x180;
        const mix_mem = @as(u64, params.mix_count) * @as(u64, params.sample_count) * 4;
        return base + voice_mem + effect_mem + mix_mem;
    }

    fn ensureRendererSession(
        self: *AudioServiceContext,
        session_handle: u32,
        params: AudioRendererParams,
    ) !*RendererSession {
        const work_size = self.computeWorkBufferSize(params);
        const entry = try self.renderer_sessions.getOrPut(session_handle);
        if (!entry.found_existing) {
            entry.value_ptr.* = RendererSession.init(params, work_size);
        } else {
            entry.value_ptr.*.params = params;
            entry.value_ptr.*.work_buffer_size = work_size;
        }
        return entry.value_ptr;
    }

    fn getRendererSession(self: *AudioServiceContext, session_handle: u32) ?*RendererSession {
        return self.renderer_sessions.getPtr(session_handle);
    }

    fn removeRendererSession(self: *AudioServiceContext, session_handle: u32) void {
        _ = self.renderer_sessions.remove(session_handle);
    }

    fn dispatchAudrenCommand(
        self: *AudioServiceContext,
        session_handle: u32,
        command_id: u32,
        buffer: []u8,
    ) Result {
        return switch (command_id) {
            0 => self.cmdOpenAudioRenderer(session_handle, buffer),
            1 => self.cmdGetWorkBufferSize(buffer),
            2, 3, 4 => SfResult.NotSupported,
            5 => self.cmdStartRenderer(session_handle),
            6 => self.cmdStopRenderer(session_handle),
            7 => SfResult.NotSupported,
            8 => self.cmdSetRenderingTimeLimit(session_handle, buffer),
            9 => self.cmdGetRenderingTimeLimit(session_handle, buffer),
            10, 11 => self.cmdRequestRendererUpdate(session_handle),
            else => SfResult.NotSupported,
        };
    }

    fn cmdOpenAudioRenderer(
        self: *AudioServiceContext,
        session_handle: u32,
        buffer: []u8,
    ) Result {
        const params = parseAudioRendererParameter(buffer) catch {
            return SfResult.InvalidHeaderSize;
        };

        const session_ptr = self.ensureRendererSession(session_handle, params) catch |err| {
            std.log.err("Audio service failed to allocate renderer session: {}", .{err});
            return SfResult.NotSupported;
        };

        session_ptr.* = RendererSession.init(params, session_ptr.work_buffer_size);

        writeRendererStateInfo(buffer, session_ptr.params) catch |err| {
            std.log.err("Audio service failed to serialize renderer state: {}", .{err});
            return SfResult.InvalidOutRawSize;
        };

        return Result.Success;
    }

    fn cmdGetWorkBufferSize(self: *AudioServiceContext, buffer: []u8) Result {
        const params = parseAudioRendererParameter(buffer) catch {
            return SfResult.InvalidHeaderSize;
        };

        const work_size = self.computeWorkBufferSize(params);
        writeResponseU64(buffer, work_size) catch |err| {
            std.log.err("Audio service failed to serialize work buffer size: {}", .{err});
            return SfResult.InvalidOutRawSize;
        };

        return Result.Success;
    }

    fn cmdStartRenderer(self: *AudioServiceContext, session_handle: u32) Result {
        const session = self.getRendererSession(session_handle) orelse return SfResult.NotSupported;
        session.started = true;
        return Result.Success;
    }

    fn cmdStopRenderer(self: *AudioServiceContext, session_handle: u32) Result {
        const session = self.getRendererSession(session_handle) orelse return SfResult.NotSupported;
        session.started = false;
        return Result.Success;
    }

    fn cmdSetRenderingTimeLimit(
        self: *AudioServiceContext,
        session_handle: u32,
        buffer: []const u8,
    ) Result {
        const session = self.getRendererSession(session_handle) orelse return SfResult.NotSupported;
        const percent = readRequestU32(buffer, 0) catch {
            return SfResult.InvalidHeaderSize;
        };

        session.rendering_time_limit = if (percent == 0) 1 else if (percent > 100) 100 else percent;
        return Result.Success;
    }

    fn cmdGetRenderingTimeLimit(
        self: *AudioServiceContext,
        session_handle: u32,
        buffer: []u8,
    ) Result {
        const session = self.getRendererSession(session_handle) orelse return SfResult.NotSupported;
        writeResponseU32(buffer, session.rendering_time_limit) catch |err| {
            std.log.err("Audio service failed to serialize rendering time limit: {}", .{err});
            return SfResult.InvalidOutRawSize;
        };
        return Result.Success;
    }

    fn cmdRequestRendererUpdate(self: *AudioServiceContext, session_handle: u32) Result {
        if (self.getRendererSession(session_handle) == null) {
            return SfResult.NotSupported;
        }
        return Result.Success;
    }
};

fn readFieldOrZero(slice: []const u8, offset: usize) u32 {
    if (offset + 4 > slice.len) return 0;
    return std.mem.readInt(u32, slice[offset .. offset + 4], .little);
}

fn parseAudioRendererParameter(buffer: []const u8) !AudioRendererParams {
    const header_size = @sizeOf(hipc.CmifInHeader);
    if (buffer.len < header_size + AUDIO_RENDERER_PARAMETER_SIZE) {
        return error.BufferTooSmall;
    }

    const params_slice = buffer[header_size .. header_size + AUDIO_RENDERER_PARAMETER_SIZE];

    return AudioRendererParams{
        .sample_rate = readFieldOrZero(params_slice, 0x0),
        .sample_count = readFieldOrZero(params_slice, 0x4),
        .mix_buffer_count = readFieldOrZero(params_slice, 0xC),
        .mix_count = readFieldOrZero(params_slice, 0x18),
        .voice_count = readFieldOrZero(params_slice, 0x20),
        .effect_count = readFieldOrZero(params_slice, 0x28),
        .revision = readFieldOrZero(params_slice, 0x2C),
    };
}

fn writeRendererStateInfo(buffer: []u8, params: AudioRendererParams) !void {
    const info = AudioRendererStateInfo{
        .sample_rate = params.sample_rate,
        .sample_count = params.sample_count,
        .mix_buffer_count = params.mix_buffer_count,
        .mix_count = params.mix_count,
        .voice_count = params.voice_count,
        .effect_count = params.effect_count,
        .revision = params.revision,
    };
    try hipc.serializeArg(AudioRendererStateInfo, buffer, @sizeOf(hipc.CmifOutHeader), info);
}

fn readRequestU32(buffer: []const u8, offset: usize) !u32 {
    const base = @sizeOf(hipc.CmifInHeader) + offset;
    if (base + 4 > buffer.len) {
        return error.BufferTooSmall;
    }
    return std.mem.readInt(u32, buffer[base .. base + 4], .little);
}

fn writeResponseU32(buffer: []u8, value: u32) !void {
    try hipc.serializeArg(u32, buffer, @sizeOf(hipc.CmifOutHeader), value);
}

fn writeResponseU64(buffer: []u8, value: u64) !void {
    try hipc.serializeArg(u64, buffer, @sizeOf(hipc.CmifOutHeader), value);
}

fn audioMain(table: *ServiceTable) void {
    std.log.info("Audio service initializing...", .{});

    // Create audio server ports based on Ryujinx AudioUserIpcServer
    // MaxSessionsCount = 30 total across all audio services
    var audren_u = IpcServerPort.init("audren:u", 30); // Audio renderer user (primary interface)
    var audout_u = IpcServerPort.init("audout:u", 30); // Audio output user
    var audin_u = IpcServerPort.init("audin:u", 30); // Audio input user
    var audrec_u = IpcServerPort.init("audrec:u", 30); // Audio recording user (final output recorder)
    var auddev = IpcServerPort.init("auddev", 30); // Audio device (snoop manager)

    // Start all audio ports
    const ports = [_]*IpcServerPort{ &audren_u, &audout_u, &audin_u, &audrec_u, &auddev };
    for (ports) |port| {
        port.start() catch |err| {
            std.log.err("Failed to start {s} port: {}", .{ port.name, err });
            // Cleanup already started ports
            for (ports) |p| {
                if (p.running.load(.acquire)) p.stop();
            }
            table.signalServiceReady();
            return;
        };
    }

    // Register all audio services
    audren_u.handle = table.registry.registerService("audren:u", 30, false) catch |err| {
        std.log.err("Failed to register audren:u: {}", .{err});
        0;
    };
    audout_u.handle = table.registry.registerService("audout:u", 30, false) catch |err| {
        std.log.err("Failed to register audout:u: {}", .{err});
        0;
    };
    audin_u.handle = table.registry.registerService("audin:u", 30, false) catch |err| {
        std.log.err("Failed to register audin:u: {}", .{err});
        0;
    };
    audrec_u.handle = table.registry.registerService("audrec:u", 30, false) catch |err| {
        std.log.err("Failed to register audrec:u: {}", .{err});
        0;
    };
    auddev.handle = table.registry.registerService("auddev", 30, false) catch |err| {
        std.log.err("Failed to register auddev: {}", .{err});
        0;
    };

    defer {
        table.registry.unregisterService("audren:u");
        table.registry.unregisterService("audout:u");
        table.registry.unregisterService("audin:u");
        table.registry.unregisterService("audrec:u");
        table.registry.unregisterService("auddev");
        for (ports) |port| {
            port.stop();
        }
        std.log.info("Audio service shutdown", .{});
    }

    table.signalServiceReady();
    std.log.info("Audio service ready", .{});

    const command_buffer_allocation = table.allocator.alloc(u8, AUDIO_COMMAND_BUFFER_SIZE);
    if (command_buffer_allocation) |command_buffer| {
        defer table.allocator.free(command_buffer);

        var session_handles = std.ArrayList(u32).init(table.allocator);
        defer session_handles.deinit();

        var session_port_map = std.AutoHashMap(u32, AudioPortType).init(table.allocator);
        defer session_port_map.deinit();

        var service_context = AudioServiceContext.init(table.allocator);
        defer service_context.deinit();

        var reply_target: u32 = 0;

        if (!table.running.load(.acquire)) {
            table.running.store(true, .release);
        }

        while (table.running.load(.acquire)) {
            acceptAudioSessions(&audren_u, .audren_u, &session_handles, &session_port_map);
            acceptAudioSessions(&audout_u, .audout_u, &session_handles, &session_port_map);
            acceptAudioSessions(&audin_u, .audin_u, &session_handles, &session_port_map);
            acceptAudioSessions(&audrec_u, .audrec_u, &session_handles, &session_port_map);
            acceptAudioSessions(&auddev, .auddev, &session_handles, &session_port_map);

            if (session_handles.items.len == 0) {
                std.time.sleep(1 * std.time.ns_per_ms);
                continue;
            }

            var index: i32 = -1;
            const svc_result = svc_ipc.svcReplyAndReceiveWithUserBuffer(
                &index,
                @as(u64, @intFromPtr(command_buffer.ptr)),
                @as(u64, AUDIO_COMMAND_BUFFER_SIZE),
                session_handles.items,
                reply_target,
                -1,
            );

            switch (svc_result) {
                .success => {},
                .timed_out => {
                    reply_target = 0;
                    continue;
                },
                .port_closed => {
                    reply_target = 0;
                    if (index >= 0 and @as(usize, @intCast(index)) < session_handles.items.len) {
                        const handle = session_handles.items[@intCast(index)];
                        removeAudioSession(handle, &session_handles, &session_port_map, &service_context);
                    } else {
                        dropAllAudioSessions(&session_handles, &session_port_map, &service_context);
                    }
                    continue;
                },
                else => {
                    reply_target = 0;
                    std.log.err("svcReplyAndReceiveWithUserBuffer failed for audio service ({})", .{svc_result});
                    std.time.sleep(1 * std.time.ns_per_ms);
                    continue;
                },
            }

            reply_target = 0;

            if (index < 0) {
                continue;
            }

            const actual_index: usize = @intCast(index);
            if (actual_index >= session_handles.items.len) {
                continue;
            }

            const session_handle = session_handles.items[actual_index];
            const port_type = session_port_map.get(session_handle) orelse {
                removeAudioSession(session_handle, &session_handles, &session_port_map, &service_context);
                continue;
            };

            const result_code = processAudioRequest(port_type, session_handle, command_buffer, &service_context);

            reply_target = session_handle;

            if (result_code.isFailure()) {
                std.log.debug(
                    "Audio IPC request on {s} returned failure result {}",
                    .{ audioPortName(port_type), result_code },
                );
            }
        }
    } else |err| {
        std.log.err("Audio service failed to allocate command buffer: {}", .{err});
    }
}

fn processAudioRequest(
    port_type: AudioPortType,
    session_handle: u32,
    buffer: []u8,
    context: *AudioServiceContext,
) Result {
    return switch (port_type) {
        .audren_u => handleAudrenRequest(context, session_handle, buffer),
        else => handleGenericAudioRequest(port_type, buffer),
    };
}

fn handleAudrenRequest(
    context: *AudioServiceContext,
    session_handle: u32,
    buffer: []u8,
) Result {
    const header = hipc.parseCmifInHeader(buffer) catch |err| {
        std.log.warn("Audio service received invalid audren request: {s}", .{@errorName(err)});
        const out_header = hipc.CmifOutHeader{
            .magic = CMIF_RESPONSE_MAGIC,
            .version = 0,
            .result = SfResult.InvalidHeaderSize,
            .token = 0,
        };
        hipc.writeCmifOutHeader(buffer, out_header) catch {};
        return out_header.result;
    };

    const out_header = hipc.CmifOutHeader{
        .magic = CMIF_RESPONSE_MAGIC,
        .version = header.version,
        .result = context.dispatchAudrenCommand(session_handle, header.command_id, buffer),
        .token = header.token,
    };

    hipc.writeCmifOutHeader(buffer, out_header) catch |err| {
        std.log.err("Audio service failed to write audren response header: {s}", .{@errorName(err)});
    };

    return out_header.result;
}

fn handleGenericAudioRequest(port_type: AudioPortType, buffer: []u8) Result {
    const header = hipc.parseCmifInHeader(buffer) catch |err| {
        std.log.warn(
            "Audio service received invalid {s} request header: {s}",
            .{ audioPortName(port_type), @errorName(err) },
        );
        const out_header = hipc.CmifOutHeader{
            .magic = CMIF_RESPONSE_MAGIC,
            .version = 0,
            .result = SfResult.InvalidHeaderSize,
            .token = 0,
        };
        hipc.writeCmifOutHeader(buffer, out_header) catch {};
        return out_header.result;
    };

    const out_header = hipc.CmifOutHeader{
        .magic = CMIF_RESPONSE_MAGIC,
        .version = header.version,
        .result = SfResult.NotSupported,
        .token = header.token,
    };

    hipc.writeCmifOutHeader(buffer, out_header) catch |err| {
        std.log.err(
            "Audio service failed to write response header for {s}: {s}",
            .{ audioPortName(port_type), @errorName(err) },
        );
    };

    return out_header.result;
}

fn acceptAudioSessions(
    port: *IpcServerPort,
    port_type: AudioPortType,
    session_handles: *std.ArrayList(u32),
    session_map: *std.AutoHashMap(u32, AudioPortType),
) void {
    if (port.handle == 0) return;

    while (true) {
        var session_handle: u32 = 0;
        const result = svc_ipc.svcAcceptSession(&session_handle, port.handle);

        switch (result) {
            .success => {
                session_handles.append(session_handle) catch |err| {
                    std.log.err(
                        "Audio service failed to track session for {s}: {s}",
                        .{ port.name, @errorName(err) },
                    );
                    return;
                };

                session_map.put(session_handle, port_type) catch |err| {
                    std.log.err(
                        "Audio service failed to map session {d} for {s}: {s}",
                        .{ session_handle, port.name, @errorName(err) },
                    );
                    _ = session_handles.pop();
                    return;
                };
            },
            .not_found => return,
            .out_of_sessions, .out_of_handles => {
                std.log.warn("Audio service session limit reached for {s}", .{port.name});
                return;
            },
            else => {
                std.log.err("svcAcceptSession failed for {s}: {}", .{ port.name, result });
                return;
            },
        }
    }
}

fn removeAudioSession(
    session_handle: u32,
    session_handles: *std.ArrayList(u32),
    session_map: *std.AutoHashMap(u32, AudioPortType),
    context: *AudioServiceContext,
) void {
    if (session_map.fetchRemove(session_handle)) |entry| {
        if (entry.value == .audren_u) {
            context.removeRendererSession(session_handle);
        }
    }

    var remove_index: ?usize = null;
    for (session_handles.items, 0..) |handle, idx| {
        if (handle == session_handle) {
            remove_index = idx;
            break;
        }
    }

    if (remove_index) |idx| {
        _ = session_handles.swapRemove(idx);
    }
}

fn dropAllAudioSessions(
    session_handles: *std.ArrayList(u32),
    session_map: *std.AutoHashMap(u32, AudioPortType),
    context: *AudioServiceContext,
) void {
    for (session_handles.items) |handle| {
        if (session_map.get(handle)) |port_type| {
            if (port_type == .audren_u) {
                context.removeRendererSession(handle);
            }
        }
    }

    session_handles.clearRetainingCapacity();
    session_map.clearRetainingCapacity();
}

fn audioPortName(port_type: AudioPortType) []const u8 {
    return switch (port_type) {
        .audren_u => "audren:u",
        .audout_u => "audout:u",
        .audin_u => "audin:u",
        .audrec_u => "audrec:u",
        .auddev => "auddev",
    };
}

/// BCAT (Background Content Asymmetric synchronized delivery and Transmission) service
/// Manages background delivery of content, news, and updates
/// Implements ServiceCreator with multiple privilege levels
fn bcatMain(table: *ServiceTable) void {
    std.log.info("BCAT service initializing...", .{});

    // Create BCAT server with multiple privilege levels
    // Based on Ryujinx BcatIpcServer: MaxSessionsCount = 8 per port, 4 ports total
    var bcat_a = IpcServerPort.init("bcat:a", 8); // Admin
    var bcat_m = IpcServerPort.init("bcat:m", 8); // Manager
    var bcat_u = IpcServerPort.init("bcat:u", 8); // User
    var bcat_s = IpcServerPort.init("bcat:s", 8); // System

    const ports = [_]*IpcServerPort{ &bcat_a, &bcat_m, &bcat_u, &bcat_s };

    // Start all BCAT ports
    for (ports) |port| {
        port.start() catch |err| {
            std.log.err("Failed to start {s} port: {}", .{ port.name, err });
            for (ports) |p| {
                if (p.running.load(.acquire)) p.stop();
            }
            table.signalServiceReady();
            return;
        };
    }

    // Register BCAT services
    bcat_a.handle = table.registry.registerService("bcat:a", 8, false) catch |err| {
        std.log.err("Failed to register bcat:a: {}", .{err});
        0;
    };
    bcat_m.handle = table.registry.registerService("bcat:m", 8, false) catch |err| {
        std.log.err("Failed to register bcat:m: {}", .{err});
        0;
    };
    bcat_u.handle = table.registry.registerService("bcat:u", 8, false) catch |err| {
        std.log.err("Failed to register bcat:u: {}", .{err});
        0;
    };
    bcat_s.handle = table.registry.registerService("bcat:s", 8, false) catch |err| {
        std.log.err("Failed to register bcat:s: {}", .{err});
        0;
    };

    table.signalServiceReady();
    std.log.info("BCAT service ready", .{});

    // Service BCAT delivery requests
    // ServiceCreator (all bcat:* interfaces) command handlers:
    // Command 0: CreateBcatService(pid) -> object<IBcatService>
    // Command 1: CreateDeliveryCacheStorageService(pid) -> object<IDeliveryCacheStorageService>
    // Command 2: CreateDeliveryCacheStorageServiceWithApplicationId(ApplicationId app_id) -> object<IDeliveryCacheStorageService>
    //
    // IBcatService command handlers (returned from CreateBcatService):
    // Command 10100: RequestSyncDeliveryCache() -> object<IDeliveryCacheProgressService>
    // Command 20100: RequestSyncDeliveryCacheWithDirectoryName(DirectoryName name) -> object<IDeliveryCacheProgressService>
    // Command 30100: SetPassphrase(Passphrase passphrase)
    // Command 30200: RegisterBackgroundDeliveryTask(DirectoryName name, DeliveryTaskConfiguration config)
    // Command 30201: UnregisterBackgroundDeliveryTask(DirectoryName name)
    // Command 30202: BlockDeliveryTask(DirectoryName name)
    // Command 30203: UnblockDeliveryTask(DirectoryName name)
    // Command 90100: EnumerateBackgroundDeliveryTask() -> s32 count, buffer<DirectoryName>
    // Command 90101: GetDeliveryList() -> s32 count, buffer<DeliveryList>
    // Command 90200: ClearDeliveryCacheStorage(DirectoryName name)
    // Command 90201: ClearDeliveryCacheStorageWithDirectoryName(DirectoryName name)
    // Command 90202: GetPushNotificationLog() -> s32 count, buffer<PushNotificationLog>
    //
    // IDeliveryCacheStorageService command handlers (returned from CreateDeliveryCacheStorageService):
    // Command 0: CreateFileService() -> object<IDeliveryCacheFileService>
    // Command 1: CreateDirectoryService() -> object<IDeliveryCacheDirectoryService>
    // Command 10: EnumerateDeliveryCacheDirectory() -> s32 count, buffer<DirectoryName>
    //
    // IDeliveryCacheProgressService command handlers:
    // Command 0: GetEvent() -> handle<copy> event
    // Command 1: GetImpl() -> DeliveryCacheProgressImpl
    //
    // The BCAT service implements Nintendo's content delivery system:
    // - Manages background downloads of game updates, DLC, and news
    // - Handles delivery cache storage (local storage of downloaded content)
    // - Provides progress tracking for ongoing deliveries
    // - Supports passphrase-protected content
    // - Manages background delivery task scheduling
    // - Integrates with LibHac.Bcat for actual BCAT protocol implementation

    while (table.running.load(.acquire)) {
        // In a real implementation:
        // 1. ServerManager processes requests from all BCAT ports
        // 2. Dispatch to ServiceCreator which creates service objects
        // 3. IBcatService handles sync requests and task management
        // 4. IDeliveryCacheStorageService provides access to cached content
        // 5. Background tasks periodically check for new content
        // 6. Download content from BCAT servers (or mock in emulation)
        // 7. Store content in delivery cache directory structure
        // 8. Notify applications of new content availability
        // 9. Manage storage space and cleanup old deliveries
        // 10. Handle push notifications for urgent updates

        // The BCAT implementation uses:
        // - LibHac.Bcat.Impl.Ipc.IServiceCreator for BCAT protocol
        // - Delivery cache storage in filesystem
        // - Background worker threads for downloads
        // - Event system for progress notifications

        std.time.sleep(100 * std.time.ns_per_ms);
    }

    // Cleanup
    table.registry.unregisterService("bcat:a");
    table.registry.unregisterService("bcat:m");
    table.registry.unregisterService("bcat:u");
    table.registry.unregisterService("bcat:s");
    for (ports) |port| {
        port.stop();
    }

    std.log.info("BCAT service shutdown", .{});
}

/// Friends service
/// Manages friend list, presence, blocked users, and social notifications
/// Implements IServiceCreator with multiple privilege levels
fn friendsMain(table: *ServiceTable) void {
    std.log.info("Friends service initializing...", .{});

    // Create Friends server with multiple privilege levels
    // Based on Ryujinx FriendsIpcServer: MaxSessionsCount = 8 per port, 5 ports total
    var friend_a = IpcServerPort.init("friend:a", 8); // Admin
    var friend_u = IpcServerPort.init("friend:u", 8); // User
    var friend_v = IpcServerPort.init("friend:v", 8); // Viewer
    var friend_m = IpcServerPort.init("friend:m", 8); // Manager
    var friend_s = IpcServerPort.init("friend:s", 8); // System

    const ports = [_]*IpcServerPort{ &friend_a, &friend_u, &friend_v, &friend_m, &friend_s };

    // Start all Friends ports
    for (ports) |port| {
        port.start() catch |err| {
            std.log.err("Failed to start {s} port: {}", .{ port.name, err });
            for (ports) |p| {
                if (p.running.load(.acquire)) p.stop();
            }
            table.signalServiceReady();
            return;
        };
    }

    // Register Friends services
    friend_a.handle = table.registry.registerService("friend:a", 8, false) catch |err| {
        std.log.err("Failed to register friend:a: {}", .{err});
        0;
    };
    friend_u.handle = table.registry.registerService("friend:u", 8, false) catch |err| {
        std.log.err("Failed to register friend:u: {}", .{err});
        0;
    };
    friend_v.handle = table.registry.registerService("friend:v", 8, false) catch |err| {
        std.log.err("Failed to register friend:v: {}", .{err});
        0;
    };
    friend_m.handle = table.registry.registerService("friend:m", 8, false) catch |err| {
        std.log.err("Failed to register friend:m: {}", .{err});
        0;
    };
    friend_s.handle = table.registry.registerService("friend:s", 8, false) catch |err| {
        std.log.err("Failed to register friend:s: {}", .{err});
        0;
    };

    table.signalServiceReady();
    std.log.info("Friends service ready", .{});

    // Service friend list requests
    // IServiceCreator (all friend:* interfaces) command handlers:
    // Command 0: CreateFriendService() -> object<IFriendService>
    // Command 1: CreateNotificationService(nn::account::Uid user_id) -> object<INotificationService>
    //
    // IFriendService command handlers (returned from CreateFriendService):
    // Command 0: GetCompletionEvent() -> handle<copy> event
    // Command 1: Cancel()
    // Command 10100: GetFriendListIds(nn::account::Uid user_id, s32 offset, InBuffer filter) -> s32 count, buffer<nn::account::NetworkServiceAccountId>
    // Command 10101: GetFriendList(nn::account::Uid user_id, s32 offset, InBuffer filter) -> s32 count, buffer<FriendInfo>
    // Command 10102: UpdateFriendInfo(nn::account::Uid user_id, InBuffer friend_ids) -> buffer<FriendInfo>
    // Command 10110: GetFriendProfileImage(nn::account::Uid user_id, nn::account::NetworkServiceAccountId friend_id) -> buffer<ProfileImage>
    // Command 10120: SendFriendRequestForApplication(nn::account::Uid user_id, nn::account::NetworkServiceAccountId friend_id, InBuffer message, InBuffer recipients)
    // Command 10121: AddFacedFriendRequestForApplication(nn::account::Uid user_id, FacedFriendRequest request)
    // Command 10400: GetBlockedUserListIds(nn::account::Uid user_id, s32 offset) -> s32 count, buffer<nn::account::NetworkServiceAccountId>
    // Command 10420: IsBlockedUser(nn::account::Uid user_id, nn::account::NetworkServiceAccountId friend_id) -> bool blocked
    // Command 10421: BlockUser(nn::account::Uid user_id, nn::account::NetworkServiceAccountId friend_id)
    // Command 10422: UnblockUser(nn::account::Uid user_id, nn::account::NetworkServiceAccountId friend_id)
    // Command 10500: GetProfileList(nn::account::Uid user_id, InBuffer friend_ids) -> buffer<ProfileInfo>
    // Command 10600: DeclareOpenOnlinePlaySession(nn::account::Uid user_id)
    // Command 10601: DeclareCloseOnlinePlaySession(nn::account::Uid user_id)
    // Command 10610: UpdateUserPresence(nn::account::Uid user_id, Presence presence)
    // Command 10700: GetPlayHistoryRegistrationKey(nn::account::Uid user_id) -> u64 registration_key
    // Command 10701: GetPlayHistoryRegistrationKeyWithNetworkServiceAccountId(nn::account::NetworkServiceAccountId friend_id) -> u64 registration_key
    // Command 10702: AddPlayHistory(nn::account::Uid user_id, u64 title_id, PlayHistoryRegistrationKey key)
    // Command 11000: GetProfileImageUrl(nn::account::NetworkServiceAccountId friend_id) -> buffer<Url>
    // Command 20100: GetFriendCount(nn::account::Uid user_id, InBuffer filter) -> s32 count
    // Command 20101: GetNewlyFriendCount(nn::account::Uid user_id) -> s32 count
    // Command 20102: GetFriendDetailedInfo(nn::account::Uid user_id, nn::account::NetworkServiceAccountId friend_id) -> FriendDetailedInfo
    // Command 20103: SyncFriendList(nn::account::Uid user_id)
    // Command 20104: RequestSyncFriendList(nn::account::Uid user_id)
    // Command 20110: LoadFriendSetting(nn::account::Uid user_id, nn::account::NetworkServiceAccountId friend_id) -> FriendSetting
    // Command 20200: GetReceivedFriendRequestCount(nn::account::Uid user_id) -> s32 count
    // Command 20201: GetFriendRequestList(nn::account::Uid user_id, s32 offset) -> s32 count, buffer<FriendRequest>
    // Command 20300: GetFriendCandidateList(nn::account::Uid user_id, s32 offset) -> s32 count, buffer<FriendCandidate>
    // Command 20301: GetNintendoNetworkIdInfo(nn::account::Uid user_id) -> NintendoNetworkIdUserInfo
    // Command 20302: GetSnsAccountLinkage(nn::account::Uid user_id) -> SnsAccountLinkage
    // Command 20303: GetSnsAccountProfile(nn::account::Uid user_id, SnsAccountId account_id) -> SnsAccountProfile
    // Command 20304: GetSnsAccountFriendList(nn::account::Uid user_id, SnsAccountId account_id) -> s32 count, buffer<SnsAccountFriend>
    // Command 20400: GetBlockedUserList(nn::account::Uid user_id, s32 offset) -> s32 count, buffer<BlockedUser>
    // Command 20401: SyncBlockedUserList(nn::account::Uid user_id)
    // Command 20500: GetProfileExtraList(nn::account::Uid user_id, InBuffer friend_ids) -> buffer<ProfileExtra>
    // Command 20501: GetRelationship(nn::account::Uid user_id, nn::account::NetworkServiceAccountId friend_id) -> Relationship
    // Command 20600: GetUserPresenceView(nn::account::Uid user_id, InBuffer friend_ids) -> buffer<UserPresenceView>
    // Command 20700: GetPlayHistoryList(nn::account::Uid user_id, InBuffer friend_ids) -> s32 count, buffer<PlayHistory>
    // Command 20701: GetPlayHistoryStatistics(nn::account::Uid user_id) -> PlayHistoryStatistics
    // Command 20800: LoadUserSetting(nn::account::Uid user_id) -> UserSetting
    // Command 20801: SyncUserSetting(nn::account::Uid user_id)
    // Command 20900: RequestListSummaryOverlayNotification()
    // Command 21000: GetExternalApplicationCatalog(nn::account::Uid user_id, ExternalApplicationCatalogId catalog_id) -> ExternalApplicationCatalog
    // Command 30100: DropFriendNewlyFlags(nn::account::Uid user_id, InBuffer friend_ids)
    // Command 30101: DeleteFriend(nn::account::Uid user_id, nn::account::NetworkServiceAccountId friend_id)
    // Command 30110: DropFriendNewlyFlag(nn::account::Uid user_id, nn::account::NetworkServiceAccountId friend_id)
    // Command 30120: ChangeFriendFavoriteFlag(nn::account::Uid user_id, nn::account::NetworkServiceAccountId friend_id, bool favorite)
    // Command 30121: ChangeFriendOnlineNotificationFlag(nn::account::Uid user_id, nn::account::NetworkServiceAccountId friend_id, bool enabled)
    // Command 30200: SendFriendRequest(nn::account::Uid user_id, nn::account::NetworkServiceAccountId friend_id, InBuffer message)
    // Command 30201: SendFriendRequestWithApplicationInfo(nn::account::Uid user_id, nn::account::NetworkServiceAccountId friend_id, InBuffer message, InBuffer app_info)
    // Command 30202: CancelFriendRequest(nn::account::Uid user_id, nn::account::NetworkServiceAccountId friend_id)
    // Command 30203: AcceptFriendRequest(nn::account::Uid user_id, nn::account::NetworkServiceAccountId friend_id)
    // Command 30204: RejectFriendRequest(nn::account::Uid user_id, nn::account::NetworkServiceAccountId friend_id)
    // Command 30205: ReadFriendRequest(nn::account::Uid user_id, nn::account::NetworkServiceAccountId friend_id)
    // Command 30210: GetFacedFriendRequestRegistrationKey(nn::account::Uid user_id) -> FacedFriendRequestRegistrationKey
    // Command 30211: AddFacedFriendRequest(nn::account::Uid user_id, FacedFriendRequestRegistrationKey key, InBuffer request)
    // Command 30212: CancelFacedFriendRequest(nn::account::Uid user_id, nn::account::NetworkServiceAccountId friend_id)
    // Command 30213: GetFacedFriendRequestProfileImage(nn::account::Uid user_id, nn::account::NetworkServiceAccountId friend_id) -> buffer<ProfileImage>
    // Command 30214: GetFacedFriendRequestProfileImageFromPath(nn::account::Uid user_id, InBuffer path) -> buffer<ProfileImage>
    // Command 30215: SendFriendRequestWithExternalApplicationCatalogId(...)
    // Command 30216: ResendFacedFriendRequest(nn::account::Uid user_id, nn::account::NetworkServiceAccountId friend_id)
    // Command 30217: SendFriendRequestWithNintendoNetworkIdInfo(...)
    //
    // INotificationService command handlers (returned from CreateNotificationService):
    // Command 0: GetEvent() -> handle<copy> event
    // Command 1: Clear()
    // Command 2: Pop() -> NotificationInfo
    //
    // The Friends service manages:
    // - Friend list database (friends, requests, blocked users)
    // - User presence and online status
    // - Play history tracking
    // - Profile data and images
    // - Social notifications (friend online, new request, etc.)
    // - Integration with Nintendo Network and other social services

    while (table.running.load(.acquire)) {
        // In a real implementation:
        // 1. ServerManager processes requests from all friend:* ports
        // 2. CreateFriendService creates IFriendService instances
        // 3. IFriendService manages friend database operations
        // 4. Track friend list changes and sync with server
        // 5. Monitor presence updates and propagate to friends
        // 6. Handle friend requests and responses
        // 7. Manage blocked user list
        // 8. Send notifications through INotificationService
        // 9. Update play history when games are played
        // 10. Cache profile images and data
        // 11. Coordinate with account service for user info

        // The Friends implementation uses:
        // - Friend database (persistent storage)
        // - Notification event system
        // - Network service for friend sync
        // - Profile image cache
        // - Presence monitoring thread

        std.time.sleep(100 * std.time.ns_per_ms);
    }

    // Cleanup
    table.registry.unregisterService("friend:a");
    table.registry.unregisterService("friend:u");
    table.registry.unregisterService("friend:v");
    table.registry.unregisterService("friend:m");
    table.registry.unregisterService("friend:s");
    for (ports) |port| {
        port.stop();
    }

    std.log.info("Friends service shutdown", .{});
}

/// SM (Service Manager) service
/// Core service that manages registration and discovery of all other services
/// This is the most critical Horizon OS service - it's the root of the service system
/// Implements IUserInterface (sm:) and IManagerInterface (sm:m)
fn smMain(table: *ServiceTable) void {
    std.log.info("SM (Service Manager) initializing...", .{});

    // The SM service is special - it doesn't register through itself
    // It's the root service that manages all other service registrations
    // Based on Ryujinx SmMain: SmMaxSessionsCount = 64, SmmMaxSessionsCount = 1

    // Create SM server with both user and manager interfaces
    var sm_user = IpcServerPort.init("sm:", 64); // User interface (GetService)
    var sm_manager = IpcServerPort.init("sm:m", 1); // Manager/privileged interface (RegisterService)

    const ports = [_]*IpcServerPort{ &sm_user, &sm_manager };

    // Start SM ports
    for (ports) |port| {
        port.start() catch |err| {
            std.log.err("Failed to start {s} port: {}", .{ port.name, err });
            for (ports) |p| {
                if (p.running.load(.acquire)) p.stop();
            }
            table.signalServiceReady();
            return;
        };
    }

    // SM doesn't register itself in the registry - it IS the registry manager
    // The sm: port is created via ManageNamedPort syscall, not through service registration
    std.log.info("SM ports initialized: sm: (64 sessions, user) and sm:m (1 session, manager)", .{});

    table.signalServiceReady();
    std.log.info("SM service ready", .{});

    // Process SM requests
    // The SM service implements the core service discovery and registration system
    //
    // IUserInterface (sm:) command handlers:
    // Command 0: Initialize(u64 client_process_id) -> Result
    //   - Establishes a client session with SM
    //   - Records the client process ID for permission checks
    //   - Initializes per-client state in SM
    //
    // Command 1: GetService(ServiceName name) -> handle<move> service_handle
    //   - Looks up a registered service by name (8-byte encoded string)
    //   - Creates a new session to the service's server port
    //   - Returns a session handle to the client
    //   - Fails with error if service not registered or max sessions reached
    //   - Common service names: "fsp-srv", "nvdrv", "vi:m", "hid", "audio", etc.
    //
    // Command 2: RegisterService(ServiceName name, bool is_light, u32 max_sessions) -> handle<move> port_handle (sm:m only)
    //   - Privileged operation - only accessible through sm:m
    //   - Creates a new named server port for a service
    //   - Registers the service in the service manager's internal table
    //   - Returns the server port handle to the registering service
    //   - Service can then use this handle with AcceptSession to accept clients
    //   - Enforces uniqueness: fails if service name already registered
    //   - is_light indicates if this is a light IPC service (lower overhead)
    //
    // Command 3: UnregisterService(ServiceName name) -> Result (sm:m only)
    //   - Privileged operation - only accessible through sm:m
    //   - Removes a service from the registry
    //   - Closes the associated server port
    //   - Future GetService calls for this name will fail
    //   - Used during service shutdown
    //
    // Command 4: DetachClient(u64 client_process_id) -> Result
    //   - Cleanup operation when a client process terminates
    //   - Removes all state associated with the client
    //   - Closes any outstanding service sessions
    //
    // Additional sm:m commands (manager interface):
    // Command 65000: AtmosphereInstallMitm(ServiceName name) -> handle<move> port_handle, handle<move> query_handle
    //   - Atmosphere extension for service interception
    //   - Allows a service to intercept another service's requests
    //   - Used for game modding and debugging
    //
    // Command 65001: AtmosphereUninstallMitm(ServiceName name) -> Result
    //   - Removes a previously installed MITM handler
    //
    // Command 65002: AtmosphereHasMitm(ServiceName name) -> bool has_mitm
    //   - Checks if a service has an active MITM handler
    //
    // Command 65003: AtmosphereRegisterProcess(u64 pid, u64 acid_sac_size, u64 aci_sac_size,
    //                                          buffer<u8> acid_sac, buffer<u8> aci_sac) -> Result
    //   - Registers process service access control information
    //   - Used for permission management
    //
    // Command 65004: AtmosphereAssociateProcessIdTidForMitm(u64 pid, u64 program_id) -> Result
    //   - Associates a process with a program ID for MITM purposes
    //
    // Service Manager Internal State:
    // - ServiceInfo table: Maps ServiceName (8 bytes) -> ServiceInfo
    //   - ServiceInfo contains: server port handle, max sessions, process ID, is_light flag
    //   - Maximum 256 services (MaxServicesCount)
    // - Client table: Maps client process ID -> client state
    //   - Tracks which services each client has accessed
    //   - Used for permission checks and cleanup
    // - MITM table: Maps ServiceName -> MITM handler info (Atmosphere extension)
    //
    // Permission System:
    // - Services can restrict which processes can access them
    // - Based on service access control (SAC) in process metadata
    // - SM checks permissions before returning service handles
    // - Some services are public (anyone can access)
    // - Others are restricted to system processes or specific applications

    while (table.running.load(.acquire)) {
        // In a real implementation:
        // 1. ServerManager listens on both sm: and sm:m ports
        // 2. For each incoming IPC request:
        //    a. Parse CMIF header to extract command ID
        //    b. Verify permissions (sm:m commands only from privileged processes)
        //    c. Dispatch to appropriate handler based on command ID
        //
        // 3. GetService flow (most common operation):
        //    a. Extract ServiceName from request buffer (8 bytes)
        //    b. Lock service table
        //    c. Lookup service in internal ServiceInfo table
        //    d. If not found, return error ServiceNotRegistered
        //    e. If found, check if max sessions reached
        //    f. Create new session to service's port using ConnectToPort syscall
        //    g. Increment active session count
        //    h. Return session handle in response
        //    i. Unlock service table
        //
        // 4. RegisterService flow (called by services during init):
        //    a. Verify request came from sm:m port (permission check)
        //    b. Extract ServiceName, is_light, max_sessions from request
        //    c. Lock service table
        //    d. Check if service name already registered
        //    e. If already registered, return error AlreadyRegistered
        //    f. Find free slot in service table (256 max)
        //    g. Create server port using CreatePort syscall
        //    h. Store ServiceInfo in table
        //    i. Return server port handle in response
        //    j. Unlock service table
        //    k. Service can now accept sessions on this port
        //
        // 5. UnregisterService flow (called during service shutdown):
        //    a. Verify request came from sm:m port
        //    b. Extract ServiceName from request
        //    c. Lock service table
        //    d. Find service in table
        //    e. Close server port handle
        //    f. Remove entry from table
        //    g. Mark slot as free
        //    h. Unlock service table
        //
        // 6. Error handling:
        //    - ServiceNotRegistered: GetService for unknown service
        //    - AlreadyRegistered: RegisterService for existing name
        //    - OutOfSessions: Service has reached max_sessions
        //    - OutOfProcess: Service manager table is full (256 services)
        //    - PermissionDenied: Unauthorized access to sm:m commands
        //    - InvalidClient: Client not initialized (Initialize not called)
        //
        // Thread safety:
        // - All service table operations are protected by mutex
        // - Multiple threads can query services concurrently
        // - Registration/unregistration is serialized
        //
        // Initialization order:
        // - SM must be first service to start
        // - All other services depend on SM for registration
        // - Services call sm:m RegisterService during their init
        // - Applications call sm: GetService to connect to services

        std.time.sleep(100 * std.time.ns_per_ms);
    }

    // Cleanup
    for (ports) |port| {
        port.stop();
    }

    std.log.info("SM service shutdown", .{});
}

/// Default service list using comptime
pub const DefaultServices = .{
    Service("arp", arpMain),
    Service("audio", audioMain),
    Service("bcat", bcatMain),
    Service("friends", friendsMain),
    Service("sm", smMain),
};

test "Service table creation" {
    var table = try ServiceTable.init(std.testing.allocator);
    defer table.deinit();

    const entries = try table.getServices(DefaultServices);
    defer std.testing.allocator.free(entries);

    try std.testing.expectEqual(@as(usize, 5), entries.len);
    try std.testing.expectEqualStrings("arp", entries[0].service.name);
}

test "All services signal ready" {
    var table = try ServiceTable.init(std.testing.allocator);
    defer table.deinit();

    const entries = try table.getServices(DefaultServices);
    defer std.testing.allocator.free(entries);

    // Initially no services are ready
    try std.testing.expectEqual(@as(u32, 0), table.ready_services.load(.acquire));
    try std.testing.expectEqual(@as(u32, 5), table.total_services);

    // Simulate each service signaling ready
    for (entries) |_| {
        table.signalServiceReady();
    }

    // All services should be ready
    try std.testing.expectEqual(@as(u32, 5), table.ready_services.load(.acquire));
}

test "Service names match expected" {
    var table = try ServiceTable.init(std.testing.allocator);
    defer table.deinit();

    const entries = try table.getServices(DefaultServices);
    defer std.testing.allocator.free(entries);

    const expected_names = [_][]const u8{ "arp", "audio", "bcat", "friends", "sm" };

    for (entries, 0..) |entry, i| {
        try std.testing.expectEqualStrings(expected_names[i], entry.service.name);
    }
}
