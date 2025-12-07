// Supervisor Call (SVC) memory operations for Nintendo Switch emulation
// Ported from Ryujinx.HLE.HOS.Kernel.SupervisorCall

const std = @import("std");
const kernel = @import("../kernel/kernel.zig");
const current = kernel.current;
const memory = @import("memory");
const MemoryAllocationFlags = memory.MemoryAllocationFlags;
const KSharedMemory = @import("../kernel/shared_memory.zig").KSharedMemory;
const KTransferMemory = @import("../kernel/transfer_memory.zig").KTransferMemory;

/// Result code for SVC operations
pub const Result = enum(u32) {
    success = 0,
    invalid_address = 0xCC01,
    invalid_size = 0xCA01,
    invalid_memory_state = 0xD401,
    invalid_memory_permission = 0xD801,
    invalid_memory_range = 0xDC01,
    invalid_handle = 0xE401,
    invalid_state = 0xE601,
    out_of_memory = 0xD001,
    out_of_range = 0xCE01,
    out_of_handles = 0xD201,
    out_of_sessions = 0xF001,
    not_found = 0xF201,
    not_implemented = 0xF601,
    port_closed = 0xF401,
    timed_out = 0xEA01,
    already_exists = 0xCC02,
    _,

    pub fn isSuccess(self: Result) bool {
        return self == .success;
    }
};

/// Memory permission flags
pub const MemoryPermission = packed struct {
    read: bool = false,
    write: bool = false,
    execute: bool = false,
    reserved: u29 = 0,

    pub const none = MemoryPermission{};
    pub const read_only = MemoryPermission{ .read = true };
    pub const read_write = MemoryPermission{ .read = true, .write = true };
    pub const read_execute = MemoryPermission{ .read = true, .execute = true };
};

/// Memory state
pub const MemoryState = enum(u32) {
    free = 0x00000000,
    io = 0x00002001,
    static = 0x00042002,
    code = 0x00DC7E03,
    code_data = 0x03FEBD04,
    normal = 0x037EBD05,
    shared = 0x00402006,
    alias = 0x00482907,
    alias_code = 0x00DD7E08,
    alias_code_data = 0x03FFBD09,
    ipc = 0x005C3C0A,
    stack = 0x005C3C0B,
    thread_local = 0x0040200C,
    transfered = 0x015C3C0D,
    shared_transfered = 0x005C380E,
    shared_code = 0x0040380F,
    inaccessible = 0x00000010,
    non_secure_ipc = 0x005C3811,
    non_device_ipc = 0x004C2812,
    kernel_stack = 0x00002013,
    code_out = 0x00402214,
    coverage = 0x00002015,
    _,
};

/// Memory attribute flags
pub const MemoryAttribute = packed struct {
    locked: bool = false,
    ipc_locked: bool = false,
    device_mapped: bool = false,
    uncached: bool = false,
    reserved: u28 = 0,
};

/// Memory information structure
pub const MemoryInfo = struct {
    base_address: u64,
    size: u64,
    state: MemoryState,
    attribute: MemoryAttribute,
    permission: MemoryPermission,
    ipc_ref_count: u32,
    device_ref_count: u32,
};

/// Page info (returned alongside MemoryInfo)
pub const PageInfo = u32;

/// SVC: SetHeapSize
/// Allocates memory for the heap
pub fn svcSetHeapSize(out_address: *u64, size: u64) Result {
    // Validate alignment
    if (!std.mem.isAligned(size, 0x200000)) {
        return .invalid_size;
    }

    // Get current process
    const process = current.getCurrentProcess() orelse {
        return .invalid_state;
    };

    // Heap base address (typical Switch heap location)
    const heap_base: u64 = 0x8000000000;

    if (size == 0) {
        // Unmap existing heap if any
        process.memory_manager.unmap(heap_base, size) catch {
            return .invalid_memory_state;
        };
        out_address.* = 0;
        return .success;
    }

    // Create memory block for heap
    const block = process.memory_manager.createBlock(size, .{}) catch {
        return .out_of_memory;
    };

    // Map heap memory
    process.memory_manager.mapBlock(
        heap_base,
        block,
        0,
        size,
        memory.MemoryPermission.read_write,
    ) catch {
        return .invalid_memory_state;
    };

    out_address.* = heap_base;
    return .success;
}

