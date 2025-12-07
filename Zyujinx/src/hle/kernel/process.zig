// Process management for kernel emulation
// Based on Ryujinx's KProcess

const std = @import("std");
const Allocator = std.mem.Allocator;
const HandleTable = @import("handle_table.zig").HandleTable;
const memory_module = @import("memory");
const MemoryManager = memory_module.MemoryManager;
const ResourceLimit = @import("resource_limit.zig").ResourceLimit;
const Thread = @import("threading.zig").Thread;
const CPU_CORES_COUNT = @import("threading.zig").CPU_CORES_COUNT;
const PRIORITIES_COUNT = @import("threading.zig").PRIORITIES_COUNT;

/// Process state
pub const ProcessState = enum {
    created,
    attached_to_debugger,
    debug_suspended,
    crashed,
    started,
    crashed_waiting,
    attached_waiting,
    exiting,
    exited,
    debug_suspended_waiting,
};

/// Memory region type
pub const MemoryRegion = enum {
    application,
    applet,
    service,
    nv_services,
};

/// Process creation flags
pub const ProcessCreationFlags = struct {
    enable_aslr: bool = true,
    enable_debug: bool = false,
    is_64bit: bool = true,
    pool_partition: MemoryRegion = .application,
};

/// Process creation information
pub const ProcessCreationInfo = struct {
    name: [12]u8,
    program_id: u64,
    code_address: u64,
    code_num_pages: u32,
    flags: ProcessCreationFlags,
    resource_limit_handle: i32,
    system_resource_num_pages: u32,
};

/// Process capabilities
pub const ProcessCapabilities = struct {
    allowed_cpu_cores_mask: u64,
    allowed_thread_prios_mask: u64,

    /// Initialize with default values (all cores and priorities allowed)
    pub fn init() ProcessCapabilities {
        return ProcessCapabilities{
            .allowed_cpu_cores_mask = 0xF, // All 4 cores allowed by default
            .allowed_thread_prios_mask = 0xFFFFFFFFFFFFFFFF, // All priorities allowed by default
        };
    }
};

/// IPC buffer descriptor for tracking borrowed buffers
const IpcBufferDescriptor = struct {
    address: u64,
    size: u64,
};

