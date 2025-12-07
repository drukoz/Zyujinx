// Supervisor Call (SVC) IPC operations for Nintendo Switch emulation
// Ported from Ryujinx.HLE.HOS.Kernel.SupervisorCall and Ipc

const std = @import("std");
const memory = @import("memory.zig");
const kernel = @import("../kernel/kernel.zig");
const kernel_ipc = @import("../kernel/ipc.zig");
const current = kernel.current;
const sync = @import("../kernel/synchronization.zig");

pub const Result = memory.Result;

/// IPC buffer descriptor types
pub const BufferType = enum(u8) {
    normal = 0,
    non_secure = 1,
    invalid = 2,
    non_device = 3,
};

/// IPC buffer flags
pub const BufferFlags = packed struct {
    map_alias: bool = false,
    map_transfer_allow_non_secure: bool = false,
    map_transfer_allow_non_device: bool = false,
    reserved: u29 = 0,
};

/// IPC handle descriptor mode
pub const HandleMode = enum(u2) {
    copy = 0,
    move = 1,
};

/// IPC message type
pub const MessageType = enum(u16) {
    invalid = 0,
    legacy_request = 1,
    close = 2,
    legacy_control = 3,
    request = 4,
    control = 5,
    request_with_context = 6,
    control_with_context = 7,
};

/// IPC session handle
pub const SessionHandle = u32;

/// IPC buffer descriptor
pub const BufferDescriptor = struct {
    address: u64,
    size: u64,
    flags: BufferFlags,
};

/// IPC message header
pub const MessageHeader = packed struct {
    message_type: MessageType,
    num_x_descriptors: u4,
    num_a_descriptors: u4,
    num_b_descriptors: u4,
    num_w_descriptors: u4,
    raw_data_size: u10,
    c_descriptor_flags: u4,
    reserved: u6,
    has_special_header: bool,
};

/// IPC special header (for handles)
pub const SpecialHeader = packed struct {
    has_process_id: bool,
    copy_handle_count: u4,
    move_handle_count: u4,
    reserved: u23,
};

/// SVC: ConnectToNamedPort
/// Connects to a named service port
pub fn svcConnectToNamedPort(out_handle: *SessionHandle, name: [*:0]const u8) Result {
    // Validate name length (max 11 characters)
    const name_len = std.mem.len(name);
    if (name_len > 11) {
        return .out_of_range;
    }

    // Convert C string to slice
    const name_slice = name[0..name_len];

    // Find named port in kernel registry
    const client_port = kernel_ipc.findNamedPort(name_slice) orelse {
        return .not_found;
    };

    // Get current process
    const process = current.getCurrentProcess() orelse {
        return .invalid_state;
    };

    // Reserve handle in process handle table
    const handle = process.handle_table.reserveHandle() catch {
        return .out_of_handles;
    };

    // Connect to client port and create session
    const client_session = client_port.connect(process.pid) catch |err| {
        process.handle_table.cancelHandleReservation(handle);
        return switch (err) {
            error.SessionCountExceeded => .out_of_sessions,
            else => .invalid_state,
        };
    };

    // Set reserved handle to client session
    process.handle_table.setReservedHandleObj(handle, client_session);
    out_handle.* = @intCast(handle);

    return .success;
}

/// SVC: SendSyncRequest
/// Sends a synchronous IPC request
pub fn svcSendSyncRequest(session_handle: SessionHandle) Result {
    if (session_handle == 0) {
        return .invalid_handle;
    }

    // Get current process
    const process = current.getCurrentProcess() orelse {
        return .invalid_state;
    };

    // Get KClientSession from handle table
    const session = process.handle_table.getObject(kernel_ipc.ClientSession, @intCast(session_handle)) orelse {
        return .invalid_handle;
    };

    // Send synchronous IPC request (no custom buffer)
    session.sendSyncRequest(0, 0) catch |err| {
        return switch (err) {
            error.PortRemoteClosed => .port_closed,
            error.NotImplemented => .not_implemented,
            else => .invalid_state,
        };
    };

    return .success;
}