/// SVC: SetMemoryPermission
/// Changes memory permissions for a region
pub fn svcSetMemoryPermission(address: u64, size: u64, permission: MemoryPermission) Result {
    // Validate alignment
    if (!std.mem.isAligned(address, 0x1000) or !std.mem.isAligned(size, 0x1000)) {
        return .invalid_address;
    }

    // Validate size
    if (size == 0) {
        return .invalid_size;
    }

    // Get current process
    const process = current.getCurrentProcess() orelse {
        return .invalid_state;
    };

    // Validate the region is mapped
    if (!process.memory_manager.isRangeMapped(address, size)) {
        return .invalid_memory_state;
    }

    // Convert SVC permission to memory permission
    const mem_perm = memory.MemoryPermission{
        .read = permission.read,
        .write = permission.write,
        .execute = permission.execute,
    };

    // Change permissions
    process.memory_manager.reprotect(address, size, mem_perm) catch {
        return .invalid_memory_permission;
    };

    return .success;
}

/// SVC: SetMemoryAttribute
/// Sets memory attributes for a region
pub fn svcSetMemoryAttribute(address: u64, size: u64, mask: u32, attribute: u32) Result {
    // Validate alignment
    if (!std.mem.isAligned(address, 0x1000) or !std.mem.isAligned(size, 0x1000)) {
        return .invalid_address;
    }

    // Validate size
    if (size == 0) {
        return .invalid_size;
    }

    // Get current process
    const process = current.getCurrentProcess() orelse {
        return .invalid_state;
    };

    // Validate the region is mapped
    if (!process.memory_manager.isRangeMapped(address, size)) {
        return .invalid_memory_state;
    }

    // Memory attributes like locked/uncached are tracked separately
    // Validate that the mask and attribute are reasonable
    const valid_mask = 0x0F; // locked, ipc_locked, device_mapped, uncached
    if ((mask & ~valid_mask) != 0 or (attribute & ~valid_mask) != 0) {
        return .invalid_state;
    }

    // Apply the attributes to the memory region
    process.memory_manager.setAttributes(address, size, mask, attribute) catch {
        return .invalid_memory_state;
    };

    return .success;
}

/// SVC: MapMemory
/// Maps memory from one location to another
pub fn svcMapMemory(dst_address: u64, src_address: u64, size: u64) Result {
    // Validate alignment
    if (!std.mem.isAligned(dst_address, 0x1000) or
        !std.mem.isAligned(src_address, 0x1000) or
        !std.mem.isAligned(size, 0x1000))
    {
        return .invalid_address;
    }

    // Validate size
    if (size == 0) {
        return .invalid_size;
    }

    // Get current process
    const process = current.getCurrentProcess() orelse {
        return .invalid_state;
    };

    // Validate source region is mapped
    if (!process.memory_manager.isRangeMapped(src_address, size)) {
        return .invalid_memory_state;
    }

    // Validate destination region is not mapped
    if (process.memory_manager.isRangeMapped(dst_address, size)) {
        return .invalid_memory_state;
    }

    // Create an alias mapping - this maps the same physical memory to a different virtual address
    // We need to look up the source pages and create new mappings at the destination
    const page_size = process.memory_manager.page_size;
    var offset: u64 = 0;

    while (offset < size) {
        const src_va = src_address + offset;
        const dst_va = dst_address + offset;

        // Look up the source page
        const page_va = std.mem.alignBackward(u64, src_va, page_size);
        const entry = process.memory_manager.page_table.get(page_va) orelse {
            return .invalid_memory_state;
        };

        // Create mapping at destination with same physical address
        process.memory_manager.map(
            dst_va,
            entry.physical_address,
            page_size,
            entry.permission,
            .{},
        ) catch {
            return .invalid_memory_state;
        };

        offset += page_size;
    }

    return .success;
}

/// SVC: UnmapMemory
/// Unmaps previously mapped memory
pub fn svcUnmapMemory(dst_address: u64, src_address: u64, size: u64) Result {
    // Validate alignment
    if (!std.mem.isAligned(dst_address, 0x1000) or
        !std.mem.isAligned(src_address, 0x1000) or
        !std.mem.isAligned(size, 0x1000))
    {
        return .invalid_address;
    }

    // Validate size
    if (size == 0) {
        return .invalid_size;
    }

    // Get current process
    const process = current.getCurrentProcess() orelse {
        return .invalid_state;
    };

    // Validate both regions are mapped
    if (!process.memory_manager.isRangeMapped(dst_address, size) or
        !process.memory_manager.isRangeMapped(src_address, size))
    {
        return .invalid_memory_state;
    }

    // Unmap the destination alias
    process.memory_manager.unmap(dst_address, size) catch {
        return .invalid_memory_state;
    };

    return .success;
}