/// Process object
pub const Process = struct {
    allocator: Allocator,
    pid: u64,
    name: [12]u8,
    program_id: u64,
    state: ProcessState,
    handle_table: HandleTable,
    memory_manager: *MemoryManager,
    resource_limit: ?*ResourceLimit,
    borrowed_ipc_buffers: std.ArrayList(IpcBufferDescriptor),
    default_cpu_core: u32,
    is_64bit: bool,
    enable_aslr: bool,
    enable_debug: bool,
    memory_region: MemoryRegion,
    threads: std.ArrayList(*Thread),
    capabilities: ProcessCapabilities,
    threads_mutex: std.Thread.Mutex,
    is_being_debugged: bool,
    is_terminated: bool,
    has_exited: bool,

    // Kernel version info
    pub const KERNEL_VERSION_MAJOR: u32 = 10;
    pub const KERNEL_VERSION_MINOR: u32 = 4;
    pub const KERNEL_VERSION_REVISION: u32 = 0;
    pub const KERNEL_VERSION_PACKED: u32 =
        (KERNEL_VERSION_MAJOR << 19) |
        (KERNEL_VERSION_MINOR << 15) |
        (KERNEL_VERSION_REVISION << 0);

    /// Initialize a new process
    pub fn init(allocator: Allocator, pid: u64, name: []const u8, title_id: u64) !Process {
        var handle_table = try HandleTable.init(allocator, 1024);
        errdefer handle_table.deinit();

        var memory_manager = try MemoryManager.init(allocator);
        errdefer memory_manager.deinit();

        var process_name: [12]u8 = [_]u8{0} ** 12;
        const name_len = @min(name.len, 12);
        @memcpy(process_name[0..name_len], name[0..name_len]);

        return Process{
            .allocator = allocator,
            .pid = pid,
            .name = process_name,
            .program_id = title_id,
            .state = .created,
            .handle_table = handle_table,
            .memory_manager = memory_manager,
            .resource_limit = null,
            .borrowed_ipc_buffers = std.ArrayList(IpcBufferDescriptor).init(allocator),
            .default_cpu_core = 0,
            .is_64bit = true,
            .enable_aslr = true,
            .enable_debug = false,
            .memory_region = .application,
            .threads = std.ArrayList(*Thread).init(allocator),
            .capabilities = ProcessCapabilities.init(),
            .threads_mutex = .{},
            .is_being_debugged = false,
            .is_terminated = false,
            .has_exited = false,
        };
    }

    /// Deinitialize the process
    pub fn deinit(self: *Process) void {
        if (self.resource_limit) |limit| {
            limit.deinit();
        }
        self.borrowed_ipc_buffers.deinit();
        self.threads.deinit();
        self.memory_manager.deinit();
        self.handle_table.deinit();
    }

    /// Start the process
    pub fn start(self: *Process, priority: i32, cpu_core: u32, main_thread_stack_size: u64) !void {
        _ = priority;
        _ = main_thread_stack_size;

        self.default_cpu_core = cpu_core;
        self.state = .started;
    }

    /// Set the resource limit for this process
    pub fn setResourceLimit(self: *Process, limit: *ResourceLimit) void {
        self.resource_limit = limit;
    }

    /// Terminate the process
    pub fn terminate(self: *Process) void {
        if (self.state == .exited or self.state == .exiting) {
            return;
        }
        self.state = .exiting;

        // Terminate all threads in the process
        self.threads_mutex.lock();
        defer self.threads_mutex.unlock();

        for (self.threads.items) |thread| {
            thread.terminate();
        }

        self.state = .exited;
    }

    /// Check if process is allowed on specific CPU core
    pub fn isCpuCoreAllowed(self: *Process, cpu_core: u32) bool {
        if (cpu_core >= CPU_CORES_COUNT) {
            return false;
        }
        const core_mask = @as(u64, 1) << @intCast(cpu_core);
        return (self.capabilities.allowed_cpu_cores_mask & core_mask) != 0;
    }

    /// Check if priority is allowed
    pub fn isPriorityAllowed(self: *Process, priority: i32) bool {
        if (priority < 0 or priority >= PRIORITIES_COUNT) {
            return false;
        }
        const priority_mask = @as(u64, 1) << @intCast(priority);
        return (self.capabilities.allowed_thread_prios_mask & priority_mask) != 0;
    }

    /// Check if process has exited
    pub fn hasExited(self: *Process) bool {
        return self.state == .exited;
    }

    /// Clear exited state if not exited (for ResetSignal)
    pub fn clearIfNotExited(self: *Process) !void {
        if (self.state != .exited) {
            return;
        }
        return error.InvalidState;
    }

    /// Borrow an IPC buffer for use during IPC operations
    /// This validates the buffer is mapped and accessible, and tracks it to prevent concurrent use
    pub fn borrowIpcBuffer(self: *Process, address: u64, size: u64) !void {
        // Validate buffer is page-aligned
        if (!std.mem.isAligned(address, 0x1000) or !std.mem.isAligned(size, 0x1000)) {
            return error.InvalidAlignment;
        }

        // Validate buffer doesn't overflow
        if (address +% size <= address) {
            return error.Overflow;
        }

        // Check if buffer is already borrowed
        for (self.borrowed_ipc_buffers.items) |borrowed| {
            const borrowed_end = borrowed.address + borrowed.size;
            const new_end = address + size;

            // Check for overlap
            if (address < borrowed_end and new_end > borrowed.address) {
                return error.BufferAlreadyBorrowed;
            }
        }

        // Validate the buffer is mapped and accessible
        if (!self.memory_manager.isRangeMapped(address, size)) {
            return error.InvalidMemoryState;
        }

        // Track the borrowed buffer
        try self.borrowed_ipc_buffers.append(.{
            .address = address,
            .size = size,
        });
    }

    /// Unborrow a previously borrowed IPC buffer
    pub fn unborrowIpcBuffer(self: *Process, address: u64, size: u64) void {
        // Find and remove the borrowed buffer descriptor
        var i: usize = 0;
        while (i < self.borrowed_ipc_buffers.items.len) {
            const borrowed = self.borrowed_ipc_buffers.items[i];
            if (borrowed.address == address and borrowed.size == size) {
                _ = self.borrowed_ipc_buffers.swapRemove(i);
                return;
            }
            i += 1;
        }
        // Buffer not found in borrowed list - this is a programming error but non-fatal
    }

    /// Add a thread to the process
    pub fn addThread(self: *Process, thread: *Thread) !void {
        self.threads_mutex.lock();
        defer self.threads_mutex.unlock();
        try self.threads.append(thread);
    }

    /// Remove a thread from the process
    pub fn removeThread(self: *Process, thread: *Thread) void {
        self.threads_mutex.lock();
        defer self.threads_mutex.unlock();

        var i: usize = 0;
        while (i < self.threads.items.len) {
            if (self.threads.items[i] == thread) {
                _ = self.threads.swapRemove(i);
                return;
            }
            i += 1;
        }
    }

    /// Get the number of threads in the process
    pub fn getThreadCount(self: *Process) usize {
        self.threads_mutex.lock();
        defer self.threads_mutex.unlock();
        return self.threads.items.len;
    }

    /// Get total memory usage of the process
    pub fn getMemoryUsage(self: *Process) usize {
        var total: usize = 0;

        // Memory manager blocks
        for (self.memory_manager.backing_blocks.items) |block| {
            total += block.size;
        }

        // Handle table
        total += @sizeOf(HandleTable);

        // Thread objects (rough estimate)
        total += self.threads.items.len * @sizeOf(Thread);

        return total;
    }
};

