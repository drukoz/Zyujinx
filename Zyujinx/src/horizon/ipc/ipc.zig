// IPC (Inter-Process Communication) module
// Horizon IPC system using comptime-based registration

pub const hipc = @import("hipc.zig");

pub const CommandContext = hipc.CommandContext;
pub const IpcCommand = hipc.IpcCommand;
pub const IpcCommandDispatcher = hipc.IpcCommandDispatcher;
pub const BufferType = hipc.BufferType;
pub const CommandType = hipc.CommandType;
pub const CmifInHeader = hipc.CmifInHeader;
pub const CmifOutHeader = hipc.CmifOutHeader;

test {
    _ = hipc;
}