/// SVC: SendSyncRequestWithUserBuffer
/// Sends a synchronous IPC request with a user-provided buffer
pub fn svcSendSyncRequestWithUserBuffer(
    buffer_address: u64,
    buffer_size: u64,
    session_handle: SessionHandle,
) Result {
    // Validate buffer alignment
    if (!std.mem.isAligned(buffer_address, 0x1000)) {
        return .invalid_address;
    }

    // Validate buffer size
    if (buffer_size == 0 or !std.mem.isAligned(buffer_size, 0x1000)) {
        return .invalid_size;
    }

    // Validate buffer doesn't overflow
    if (buffer_address +% buffer_size <= buffer_address) {
        return .invalid_memory_state;
    }

    if (session_handle == 0) {
        return .invalid_handle;
    }

    // Get current process
    const process = current.getCurrentProcess() orelse {
        return .invalid_state;
    };

    // Borrow IPC buffer from process memory manager
    process.borrowIpcBuffer(buffer_address, buffer_size) catch |err| {
        return switch (err) {
            error.InvalidAlignment => .invalid_address,
            error.Overflow => .invalid_memory_state,
            error.BufferAlreadyBorrowed => .busy,
            error.InvalidMemoryState => .invalid_memory_state,
            else => .invalid_state,
        };
    };
    defer process.unborrowIpcBuffer(buffer_address, buffer_size);

    // Get KClientSession from handle table
    const session = process.handle_table.getObject(kernel_ipc.ClientSession, @intCast(session_handle)) orelse {
        return .invalid_handle;
    };

    // Send synchronous IPC request with user buffer
    session.sendSyncRequest(buffer_address, buffer_size) catch |err| {
        return switch (err) {
            error.PortRemoteClosed => .port_closed,
            error.NotImplemented => .not_implemented,
            else => .invalid_state,
        };
    };

    return .success;
}

/// SVC: SendAsyncRequestWithUserBuffer
/// Sends an asynchronous IPC request with a user-provided buffer
pub fn svcSendAsyncRequestWithUserBuffer(
    out_event_handle: *u32,
    buffer_address: u64,
    buffer_size: u64,
    session_handle: SessionHandle,
) Result {
    // Validate buffer alignment
    if (!std.mem.isAligned(buffer_address, 0x1000)) {
        return .invalid_address;
    }

    // Validate buffer size
    if (buffer_size == 0 or !std.mem.isAligned(buffer_size, 0x1000)) {
        return .invalid_size;
    }

    // Validate buffer doesn't overflow
    if (buffer_address +% buffer_size <= buffer_address) {
        return .invalid_memory_state;
    }

    if (session_handle == 0) {
        return .invalid_handle;
    }

    // Get current process
    const process = current.getCurrentProcess() orelse {
        return .invalid_state;
    };

    // Borrow IPC buffer from process memory manager
    process.borrowIpcBuffer(buffer_address, buffer_size) catch |err| {
        return switch (err) {
            error.InvalidAlignment => .invalid_address,
            error.Overflow => .invalid_memory_state,
            error.BufferAlreadyBorrowed => .busy,
            error.InvalidMemoryState => .invalid_memory_state,
            else => .invalid_state,
        };
    };
    errdefer process.unborrowIpcBuffer(buffer_address, buffer_size);

    // Check resource limit for Event reservation
    if (process.resource_limit) |resource_limit| {
        if (!resource_limit.reserve(.event, 1)) {
            return .resource_limit_exceeded;
        }
    }
    errdefer {
        if (process.resource_limit) |resource_limit| {
            resource_limit.release(.event, 1);
        }
    }

    // Get KClientSession from handle table
    const session = process.handle_table.getObject(kernel_ipc.ClientSession, @intCast(session_handle)) orelse {
        return .invalid_handle;
    };

    // Create KEvent for async completion
    var done_event = sync.Event.init(process.allocator) catch {
        return .out_of_memory;
    };
    errdefer done_event.deinit();

    const event_handle = process.handle_table.generateHandle(done_event.readable) catch |err| {
        done_event.deinit();
        return switch (err) {
            error.OutOfMemory => .out_of_handles,
            else => .out_of_handles,
        };
    };

    // Send asynchronous IPC request with user buffer
    var event_obj: u32 = 0;
    session.sendAsyncRequest(&event_obj, buffer_address, buffer_size) catch |err| {
        _ = process.handle_table.closeHandle(event_handle);
        done_event.deinit();
        return switch (err) {
            error.PortRemoteClosed => .port_closed,
            error.NotImplemented => .not_implemented,
            else => .invalid_state,
        };
    };

    // Unborrow IPC buffer now that async operation is started
    process.unborrowIpcBuffer(buffer_address, buffer_size);

    out_event_handle.* = @intCast(event_handle);
    return .success;
}