test "Process init and deinit" {
    const allocator = std.testing.allocator;

    const info = ProcessCreationInfo{
        .name = "TestProc\x00\x00\x00\x00".*,
        .program_id = 0x0100000000001000,
        .code_address = 0x8000000,
        .code_num_pages = 256,
        .flags = .{},
        .resource_limit_handle = 0,
        .system_resource_num_pages = 0,
    };

    var process = try Process.init(allocator, 1, info.name[0..], info.program_id);
    defer process.deinit();

    try std.testing.expectEqual(@as(u64, 1), process.pid);
    try std.testing.expectEqual(ProcessState.created, process.state);
    try std.testing.expect(process.borrowed_ipc_buffers.items.len == 0);
}

test "Process start" {
    const allocator = std.testing.allocator;

    const info = ProcessCreationInfo{
        .name = "TestProc\x00\x00\x00\x00".*,
        .program_id = 0x0100000000001000,
        .code_address = 0x8000000,
        .code_num_pages = 256,
        .flags = .{},
        .resource_limit_handle = 0,
        .system_resource_num_pages = 0,
    };

    var process = try Process.init(allocator, 1, info.name[0..], info.program_id);
    defer process.deinit();

    try process.start(32, 3, 0x1000);
    try std.testing.expectEqual(ProcessState.started, process.state);
    try std.testing.expectEqual(@as(u32, 3), process.default_cpu_core);
}

test "Process IPC buffer borrowing" {
    const allocator = std.testing.allocator;
    const MemoryPermission = memory_module.MemoryPermission;

    const info = ProcessCreationInfo{
        .name = "TestProc\x00\x00\x00\x00".*,
        .program_id = 0x0100000000001000,
        .code_address = 0x8000000,
        .code_num_pages = 256,
        .flags = .{},
        .resource_limit_handle = 0,
        .system_resource_num_pages = 0,
    };

    var process = try Process.init(allocator, 1, info.name[0..], info.program_id);
    defer process.deinit();

    // Map a region for testing
    const buffer_addr: u64 = 0x100000;
    const buffer_size: u64 = 0x1000;
    try process.memory_manager.map(buffer_addr, 0x200000, buffer_size, MemoryPermission.read_write, .{});

    // Should successfully borrow the buffer
    try process.borrowIpcBuffer(buffer_addr, buffer_size);
    try std.testing.expectEqual(@as(usize, 1), process.borrowed_ipc_buffers.items.len);

    // Should fail to borrow the same buffer again
    const result = process.borrowIpcBuffer(buffer_addr, buffer_size);
    try std.testing.expectError(error.BufferAlreadyBorrowed, result);

    // Should successfully unborrow
    process.unborrowIpcBuffer(buffer_addr, buffer_size);
    try std.testing.expectEqual(@as(usize, 0), process.borrowed_ipc_buffers.items.len);

    // Should be able to borrow again after unborrow
    try process.borrowIpcBuffer(buffer_addr, buffer_size);
    try std.testing.expectEqual(@as(usize, 1), process.borrowed_ipc_buffers.items.len);

    process.unborrowIpcBuffer(buffer_addr, buffer_size);
}
