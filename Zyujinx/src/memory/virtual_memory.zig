// Virtual Memory - Maps virtual addresses to physical memory
// Handles page tables, permissions, and address translation

const std = @import("std");
const Allocator = std.mem.Allocator;
const PhysicalMemory = @import("physical_memory.zig").PhysicalMemory;

pub const MemoryPermission = struct {
    read: bool = false,
    write: bool = false,
    execute: bool = false,
};

const MemoryRegion = struct {
    virtual_addr: u64,
    size: usize,
    physical_ptr: [*]u8,
    permissions: MemoryPermission,
};

pub const VirtualMemory = struct {
    const Self = @This();
    
    allocator: Allocator,
    physical: *PhysicalMemory,
    regions: std.ArrayList(MemoryRegion),
    
    pub fn init(allocator: Allocator, physical: *PhysicalMemory) !*Self {
        const self = try allocator.create(Self);
        errdefer allocator.destroy(self);
        
        self.* = .{
            .allocator = allocator,
            .physical = physical,
            .regions = std.ArrayList(MemoryRegion).init(allocator),
        };
        
        return self;
    }
    
    pub fn deinit(self: *Self) void {
        self.regions.deinit();
        self.allocator.destroy(self);
    }
    
    /// Map a memory region
    pub fn mapRegion(
        self: *Self,
        virtual_addr: u64,
        size: usize,
        physical_ptr: [*]u8,
        permissions: MemoryPermission,
    ) !void {
        // Check for overlaps
        for (self.regions.items) |region| {
            const region_end = region.virtual_addr + region.size;
            const new_end = virtual_addr + size;
            
            if ((virtual_addr >= region.virtual_addr and virtual_addr < region_end) or
                (new_end > region.virtual_addr and new_end <= region_end))
            {
                return error.OverlappingRegion;
            }
        }
        
        try self.regions.append(.{
            .virtual_addr = virtual_addr,
            .size = size,
            .physical_ptr = physical_ptr,
            .permissions = permissions,
        });
        
        // Sort regions by address for faster lookup
        std.mem.sort(MemoryRegion, self.regions.items, {}, struct {
            fn lessThan(_: void, a: MemoryRegion, b: MemoryRegion) bool {
                return a.virtual_addr < b.virtual_addr;
            }
        }.lessThan);
    }
    
    /// Find region containing virtual address
    fn findRegion(self: *const Self, virtual_addr: u64) ?MemoryRegion {
        for (self.regions.items) |region| {
            if (virtual_addr >= region.virtual_addr and
                virtual_addr < region.virtual_addr + region.size)
            {
                return region;
            }
        }
        return null;
    }
    
    /// Read from virtual memory
    pub fn read(self: *const Self, virtual_addr: u64, buffer: []u8) !usize {
        const region = self.findRegion(virtual_addr) orelse return error.UnmappedMemory;
        
        if (!region.permissions.read) {
            return error.AccessViolation;
        }
        
        const offset = virtual_addr - region.virtual_addr;
        const available = @min(buffer.len, region.size - offset);
        
        const src_ptr = region.physical_ptr + offset;
        @memcpy(buffer[0..available], src_ptr[0..available]);
        
        return available;
    }
    
    /// Write to virtual memory
    pub fn write(self: *Self, virtual_addr: u64, data: []const u8) !void {
        const region = self.findRegion(virtual_addr) orelse return error.UnmappedMemory;
        
        if (!region.permissions.write) {
            return error.AccessViolation;
        }
        
        const offset = virtual_addr - region.virtual_addr;
        if (offset + data.len > region.size) {
            return error.OutOfBounds;
        }
        
        const dst_ptr = region.physical_ptr + offset;
        @memcpy(dst_ptr[0..data.len], data);
    }
    
    /// Read typed value from virtual memory
    pub fn readValue(self: *const Self, comptime T: type, virtual_addr: u64) !T {
        var buffer: [@sizeOf(T)]u8 = undefined;
        const bytes_read = try self.read(virtual_addr, &buffer);
        
        if (bytes_read != @sizeOf(T)) {
            return error.IncompleteRead;
        }
        
        return std.mem.bytesToValue(T, &buffer);
    }
    
    /// Write typed value to virtual memory
    pub fn writeValue(self: *Self, comptime T: type, virtual_addr: u64, value: T) !void {
        var buffer: [@sizeOf(T)]u8 = undefined;
        std.mem.writeInt(T, &buffer, value, .little);
        try self.write(virtual_addr, &buffer);
    }
    
    /// Unmap a region
    pub fn unmapRegion(self: *Self, virtual_addr: u64) !void {
        for (self.regions.items, 0..) |region, i| {
            if (region.virtual_addr == virtual_addr) {
                _ = self.regions.orderedRemove(i);
                return;
            }
        }
        return error.RegionNotFound;
    }
    
    /// Get memory statistics
    pub fn getStats(self: *const Self) MemoryStats {
        var total_mapped: usize = 0;
        var executable: usize = 0;
        var writable: usize = 0;
        
        for (self.regions.items) |region| {
            total_mapped += region.size;
            if (region.permissions.execute) executable += region.size;
            if (region.permissions.write) writable += region.size;
        }
        
        return .{
            .num_regions = self.regions.items.len,
            .total_mapped = total_mapped,
            .executable = executable,
            .writable = writable,
        };
    }
};

pub const MemoryStats = struct {
    num_regions: usize,
    total_mapped: usize,
    executable: usize,
    writable: usize,
};
