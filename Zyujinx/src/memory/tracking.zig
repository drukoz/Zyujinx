// tracking.zig - Memory tracking for read/write monitoring

const std = @import("std");
const types = @import("types.zig");

const MemoryRange = types.MemoryRange;
const MemoryPermission = types.MemoryPermission;

/// Region flags for tracking state
pub const RegionFlags = packed struct(u8) {
    /// Region has been written to
    dirty: bool = false,
    /// Region has been read from
    read: bool = false,
    /// Region is being tracked
    tracked: bool = false,
    _padding: u5 = 0,
};

/// Abstract region for memory tracking
pub const AbstractRegion = struct {
    range: MemoryRange,
    flags: RegionFlags,
    handler_id: ?usize,

    pub fn init(address: u64, size: u64) AbstractRegion {
        return .{
            .range = MemoryRange.init(address, size),
            .flags = .{},
            .handler_id = null,
        };
    }

    pub fn markDirty(self: *AbstractRegion) void {
        self.flags.dirty = true;
    }

    pub fn markRead(self: *AbstractRegion) void {
        self.flags.read = true;
    }

    pub fn clearFlags(self: *AbstractRegion) void {
        self.flags = .{};
    }
};

/// Region handle for tracking memory modifications
pub const RegionHandle = struct {
    region: AbstractRegion,
    callback: ?*const fn (address: u64, size: u64, write: bool) void,

    pub fn init(address: u64, size: u64) RegionHandle {
        return .{
            .region = AbstractRegion.init(address, size),
            .callback = null,
        };
    }

    pub fn signal(self: *RegionHandle, write: bool) void {
        if (write) {
            self.region.markDirty();
        } else {
            self.region.markRead();
        }

        if (self.callback) |cb| {
            cb(self.region.range.address, self.region.range.size, write);
        }
    }

    pub fn isDirty(self: *const RegionHandle) bool {
        return self.region.flags.dirty;
    }

    pub fn clearDirty(self: *RegionHandle) void {
        self.region.flags.dirty = false;
    }
};

/// Memory tracking system
pub const MemoryTracking = struct {
    allocator: std.mem.Allocator,
    regions: std.ArrayList(RegionHandle),

    pub fn init(allocator: std.mem.Allocator) !*MemoryTracking {
        const tracking = try allocator.create(MemoryTracking);
        errdefer allocator.destroy(tracking);

        tracking.* = MemoryTracking{
            .allocator = allocator,
            .regions = std.ArrayList(RegionHandle).init(allocator),
        };

        return tracking;
    }

    pub fn deinit(self: *MemoryTracking) void {
        self.regions.deinit();
        self.allocator.destroy(self);
    }

    /// Registers a memory region for tracking
    pub fn trackRegion(self: *MemoryTracking, address: u64, size: u64) !*RegionHandle {
        var handle = RegionHandle.init(address, size);
        handle.region.flags.tracked = true;

        try self.regions.append(handle);
        return &self.regions.items[self.regions.items.len - 1];
    }

    /// Signals that a memory region has been accessed
    pub fn signalMemoryAccess(
        self: *MemoryTracking,
        address: u64,
        size: u64,
        write: bool,
    ) void {
        const access_range = MemoryRange.init(address, size);

        for (self.regions.items) |*handle| {
            if (handle.region.range.overlaps(access_range)) {
                handle.signal(write);
            }
        }
    }

    /// Clears dirty flags for a region
    pub fn clearDirtyRegion(self: *MemoryTracking, address: u64, size: u64) void {
        const clear_range = MemoryRange.init(address, size);

        for (self.regions.items) |*handle| {
            if (handle.region.range.overlaps(clear_range)) {
                handle.clearDirty();
            }
        }
    }

    /// Checks if any region in range is dirty
    pub fn isRangeDirty(self: *MemoryTracking, address: u64, size: u64) bool {
        const check_range = MemoryRange.init(address, size);

        for (self.regions.items) |*handle| {
            if (handle.region.range.overlaps(check_range) and handle.isDirty()) {
                return true;
            }
        }

        return false;
    }
};

test "RegionHandle basic operations" {
    var handle = RegionHandle.init(0x1000, 0x1000);

    try std.testing.expect(!handle.isDirty());

    handle.signal(true); // Write access
    try std.testing.expect(handle.isDirty());

    handle.clearDirty();
    try std.testing.expect(!handle.isDirty());
}

test "MemoryTracking" {
    const testing = std.testing;
    const tracking = try MemoryTracking.init(testing.allocator);
    defer tracking.deinit();

    const handle = try tracking.trackRegion(0x10000, 0x1000);
    try testing.expect(!handle.isDirty());

    tracking.signalMemoryAccess(0x10000, 0x100, true);
    try testing.expect(handle.isDirty());

    tracking.clearDirtyRegion(0x10000, 0x1000);
    try testing.expect(!handle.isDirty());
}