/// SVC: CreateSession
/// Creates a client/server session pair
pub fn svcCreateSession(
    out_server_handle: *SessionHandle,
    out_client_handle: *SessionHandle,
    is_light: bool,
    name: u64,
) Result {
    _ = name; // Name parameter not used in kernel implementation

    // Get current process
    const process = current.getCurrentProcess() orelse {
        return .invalid_state;
    };

    // Check resource limit for Session reservation
    if (process.resource_limit) |resource_limit| {
        if (!resource_limit.reserve(.session, 1)) {
            return .resource_limit_exceeded;
        }
    }
    errdefer {
        if (process.resource_limit) |resource_limit| {
            resource_limit.release(.session, 1);
        }
    }

    // Create session (light or regular)
    const session = kernel_ipc.Session.init(process.allocator, is_light, process.pid) catch {
        return .out_of_memory;
    };

    // Generate handle for server session
    const server_handle = process.handle_table.generateHandle(&session.server_session) catch {
        session.deinit();
        return .out_of_handles;
    };

    // Generate handle for client session
    const client_handle = process.handle_table.generateHandle(&session.client_session) catch {
        _ = process.handle_table.closeHandle(server_handle);
        session.deinit();
        return .out_of_handles;
    };

    out_server_handle.* = @intCast(server_handle);
    out_client_handle.* = @intCast(client_handle);

    return .success;
}

/// SVC: AcceptSession
/// Accepts an incoming session connection
pub fn svcAcceptSession(out_session_handle: *SessionHandle, port_handle: u32) Result {
    if (port_handle == 0) {
        return .invalid_handle;
    }

    // Get current process
    const process = current.getCurrentProcess() orelse {
        return .invalid_state;
    };

    // Get KServerPort from handle table
    const server_port = process.handle_table.getObject(kernel_ipc.ServerPort, @intCast(port_handle)) orelse {
        return .invalid_handle;
    };

    // Reserve handle in process handle table
    const handle = process.handle_table.reserveHandle() catch {
        return .out_of_handles;
    };

    // Accept incoming connection
    const session = server_port.acceptIncomingConnection();

    if (session) |server_session| {
        // Set reserved handle to session object
        process.handle_table.setReservedHandleObj(handle, server_session);
        out_session_handle.* = @intCast(handle);
        return .success;
    } else {
        // No session available, cancel reservation
        process.handle_table.cancelHandleReservation(handle);
        return .not_found;
    }
}

