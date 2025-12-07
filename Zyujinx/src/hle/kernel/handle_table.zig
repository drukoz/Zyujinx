// Handle table implementation for kernel objects
// Based on Ryujinx's KHandleTable

const std = @import("std");
const Allocator = std.mem.Allocator;

/// Special handle values
pub const SELF_THREAD_HANDLE: i32 = @bitCast(@as(u32, (0x1ffff << 15) | 0));
pub const SELF_PROCESS_HANDLE: i32 = @bitCast(@as(u32, (0x1ffff << 15) | 1));

/// Maximum handle table size
pub const MAX_TABLE_SIZE: u32 = 1024;

/// Handle table entry
const HandleEntry = struct {
    obj: ?*anyopaque,
    handle_id: u16,
    index: u16,
    next: ?*HandleEntry,
};

/// Handle table for managing kernel object handles
pub const HandleTable = struct {
    allocator: Allocator,
    table: []HandleEntry,
    table_head: *HandleEntry,
    next_free_entry: ?*HandleEntry,
    active_slots_count: u32,
    size: u32,
    id_counter: u16,

    /// Initialize a new handle table
    pub fn init(allocator: Allocator, size: u32) !HandleTable {
        var actual_size = size;
        if (actual_size > MAX_TABLE_SIZE) {
            return error.OutOfMemory;
        }
        if (actual_size < 1) {
            actual_size = MAX_TABLE_SIZE;
        }

        const table = try allocator.alloc(HandleEntry, actual_size);
        errdefer allocator.free(table);

        // Initialize all entries in the free list
        for (table, 0..) |*t_entry, i| {
            t_entry.* = .{
                .obj = null,
                .handle_id = 0,
                .index = @intCast(i),
                .next = if (i + 1 < actual_size) &table[i + 1] else null,
            };
        }

        // Create a dummy table head
        const table_head = try allocator.create(HandleEntry);
        errdefer allocator.destroy(table_head);
        table_head.* = .{
            .obj = null,
            .handle_id = 0,
            .index = 0,
            .next = if (table.len > 0) &table[0] else null,
        };

        return HandleTable{
            .allocator = allocator,
            .table = table,
            .table_head = table_head,
            .next_free_entry = if (table.len > 0) &table[0] else null,
            .active_slots_count = 0,
            .size = actual_size,
            .id_counter = 1,
        };
    }

    /// Deinitialize the handle table
    pub fn deinit(self: *HandleTable) void {
        self.destroy();
        self.allocator.free(self.table);
        self.allocator.destroy(self.table_head);
    }

    /// Generate a new handle for an object
    pub fn generateHandle(self: *HandleTable, obj: *anyopaque) !i32 {
        if (self.active_slots_count >= self.size) {
            return error.HandleTableFull;
        }

        const entry = self.next_free_entry orelse return error.HandleTableFull;
        self.next_free_entry = entry.next;

        entry.obj = obj;
        entry.handle_id = self.id_counter;
        self.active_slots_count += 1;

        const handle: i32 = (@as(i32, self.id_counter) << 15) | entry.index;

        // Increment counter, wrapping to 1 if overflow
        if (@as(i16, @bitCast(self.id_counter)) + 1 >= 0) {
            self.id_counter += 1;
        } else {
            self.id_counter = 1;
        }

        return handle;
    }

    /// Reserve a handle slot without assigning an object
    pub fn reserveHandle(self: *HandleTable) !i32 {
        if (self.active_slots_count >= self.size) {
            return error.HandleTableFull;
        }

        const entry = self.next_free_entry orelse return error.HandleTableFull;
        self.next_free_entry = entry.next;
        self.active_slots_count += 1;

        const handle: i32 = (@as(i32, self.id_counter) << 15) | entry.index;

        if (@as(i16, @bitCast(self.id_counter)) + 1 >= 0) {
            self.id_counter += 1;
        } else {
            self.id_counter = 1;
        }

        return handle;
    }

    /// Cancel a reserved handle
    pub fn cancelHandleReservation(self: *HandleTable, handle: i32) void {
        const index: usize = @intCast(handle & 0x7fff);
        if (index >= self.size) return;

        const entry = &self.table[index];
        entry.obj = null;
        entry.next = self.next_free_entry;
        self.next_free_entry = entry;
        self.active_slots_count -= 1;
    }

    /// Set the object for a reserved handle
    pub fn setReservedHandleObj(self: *HandleTable, handle: i32, obj: *anyopaque) void {
        const index: usize = @intCast(handle & 0x7fff);
        const handle_id: u16 = @intCast((handle >> 15) & 0xFFFF);

        if (index >= self.size) return;

        const entry = &self.table[index];
        entry.obj = obj;
        entry.handle_id = handle_id;
    }

    /// Close a handle and free the slot
    pub fn closeHandle(self: *HandleTable, handle: i32) bool {
        // Special handles cannot be closed
        if ((handle >> 30) != 0 or
            handle == SELF_THREAD_HANDLE or
            handle == SELF_PROCESS_HANDLE)
        {
            return false;
        }

        const index: usize = @intCast(handle & 0x7fff);
        const handle_id: u16 = @intCast((handle >> 15) & 0xFFFF);

        if (handle_id == 0 or index >= self.size) {
            return false;
        }

        const entry = &self.table[index];
        if (entry.obj == null or entry.handle_id != handle_id) {
            return false;
        }

        entry.obj = null;
        entry.next = self.next_free_entry;
        self.next_free_entry = entry;
        self.active_slots_count -= 1;

        return true;
    }

    /// Get an object by handle
    pub fn getObject(self: *HandleTable, comptime T: type, handle: i32) ?*T {
        const index: usize = @intCast(handle & 0x7fff);
        const handle_id: u16 = @intCast((handle >> 15) & 0xFFFF);

        if ((handle >> 30) != 0 or handle_id == 0 or index >= self.size) {
            return null;
        }

        const entry = &self.table[index];
        if (entry.handle_id != handle_id or entry.obj == null) {
            return null;
        }

        return @ptrCast(@alignCast(entry.obj));
    }

    /// Destroy all handles in the table
    pub fn destroy(self: *HandleTable) void {
        for (self.table) |*entry| {
            if (entry.obj != null) {
                entry.obj = null;
                entry.next = self.next_free_entry;
                self.next_free_entry = entry;
            }
        }
        self.active_slots_count = 0;
    }
};

test "HandleTable init and deinit" {
    const allocator = std.testing.allocator;
    var table = try HandleTable.init(allocator, 16);
    defer table.deinit();

    try std.testing.expectEqual(@as(u32, 0), table.active_slots_count);
    try std.testing.expectEqual(@as(u32, 16), table.size);
}

test "HandleTable generate and close handle" {
    const allocator = std.testing.allocator;
    var table = try HandleTable.init(allocator, 16);
    defer table.deinit();

    var dummy_obj: u32 = 42;
    const handle = try table.generateHandle(&dummy_obj);

    try std.testing.expectEqual(@as(u32, 1), table.active_slots_count);

    const result = table.closeHandle(handle);
    try std.testing.expect(result);
    try std.testing.expectEqual(@as(u32, 0), table.active_slots_count);
}

test "HandleTable get object" {
    const allocator = std.testing.allocator;
    var table = try HandleTable.init(allocator, 16);
    defer table.deinit();

    var dummy_obj: u32 = 42;
    const handle = try table.generateHandle(&dummy_obj);

    const retrieved = table.getObject(u32, handle);
    try std.testing.expect(retrieved != null);
    try std.testing.expectEqual(@as(u32, 42), retrieved.?.*);
}
