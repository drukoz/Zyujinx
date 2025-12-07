// Network Interface Manager (nifm) service
// Based on Ryujinx's nifm service implementation

const std = @import("std");
const Allocator = std.mem.Allocator;

/// Network state
pub const NetworkState = enum(u32) {
    unavailable = 0,
    local = 1,
    internet = 2,
};

/// Internet connection type
pub const ConnectionType = enum(u32) {
    wifi = 1,
    ethernet = 2,
};

/// IP address configuration mode
pub const IpAddressMode = enum(u32) {
    static = 0,
    dhcp = 1,
};

/// Network profile
pub const NetworkProfile = struct {
    profile_id: u128,
    ssid: [33]u8,
    password: [64]u8,
    connection_type: ConnectionType,
    ip_mode: IpAddressMode,
    ip_address: [4]u8,
    subnet_mask: [4]u8,
    gateway: [4]u8,
    dns_primary: [4]u8,
    dns_secondary: [4]u8,
    
    pub fn init(profile_id: u128) NetworkProfile {
        return NetworkProfile{
            .profile_id = profile_id,
            .ssid = [_]u8{0} ** 33,
            .password = [_]u8{0} ** 64,
            .connection_type = .ethernet,
            .ip_mode = .dhcp,
            .ip_address = [_]u8{0, 0, 0, 0},
            .subnet_mask = [_]u8{0, 0, 0, 0},
            .gateway = [_]u8{0, 0, 0, 0},
            .dns_primary = [_]u8{0, 0, 0, 0},
            .dns_secondary = [_]u8{0, 0, 0, 0},
        };
    }
};

/// Network interface information
pub const NetworkInterface = struct {
    is_connected: bool,
    state: NetworkState,
    ip_address: [4]u8,
    subnet_mask: [4]u8,
    gateway: [4]u8,
    mac_address: [6]u8,
    
    pub fn init() NetworkInterface {
        return NetworkInterface{
            .is_connected = false,
            .state = .unavailable,
            .ip_address = [_]u8{0, 0, 0, 0},
            .subnet_mask = [_]u8{0, 0, 0, 0},
            .gateway = [_]u8{0, 0, 0, 0},
            .mac_address = [_]u8{0, 0, 0, 0, 0, 0},
        };
    }
};

/// Network Interface Manager
pub const NetworkManager = struct {
    allocator: Allocator,
    profiles: std.AutoHashMap(u128, NetworkProfile),
    current_interface: NetworkInterface,
    active_profile: ?u128,
    
    pub fn init(allocator: Allocator) NetworkManager {
        return NetworkManager{
            .allocator = allocator,
            .profiles = std.AutoHashMap(u128, NetworkProfile).init(allocator),
            .current_interface = NetworkInterface.init(),
            .active_profile = null,
        };
    }
    
    pub fn deinit(self: *NetworkManager) void {
        self.profiles.deinit();
    }
    
    /// Create a network profile
    pub fn createProfile(self: *NetworkManager, profile_id: u128) !void {
        const profile = NetworkProfile.init(profile_id);
        try self.profiles.put(profile_id, profile);
    }
    
    /// Get profile by ID
    pub fn getProfile(self: *NetworkManager, profile_id: u128) ?*NetworkProfile {
        return self.profiles.getPtr(profile_id);
    }
    
    /// Connect to network using profile
    pub fn connect(self: *NetworkManager, profile_id: u128) !void {
        const profile = self.profiles.getPtr(profile_id) orelse return error.ProfileNotFound;
        _ = profile;
        
        // Simulate connection
        self.current_interface.is_connected = true;
        self.current_interface.state = .internet;
        self.current_interface.ip_address = [_]u8{192, 168, 1, 100};
        self.current_interface.subnet_mask = [_]u8{255, 255, 255, 0};
        self.current_interface.gateway = [_]u8{192, 168, 1, 1};
        self.active_profile = profile_id;
    }
    
    /// Disconnect from network
    pub fn disconnect(self: *NetworkManager) void {
        self.current_interface.is_connected = false;
        self.current_interface.state = .unavailable;
        self.active_profile = null;
    }
    
    /// Get network state
    pub fn getNetworkState(self: *NetworkManager) NetworkState {
        return self.current_interface.state;
    }
    
    /// Check if connected
    pub fn isConnected(self: *NetworkManager) bool {
        return self.current_interface.is_connected;
    }
    
    /// Get IP address
    pub fn getIpAddress(self: *NetworkManager) [4]u8 {
        return self.current_interface.ip_address;
    }
};

test "NetworkManager create profile" {
    const allocator = std.testing.allocator;
    var nifm = NetworkManager.init(allocator);
    defer nifm.deinit();
    
    try nifm.createProfile(1);
    const profile = nifm.getProfile(1);
    try std.testing.expect(profile != null);
}

test "NetworkManager connect and disconnect" {
    const allocator = std.testing.allocator;
    var nifm = NetworkManager.init(allocator);
    defer nifm.deinit();
    
    try nifm.createProfile(1);
    try nifm.connect(1);
    
    try std.testing.expect(nifm.isConnected());
    try std.testing.expectEqual(NetworkState.internet, nifm.getNetworkState());
    
    nifm.disconnect();
    try std.testing.expect(!nifm.isConnected());
}
