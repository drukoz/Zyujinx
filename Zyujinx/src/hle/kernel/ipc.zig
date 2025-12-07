// IPC kernel objects for session and port management
// Based on Ryujinx's KSession, KPort, KClientSession, KServerSession

const std = @import("std");
const Allocator = std.mem.Allocator;
const current = @import("current.zig");
const Thread = @import("threading.zig").Thread;
const Event = @import("synchronization.zig").Event;
const Process = @import("process.zig").Process;
const HandleTable = @import("handle_table.zig").HandleTable;

// CMIF (Command Interface) Protocol Structures
// Nintendo Switch uses CMIF for IPC message format

/// CMIF Message Type
pub const CmifMessageType = enum(u16) {
    invalid = 0,
    legacy_request = 1,
    close = 2,
    legacy_control = 3,
    request = 4,
    control = 5,
    request_with_context = 6,
    control_with_context = 7,
};

/// IPC Buffer Descriptor Type
pub const BufferDescriptorType = enum(u2) {
    send = 0, // Type A - Send buffer (client -> server)
    receive = 1, // Type B - Receive buffer (server -> client)
    exchange = 2, // Type W - Exchange buffer (bidirectional)
    pointer = 3, // Type X - Pointer buffer
};

/// Buffer Flags for descriptors
pub const BufferFlags = packed struct(u8) {
    map_alias: bool = false,
    map_transfer_allow_non_secure: bool = false,
    map_transfer_allow_non_device: bool = false,
    _reserved: u5 = 0,
};

/// IPC Buffer Descriptor
pub const BufferDescriptor = struct {
    size: u32,
    address: u64,
    descriptor_type: BufferDescriptorType,
    flags: BufferFlags,

    /// Parse buffer descriptor from raw value
    pub fn parse(lower: u32, upper: u32) BufferDescriptor {
        const size_low = lower & 0xFFFF;
        const addr_low = (lower >> 16) & 0xFFFF;
        const addr_mid = upper & 0xFFFFFFFF;

        const size = (upper >> 32) | (@as(u64, size_low) << 32);
        const address = @as(u64, addr_low) | (@as(u64, addr_mid) << 16);

        const desc_type: BufferDescriptorType = @enumFromInt((lower >> 30) & 0x3);
        const raw_flags: u8 = @intCast((lower >> 24) & 0x3F);

        return .{
            .size = @intCast(size),
            .address = address,
            .descriptor_type = desc_type,
            .flags = @bitCast(raw_flags),
        };
    }

    /// Encode buffer descriptor to raw values
    pub fn encode(self: BufferDescriptor) [2]u32 {
        const size_low = @as(u32, @intCast(self.size & 0xFFFF));
        const size_high = @as(u32, @intCast(self.size >> 16));
        const addr_low = @as(u32, @intCast(self.address & 0xFFFF));
        const addr_mid = @as(u32, @intCast((self.address >> 16) & 0xFFFFFFFF));

        const desc_bits = @as(u32, @intFromEnum(self.descriptor_type));
        const flags_bits = @as(u32, @as(u8, @bitCast(self.flags)));

        const lower = size_low | (addr_low << 16) | (flags_bits << 24) | (desc_bits << 30);
        const upper = addr_mid | (size_high << 32);

        return .{ lower, upper };
    }
};

/// CMIF Message Header (first 16 bytes of IPC buffer)
pub const CmifHeader = packed struct(u128) {
    message_type: CmifMessageType,
    num_send_statics: u8, // Type A (Send) buffers
    num_recv_statics: u8, // Type B (Receive) buffers
    num_exch_statics: u8, // Type W (Exchange) buffers
    num_data_words: u16, // Raw data words (u32) count
    recv_static_mode: u8, // Receive list mode
    _padding: u8,
    has_special_header: bool,
    _padding2: u7,
    send_pid: bool,
    num_copy_handles: u8, // Copy handles count
    num_move_handles: u8, // Move handles count
    _reserved: u32,
};

/// CMIF Special Header (optional, after main header)
pub const CmifSpecialHeader = packed struct(u64) {
    pid: u64, // Process ID if send_pid is true
};

/// Mapped Buffer Information (for Type A/B/W descriptors)
pub const MappedBuffer = struct {
    client_address: u64,
    server_address: u64,
    size: u64,
    descriptor_type: BufferDescriptorType,
    memory_state: MemoryState,
    client_process: *Process,
};