/// SVC: QueryMemory
/// Queries information about a memory region
pub fn svcQueryMemory(memory_info: *MemoryInfo, page_info: *PageInfo, address: u64) Result {
    // Get current process
    const process = current.getCurrentProcess() orelse {
        return .invalid_state;
    };

    const page_size = process.memory_manager.page_size;
    const page_address = std.mem.alignBackward(u64, address, page_size);

    // Look up the page in the page table
    if (process.memory_manager.page_table.get(page_address)) |entry| {
        // Page is mapped - determine size of contiguous region
        var region_size = page_size;
        var next_page = page_address + page_size;

        // Find the end of the contiguous region with same properties
        while (process.memory_manager.page_table.get(next_page)) |next_entry| {
            // Check if properties match
            if (next_entry.physical_address != entry.physical_address + region_size or
                @as(u8, @bitCast(next_entry.permission)) != @as(u8, @bitCast(entry.permission)))
            {
                break;
            }
            region_size += page_size;
            next_page += page_size;
        }

        memory_info.* = .{
            .base_address = page_address,
            .size = region_size,
            .state = .normal, // Mapped memory is typically normal
            .attribute = MemoryAttribute{
                .locked = entry.attribute.locked,
                .ipc_locked = entry.attribute.ipc_locked,
                .device_mapped = entry.attribute.device_mapped,
                .uncached = entry.attribute.uncached,
            },
            .permission = MemoryPermission{
                .read = entry.permission.read,
                .write = entry.permission.write,
                .execute = entry.permission.execute,
            },
            .ipc_ref_count = 0,
            .device_ref_count = 0,
        };
    } else {
        // Page is not mapped - find the next mapped page
        var region_size = page_size;
        var next_page = page_address + page_size;

        // Find extent of unmapped region
        while (!process.memory_manager.isMapped(next_page)) {
            region_size += page_size;
            next_page += page_size;
            // Limit search to prevent infinite loops
            if (region_size >= 0x100000000) break;
        }

        memory_info.* = .{
            .base_address = page_address,
            .size = region_size,
            .state = .free,
            .attribute = .{},
            .permission = .{},
            .ipc_ref_count = 0,
            .device_ref_count = 0,
        };
    }

    page_info.* = 0;
    return .success;
}

/// SVC: MapSharedMemory
/// Maps shared memory into the process
pub fn svcMapSharedMemory(handle: u32, address: u64, size: u64, permission: MemoryPermission) Result {
    // Validate alignment
    if (!std.mem.isAligned(address, 0x1000) or !std.mem.isAligned(size, 0x1000)) {
        return .invalid_address;
    }

    // Validate size
    if (size == 0) {
        return .invalid_size;
    }

    // Get current process
    const process = current.getCurrentProcess() orelse {
        return .invalid_state;
    };

    // Validate destination is not already mapped
    if (process.memory_manager.isRangeMapped(address, size)) {
        return .invalid_memory_state;
    }

    // Look up shared memory object by handle
    const shared_mem = process.handle_table.getObject(KSharedMemory, @bitCast(handle)) orelse {
        return .invalid_handle;
    };

    // Validate size matches
    if (shared_mem.getSize() != size) {
        return .invalid_size;
    }

    // Determine if this process is the owner (for permission checking)
    // For now, treat all processes as users (not owners)
    const is_owner = false;

    const mem_perm = memory.MemoryPermission{
        .read = permission.read,
        .write = permission.write,
        .execute = permission.execute,
    };

    // Validate requested permission
    if (!shared_mem.validatePermission(is_owner, mem_perm)) {
        return .invalid_memory_permission;
    }

    // Map the shared memory block
    process.memory_manager.mapBlock(
        address,
        shared_mem.getBlock(),
        0,
        size,
        mem_perm,
    ) catch {
        return .invalid_memory_state;
    };

    return .success;
}

