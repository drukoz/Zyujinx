// Applet Manager (am) service - Manages application lifecycle and applets
// Based on Ryujinx's am service implementation

const std = @import("std");
const Allocator = std.mem.Allocator;

/// Applet type
pub const AppletType = enum(u32) {
    none = 0,
    application = 1,
    system_applet = 2,
    library_applet = 3,
    overlay_applet = 4,
    system_application = 5,
};

/// Application state
pub const ApplicationState = enum(u32) {
    not_initialized = 0,
    initialized = 1,
    started = 2,
    running = 3,
    suspended = 4,
    exited = 5,
};

/// Focus state
pub const FocusState = enum(u32) {
    in_focus = 0,
    out_of_focus = 1,
    background = 2,
};

/// Operation mode
pub const OperationMode = enum(u32) {
    handheld = 0,
    docked = 1,
};

/// Applet resource user ID
pub const AppletResourceUserId = u64;

/// Application ID
pub const ApplicationId = u64;

/// Applet instance
pub const Applet = struct {
    applet_id: u64,
    applet_type: AppletType,
    state: ApplicationState,
    focus_state: FocusState,
    program_id: u64,
    
    pub fn init(applet_id: u64, applet_type: AppletType, program_id: u64) Applet {
        return Applet{
            .applet_id = applet_id,
            .applet_type = applet_type,
            .state = .not_initialized,
            .focus_state = .out_of_focus,
            .program_id = program_id,
        };
    }
    
    pub fn setState(self: *Applet, state: ApplicationState) void {
        self.state = state;
    }
    
    pub fn setFocus(self: *Applet, focus: FocusState) void {
        self.focus_state = focus;
    }
};

/// Applet Manager
pub const AppletManager = struct {
    allocator: Allocator,
    applets: std.AutoHashMap(u64, Applet),
    current_applet_id: u64,
    operation_mode: OperationMode,
    performance_mode: u32,
    
    pub fn init(allocator: Allocator) AppletManager {
        return AppletManager{
            .allocator = allocator,
            .applets = std.AutoHashMap(u64, Applet).init(allocator),
            .current_applet_id = 0,
            .operation_mode = .docked,
            .performance_mode = 0,
        };
    }
    
    pub fn deinit(self: *AppletManager) void {
        self.applets.deinit();
    }
    
    /// Create a new applet
    pub fn createApplet(self: *AppletManager, applet_type: AppletType, program_id: u64) !u64 {
        const applet_id = self.current_applet_id;
        self.current_applet_id += 1;
        
        const applet = Applet.init(applet_id, applet_type, program_id);
        try self.applets.put(applet_id, applet);
        
        return applet_id;
    }
    
    /// Get applet by ID
    pub fn getApplet(self: *AppletManager, applet_id: u64) ?*Applet {
        return self.applets.getPtr(applet_id);
    }
    
    /// Set operation mode (handheld/docked)
    pub fn setOperationMode(self: *AppletManager, mode: OperationMode) void {
        self.operation_mode = mode;
    }
    
    /// Get operation mode
    pub fn getOperationMode(self: *AppletManager) OperationMode {
        return self.operation_mode;
    }
    
    /// Set performance mode
    pub fn setPerformanceMode(self: *AppletManager, mode: u32) void {
        self.performance_mode = mode;
    }
    
    /// Request application exit
    pub fn requestExit(self: *AppletManager, applet_id: u64) !void {
        const applet = self.applets.getPtr(applet_id) orelse return error.AppletNotFound;
        applet.setState(.exited);
    }
};

test "AppletManager create applet" {
    const allocator = std.testing.allocator;
    var am = AppletManager.init(allocator);
    defer am.deinit();
    
    const applet_id = try am.createApplet(.application, 0x0100000000001000);
    const applet = am.getApplet(applet_id);
    
    try std.testing.expect(applet != null);
    try std.testing.expectEqual(AppletType.application, applet.?.applet_type);
}

test "AppletManager operation mode" {
    const allocator = std.testing.allocator;
    var am = AppletManager.init(allocator);
    defer am.deinit();
    
    am.setOperationMode(.handheld);
    try std.testing.expectEqual(OperationMode.handheld, am.getOperationMode());
}