/// Memory states for IPC buffers (matching Switch kernel)
pub const MemoryState = enum(u8) {
    ipc_buffer0 = 0, // Type A - Send buffers
    ipc_buffer1 = 1, // Type B - Receive buffers
    ipc_buffer3 = 3, // Type W - Exchange buffers
};

/// IPC Context for handling a single IPC transaction
pub const IpcContext = struct {
    allocator: Allocator,
    client_process: *Process,
    server_process: *Process,
    mapped_buffers: std.ArrayList(MappedBuffer),
    copied_handles: std.ArrayList(i32), // Handles copied to server
    moved_handles: std.ArrayList(i32), // Handles moved to server

    pub fn init(allocator: Allocator, client: *Process, server: *Process) IpcContext {
        return .{
            .allocator = allocator,
            .client_process = client,
            .server_process = server,
            .mapped_buffers = std.ArrayList(MappedBuffer).init(allocator),
            .copied_handles = std.ArrayList(i32).init(allocator),
            .moved_handles = std.ArrayList(i32).init(allocator),
        };
    }

    pub fn deinit(self: *IpcContext) void {
        self.mapped_buffers.deinit();
        self.copied_handles.deinit();
        self.moved_handles.deinit();
    }

    /// Cleanup all mapped buffers and handles
    /// Order matches C# KServerSession.FinishRequest:
    /// 1. Copy buffers back to client (while still mapped)
    /// 2. Unmap from server
    /// 3. Restore client buffer state
    pub fn cleanup(self: *IpcContext) void {
        // Step 1: Copy receive and exchange buffers back to client
        // MUST happen BEFORE unmapping so server addresses are still valid
        self.copyBuffersToClient() catch {};

        // Step 2: Unmap server buffers
        self.unmapServerBuffers();

        // Step 3: Restore client buffer permissions (unborrow)
        self.restoreClientBuffers();

        self.mapped_buffers.clearRetainingCapacity();

        // Close copied handles in server process
        for (self.copied_handles.items) |handle| {
            _ = self.server_process.handle_table.closeHandle(handle) catch {};
        }
        self.copied_handles.clearRetainingCapacity();

        // Moved handles are now owned by server, don't close them
        self.moved_handles.clearRetainingCapacity();
    }

    /// Unmap all buffers from server address space
    fn unmapServerBuffers(self: *IpcContext) void {
        for (self.mapped_buffers.items) |mapped| {
            // Step 1: Unmap from server's address space using proper IPC unmap
            self.server_process.memory_manager.unmapIpcBuffer(mapped.server_address, mapped.size) catch {};
        }
    }

    /// Copy receive and exchange buffers back to client
    /// Matches C# KBufferDescriptorTable.CopyToClient implementation
    fn copyBuffersToClient(self: *IpcContext) !void {
        for (self.mapped_buffers.items) |mapped| {
            // Only copy back receive and exchange buffers (not send-only)
            // Send buffers are one-way: client→server only
            if (mapped.descriptor_type == .receive or mapped.descriptor_type == .exchange) {
                // C# handles unaligned addresses by doing up to 2 copies:
                // 1. Copy unaligned start portion (if client addr not page-aligned)
                // 2. Copy unaligned end portion (if client end addr not page-aligned)
                //
                // For emulation simplicity, we do a single full copy since our
                // memory manager handles unaligned reads/writes correctly

                const buffer = try self.allocator.alloc(u8, mapped.size);
                defer self.allocator.free(buffer);

                // Read from server address space (buffers still mapped here)
                self.server_process.memory_manager.readBytes(mapped.server_address, buffer) catch continue;

                // Write to client address space
                // C# uses CopyDataFromCurrentProcess with specific state masks and permissions
                // For emulation, direct write is sufficient
                self.client_process.memory_manager.writeBytes(mapped.client_address, buffer) catch continue;
            }
        }
    }

    /// Restore client buffer permissions (unborrow all)
    fn restoreClientBuffers(self: *IpcContext) void {
        for (self.mapped_buffers.items) |mapped| {
            // Step 1: Restore IPC attributes on client pages
            self.client_process.memory_manager.restoreClientIpcBuffer(mapped.client_address, mapped.size);

            // Step 2: Unborrow the buffer to restore original permissions
            self.client_process.unborrowIpcBuffer(mapped.client_address, mapped.size);
        }
    }
};

/// Channel state for sessions and ports
pub const ChannelState = enum {
    open,
    client_disconnected,
    server_disconnected,
};

