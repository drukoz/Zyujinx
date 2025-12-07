// Account management system - User profiles and save data association
// Based on Ryujinx's account service implementation

const std = @import("std");
const Allocator = std.mem.Allocator;

/// User ID (UUID)
pub const UserId = u128;

/// Account state
pub const AccountState = enum(u32) {
    closed = 0,
    open = 1,
};

/// User profile
pub const UserProfile = struct {
    user_id: UserId,
    name: [32]u8,
    account_state: AccountState,
    last_modified_timestamp: i64,
    image_size: u32,
    profile_image: ?[]u8,
    allocator: ?Allocator,

    pub fn init(allocator: Allocator, user_id: UserId, name: []const u8) !UserProfile {
        if (name.len > 32) return error.NameTooLong;

        var user_name: [32]u8 = [_]u8{0} ** 32;
        @memcpy(user_name[0..name.len], name);

        return UserProfile{
            .user_id = user_id,
            .name = user_name,
            .account_state = .closed,
            .last_modified_timestamp = @intCast(std.time.nanoTimestamp()),
            .image_size = 0,
            .profile_image = null,
            .allocator = allocator,
        };
    }

    pub fn deinit(self: *UserProfile) void {
        if (self.profile_image) |image| {
            if (self.allocator) |allocator| {
                allocator.free(image);
            }
        }
    }

    pub fn setProfileImage(self: *UserProfile, allocator: Allocator, image_data: []const u8) !void {
        // Free existing image
        if (self.profile_image) |old_image| {
            if (self.allocator) |alloc| {
                alloc.free(old_image);
            }
        }

        const new_image = try allocator.alloc(u8, image_data.len);
        @memcpy(new_image, image_data);

        self.profile_image = new_image;
        self.image_size = @intCast(image_data.len);
        self.allocator = allocator;
    }

    pub fn open(self: *UserProfile) void {
        self.account_state = .open;
    }

    pub fn close(self: *UserProfile) void {
        self.account_state = .closed;
    }
};

/// Account Manager
pub const AccountManager = struct {
    allocator: Allocator,
    profiles: std.AutoHashMap(UserId, UserProfile),
    opened_users: std.ArrayList(UserId),
    last_opened_user: ?UserId,

    pub fn init(allocator: Allocator) AccountManager {
        return AccountManager{
            .allocator = allocator,
            .profiles = std.AutoHashMap(UserId, UserProfile).init(allocator),
            .opened_users = std.ArrayList(UserId).init(allocator),
            .last_opened_user = null,
        };
    }

    pub fn deinit(self: *AccountManager) void {
        var it = self.profiles.valueIterator();
        while (it.next()) |profile| {
            profile.deinit();
        }
        self.profiles.deinit();
        self.opened_users.deinit();
    }

    /// Add a user profile
    pub fn addUser(self: *AccountManager, name: []const u8) !UserId {
        // Generate a random user ID
        var prng = std.Random.DefaultPrng.init(@intCast(std.time.nanoTimestamp()));
        const user_id = prng.random().int(u128);

        const profile = try UserProfile.init(self.allocator, user_id, name);
        try self.profiles.put(user_id, profile);

        return user_id;
    }

    /// Get user profile
    pub fn getUser(self: *AccountManager, user_id: UserId) ?*UserProfile {
        return self.profiles.getPtr(user_id);
    }

    /// Try to get user (for existence check)
    pub fn tryGetUser(self: *AccountManager, user_id: UserId) bool {
        return self.profiles.contains(user_id);
    }

    /// Delete user profile
    pub fn deleteUser(self: *AccountManager, user_id: UserId) !void {
        if (self.profiles.fetchRemove(user_id)) |entry| {
            var profile = entry.value;
            profile.deinit();

            // Remove from opened users if present
            for (self.opened_users.items, 0..) |uid, i| {
                if (uid == user_id) {
                    _ = self.opened_users.orderedRemove(i);
                    break;
                }
            }

            if (self.last_opened_user == user_id) {
                self.last_opened_user = null;
            }
        } else {
            return error.UserNotFound;
        }
    }

    /// Open user (mark as active)
    pub fn openUser(self: *AccountManager, user_id: UserId) !void {
        const profile = self.profiles.getPtr(user_id) orelse return error.UserNotFound;

        // Check if already opened
        for (self.opened_users.items) |uid| {
            if (uid == user_id) return;
        }

        profile.open();
        try self.opened_users.append(user_id);
        self.last_opened_user = user_id;
    }

    /// Close user
    pub fn closeUser(self: *AccountManager, user_id: UserId) !void {
        const profile = self.profiles.getPtr(user_id) orelse return error.UserNotFound;
        profile.close();

        for (self.opened_users.items, 0..) |uid, i| {
            if (uid == user_id) {
                _ = self.opened_users.orderedRemove(i);
                break;
            }
        }
    }

    /// Get all users
    pub fn getAllUsers(self: *AccountManager, allocator: Allocator) ![]UserId {
        const users = try allocator.alloc(UserId, self.profiles.count());
        var it = self.profiles.keyIterator();
        var i: usize = 0;
        while (it.next()) |user_id| {
            users[i] = user_id.*;
            i += 1;
        }
        return users;
    }

    /// Get opened users
    pub fn getOpenedUsers(self: *AccountManager) []const UserId {
        return self.opened_users.items;
    }

    /// Get user count
    pub fn getUserCount(self: *AccountManager) u32 {
        return @intCast(self.profiles.count());
    }

    /// Get last opened user
    pub fn getLastOpenedUser(self: *AccountManager) ?UserId {
        return self.last_opened_user;
    }

    /// Initialize with default user if empty
    pub fn ensureDefaultUser(self: *AccountManager) !UserId {
        if (self.profiles.count() == 0) {
            return try self.addUser("Player");
        }

        // Return first user
        var it = self.profiles.keyIterator();
        if (it.next()) |user_id| {
            return user_id.*;
        }

        return error.NoUsers;
    }
};

test "AccountManager add user" {
    const allocator = std.testing.allocator;
    var am = AccountManager.init(allocator);
    defer am.deinit();

    const user_id = try am.addUser("TestUser");
    const profile = am.getUser(user_id);

    try std.testing.expect(profile != null);
    try std.testing.expectEqual(@as(u32, 1), am.getUserCount());
}

test "AccountManager open and close user" {
    const allocator = std.testing.allocator;
    var am = AccountManager.init(allocator);
    defer am.deinit();

    const user_id = try am.addUser("TestUser");
    try am.openUser(user_id);

    try std.testing.expectEqual(@as(usize, 1), am.getOpenedUsers().len);
    try std.testing.expectEqual(user_id, am.getLastOpenedUser().?);

    try am.closeUser(user_id);
    try std.testing.expectEqual(@as(usize, 0), am.getOpenedUsers().len);
}

test "AccountManager delete user" {
    const allocator = std.testing.allocator;
    var am = AccountManager.init(allocator);
    defer am.deinit();

    const user_id = try am.addUser("TestUser");
    try std.testing.expectEqual(@as(u32, 1), am.getUserCount());

    try am.deleteUser(user_id);
    try std.testing.expectEqual(@as(u32, 0), am.getUserCount());
}
