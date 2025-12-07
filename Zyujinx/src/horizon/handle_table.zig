// Handle table for managing kernel objects
// Used by services for handle-based object management

const std = @import("std");

/// Handle value type
pub const Handle = i32;

/// Invalid handle constant
pub const INVALID_HANDLE: Handle = 0;

/// Handle table managing kernel objects
pub const HandleTable = struct {
    allocator: std.mem.Allocator,
    objects: std.AutoHashMap(Handle, *anyopaque),
    next_handle: Handle,
    mutex: std.Thread.Mutex,

    pub fn init(allocator: std.mem.Allocator) HandleTable {
        return .{
            .allocator = allocator,
            .objects = std.AutoHashMap(Handle, *anyopaque).init(allocator),
            .next_handle = 1,
            .mutex = .{},
        };
    }

    pub fn deinit(self: *HandleTable) void {
        self.objects.deinit();
    }

    /// Generate a new handle for an object
    pub fn generateHandle(self: *HandleTable, object: anytype) !Handle {
        self.mutex.lock();
        defer self.mutex.unlock();

        const handle = self.next_handle;
        self.next_handle += 1;

        // Store as opaque pointer
        const ptr: *anyopaque = @ptrCast(object);
        try self.objects.put(handle, ptr);

        return handle;
    }

    /// Get object by handle with type checking
    pub fn getObject(self: *HandleTable, comptime T: type, handle: Handle) ?*T {
        self.mutex.lock();
        defer self.mutex.unlock();

        const ptr = self.objects.get(handle) orelse return null;
        return @ptrCast(@alignCast(ptr));
    }

    /// Close a handle and remove object
    pub fn closeHandle(self: *HandleTable, handle: Handle) bool {
        self.mutex.lock();
        defer self.mutex.unlock();

        return self.objects.remove(handle);
    }

    /// Check if handle exists
    pub fn hasHandle(self: *HandleTable, handle: Handle) bool {
        self.mutex.lock();
        defer self.mutex.unlock();

        return self.objects.contains(handle);
    }
};

test "Handle table operations" {
    var table = HandleTable.init(std.testing.allocator);
    defer table.deinit();

    // Create test object
    var value: u64 = 42;

    // Generate handle
    const handle = try table.generateHandle(&value);
    try std.testing.expect(handle != INVALID_HANDLE);

    // Get object
    const obj = table.getObject(u64, handle);
    try std.testing.expect(obj != null);
    try std.testing.expectEqual(@as(u64, 42), obj.?.*);

    // Close handle
    const closed = table.closeHandle(handle);
    try std.testing.expect(closed);

    // Verify handle is gone
    const obj2 = table.getObject(u64, handle);
    try std.testing.expect(obj2 == null);
}