/// Session request for IPC communication
pub const SessionRequest = struct {
    client_thread: ?*Thread,
    client_process: *Process,
    custom_cmd_buff_addr: u64,
    custom_cmd_buff_size: u64,
    async_event: ?*Event, // Event to signal when async request completes
    ipc_context: ?*IpcContext, // IPC transaction context

    pub fn init(client_thread: ?*Thread, client_process: *Process, buffer_addr: u64, buffer_size: u64) SessionRequest {
        return .{
            .client_thread = client_thread,
            .client_process = client_process,
            .custom_cmd_buff_addr = buffer_addr,
            .custom_cmd_buff_size = buffer_size,
            .async_event = null,
            .ipc_context = null,
        };
    }
};

/// Client session - used to send IPC requests
pub const ClientSession = struct {
    allocator: Allocator,
    parent: *Session,
    parent_port: ?*ClientPort,
    state: ChannelState,
    creator_process_pid: u64,

    pub fn init(allocator: Allocator, parent: *Session, parent_port: ?*ClientPort, pid: u64) ClientSession {
        return .{
            .allocator = allocator,
            .parent = parent,
            .parent_port = parent_port,
            .state = .open,
            .creator_process_pid = pid,
        };
    }

    pub fn deinit(self: *ClientSession) void {
        _ = self;
    }

    /// Send a synchronous IPC request
    pub fn sendSyncRequest(self: *ClientSession, custom_buffer_addr: u64, custom_buffer_size: u64) !void {
        if (self.state != .open) {
            return error.PortRemoteClosed;
        }

        // Get current thread and process from TLS
        const client_thread_opaque = current.getCurrentThread();
        const client_thread: ?*Thread = if (client_thread_opaque) |t| @ptrCast(@alignCast(t)) else null;
        const client_process = current.getCurrentProcess() orelse return error.InvalidState;

        // Validate buffer parameters if provided
        if (custom_buffer_addr != 0 and custom_buffer_size != 0) {
            // Borrow the IPC buffer to prevent concurrent use
            try client_process.borrowIpcBuffer(custom_buffer_addr, custom_buffer_size);
        }

        // Create request
        const request = SessionRequest.init(client_thread, client_process, custom_buffer_addr, custom_buffer_size);

        // Enqueue request to server session
        try self.parent.server_session.enqueueRequest(request);

        // Block current thread until the server replies
        // The thread will be woken by the server's reply() call via cancelSynchronization()
        if (client_thread) |thread| {
            thread.state = .waiting;
            thread.sync_handle = @intFromPtr(&self.parent.server_session);
        }
    }

    /// Send an asynchronous IPC request
    pub fn sendAsyncRequest(self: *ClientSession, event: *Event, custom_buffer_addr: u64, custom_buffer_size: u64) !void {
        if (self.state != .open) {
            return error.PortRemoteClosed;
        }

        // Get current thread and process from TLS
        const client_thread_opaque = current.getCurrentThread();
        const client_thread: ?*Thread = if (client_thread_opaque) |t| @ptrCast(@alignCast(t)) else null;
        const client_process = current.getCurrentProcess() orelse return error.InvalidState;

        // Validate buffer parameters if provided
        if (custom_buffer_addr != 0 and custom_buffer_size != 0) {
            // Borrow the IPC buffer to prevent concurrent use
            try client_process.borrowIpcBuffer(custom_buffer_addr, custom_buffer_size);
        }

        // Create async request
        var request = SessionRequest.init(client_thread, client_process, custom_buffer_addr, custom_buffer_size);
        request.async_event = event;

        // Clear the event initially (will be signaled when request completes)
        event.writable.clear();

        // Enqueue request to server session
        try self.parent.server_session.enqueueRequest(request);

        // Don't block - async requests return immediately
        // The event will be signaled when the server processes and replies to this request
    }

    pub fn disconnectFromPort(self: *ClientSession) void {
        if (self.parent_port) |port| {
            // Decrement active session count
            if (port.active_sessions > 0) {
                port.active_sessions -= 1;
            }
        }
        self.state = .client_disconnected;
    }
};

