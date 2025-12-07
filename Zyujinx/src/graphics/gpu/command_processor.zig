// GPU Command Buffer Processor
// Parses pushbuffers and executes Maxwell GPU commands
// Tier 2 Component - Core of GPU emulation

const std = @import("std");
const Allocator = std.mem.Allocator;

/// GPU command method call
pub const MethodCall = struct {
    method: u32, // Register offset / 4
    argument: u32, // Value to write
    subchannel: u3, // 0-7
    is_last: bool, // Last in batch
};

/// Pushbuffer entry (GPFIFO entry)
pub const PushBufferEntry = packed struct(u64) {
    /// GPU virtual address (40-bit)
    address: u40,

    /// Reserved bits
    _reserved1: u2,

    /// Size in words minus 1
    size: u21,

    /// Sync - wait for completion
    sync: u1,

    pub fn getAddress(self: PushBufferEntry) u64 {
        return @as(u64, self.address) << 2; // Address is in 32-bit words
    }

    pub fn getSizeBytes(self: PushBufferEntry) u32 {
        return (@as(u32, self.size) + 1) * 4;
    }
};

/// Command packet types
pub const CommandType = enum(u2) {
    IncMethod = 0, // Increment method register after each arg
    NonIncMethod = 1, // Keep method register the same
    OneInc = 2, // Increment once then keep the same
    ImmdData = 3, // Inline immediate data
};

/// Packed GPU command word
pub const Command = packed struct(u32) {
    method_or_data: u13,
    subchannel: u3,
    argument_count_or_data: u13,
    command_type: u2,
    _reserved: u1,

    pub fn getMethod(self: Command) u32 {
        return @as(u32, self.method_or_data);
    }

    pub fn getSubchannel(self: Command) u3 {
        return self.subchannel;
    }

    pub fn getArgumentCount(self: Command) u32 {
        return @as(u32, self.argument_count_or_data);
    }

    pub fn getImmediate(self: Command) u32 {
        return (@as(u32, self.argument_count_or_data) << 13) | @as(u32, self.method_or_data);
    }

    pub fn getType(self: Command) CommandType {
        return @enumFromInt(self.command_type);
    }
};

/// Command buffer processor state
pub const CommandProcessor = struct {
    const Self = @This();

    allocator: Allocator,

    // Method dispatch table: subchannel -> engine
    subchannels: [8]?*IEngine = [_]?*IEngine{null} ** 8,

    // Statistics
    commands_processed: u64 = 0,
    methods_called: u64 = 0,
    pushbuffers_processed: u64 = 0,

    /// Engine interface
    pub const IEngine = struct {
        ptr: *anyopaque,
        vtable: *const VTable,

        pub const VTable = struct {
            call_method: *const fn (ptr: *anyopaque, method: u32, argument: u32, is_last: bool) anyerror!void,
            get_class_id: *const fn (ptr: *anyopaque) u16,
        };

        pub fn callMethod(self: IEngine, method: u32, argument: u32, is_last: bool) !void {
            return self.vtable.call_method(self.ptr, method, argument, is_last);
        }

        pub fn getClassId(self: IEngine) u16 {
            return self.vtable.get_class_id(self.ptr);
        }
    };

    pub fn init(allocator: Allocator) Self {
        return .{
            .allocator = allocator,
        };
    }

    pub fn deinit(self: *Self) void {
        // Nothing to cleanup - embedded in parent struct
        _ = self;
    }

    /// Bind an engine to a subchannel
    pub fn bindEngine(self: *Self, subchannel: u3, engine: *IEngine) void {
        self.subchannels[subchannel] = engine;
    }

    /// Process a pushbuffer from guest memory
    pub fn processPushBuffer(
        self: *Self,
        entry: PushBufferEntry,
        read_memory_fn: *const fn (address: u64, size: usize) anyerror![]const u8,
    ) !void {
        self.pushbuffers_processed += 1;

        const address = entry.getAddress();
        const size = entry.getSizeBytes();

        // Read pushbuffer from GPU memory
        const data = try read_memory_fn(address, size);
        defer self.allocator.free(@constCast(data));

        // Parse commands
        var offset: usize = 0;
        while (offset + 4 <= data.len) {
            const command_word = std.mem.readInt(u32, data[offset..][0..4], .little);
            const command: Command = @bitCast(command_word);

            offset += 4;
            self.commands_processed += 1;

            try self.processCommand(command, data, &offset);
        }

        // Sync if requested
        if (entry.sync != 0) {
            // TODO: Insert fence/sync point
        }
    }

    /// Process a single command
    fn processCommand(self: *Self, command: Command, data: []const u8, offset: *usize) !void {
        const subchannel = command.getSubchannel();
        const engine = self.subchannels[subchannel] orelse return error.UnboundSubchannel;

        switch (command.getType()) {
            .ImmdData => {
                // Inline immediate data
                const method = command.getMethod();
                const value = command.getImmediate();

                try engine.callMethod(method, value, true);
                self.methods_called += 1;
            },

            .IncMethod => {
                // Incrementing method calls
                var method = command.getMethod();
                const count = command.getArgumentCount();

                var i: u32 = 0;
                while (i < count) : (i += 1) {
                    if (offset.* + 4 > data.len) return error.TruncatedCommand;

                    const argument = std.mem.readInt(u32, data[offset.*..][0..4], .little);
                    offset.* += 4;

                    const is_last = (i == count - 1);
                    try engine.callMethod(method, argument, is_last);

                    method += 1; // Increment for next call
                    self.methods_called += 1;
                }
            },

            .NonIncMethod => {
                // Non-incrementing method calls
                const method = command.getMethod();
                const count = command.getArgumentCount();

                var i: u32 = 0;
                while (i < count) : (i += 1) {
                    if (offset.* + 4 > data.len) return error.TruncatedCommand;

                    const argument = std.mem.readInt(u32, data[offset.*..][0..4], .little);
                    offset.* += 4;

                    const is_last = (i == count - 1);
                    try engine.callMethod(method, argument, is_last);
                    self.methods_called += 1;
                }
            },

            .OneInc => {
                // Increment once then non-incrementing
                var method = command.getMethod();
                const count = command.getArgumentCount();

                var i: u32 = 0;
                while (i < count) : (i += 1) {
                    if (offset.* + 4 > data.len) return error.TruncatedCommand;

                    const argument = std.mem.readInt(u32, data[offset.*..][0..4], .little);
                    offset.* += 4;

                    const is_last = (i == count - 1);
                    try engine.callMethod(method, argument, is_last);

                    if (i == 0) method += 1; // Increment only once
                    self.methods_called += 1;
                }
            },
        }
    }

    /// Submit a batch of method calls (alternative API)
    pub fn submitMethods(self: *Self, methods: []const MethodCall) !void {
        for (methods) |call| {
            const engine = self.subchannels[call.subchannel] orelse return error.UnboundSubchannel;
            try engine.callMethod(call.method, call.argument, call.is_last);
            self.methods_called += 1;
        }
    }

    /// Get statistics
    pub fn getStats(self: *const Self) struct {
        commands_processed: u64,
        methods_called: u64,
        pushbuffers_processed: u64,
    } {
        return .{
            .commands_processed = self.commands_processed,
            .methods_called = self.methods_called,
            .pushbuffers_processed = self.pushbuffers_processed,
        };
    }

    /// Reset statistics
    pub fn resetStats(self: *Self) void {
        self.commands_processed = 0;
        self.methods_called = 0;
        self.pushbuffers_processed = 0;
    }
};

