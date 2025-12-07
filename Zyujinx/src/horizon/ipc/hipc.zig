// HIPC (Horizon IPC) protocol implementation
// Replacement for C# HIPC generators using Zig comptime

const std = @import("std");
const Result = @import("../common/common.zig").Result;
const SfResult = @import("../common/common.zig").SfResult;

/// IPC buffer descriptor types
pub const BufferType = enum(u8) {
    normal = 0,
    type1 = 1,
    invalid = 2,
    type3 = 3,
};

/// IPC command type
pub const CommandType = enum(u16) {
    invalid = 0,
    legacy_request = 1,
    close = 2,
    legacy_control = 3,
    request = 4,
    control = 5,
    request_with_context = 6,
    control_with_context = 7,
};

/// CMIF (Command Interface) message header
pub const CmifInHeader = packed struct {
    magic: u32,
    version: u32,
    command_id: u32,
    token: u32,
};

/// CMIF out header
pub const CmifOutHeader = packed struct {
    magic: u32,
    version: u32,
    result: Result,
    token: u32,
};

/// HIPC special header
pub const HipcSpecialHeader = packed struct {
    has_pid: bool,
    copy_handle_count: u4,
    move_handle_count: u4,
    _padding: u23 = 0,
};

/// HIPC message header
pub const HipcMessageHeader = packed struct {
    type_: CommandType,
    num_x_descriptors: u4,
    num_a_descriptors: u4,
    num_b_descriptors: u4,
    num_w_descriptors: u4,
    raw_data_size: u10,
    receive_list_flags: u4,
    _padding: u1 = 0,
    has_special_header: bool,
};

/// Buffer descriptor
pub const BufferDescriptor = packed struct {
    size_low: u32,
    address_low: u32,
    flags: u32,

    pub fn getSize(self: BufferDescriptor) u64 {
        const size_high = (self.flags >> 24) & 0xF;
        return (@as(u64, size_high) << 32) | self.size_low;
    }

    pub fn getAddress(self: BufferDescriptor) u64 {
        const addr_high = (self.flags >> 2) & 0x7;
        const addr_mid = (self.flags >> 12) & 0xF;
        return (@as(u64, addr_high) << 36) | (@as(u64, addr_mid) << 32) | self.address_low;
    }

    pub fn getType(self: BufferDescriptor) BufferType {
        return @enumFromInt(@as(u8, @intCast(self.flags & 0x3)));
    }
};

/// IPC command context
pub const CommandContext = struct {
    request: []const u8,
    response: []u8,
    in_message_size: usize,
    out_message_size: usize,

    pub fn init(request: []const u8, response: []u8) CommandContext {
        return .{
            .request = request,
            .response = response,
            .in_message_size = request.len,
            .out_message_size = response.len,
        };
    }
};

/// Comptime IPC command registration
pub fn IpcCommand(comptime command_id: u32, comptime Func: type) type {
    return struct {
        pub const id = command_id;
        pub const func = Func;
    };
}

/// Generate IPC command dispatcher using comptime
pub fn IpcCommandDispatcher(comptime commands: anytype) type {
    const commands_info = @typeInfo(@TypeOf(commands)).@"struct";

    return struct {
        /// Dispatch IPC command based on command ID
        pub fn dispatch(command_id: u32, context: *CommandContext) Result {
            inline for (commands_info.fields) |field| {
                const cmd = @field(commands, field.name);
                if (cmd.id == command_id) {
                    return cmd.func(context);
                }
            }
            return SfResult.NotSupported;
        }

        /// Get command table at comptime
        pub fn getCommandTable() []const u32 {
            comptime {
                var table: [commands_info.fields.len]u32 = undefined;
                for (commands_info.fields, 0..) |field, i| {
                    const cmd = @field(commands, field.name);
                    table[i] = cmd.id;
                }
                return &table;
            }
        }
    };
}

/// Parse CMIF in header from buffer
pub fn parseCmifInHeader(buffer: []const u8) !CmifInHeader {
    if (buffer.len < @sizeOf(CmifInHeader)) {
        return error.InvalidHeaderSize;
    }
    return std.mem.bytesAsValue(CmifInHeader, buffer[0..@sizeOf(CmifInHeader)]).*;
}

/// Write CMIF out header to buffer
pub fn writeCmifOutHeader(buffer: []u8, header: CmifOutHeader) !void {
    if (buffer.len < @sizeOf(CmifOutHeader)) {
        return error.BufferTooSmall;
    }
    @memcpy(buffer[0..@sizeOf(CmifOutHeader)], std.mem.asBytes(&header));
}

/// Serialize argument to buffer
pub fn serializeArg(comptime T: type, buffer: []u8, offset: usize, value: T) !void {
    if (offset + @sizeOf(T) > buffer.len) {
        return error.BufferTooSmall;
    }
    @memcpy(buffer[offset..][0..@sizeOf(T)], std.mem.asBytes(&value));
}

/// Deserialize argument from buffer
pub fn deserializeArg(comptime T: type, buffer: []const u8, offset: usize) !T {
    if (offset + @sizeOf(T) > buffer.len) {
        return error.BufferTooSmall;
    }
    return std.mem.bytesAsValue(T, buffer[offset..][0..@sizeOf(T)]).*;
}

test "CMIF header parsing" {
    const header = CmifInHeader{
        .magic = 0x49434653, // "SFCI"
        .version = 1,
        .command_id = 42,
        .token = 0,
    };

    var buffer: [@sizeOf(CmifInHeader)]u8 = undefined;
    @memcpy(&buffer, std.mem.asBytes(&header));

    const parsed = try parseCmifInHeader(&buffer);
    try std.testing.expectEqual(header.magic, parsed.magic);
    try std.testing.expectEqual(header.command_id, parsed.command_id);
}

test "IPC command dispatcher" {
    const TestCmd1 = struct {
        fn handler(_: *CommandContext) Result {
            return Result.Success;
        }
    };

    const TestCmd2 = struct {
        fn handler(_: *CommandContext) Result {
            return Result.Success;
        }
    };

    const commands = .{
        IpcCommand(1, TestCmd1.handler){},
        IpcCommand(2, TestCmd2.handler){},
    };

    const Dispatcher = IpcCommandDispatcher(commands);

    var request: [64]u8 = [_]u8{0} ** 64;
    var response: [64]u8 = [_]u8{0} ** 64;
    var ctx = CommandContext.init(&request, &response);

    const result1 = Dispatcher.dispatch(1, &ctx);
    try std.testing.expect(result1.isSuccess());

    const result_unknown = Dispatcher.dispatch(99, &ctx);
    try std.testing.expect(result_unknown.isFailure());
}