/// Server session - used to receive and process IPC requests
pub const ServerSession = struct {
    allocator: Allocator,
    parent: *Session,
    requests: std.ArrayList(SessionRequest),
    active_request: ?SessionRequest,
    current_ipc_context: ?*IpcContext,
    waiting_threads: std.ArrayList(*Thread),

    pub fn init(allocator: Allocator, parent: *Session) ServerSession {
        return .{
            .allocator = allocator,
            .parent = parent,
            .requests = std.ArrayList(SessionRequest).init(allocator),
            .active_request = null,
            .current_ipc_context = null,
            .waiting_threads = std.ArrayList(*Thread).init(allocator),
        };
    }

    pub fn deinit(self: *ServerSession) void {
        if (self.current_ipc_context) |ctx| {
            ctx.cleanup();
            ctx.deinit();
            self.allocator.destroy(ctx);
        }
        self.requests.deinit();
        self.waiting_threads.deinit();
    }

    /// Enqueue an incoming IPC request
    pub fn enqueueRequest(self: *ServerSession, request: SessionRequest) !void {
        if (self.parent.client_session.state != .open) {
            return error.PortRemoteClosed;
        }

        if (request.async_event == null) {
            if (request.client_thread) |thread| {
                // Pause client thread for synchronous requests
                thread.sched_state = .paused;
            }
        }

        try self.requests.append(request);

        // Signal if this is the first request (transitions to signaled state)
        if (self.requests.items.len == 1) {
            self.signal();
        }
    }

    /// Check if server session is signaled (has pending requests)
    pub fn isSignaled(self: *ServerSession) bool {
        if (self.parent.client_session.state != .open) {
            return true;
        }
        return self.requests.items.len > 0 and self.active_request == null;
    }

    /// Signal waiting threads that a request is available
    fn signal(self: *ServerSession) void {
        // Wake all threads waiting on this server session
        while (self.waiting_threads.items.len > 0) {
            const thread = self.waiting_threads.orderedRemove(0);
            thread.cancelSynchronization();
        }
    }

    /// Receive and process an IPC request
    pub fn receive(self: *ServerSession, custom_buffer_addr: u64, custom_buffer_size: u64) !void {
        if (self.parent.client_session.state != .open) {
            return error.PortRemoteClosed;
        }

        if (self.active_request != null or self.requests.items.len == 0) {
            return error.NotFound;
        }

        const request = self.requests.orderedRemove(0);
        self.active_request = request;

        // Process IPC message from client to server
        if (custom_buffer_addr != 0 and custom_buffer_size != 0 and
            request.custom_cmd_buff_addr != 0 and request.custom_cmd_buff_size != 0)
        {
            const server_process = current.getCurrentProcess() orelse return error.InvalidState;
            const client_process = request.client_process;

            // Create IPC context for this transaction
            const ctx = try self.allocator.create(IpcContext);
            ctx.* = IpcContext.init(self.allocator, client_process, server_process);
            self.current_ipc_context = ctx;

            // Read CMIF header from client buffer
            const header_size = @sizeOf(CmifHeader);
            if (request.custom_cmd_buff_size < header_size) {
                return error.InvalidIpcMessage;
            }

            var header_bytes: [@sizeOf(CmifHeader)]u8 = undefined;
            try client_process.memory_manager.readBytes(request.custom_cmd_buff_addr, &header_bytes);
            const header: CmifHeader = @bitCast(@as(u128, std.mem.readInt(u128, &header_bytes, .little)));

            var client_offset: u64 = header_size;
            var server_offset: u64 = header_size;

            // Handle special header (PID)
            if (header.has_special_header) {
                client_offset += @sizeOf(CmifSpecialHeader);
                server_offset += @sizeOf(CmifSpecialHeader);
            }

            // Process Send (Type A) buffer descriptors
            for (0..header.num_send_statics) |_| {
                var desc_bytes: [8]u8 = undefined;
                try client_process.memory_manager.readBytes(request.custom_cmd_buff_addr + client_offset, &desc_bytes);
                const lower = std.mem.readInt(u32, desc_bytes[0..4], .little);
                const upper = std.mem.readInt(u32, desc_bytes[4..8], .little);
                const desc = BufferDescriptor.parse(lower, upper);

                // Map client buffer into server address space
                const server_addr = try self.mapClientBuffer(ctx, desc.address, desc.size, desc.descriptor_type);

                // Write mapped address to server's descriptor
                const server_desc = BufferDescriptor{
                    .address = server_addr,
                    .size = desc.size,
                    .descriptor_type = desc.descriptor_type,
                    .flags = desc.flags,
                };
                const encoded = server_desc.encode();
                std.mem.writeInt(u32, desc_bytes[0..4], encoded[0], .little);
                std.mem.writeInt(u32, desc_bytes[4..8], encoded[1], .little);
                try server_process.memory_manager.writeBytes(custom_buffer_addr + server_offset, &desc_bytes);

                client_offset += 8;
                server_offset += 8;
            }

            // Process Receive (Type B) buffer descriptors
            for (0..header.num_recv_statics) |_| {
                var desc_bytes: [8]u8 = undefined;
                try client_process.memory_manager.readBytes(request.custom_cmd_buff_addr + client_offset, &desc_bytes);
                const lower = std.mem.readInt(u32, desc_bytes[0..4], .little);
                const upper = std.mem.readInt(u32, desc_bytes[4..8], .little);
                const desc = BufferDescriptor.parse(lower, upper);

                const server_addr = try self.mapClientBuffer(ctx, desc.address, desc.size, desc.descriptor_type);

                const server_desc = BufferDescriptor{
                    .address = server_addr,
                    .size = desc.size,
                    .descriptor_type = desc.descriptor_type,
                    .flags = desc.flags,
                };
                const encoded = server_desc.encode();
                std.mem.writeInt(u32, desc_bytes[0..4], encoded[0], .little);
                std.mem.writeInt(u32, desc_bytes[4..8], encoded[1], .little);
                try server_process.memory_manager.writeBytes(custom_buffer_addr + server_offset, &desc_bytes);

                client_offset += 8;
                server_offset += 8;
            }

            // Process Exchange (Type W) buffer descriptors
            for (0..header.num_exch_statics) |_| {
                var desc_bytes: [8]u8 = undefined;
                try client_process.memory_manager.readBytes(request.custom_cmd_buff_addr + client_offset, &desc_bytes);
                const lower = std.mem.readInt(u32, desc_bytes[0..4], .little);
                const upper = std.mem.readInt(u32, desc_bytes[4..8], .little);
                const desc = BufferDescriptor.parse(lower, upper);

                const server_addr = try self.mapClientBuffer(ctx, desc.address, desc.size, desc.descriptor_type);

                const server_desc = BufferDescriptor{
                    .address = server_addr,
                    .size = desc.size,
                    .descriptor_type = desc.descriptor_type,
                    .flags = desc.flags,
                };
                const encoded = server_desc.encode();
                std.mem.writeInt(u32, desc_bytes[0..4], encoded[0], .little);
                std.mem.writeInt(u32, desc_bytes[4..8], encoded[1], .little);
                try server_process.memory_manager.writeBytes(custom_buffer_addr + server_offset, &desc_bytes);

                client_offset += 8;
                server_offset += 8;
            }

            // Process Copy/Move handles
            const total_handles = @as(u64, header.num_copy_handles) + @as(u64, header.num_move_handles);
            if (total_handles > 0) {
                for (0..total_handles) |i| {
                    var handle_bytes: [4]u8 = undefined;
                    try client_process.memory_manager.readBytes(request.custom_cmd_buff_addr + client_offset, &handle_bytes);
                    const client_handle = std.mem.readInt(i32, &handle_bytes, .little);

                    const is_copy = i < header.num_copy_handles;
                    const server_handle = try self.translateHandle(ctx, client_handle, is_copy);

                    std.mem.writeInt(i32, &handle_bytes, server_handle, .little);
                    try server_process.memory_manager.writeBytes(custom_buffer_addr + server_offset, &handle_bytes);

                    client_offset += 4;
                    server_offset += 4;
                }
            }

            // Copy raw data section
            const data_size = @as(u64, header.num_data_words) * 4;
            if (data_size > 0) {
                const data_buffer = try self.allocator.alloc(u8, data_size);
                defer self.allocator.free(data_buffer);

                try client_process.memory_manager.readBytes(request.custom_cmd_buff_addr + client_offset, data_buffer);
                try server_process.memory_manager.writeBytes(custom_buffer_addr + server_offset, data_buffer);
            }

            // Copy CMIF header to server buffer
            try server_process.memory_manager.writeBytes(custom_buffer_addr, &header_bytes);

            // Mark the server's buffer as locked for IPC
            const attr_mask: u32 = 0x00000002;
            const attr_value: u32 = 0x00000002;
            server_process.memory_manager.setAttributes(custom_buffer_addr, custom_buffer_size, attr_mask, attr_value) catch {};
        }
    }

    /// Map a client buffer into server address space
    /// Based on C# KServerSession.Receive buffer mapping logic
    fn mapClientBuffer(_: *ServerSession, ctx: *IpcContext, client_addr: u64, size: u64, desc_type: BufferDescriptorType) !u64 {
        // Determine memory state based on descriptor type (matches C# _ipcMemoryStates array)
        const memory_state: MemoryState = switch (desc_type) {
            .send => .ipc_buffer0, // Type A - Send buffers use IpcBuffer0
            .receive => .ipc_buffer1, // Type B - Receive buffers use IpcBuffer1
            .exchange => .ipc_buffer3, // Type W - Exchange buffers use IpcBuffer3
            .pointer => .ipc_buffer0, // Type X - Pointer buffers treated like send
        };

        // Determine if this is a send descriptor (affects reprotection behavior)
        const is_send = (desc_type == .send) or (desc_type == .pointer);
        const not_receive = is_send or (desc_type == .exchange);

        // Get permission based on descriptor type
        // Send: Read-only for server
        // Receive: Write-only for server
        // Exchange/Pointer: Read-write for server
        const permission = switch (desc_type) {
            .send => @import("../memory/types.zig").MemoryPermission{ .read = true, .write = false, .execute = false },
            .receive => @import("../memory/types.zig").MemoryPermission{ .read = false, .write = true, .execute = false },
            .exchange, .pointer => @import("../memory/types.zig").MemoryPermission{ .read = true, .write = true, .execute = false },
        };

        // Step 1: Borrow client buffer
        // This marks the buffer as borrowed in client's memory manager
        // Corresponds to srcPageTable.ReprotectClientProcess in C#
        try ctx.client_process.borrowIpcBuffer(client_addr, size);
        errdefer ctx.client_process.unborrowIpcBuffer(client_addr, size);

        // Step 2: Map buffer from client process into server's address space
        // This is the core operation matching C# MapBufferFromClientProcess
        const server_addr = try ctx.server_process.memory_manager.mapBufferFromClientProcess(
            ctx.client_process.memory_manager,
            client_addr,
            size,
            permission,
            memory_state,
            not_receive, // send flag - affects how mapping is done
        );
        errdefer ctx.server_process.memory_manager.unmapIpcBuffer(server_addr, size) catch {};

        // Step 3: Track the mapping in buffer descriptor table
        // Corresponds to BufferDescriptorTable.AddSendBuffer/AddReceiveBuffer/AddExchangeBuffer
        try ctx.mapped_buffers.append(.{
            .client_address = client_addr,
            .server_address = server_addr,
            .size = size,
            .descriptor_type = desc_type,
            .memory_state = memory_state,
            .client_process = ctx.client_process,
        });

        return server_addr;
    }

    /// Translate a handle from client to server
    fn translateHandle(_: *ServerSession, ctx: *IpcContext, client_handle: i32, is_copy: bool) !i32 {
        // Get the object from client's handle table
        const obj = try ctx.client_process.handle_table.getObject(client_handle);

        if (is_copy) {
            // Copy handle - object remains in both handle tables
            const server_handle = try ctx.server_process.handle_table.generateHandle(obj);
            try ctx.copied_handles.append(server_handle);
            return server_handle;
        } else {
            // Move handle - object is transferred to server, removed from client
            const server_handle = try ctx.server_process.handle_table.generateHandle(obj);
            try ctx.moved_handles.append(server_handle);
            // Close in client handle table
            _ = try ctx.client_process.handle_table.closeHandle(client_handle);
            return server_handle;
        }
    }

    /// Reply to the current IPC request
    pub fn reply(self: *ServerSession, custom_buffer_addr: u64, custom_buffer_size: u64) !void {
        if (self.active_request == null) {
            return error.InvalidState;
        }

        const request = self.active_request.?;
        const ctx = self.current_ipc_context;

        // Send reply back to client thread
        if (custom_buffer_addr != 0 and custom_buffer_size != 0 and
            request.custom_cmd_buff_addr != 0 and request.custom_cmd_buff_size != 0)
        {
            const server_process = current.getCurrentProcess() orelse return error.InvalidState;
            const client_process = request.client_process;

            // Read CMIF response header from server buffer
            const header_size = @sizeOf(CmifHeader);
            var header_bytes: [@sizeOf(CmifHeader)]u8 = undefined;
            try server_process.memory_manager.readBytes(custom_buffer_addr, &header_bytes);
            const header: CmifHeader = @bitCast(@as(u128, std.mem.readInt(u128, &header_bytes, .little)));

            var server_offset: u64 = header_size;
            var client_offset: u64 = header_size;

            // Handle special header
            if (header.has_special_header) {
                server_offset += @sizeOf(CmifSpecialHeader);
                client_offset += @sizeOf(CmifSpecialHeader);
            }

            // Skip buffer descriptors (they were input, not modified in response)
            const total_descriptors = @as(u64, header.num_send_statics) +
                @as(u64, header.num_recv_statics) +
                @as(u64, header.num_exch_statics);
            server_offset += total_descriptors * 8;
            client_offset += total_descriptors * 8;

            // Process response handles (copy from server to client)
            const total_handles = @as(u64, header.num_copy_handles) + @as(u64, header.num_move_handles);
            if (total_handles > 0) {
                for (0..total_handles) |i| {
                    var handle_bytes: [4]u8 = undefined;
                    try server_process.memory_manager.readBytes(custom_buffer_addr + server_offset, &handle_bytes);
                    const server_handle = std.mem.readInt(i32, &handle_bytes, .little);

                    // Get object from server handle table
                    const obj = try server_process.handle_table.getObject(server_handle);

                    // Create handle in client's table
                    const is_copy = i < header.num_copy_handles;
                    const client_handle = try client_process.handle_table.generateHandle(obj);

                    // If it's a move, close the server handle
                    if (!is_copy) {
                        _ = try server_process.handle_table.closeHandle(server_handle);
                    }

                    std.mem.writeInt(i32, &handle_bytes, client_handle, .little);
                    try client_process.memory_manager.writeBytes(request.custom_cmd_buff_addr + client_offset, &handle_bytes);

                    server_offset += 4;
                    client_offset += 4;
                }
            }

            // Copy raw data section
            const data_size = @as(u64, header.num_data_words) * 4;
            if (data_size > 0) {
                const data_buffer = try self.allocator.alloc(u8, data_size);
                defer self.allocator.free(data_buffer);

                try server_process.memory_manager.readBytes(custom_buffer_addr + server_offset, data_buffer);
                try client_process.memory_manager.writeBytes(request.custom_cmd_buff_addr + client_offset, data_buffer);
            }

            // Copy CMIF header to client buffer
            try client_process.memory_manager.writeBytes(request.custom_cmd_buff_addr, &header_bytes);

            // Cleanup IPC context (unmap buffers, close handles)
            if (ctx) |context| {
                context.cleanup();
                context.deinit();
                self.allocator.destroy(context);
                self.current_ipc_context = null;
            }

            // Unlock the server's IPC buffer
            const attr_mask: u32 = 0x00000002;
            const attr_value: u32 = 0x00000000;
            server_process.memory_manager.setAttributes(custom_buffer_addr, custom_buffer_size, attr_mask, attr_value) catch {};
        }

        self.active_request = null;

        // Signal if there are more pending requests
        if (self.requests.items.len > 0) {
            self.signal();
        }

        // Wake client thread if this was a synchronous request
        if (request.client_thread) |thread| {
            if (thread.sched_state == .paused) {
                thread.sched_state = .running;
                thread.cancelSynchronization();
            }
        }

        // Signal async event if this was an async request
        if (request.async_event) |event| {
            event.writable.signal();
        }
    }
};

