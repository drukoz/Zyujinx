//! Horizon OS services module
//! Contains IPC system and additional OS service implementations
//! Uses comptime-based service registration instead of C# generators

const std = @import("std");

pub const common = @import("common/common.zig");
pub const ipc = @import("ipc/ipc.zig");
pub const service_table = @import("service_table.zig");
pub const handle_table = @import("handle_table.zig");

// Re-export commonly used types
pub const Result = common.Result;
pub const KernelResult = common.KernelResult;
pub const SfResult = common.SfResult;
pub const ServiceTable = service_table.ServiceTable;
pub const ServiceEntry = service_table.ServiceEntry;
pub const IService = service_table.IService;
pub const Service = service_table.Service;
pub const DefaultServices = service_table.DefaultServices;
pub const HandleTable = handle_table.HandleTable;
pub const Handle = handle_table.Handle;
pub const CommandContext = ipc.CommandContext;
pub const IpcCommand = ipc.IpcCommand;
pub const IpcCommandDispatcher = ipc.IpcCommandDispatcher;

test {
    _ = common;
    _ = ipc;
    _ = service_table;
    _ = handle_table;
}
