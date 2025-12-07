// Physical Memory - Simple flat memory array
// Represents the actual RAM available to the system

const std = @import("std");
const Allocator = std.mem.Allocator;

pub const PhysicalMemory = struct {
    const Self = @This();
    
    allocator: Allocator,
    data: []u8,
    size: usize,
    
    pub fn init(allocator: Allocator, size: usize) !*Self {
        const self = try allocator.create(Self);
        errdefer allocator.destroy(self);
        
        const data = try allocator.alloc(u8, size);
        errdefer allocator.free(data);
        @memset(data, 0);
        
        self.* = .{
            .allocator = allocator,
            .data = data,
            .size = size,
        };
        
        return self;
    }
    
    pub fn deinit(self: *Self) void {
        self.allocator.free(self.data);
        self.allocator.destroy(self);
    }
    
    pub fn read(self: *const Self, offset: usize, buffer: []u8) !usize {
        if (offset >= self.size) return error.OutOfBounds;
        
        const available = @min(buffer.len, self.size - offset);
        @memcpy(buffer[0..available], self.data[offset..][0..available]);
        
        return available;
    }
    
    pub fn write(self: *Self, offset: usize, data: []const u8) !void {
        if (offset >= self.size) return error.OutOfBounds;
        if (offset + data.len > self.size) return error.OutOfBounds;
        
        @memcpy(self.data[offset..][0..data.len], data);
    }
    
    pub fn readU8(self: *const Self, offset: usize) !u8 {
        if (offset >= self.size) return error.OutOfBounds;
        return self.data[offset];
    }
    
    pub fn readU16(self: *const Self, offset: usize) !u16 {
        if (offset + 2 > self.size) return error.OutOfBounds;
        return std.mem.readInt(u16, self.data[offset..][0..2], .little);
    }
    
    pub fn readU32(self: *const Self, offset: usize) !u32 {
        if (offset + 4 > self.size) return error.OutOfBounds;
        return std.mem.readInt(u32, self.data[offset..][0..4], .little);
    }
    
    pub fn readU64(self: *const Self, offset: usize) !u64 {
        if (offset + 8 > self.size) return error.OutOfBounds;
        return std.mem.readInt(u64, self.data[offset..][0..8], .little);
    }
    
    pub fn writeU8(self: *Self, offset: usize, value: u8) !void {
        if (offset >= self.size) return error.OutOfBounds;
        self.data[offset] = value;
    }
    
    pub fn writeU16(self: *Self, offset: usize, value: u16) !void {
        if (offset + 2 > self.size) return error.OutOfBounds;
        std.mem.writeInt(u16, self.data[offset..][0..2], value, .little);
    }
    
    pub fn writeU32(self: *Self, offset: usize, value: u32) !void {
        if (offset + 4 > self.size) return error.OutOfBounds;
        std.mem.writeInt(u32, self.data[offset..][0..4], value, .little);
    }
    
    pub fn writeU64(self: *Self, offset: usize, value: u64) !void {
        if (offset + 8 > self.size) return error.OutOfBounds;
        std.mem.writeInt(u64, self.data[offset..][0..8], value, .little);
    }
};