/// Session pair (client + server)
pub const Session = struct {
    allocator: Allocator,
    client_session: ClientSession,
    server_session: ServerSession,
    is_light: bool,

    pub fn init(allocator: Allocator, is_light: bool, pid: u64) !*Session {
        const session = try allocator.create(Session);
        errdefer allocator.destroy(session);

        session.* = .{
            .allocator = allocator,
            .client_session = undefined,
            .server_session = undefined,
            .is_light = is_light,
        };

        session.client_session = ClientSession.init(allocator, session, null, pid);
        session.server_session = ServerSession.init(allocator, session);

        return session;
    }

    pub fn deinit(self: *Session) void {
        self.client_session.deinit();
        self.server_session.deinit();
        self.allocator.destroy(self);
    }
};

/// Client port - used to connect to services
pub const ClientPort = struct {
    allocator: Allocator,
    parent: *Port,
    max_sessions: u32,
    active_sessions: u32,
    name: ?[]const u8,

    pub fn init(allocator: Allocator, parent: *Port, max_sessions: u32) ClientPort {
        return .{
            .allocator = allocator,
            .parent = parent,
            .max_sessions = max_sessions,
            .active_sessions = 0,
            .name = null,
        };
    }

    pub fn deinit(self: *ClientPort) void {
        if (self.name) |name| {
            self.allocator.free(name);
        }
    }

    /// Set the name for this port (for named ports)
    pub fn setName(self: *ClientPort, name: []const u8) !void {
        if (self.name != null) {
            return error.AlreadyExists;
        }
        self.name = try self.allocator.dupe(u8, name);
    }

    /// Connect to the port and create a session
    pub fn connect(self: *ClientPort, pid: u64) !*ClientSession {
        if (self.active_sessions >= self.max_sessions) {
            return error.SessionCountExceeded;
        }

        const session = try Session.init(self.allocator, self.parent.is_light, pid);
        session.client_session.parent_port = self;
        self.active_sessions += 1;

        // Enqueue session to server port for AcceptSession
        try self.parent.server_port.enqueueIncomingSession(&session.server_session);

        return &session.client_session;
    }
};

