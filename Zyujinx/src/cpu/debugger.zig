//! CPU debugging support with breakpoints and watchpoints
//! Allows setting code breakpoints and memory watchpoints for debugging

const std = @import("std");
const ExecutionContext = @import("execution_context.zig").ExecutionContext;

/// Breakpoint type
pub const BreakpointType = enum {
    /// Code execution breakpoint
    execution,
    /// Data read watchpoint
    read,
    /// Data write watchpoint
    write,
    /// Data read/write watchpoint
    access,
};

/// Breakpoint condition
pub const BreakpointCondition = struct {
    /// Condition type
    condition_type: enum { always, equals, not_equals, greater, less } = .always,
    /// Register to check (if applicable)
    register: ?u5 = null,
    /// Value to compare against
    compare_value: u64 = 0,
    
    /// Evaluate condition against execution context
    pub fn evaluate(self: BreakpointCondition, context: *const ExecutionContext) bool {
        return switch (self.condition_type) {
            .always => true,
            .equals => blk: {
                if (self.register) |reg| {
                    break :blk context.getX(reg) == self.compare_value;
                }
                break :blk false;
            },
            .not_equals => blk: {
                if (self.register) |reg| {
                    break :blk context.getX(reg) != self.compare_value;
                }
                break :blk false;
            },
            .greater => blk: {
                if (self.register) |reg| {
                    break :blk context.getX(reg) > self.compare_value;
                }
                break :blk false;
            },
            .less => blk: {
                if (self.register) |reg| {
                    break :blk context.getX(reg) < self.compare_value;
                }
                break :blk false;
            },
        };
    }
};

/// Code breakpoint
pub const Breakpoint = struct {
    /// Breakpoint ID
    id: u64,
    /// Address where breakpoint is set
    address: u64,
    /// Breakpoint type
    breakpoint_type: BreakpointType,
    /// Enabled flag
    enabled: bool,
    /// Condition for triggering
    condition: BreakpointCondition,
    /// Hit count
    hit_count: u64,
    
    const Self = @This();
    
    pub fn init(id: u64, address: u64, breakpoint_type: BreakpointType) Breakpoint {
        return .{
            .id = id,
            .address = address,
            .breakpoint_type = breakpoint_type,
            .enabled = true,
            .condition = BreakpointCondition{},
            .hit_count = 0,
        };
    }
    
    /// Check if breakpoint should trigger
    pub fn shouldTrigger(self: *Self, context: *const ExecutionContext) bool {
        if (!self.enabled) return false;
        return self.condition.evaluate(context);
    }
    
    /// Record a hit
    pub fn recordHit(self: *Self) void {
        self.hit_count += 1;
    }
};

/// Memory watchpoint
pub const Watchpoint = struct {
    /// Watchpoint ID
    id: u64,
    /// Start address of watched region
    address: u64,
    /// Size of watched region
    size: u64,
    /// Watchpoint type (read/write/access)
    watchpoint_type: BreakpointType,
    /// Enabled flag
    enabled: bool,
    /// Hit count
    hit_count: u64,
    
    const Self = @This();
    
    pub fn init(id: u64, address: u64, size: u64, watchpoint_type: BreakpointType) Watchpoint {
        return .{
            .id = id,
            .address = address,
            .size = size,
            .watchpoint_type = watchpoint_type,
            .enabled = true,
            .hit_count = 0,
        };
    }
    
    /// Check if address is within watchpoint range
    pub fn containsAddress(self: *const Self, addr: u64) bool {
        return addr >= self.address and addr < (self.address + self.size);
    }
    
    /// Record a hit
    pub fn recordHit(self: *Self) void {
        self.hit_count += 1;
    }
};