/// SVC: UnmapSharedMemory
/// Unmaps shared memory from the process
pub fn svcUnmapSharedMemory(handle: u32, address: u64, size: u64) Result {
    // Validate alignment
    if (!std.mem.isAligned(address, 0x1000) or !std.mem.isAligned(size, 0x1000)) {
        return .invalid_address;
    }

    // Validate size
    if (size == 0) {
        return .invalid_size;
    }

    // Get current process
    const process = current.getCurrentProcess() orelse {
        return .invalid_state;
    };

    // Validate the region is mapped
    if (!process.memory_manager.isRangeMapped(address, size)) {
        return .invalid_memory_state;
    }

    // Verify handle is valid and corresponds to a shared memory object
    const shared_mem = process.handle_table.getObject(KSharedMemory, @bitCast(handle)) orelse {
        return .invalid_handle;
    };

    // Validate size matches the shared memory object
    if (shared_mem.getSize() != size) {
        return .invalid_size;
    }

    // Unmap the shared memory
    process.memory_manager.unmap(address, size) catch {
        return .invalid_memory_state;
    };

    return .success;
}

/// SVC: CreateTransferMemory
/// Creates a transfer memory object
pub fn svcCreateTransferMemory(out_handle: *u32, address: u64, size: u64, permission: MemoryPermission) Result {
    // Validate alignment
    if (!std.mem.isAligned(address, 0x1000) or !std.mem.isAligned(size, 0x1000)) {
        return .invalid_address;
    }

    // Validate size
    if (size == 0) {
        return .invalid_size;
    }

    // Get current process
    const process = current.getCurrentProcess() orelse {
        return .invalid_state;
    };

    // Validate the region is mapped with appropriate permissions
    if (!process.memory_manager.isRangeMapped(address, size)) {
        return .invalid_memory_state;
    }

    // Validate permission is not None or execute-only
    if (!permission.read and !permission.write) {
        return .invalid_memory_permission;
    }

    // Convert SVC permission to memory permission
    const mem_perm = memory.MemoryPermission{
        .read = permission.read,
        .write = permission.write,
        .execute = permission.execute,
    };

    // Create transfer memory object
    const transfer_mem = KTransferMemory.init(
        process.allocator,
        address,
        size,
        mem_perm,
        process.pid,
    ) catch {
        return .out_of_memory;
    };
    errdefer transfer_mem.deinit();

    // Register in handle table
    const handle = process.handle_table.generateHandle(transfer_mem) catch {
        return .out_of_handles;
    };

    // Mark the memory region as borrowed (prevents concurrent use)
    process.borrowIpcBuffer(address, size) catch {
        _ = process.handle_table.closeHandle(handle);
        return .invalid_memory_state;
    };

    out_handle.* = @bitCast(handle);
    return .success;
}

/// SVC: MapPhysicalMemory
/// Maps physical memory (used for DMA, etc.)
pub fn svcMapPhysicalMemory(address: u64, size: u64) Result {
    // Validate alignment
    if (!std.mem.isAligned(address, 0x1000) or !std.mem.isAligned(size, 0x1000)) {
        return .invalid_address;
    }

    // Validate size
    if (size == 0) {
        return .invalid_size;
    }

    // Get current process
    const process = current.getCurrentProcess() orelse {
        return .invalid_state;
    };

    // Check if already mapped (partial mapping not allowed)
    if (process.memory_manager.isRangeMapped(address, size)) {
        return .invalid_memory_state;
    }

    // Allocate physical memory backing
    const block = process.memory_manager.createBlock(size, .{}) catch {
        return .out_of_memory;
    };

    // Map as read-write (typical for heap-like physical memory)
    process.memory_manager.mapBlock(
        address,
        block,
        0,
        size,
        memory.MemoryPermission.read_write,
    ) catch {
        return .invalid_memory_state;
    };

    return .success;
}

/// SVC: UnmapPhysicalMemory
/// Unmaps physical memory
pub fn svcUnmapPhysicalMemory(address: u64, size: u64) Result {
    // Validate alignment
    if (!std.mem.isAligned(address, 0x1000) or !std.mem.isAligned(size, 0x1000)) {
        return .invalid_address;
    }

    // Validate size
    if (size == 0) {
        return .invalid_size;
    }

    // Get current process
    const process = current.getCurrentProcess() orelse {
        return .invalid_state;
    };

    // Validate the entire region is mapped
    if (!process.memory_manager.isRangeMapped(address, size)) {
        return .invalid_memory_state;
    }

    // Unmap the physical memory
    process.memory_manager.unmap(address, size) catch {
        return .invalid_memory_state;
    };

    return .success;
}