/// Server port - used to accept incoming connections
pub const ServerPort = struct {
    allocator: Allocator,
    parent: *Port,
    incoming_sessions: std.ArrayList(*ServerSession),
    waiting_threads: std.ArrayList(*Thread),

    pub fn init(allocator: Allocator, parent: *Port) ServerPort {
        return .{
            .allocator = allocator,
            .parent = parent,
            .incoming_sessions = std.ArrayList(*ServerSession).init(allocator),
            .waiting_threads = std.ArrayList(*Thread).init(allocator),
        };
    }

    pub fn deinit(self: *ServerPort) void {
        self.incoming_sessions.deinit();
        self.waiting_threads.deinit();
    }

    /// Enqueue an incoming session connection
    pub fn enqueueIncomingSession(self: *ServerPort, session: *ServerSession) !void {
        try self.incoming_sessions.append(session);

        // Signal if this is the first incoming session (transitions to signaled state)
        if (self.incoming_sessions.items.len == 1) {
            self.signal();
        }
    }

    /// Check if server port is signaled (has pending connections)
    pub fn isSignaled(self: *ServerPort) bool {
        return self.incoming_sessions.items.len > 0;
    }

    /// Signal waiting threads that a connection is available
    fn signal(self: *ServerPort) void {
        // Wake all threads waiting on this server port
        while (self.waiting_threads.items.len > 0) {
            const thread = self.waiting_threads.orderedRemove(0);
            thread.cancelSynchronization();
        }
    }

    /// Accept an incoming connection
    pub fn acceptIncomingConnection(self: *ServerPort) ?*ServerSession {
        if (self.incoming_sessions.items.len == 0) {
            return null;
        }
        return self.incoming_sessions.orderedRemove(0);
    }
};