// Tests
const testing = std.testing;

test "CommandProcessor: parse immediate data command" {
    var cmd: Command = undefined;

    // Immediate data: method 0x100, data 0x1234
    const cmd_word: u32 = 0x100 | (0x1234 << 13) | (@as(u32, 3) << 29); // Type = ImmdData
    cmd = @bitCast(cmd_word);

    try testing.expectEqual(CommandType.ImmdData, cmd.getType());
    try testing.expectEqual(@as(u32, 0x100), cmd.getMethod());
}

test "CommandProcessor: parse inc method command" {
    var cmd: Command = undefined;

    // Inc method: method 0x200, count 4
    const cmd_word: u32 = 0x200 | (4 << 13) | (@as(u32, 0) << 29); // Type = IncMethod
    cmd = @bitCast(cmd_word);

    try testing.expectEqual(CommandType.IncMethod, cmd.getType());
    try testing.expectEqual(@as(u32, 0x200), cmd.getMethod());
    try testing.expectEqual(@as(u32, 4), cmd.getArgumentCount());
}

test "CommandProcessor: engine binding and dispatch" {
    const allocator = testing.allocator;

    var processor = try CommandProcessor.init(allocator);
    defer processor.deinit();

    // Mock engine
    const MockEngine = struct {
        calls_received: u32 = 0,

        fn callMethod(ptr: *anyopaque, method: u32, argument: u32, is_last: bool) !void {
            _ = method;
            _ = argument;
            _ = is_last;
            const self: *@This() = @ptrCast(@alignCast(ptr));
            self.calls_received += 1;
        }

        fn getClassId(_: *anyopaque) u16 {
            return 0xB197; // Maxwell 3D
        }
    };

    var mock_engine = MockEngine{};
    const engine = CommandProcessor.IEngine{
        .ptr = &mock_engine,
        .vtable = &.{
            .call_method = MockEngine.callMethod,
            .get_class_id = MockEngine.getClassId,
        },
    };

    processor.bindEngine(0, @constCast(&engine));

    // Submit methods
    const methods = [_]MethodCall{
        .{ .method = 0x100, .argument = 0x1234, .subchannel = 0, .is_last = false },
        .{ .method = 0x101, .argument = 0x5678, .subchannel = 0, .is_last = true },
    };

    try processor.submitMethods(&methods);

    try testing.expectEqual(@as(u32, 2), mock_engine.calls_received);
    try testing.expectEqual(@as(u64, 2), processor.methods_called);
}

test "CommandProcessor: pushbuffer entry parsing" {
    const entry_data: u64 = (0x80000000 >> 2) | (@as(u64, 15) << 42) | (@as(u64, 1) << 63);
    const entry: PushBufferEntry = @bitCast(entry_data);

    try testing.expectEqual(@as(u64, 0x80000000), entry.getAddress());
    try testing.expectEqual(@as(u32, 64), entry.getSizeBytes()); // (15+1) * 4
    try testing.expectEqual(@as(u1, 1), entry.sync);
}