/// SVC: ReplyAndReceive
/// Replies to an IPC request and waits for the next one
pub fn svcReplyAndReceive(
    out_index: *i32,
    handles: []const u32,
    reply_target: u32,
    timeout: i64,
) Result {
    // Validate handle count
    if (handles.len == 0 or handles.len > 64) {
        return .invalid_size;
    }

    // Get current process
    const process = current.getCurrentProcess() orelse {
        return .invalid_state;
    };

    // Validate all handles exist
    for (handles) |handle| {
        const obj = process.handle_table.getObject(kernel_ipc.ServerSession, @intCast(handle));
        if (obj == null) {
            return .invalid_handle;
        }
    }

    // Handle reply if reply_target is specified
    if (reply_target != 0) {
        const reply_session = process.handle_table.getObject(kernel_ipc.ServerSession, @intCast(reply_target)) orelse {
            return .invalid_handle;
        };

        reply_session.reply(0, 0) catch |err| {
            return switch (err) {
                error.InvalidState => .invalid_state,
                else => .invalid_state,
            };
        };
    }

    // Synchronization wait loop with timeout
    // Wait for any handle to have an available request
    // This implements a WaitSynchronization-like mechanism for server sessions

    const start_time = std.time.nanoTimestamp();
    const timeout_ns = if (timeout < 0) std.math.maxInt(i64) else timeout;
    const sleep_interval_ns: u64 = 10_000; // 10 microseconds between checks

    // Wait loop: check all sessions for available requests
    while (true) {
        // First pass: try to receive from any session that has a pending request
        for (handles, 0..) |handle, i| {
            const session = process.handle_table.getObject(kernel_ipc.ServerSession, @intCast(handle)) orelse continue;

            // Attempt to receive from this session
            session.receive(0, 0) catch |err| {
                if (err == error.NotFound) continue; // No request available, try next session
                return switch (err) {
                    error.PortRemoteClosed => .port_closed,
                    else => .invalid_state,
                };
            };

            // Successfully received a request
            out_index.* = @intCast(i);
            return .success;
        }

        // Check timeout before sleeping
        if (timeout >= 0) {
            const elapsed = std.time.nanoTimestamp() - start_time;
            if (elapsed >= timeout_ns) {
                out_index.* = -1;
                return .timed_out;
            }
            // Calculate remaining time and sleep for shorter interval if needed
            const remaining = timeout_ns - elapsed;
            if (remaining < sleep_interval_ns) {
                std.time.sleep(@intCast(remaining));
                // Final check after sleep
                for (handles, 0..) |handle, i| {
                    const session = process.handle_table.getObject(kernel_ipc.ServerSession, @intCast(handle)) orelse continue;
                    session.receive(0, 0) catch |err| {
                        if (err == error.NotFound) continue;
                        return switch (err) {
                            error.PortRemoteClosed => .port_closed,
                            else => .invalid_state,
                        };
                    };
                    out_index.* = @intCast(i);
                    return .success;
                }
                out_index.* = -1;
                return .timed_out;
            }
        }

        // Sleep briefly to reduce CPU usage while waiting
        // In a full kernel implementation, this would use proper thread scheduling
        // with the thread added to wait queues on each session's request availability event
        std.time.sleep(sleep_interval_ns);
    }
}

/// SVC: ReplyAndReceiveWithUserBuffer
/// Replies to an IPC request and waits for the next one with a user buffer
pub fn svcReplyAndReceiveWithUserBuffer(
    out_index: *i32,
    buffer_address: u64,
    buffer_size: u64,
    handles: []const u32,
    reply_target: u32,
    timeout: i64,
) Result {
    // Validate buffer alignment
    if (!std.mem.isAligned(buffer_address, 0x1000)) {
        return .invalid_address;
    }

    // Validate buffer size
    if (buffer_size == 0 or !std.mem.isAligned(buffer_size, 0x1000)) {
        return .invalid_size;
    }

    // Validate handle count
    if (handles.len == 0 or handles.len > 64) {
        return .invalid_size;
    }

    // Get current process
    const process = current.getCurrentProcess() orelse {
        return .invalid_state;
    };

    // Borrow IPC buffer from process memory manager
    process.borrowIpcBuffer(buffer_address, buffer_size) catch |err| {
        return switch (err) {
            error.InvalidAlignment => .invalid_address,
            error.Overflow => .invalid_memory_state,
            error.BufferAlreadyBorrowed => .busy,
            error.InvalidMemoryState => .invalid_memory_state,
            else => .invalid_state,
        };
    };
    defer process.unborrowIpcBuffer(buffer_address, buffer_size);

    // Validate all handles exist
    for (handles) |handle| {
        const obj = process.handle_table.getObject(kernel_ipc.ServerSession, @intCast(handle));
        if (obj == null) {
            return .invalid_handle;
        }
    }

    // Handle reply if reply_target is specified
    if (reply_target != 0) {
        const reply_session = process.handle_table.getObject(kernel_ipc.ServerSession, @intCast(reply_target)) orelse {
            return .invalid_handle;
        };

        reply_session.reply(buffer_address, buffer_size) catch |err| {
            return switch (err) {
                error.InvalidState => .invalid_state,
                else => .invalid_state,
            };
        };
    }

    // Synchronization wait loop with timeout and user buffer
    // Wait for any handle to have an available request, using the provided user buffer
    // This implements a WaitSynchronization-like mechanism for server sessions

    const start_time = std.time.nanoTimestamp();
    const timeout_ns = if (timeout < 0) std.math.maxInt(i64) else timeout;
    const sleep_interval_ns: u64 = 10_000; // 10 microseconds between checks

    // Wait loop: check all sessions for available requests
    while (true) {
        // First pass: try to receive from any session that has a pending request
        for (handles, 0..) |handle, i| {
            const session = process.handle_table.getObject(kernel_ipc.ServerSession, @intCast(handle)) orelse continue;

            // Attempt to receive from this session using the user buffer
            session.receive(buffer_address, buffer_size) catch |err| {
                if (err == error.NotFound) continue; // No request available, try next session
                return switch (err) {
                    error.PortRemoteClosed => .port_closed,
                    else => .invalid_state,
                };
            };

            // Successfully received a request
            out_index.* = @intCast(i);
            return .success;
        }

        // Check timeout before sleeping
        if (timeout >= 0) {
            const elapsed = std.time.nanoTimestamp() - start_time;
            if (elapsed >= timeout_ns) {
                out_index.* = -1;
                return .timed_out;
            }
            // Calculate remaining time and sleep for shorter interval if needed
            const remaining = timeout_ns - elapsed;
            if (remaining < sleep_interval_ns) {
                std.time.sleep(@intCast(remaining));
                // Final check after sleep
                for (handles, 0..) |handle, i| {
                    const session = process.handle_table.getObject(kernel_ipc.ServerSession, @intCast(handle)) orelse continue;
                    session.receive(buffer_address, buffer_size) catch |err| {
                        if (err == error.NotFound) continue;
                        return switch (err) {
                            error.PortRemoteClosed => .port_closed,
                            else => .invalid_state,
                        };
                    };
                    out_index.* = @intCast(i);
                    return .success;
                }
                out_index.* = -1;
                return .timed_out;
            }
        }

        // Sleep briefly to reduce CPU usage while waiting
        // In a full kernel implementation, this would use proper thread scheduling
        // with the thread added to wait queues on each session's request availability event
        std.time.sleep(sleep_interval_ns);
    }
}