/// Port pair (client + server)
pub const Port = struct {
    allocator: Allocator,
    client_port: ClientPort,
    server_port: ServerPort,
    state: ChannelState,
    is_light: bool,
    name: ?[]const u8,

    pub fn init(allocator: Allocator, max_sessions: u32, is_light: bool, name: ?[]const u8) !*Port {
        const port = try allocator.create(Port);
        errdefer allocator.destroy(port);

        port.* = .{
            .allocator = allocator,
            .client_port = undefined,
            .server_port = undefined,
            .state = .open,
            .is_light = is_light,
            .name = if (name) |n| try allocator.dupe(u8, n) else null,
        };

        port.client_port = ClientPort.init(allocator, port, max_sessions);
        port.server_port = ServerPort.init(allocator, port);

        return port;
    }

    pub fn deinit(self: *Port) void {
        self.client_port.deinit();
        self.server_port.deinit();
        if (self.name) |name| {
            self.allocator.free(name);
        }
        self.allocator.destroy(self);
    }
};

// Named object registry for kernel
var named_objects_mutex = std.Thread.Mutex{};
var named_objects: ?std.StringHashMap(*ClientPort) = null;

/// Initialize the named object registry
pub fn initNamedObjectRegistry(allocator: Allocator) !void {
    named_objects_mutex.lock();
    defer named_objects_mutex.unlock();

    if (named_objects == null) {
        named_objects = std.StringHashMap(*ClientPort).init(allocator);
    }
}

/// Deinitialize the named object registry
pub fn deinitNamedObjectRegistry() void {
    named_objects_mutex.lock();
    defer named_objects_mutex.unlock();

    if (named_objects) |*registry| {
        registry.deinit();
        named_objects = null;
    }
}

/// Register a named port
pub fn registerNamedPort(name: []const u8, port: *ClientPort) !void {
    named_objects_mutex.lock();
    defer named_objects_mutex.unlock();

    if (named_objects) |*registry| {
        try registry.put(name, port);
    } else {
        return error.RegistryNotInitialized;
    }
}

/// Find a named port
pub fn findNamedPort(name: []const u8) ?*ClientPort {
    named_objects_mutex.lock();
    defer named_objects_mutex.unlock();

    if (named_objects) |*registry| {
        return registry.get(name);
    }
    return null;
}

/// Remove a named port from the registry
/// Returns true if the port was found and removed, false otherwise
pub fn removeNamedPort(name: []const u8) bool {
    named_objects_mutex.lock();
    defer named_objects_mutex.unlock();

    if (named_objects) |*registry| {
        // Check if the port exists before attempting removal
        if (registry.fetchRemove(name)) |_| {
            return true;
        }
        return false;
    }
    return false;
}