/// Debugger for managing breakpoints and watchpoints
pub const CpuDebugger = struct {
    allocator: std.mem.Allocator,
    
    /// Code breakpoints
    breakpoints: std.AutoHashMap(u64, Breakpoint),
    
    /// Memory watchpoints
    watchpoints: std.ArrayList(Watchpoint),
    
    /// Next breakpoint ID
    next_breakpoint_id: u64,
    
    /// Next watchpoint ID
    next_watchpoint_id: u64,
    
    /// Debugger enabled flag
    enabled: std.atomic.Value(bool),
    
    /// Single-step mode
    single_step: std.atomic.Value(bool),
    
    /// Mutex for thread safety
    mutex: std.Thread.Mutex,
    
    const Self = @This();
    
    /// Initialize debugger
    pub fn init(allocator: std.mem.Allocator) !*Self {
        const debugger = try allocator.create(Self);
        debugger.* = .{
            .allocator = allocator,
            .breakpoints = std.AutoHashMap(u64, Breakpoint).init(allocator),
            .watchpoints = std.ArrayList(Watchpoint).init(allocator),
            .next_breakpoint_id = 1,
            .next_watchpoint_id = 1,
            .enabled = std.atomic.Value(bool).init(false),
            .single_step = std.atomic.Value(bool).init(false),
            .mutex = .{},
        };
        return debugger;
    }
    
    /// Cleanup debugger
    pub fn deinit(self: *Self) void {
        self.breakpoints.deinit();
        self.watchpoints.deinit();
        self.allocator.destroy(self);
    }
    
    /// Enable debugger
    pub fn enable(self: *Self) void {
        self.enabled.store(true, .release);
    }
    
    /// Disable debugger
    pub fn disable(self: *Self) void {
        self.enabled.store(false, .release);
    }
    
    /// Check if debugger is enabled
    pub fn isEnabled(self: *const Self) bool {
        return self.enabled.load(.acquire);
    }
    
    /// Add a code breakpoint
    pub fn addBreakpoint(self: *Self, address: u64) !u64 {
        self.mutex.lock();
        defer self.mutex.unlock();
        
        const id = self.next_breakpoint_id;
        self.next_breakpoint_id += 1;
        
        const bp = Breakpoint.init(id, address, .execution);
        try self.breakpoints.put(address, bp);
        
        return id;
    }
    
    /// Remove a breakpoint
    pub fn removeBreakpoint(self: *Self, address: u64) bool {
        self.mutex.lock();
        defer self.mutex.unlock();
        
        return self.breakpoints.remove(address);
    }
    
    /// Enable/disable a breakpoint
    pub fn setBreakpointEnabled(self: *Self, address: u64, enabled: bool) void {
        self.mutex.lock();
        defer self.mutex.unlock();
        
        if (self.breakpoints.getPtr(address)) |bp| {
            bp.enabled = enabled;
        }
    }
    
    /// Set breakpoint condition
    pub fn setBreakpointCondition(self: *Self, address: u64, condition: BreakpointCondition) void {
        self.mutex.lock();
        defer self.mutex.unlock();
        
        if (self.breakpoints.getPtr(address)) |bp| {
            bp.condition = condition;
        }
    }
    
    /// Check if address has a breakpoint that should trigger
    pub fn checkBreakpoint(self: *Self, address: u64, context: *const ExecutionContext) bool {
        if (!self.isEnabled()) return false;
        
        self.mutex.lock();
        defer self.mutex.unlock();
        
        if (self.breakpoints.getPtr(address)) |bp| {
            if (bp.shouldTrigger(context)) {
                bp.recordHit();
                return true;
            }
        }
        
        return false;
    }
    
    /// Add a memory watchpoint
    pub fn addWatchpoint(
        self: *Self,
        address: u64,
        size: u64,
        watchpoint_type: BreakpointType,
    ) !u64 {
        self.mutex.lock();
        defer self.mutex.unlock();
        
        const id = self.next_watchpoint_id;
        self.next_watchpoint_id += 1;
        
        const wp = Watchpoint.init(id, address, size, watchpoint_type);
        try self.watchpoints.append(wp);
        
        return id;
    }
    
    /// Remove a watchpoint by ID
    pub fn removeWatchpoint(self: *Self, id: u64) bool {
        self.mutex.lock();
        defer self.mutex.unlock();
        
        for (self.watchpoints.items, 0..) |wp, i| {
            if (wp.id == id) {
                _ = self.watchpoints.orderedRemove(i);
                return true;
            }
        }
        
        return false;
    }
    
    /// Check if memory access triggers a watchpoint
    pub fn checkWatchpoint(self: *Self, address: u64, is_write: bool) bool {
        if (!self.isEnabled()) return false;
        
        self.mutex.lock();
        defer self.mutex.unlock();
        
        for (self.watchpoints.items) |*wp| {
            if (!wp.enabled) continue;
            if (!wp.containsAddress(address)) continue;
            
            const triggers = switch (wp.watchpoint_type) {
                .read => !is_write,
                .write => is_write,
                .access => true,
                else => false,
            };
            
            if (triggers) {
                wp.recordHit();
                return true;
            }
        }
        
        return false;
    }
    
    /// Enable single-step mode
    pub fn enableSingleStep(self: *Self) void {
        self.single_step.store(true, .release);
    }
    
    /// Disable single-step mode
    pub fn disableSingleStep(self: *Self) void {
        self.single_step.store(false, .release);
    }
    
    /// Check if in single-step mode
    pub fn isSingleStep(self: *const Self) bool {
        return self.single_step.load(.acquire);
    }
    
    /// Clear all breakpoints and watchpoints
    pub fn clearAll(self: *Self) void {
        self.mutex.lock();
        defer self.mutex.unlock();
        
        self.breakpoints.clearRetainingCapacity();
        self.watchpoints.clearRetainingCapacity();
    }
};

test "CpuDebugger creation" {
    const allocator = std.testing.allocator;
    
    const debugger = try CpuDebugger.init(allocator);
    defer debugger.deinit();
    
    try std.testing.expect(!debugger.isEnabled());
}

test "CpuDebugger breakpoints" {
    const allocator = std.testing.allocator;
    const ExceptionCallbacks = @import("execution_context.zig").ExceptionCallbacks;
    
    const debugger = try CpuDebugger.init(allocator);
    defer debugger.deinit();
    
    debugger.enable();
    
    const bp_id = try debugger.addBreakpoint(0x80000000);
    try std.testing.expect(bp_id > 0);
    
    const callbacks = ExceptionCallbacks{};
    const context = try ExecutionContext.init(allocator, callbacks);
    defer context.deinit();
    
    const triggered = debugger.checkBreakpoint(0x80000000, context);
    try std.testing.expect(triggered);
    
    const removed = debugger.removeBreakpoint(0x80000000);
    try std.testing.expect(removed);
}

test "CpuDebugger watchpoints" {
    const allocator = std.testing.allocator;
    
    const debugger = try CpuDebugger.init(allocator);
    defer debugger.deinit();
    
    debugger.enable();
    
    const wp_id = try debugger.addWatchpoint(0x1000, 0x100, .write);
    try std.testing.expect(wp_id > 0);
    
    // Write should trigger
    const triggered_write = debugger.checkWatchpoint(0x1050, true);
    try std.testing.expect(triggered_write);
    
    // Read should not trigger (write watchpoint)
    const triggered_read = debugger.checkWatchpoint(0x1050, false);
    try std.testing.expect(!triggered_read);
}