/// SVC: CreatePort
/// Creates a server port for accepting connections
pub fn svcCreatePort(
    out_server_handle: *u32,
    out_client_handle: *u32,
    max_sessions: u32,
    is_light: bool,
    name: [*:0]const u8,
) Result {
    // Validate max sessions
    if (max_sessions < 1) {
        return .out_of_range;
    }

    // Get current process
    const process = current.getCurrentProcess() orelse {
        return .invalid_state;
    };

    // Convert name pointer to slice if not empty
    const name_len = std.mem.len(name);
    const name_slice: ?[]const u8 = if (name_len > 0) name[0..name_len] else null;

    // Create KPort with max_sessions, is_light, and name
    const port = kernel_ipc.Port.init(process.allocator, max_sessions, is_light, name_slice) catch {
        return .out_of_memory;
    };

    // Generate handle for port.ClientPort
    const client_handle = process.handle_table.generateHandle(&port.client_port) catch {
        port.deinit();
        return .out_of_handles;
    };

    // Generate handle for port.ServerPort
    const server_handle = process.handle_table.generateHandle(&port.server_port) catch {
        _ = process.handle_table.closeHandle(client_handle);
        port.deinit();
        return .out_of_handles;
    };

    out_client_handle.* = @intCast(client_handle);
    out_server_handle.* = @intCast(server_handle);

    return .success;
}

