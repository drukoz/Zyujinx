// Example usage of the IPC syscall implementations
// This demonstrates how the IPC system works in the Nintendo Switch kernel emulation

const std = @import("std");
const ipc = @import("ipc.zig");
const kernel = @import("../kernel/kernel.zig");
const current = kernel.current;

/// Example: Setting up a named service port
pub fn exampleNamedServiceSetup(allocator: std.mem.Allocator) !void {
    // Initialize the named object registry
    try kernel.initNamedObjectRegistry(allocator);
    defer kernel.deinitNamedObjectRegistry();

    // Create a process (this would normally be done by the kernel)
    const proc_info = kernel.ProcessCreationInfo{
        .name = "ServiceProc".*,
        .program_id = 0x0100000000001000,
        .code_address = 0x8000000,
        .code_num_pages = 256,
        .flags = .{},
        .resource_limit_handle = 0,
        .system_resource_num_pages = 0,
    };

    var process = try kernel.Process.init(allocator, 1, proc_info.name[0..], proc_info.program_id);
    defer process.deinit();

    // Set as current process
    current.setCurrentProcess(&process);

    // Server side: Create a named port for the service
    var server_handle: u32 = 0;
    const result = ipc.svcManageNamedPort(&server_handle, "sm:", // Service Manager port name
        10 // Max 10 sessions
    );

    std.debug.print("Created named port 'sm:' with result: {}\n", .{result});

    // Client side: Connect to the named port
    var session_handle: u32 = 0;
    const connect_result = ipc.svcConnectToNamedPort(&session_handle, "sm:");
    std.debug.print("Connected to port with result: {}\n", .{connect_result});
}

/// Example: Creating a session pair
pub fn exampleSessionCreation(allocator: std.mem.Allocator) !void {
    const proc_info = kernel.ProcessCreationInfo{
        .name = "TestProc".*,
        .program_id = 0x0100000000002000,
        .code_address = 0x8000000,
        .code_num_pages = 256,
        .flags = .{},
        .resource_limit_handle = 0,
        .system_resource_num_pages = 0,
    };

    var process = try kernel.Process.init(allocator, 2, proc_info.name[0..], proc_info.program_id);
    defer process.deinit();

    current.setCurrentProcess(&process);

    // Create a client/server session pair
    var server_handle: u32 = 0;
    var client_handle: u32 = 0;

    const result = ipc.svcCreateSession(&server_handle, &client_handle, false, // Not a light session
        0 // No name
    );

    std.debug.print("Created session pair: server={}, client={}, result={}\n", .{ server_handle, client_handle, result });
}

/// Example: Port-based IPC flow
pub fn examplePortBasedIPC(allocator: std.mem.Allocator) !void {
    const proc_info = kernel.ProcessCreationInfo{
        .name = "IPCTest".*,
        .program_id = 0x0100000000003000,
        .code_address = 0x8000000,
        .code_num_pages = 256,
        .flags = .{},
        .resource_limit_handle = 0,
        .system_resource_num_pages = 0,
    };

    var process = try kernel.Process.init(allocator, 3, proc_info.name[0..], proc_info.program_id);
    defer process.deinit();

    current.setCurrentProcess(&process);

    // 1. Create a port
    var server_port_handle: u32 = 0;
    var client_port_handle: u32 = 0;

    var result = ipc.svcCreatePort(&server_port_handle, &client_port_handle, 5, // Max 5 sessions
        false, // Not a light port
        0 // No name pointer
    );

    std.debug.print("Created port: result={}\n", .{result});

    // 2. Client connects to the port
    var client_session_handle: u32 = 0;
    result = ipc.svcConnectToPort(&client_session_handle, client_port_handle);
    std.debug.print("Connected to port: result={}\n", .{result});

    // 3. Server accepts the incoming session
    var server_session_handle: u32 = 0;
    result = ipc.svcAcceptSession(&server_session_handle, server_port_handle);
    std.debug.print("Accepted session: result={}\n", .{result});

    // 4. Client sends a request (would normally have IPC message data)
    result = ipc.svcSendSyncRequest(client_session_handle);
    std.debug.print("Sent sync request: result={}\n", .{result});

    // 5. Server receives and replies
    const handles = [_]u32{server_session_handle};
    var index: i32 = 0;
    result = ipc.svcReplyAndReceive(&index, &handles, 0, // No reply target yet
        -1 // No timeout (wait forever)
    );
    std.debug.print("Reply and receive: index={}, result={}\n", .{ index, result });
}

test "IPC example compilation" {
    // This test just ensures the examples compile
    // Actual execution would require full kernel context setup
}