/// SVC: ManageNamedPort
/// Manages a named port (registers it with the kernel)
pub fn svcManageNamedPort(out_server_handle: *u32, name: [*:0]const u8, max_sessions: u32) Result {
    // Validate max sessions
    if (max_sessions > 64) {
        return .out_of_range;
    }

    // Convert name to slice
    const name_len = std.mem.len(name);
    const name_slice = name[0..name_len];

    // If max_sessions == 0, remove the named port
    if (max_sessions == 0) {
        _ = kernel_ipc.removeNamedPort(name_slice);
        out_server_handle.* = 0;
        return .success;
    }

    // Get current process
    const process = current.getCurrentProcess() orelse {
        return .invalid_state;
    };

    // Create KPort with max_sessions, is_light=false, name=null
    const port = kernel_ipc.Port.init(process.allocator, max_sessions, false, null) catch {
        return .out_of_memory;
    };

    // Generate handle for port.ServerPort
    const server_handle = process.handle_table.generateHandle(&port.server_port) catch {
        port.deinit();
        return .out_of_handles;
    };

    // Set name on port.ClientPort and register in kernel
    port.client_port.setName(name_slice) catch |err| {
        _ = process.handle_table.closeHandle(server_handle);
        port.deinit();
        return switch (err) {
            error.AlreadyExists => .already_exists,
            else => .out_of_memory,
        };
    };

    // Register the named port
    kernel_ipc.registerNamedPort(name_slice, &port.client_port) catch |err| {
        _ = process.handle_table.closeHandle(server_handle);
        port.deinit();
        return switch (err) {
            error.RegistryNotInitialized => .invalid_state,
            else => .out_of_memory,
        };
    };

    out_server_handle.* = @intCast(server_handle);
    return .success;
}

/// SVC: ConnectToPort
/// Connects to a server port
pub fn svcConnectToPort(out_session_handle: *SessionHandle, port_handle: u32) Result {
    if (port_handle == 0) {
        return .invalid_handle;
    }

    // Get current process
    const process = current.getCurrentProcess() orelse {
        return .invalid_state;
    };

    // Get KClientPort from handle table
    const client_port = process.handle_table.getObject(kernel_ipc.ClientPort, @intCast(port_handle)) orelse {
        return .invalid_handle;
    };

    // Reserve handle in process handle table
    const handle = process.handle_table.reserveHandle() catch {
        return .out_of_handles;
    };

    // Connect to port
    const client_session = client_port.connect(process.pid) catch |err| {
        process.handle_table.cancelHandleReservation(handle);
        return switch (err) {
            error.SessionCountExceeded => .out_of_sessions,
            else => .invalid_state,
        };
    };

    // Set reserved handle to client session
    process.handle_table.setReservedHandleObj(handle, client_session);
    out_session_handle.* = @intCast(handle);

    return .success;
}

/// IPC command context for processing requests
pub const IpcCommandContext = struct {
    request_buffer: []u8,
    response_buffer: []u8,
    handles: std.ArrayList(u32),
    process_id: u64,

    pub fn init(allocator: std.mem.Allocator, request: []u8, response: []u8) IpcCommandContext {
        return .{
            .request_buffer = request,
            .response_buffer = response,
            .handles = std.ArrayList(u32).init(allocator),
            .process_id = 0,
        };
    }

    pub fn deinit(self: *IpcCommandContext) void {
        self.handles.deinit();
    }

    /// Parse message header from request buffer
    pub fn parseHeader(self: *const IpcCommandContext) !MessageHeader {
        if (self.request_buffer.len < @sizeOf(MessageHeader)) {
            return error.BufferTooSmall;
        }
        return @as(*const MessageHeader, @ptrCast(@alignCast(self.request_buffer.ptr))).*;
    }

    /// Write message header to response buffer
    pub fn writeHeader(self: *IpcCommandContext, header: MessageHeader) !void {
        if (self.response_buffer.len < @sizeOf(MessageHeader)) {
            return error.BufferTooSmall;
        }
        @as(*MessageHeader, @ptrCast(@alignCast(self.response_buffer.ptr))).* = header;
    }

    /// Read raw data from request buffer
    pub fn readRawData(self: *const IpcCommandContext, comptime T: type, offset: usize) !T {
        const data_start = @sizeOf(MessageHeader) + offset;
        if (data_start + @sizeOf(T) > self.request_buffer.len) {
            return error.BufferOverrun;
        }
        return @as(*const T, @ptrCast(@alignCast(&self.request_buffer[data_start]))).*;
    }

    /// Write raw data to response buffer
    pub fn writeRawData(self: *IpcCommandContext, comptime T: type, offset: usize, data: T) !void {
        const data_start = @sizeOf(MessageHeader) + offset;
        if (data_start + @sizeOf(T) > self.response_buffer.len) {
            return error.BufferOverrun;
        }
        @as(*T, @ptrCast(@alignCast(&self.response_buffer[data_start]))).* = data;
    }
};
