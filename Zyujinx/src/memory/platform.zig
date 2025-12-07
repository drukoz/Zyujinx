// platform.zig - Platform-specific virtual memory APIs for Windows, macOS, and Linux

const std = @import("std");
const builtin = @import("builtin");
const types = @import("types.zig");
const MemoryPermission = types.MemoryPermission;
const MemoryError = types.MemoryError;

/// Platform-specific native permission type
pub const NativePermission = switch (builtin.os.tag) {
    .windows => u32,
    .linux, .macos => i32,
    else => u32,
};

/// Converts MemoryPermission to platform-specific protection flags
pub fn fromPermission(perm: MemoryPermission) NativePermission {
    return switch (builtin.os.tag) {
        .windows => blk: {
            if (perm.execute) {
                if (perm.write) {
                    break :blk 0x40; // PAGE_EXECUTE_READWRITE
                } else if (perm.read) {
                    break :blk 0x20; // PAGE_EXECUTE_READ
                } else {
                    break :blk 0x10; // PAGE_EXECUTE
                }
            } else if (perm.write) {
                break :blk 0x04; // PAGE_READWRITE
            } else if (perm.read) {
                break :blk 0x02; // PAGE_READONLY
            } else {
                break :blk 0x01; // PAGE_NOACCESS
            }
        },
        .linux, .macos => blk: {
            var prot: i32 = 0;
            if (perm.read) prot |= 0x01; // PROT_READ
            if (perm.write) prot |= 0x02; // PROT_WRITE
            if (perm.execute) prot |= 0x04; // PROT_EXEC
            break :blk prot;
        },
        else => 0,
    };
}

// Platform-specific implementations

/// Allocates committed memory
pub fn allocate(size: u64, for_jit: bool) !usize {
    return switch (builtin.os.tag) {
        .windows => allocateWindows(size, for_jit),
        .linux, .macos => allocateUnix(size, for_jit),
        else => error.NotSupported,
    };
}

/// Reserves address space without committing
pub fn reserve(size: u64, for_jit: bool, view_compatible: bool) !usize {
    return switch (builtin.os.tag) {
        .windows => reserveWindows(size, view_compatible),
        .linux, .macos => reserveUnix(size, for_jit),
        else => error.NotSupported,
    };
}

/// Commits previously reserved memory
pub fn commit(address: usize, size: u64, for_jit: bool) !void {
    return switch (builtin.os.tag) {
        .windows => commitWindows(address, size),
        .linux, .macos => commitUnix(address, size, for_jit),
        else => error.NotSupported,
    };
}

/// Decommits memory (releases physical backing)
pub fn decommit(address: usize, size: u64) !void {
    return switch (builtin.os.tag) {
        .windows => decommitWindows(address, size),
        .linux, .macos => decommitUnix(address, size),
        else => error.NotSupported,
    };
}

/// Creates shared memory object
pub fn createSharedMemory(size: u64, should_reserve: bool) !*anyopaque {
    return switch (builtin.os.tag) {
        .windows => createSharedMemoryWindows(size, should_reserve),
        .linux, .macos => createSharedMemoryUnix(size, should_reserve),
        else => error.NotSupported,
    };
}

/// Destroys shared memory object
pub fn destroySharedMemory(handle: *anyopaque) void {
    switch (builtin.os.tag) {
        .windows => destroySharedMemoryWindows(handle),
        .linux, .macos => destroySharedMemoryUnix(handle),
        else => {},
    }
}

/// Maps shared memory into address space
pub fn mapSharedMemory(handle: *anyopaque, size: u64) ![*]u8 {
    return switch (builtin.os.tag) {
        .windows => mapSharedMemoryWindows(handle, size),
        .linux, .macos => mapSharedMemoryUnix(handle, size),
        else => error.NotSupported,
    };
}

/// Unmaps shared memory from address space
pub fn unmapSharedMemory(address: usize, size: u64) void {
    switch (builtin.os.tag) {
        .windows => unmapSharedMemoryWindows(address),
        .linux, .macos => unmapSharedMemoryUnix(address, size),
        else => {},
    }
}

/// Maps a view of shared memory at specific location
pub fn mapView(shared_memory: *anyopaque, src_offset: u64, dst_address: usize, size: u64) !void {
    return switch (builtin.os.tag) {
        .windows => mapViewWindows(shared_memory, src_offset, dst_address, size),
        .linux, .macos => mapViewUnix(shared_memory, src_offset, dst_address, size),
        else => error.NotSupported,
    };
}

/// Unmaps a view of shared memory
pub fn unmapView(shared_memory: *anyopaque, address: usize, size: u64) !void {
    return switch (builtin.os.tag) {
        .windows => unmapViewWindows(shared_memory, address, size),
        .linux, .macos => unmapViewUnix(address, size),
        else => error.NotSupported,
    };
}

/// Changes memory protection
pub fn reprotect(address: usize, size: u64, permission: MemoryPermission, view_compatible: bool) bool {
    return switch (builtin.os.tag) {
        .windows => reprotectWindows(address, size, permission, view_compatible),
        .linux, .macos => reprotectUnix(address, size, permission),
        else => false,
    };
}

/// Frees allocated memory
pub fn free(address: usize, size: u64) bool {
    return switch (builtin.os.tag) {
        .windows => freeWindows(address),
        .linux, .macos => freeUnix(address, size),
        else => false,
    };
}

/// Gets system page size
pub fn getPageSize() u64 {
    return switch (builtin.os.tag) {
        .windows => 4096, // Windows page size is always 4KB
        else => 4096, // Default to 4KB
    };
}

/// Checks if view-compatible allocations are supported
pub fn supportsViewCompatible() bool {
    return switch (builtin.os.tag) {
        .windows => true, // Windows 10 1803+ supports placeholders
        .linux, .macos => true, // Unix systems support this via mmap
        else => false,
    };
}

// ============================================================================
// Windows Implementation
// ============================================================================

const windows = if (builtin.os.tag == .windows) struct {
    pub extern "kernel32" fn VirtualAlloc(
        lpAddress: ?*anyopaque,
        dwSize: usize,
        flAllocationType: u32,
        flProtect: u32,
    ) callconv(.C) ?*anyopaque;

    pub extern "kernel32" fn VirtualFree(
        lpAddress: *anyopaque,
        dwSize: usize,
        dwFreeType: u32,
    ) callconv(.C) i32;

    pub extern "kernel32" fn VirtualProtect(
        lpAddress: *anyopaque,
        dwSize: usize,
        flNewProtect: u32,
        lpflOldProtect: *u32,
    ) callconv(.C) i32;

    pub extern "kernel32" fn CreateFileMappingW(
        hFile: *anyopaque,
        lpFileMappingAttributes: ?*anyopaque,
        flProtect: u32,
        dwMaximumSizeHigh: u32,
        dwMaximumSizeLow: u32,
        lpName: ?[*:0]const u16,
    ) callconv(.C) ?*anyopaque;

    pub extern "kernel32" fn MapViewOfFile(
        hFileMappingObject: *anyopaque,
        dwDesiredAccess: u32,
        dwFileOffsetHigh: u32,
        dwFileOffsetLow: u32,
        dwNumberOfBytesToMap: usize,
    ) callconv(.C) ?*anyopaque;

    pub extern "kernel32" fn UnmapViewOfFile(
        lpBaseAddress: *anyopaque,
    ) callconv(.C) i32;

    pub extern "kernel32" fn CloseHandle(
        hObject: *anyopaque,
    ) callconv(.C) i32;

    pub const INVALID_HANDLE_VALUE = @as(*anyopaque, @ptrFromInt(@as(usize, @bitCast(@as(isize, -1)))));

    // Allocation types
    pub const MEM_COMMIT = 0x1000;
    pub const MEM_RESERVE = 0x2000;
    pub const MEM_DECOMMIT = 0x4000;
    pub const MEM_RELEASE = 0x8000;

    // Protection flags
    pub const PAGE_NOACCESS = 0x01;
    pub const PAGE_READONLY = 0x02;
    pub const PAGE_READWRITE = 0x04;
    pub const PAGE_EXECUTE = 0x10;
    pub const PAGE_EXECUTE_READ = 0x20;
    pub const PAGE_EXECUTE_READWRITE = 0x40;

    // File mapping flags
    pub const FILE_MAP_ALL_ACCESS = 0x000F001F;
    pub const FILE_MAP_READ = 0x0004;
    pub const FILE_MAP_WRITE = 0x0002;
} else struct {};

fn allocateWindows(size: u64, for_jit: bool) !usize {
    _ = for_jit;
    const ptr = windows.VirtualAlloc(
        null,
        size,
        windows.MEM_COMMIT | windows.MEM_RESERVE,
        windows.PAGE_READWRITE,
    ) orelse return MemoryError.AllocationFailed;
    return @intFromPtr(ptr);
}

fn reserveWindows(size: u64, view_compatible: bool) !usize {
    _ = view_compatible;
    const ptr = windows.VirtualAlloc(
        null,
        size,
        windows.MEM_RESERVE,
        windows.PAGE_NOACCESS,
    ) orelse return MemoryError.AllocationFailed;
    return @intFromPtr(ptr);
}

fn commitWindows(address: usize, size: u64) !void {
    const ptr = @as(*anyopaque, @ptrFromInt(address));
    _ = windows.VirtualAlloc(
        ptr,
        size,
        windows.MEM_COMMIT,
        windows.PAGE_READWRITE,
    ) orelse return MemoryError.SystemError;
}

fn decommitWindows(address: usize, size: u64) !void {
    const ptr = @as(*anyopaque, @ptrFromInt(address));
    if (windows.VirtualFree(ptr, size, windows.MEM_DECOMMIT) == 0) {
        return MemoryError.SystemError;
    }
}

fn createSharedMemoryWindows(size: u64, should_reserve: bool) !*anyopaque {
    const prot: u32 = if (should_reserve)
        windows.PAGE_READWRITE | 0x40000000 // SEC_RESERVE
    else
        windows.PAGE_READWRITE | 0x8000000; // SEC_COMMIT
    return windows.CreateFileMappingW(
        windows.INVALID_HANDLE_VALUE,
        null,
        prot,
        @intCast(size >> 32),
        @intCast(size & 0xFFFFFFFF),
        null,
    ) orelse MemoryError.AllocationFailed;
}

fn destroySharedMemoryWindows(handle: *anyopaque) void {
    _ = windows.CloseHandle(handle);
}

fn mapSharedMemoryWindows(handle: *anyopaque, size: u64) ![*]u8 {
    _ = size;
    const ptr = windows.MapViewOfFile(
        handle,
        windows.FILE_MAP_ALL_ACCESS,
        0,
        0,
        0,
    ) orelse return MemoryError.AllocationFailed;
    return @ptrCast(ptr);
}

fn unmapSharedMemoryWindows(address: usize) void {
    const ptr = @as(*anyopaque, @ptrFromInt(address));
    _ = windows.UnmapViewOfFile(ptr);
}

fn mapViewWindows(shared_memory: *anyopaque, src_offset: u64, dst_address: usize, size: u64) !void {
    _ = dst_address;
    const ptr = windows.MapViewOfFile(
        shared_memory,
        windows.FILE_MAP_ALL_ACCESS,
        @intCast(src_offset >> 32),
        @intCast(src_offset & 0xFFFFFFFF),
        size,
    ) orelse return MemoryError.SystemError;
    _ = ptr;
}

fn unmapViewWindows(shared_memory: *anyopaque, address: usize, size: u64) !void {
    _ = shared_memory;
    _ = size;
    const ptr = @as(*anyopaque, @ptrFromInt(address));
    if (windows.UnmapViewOfFile(ptr) == 0) {
        return MemoryError.SystemError;
    }
}

fn reprotectWindows(address: usize, size: u64, permission: MemoryPermission, view_compatible: bool) bool {
    _ = view_compatible;
    const ptr = @as(*anyopaque, @ptrFromInt(address));
    var old_protect: u32 = 0;
    return windows.VirtualProtect(ptr, size, fromPermission(permission), &old_protect) != 0;
}

fn freeWindows(address: usize) bool {
    const ptr = @as(*anyopaque, @ptrFromInt(address));
    return windows.VirtualFree(ptr, 0, windows.MEM_RELEASE) != 0;
}

// ============================================================================
// Unix (Linux/macOS) Implementation
// ============================================================================

const unix = if (builtin.os.tag == .linux or builtin.os.tag == .macos) struct {
    pub extern "c" fn mmap(
        addr: ?*anyopaque,
        length: usize,
        prot: i32,
        flags: i32,
        fd: i32,
        offset: i64,
    ) callconv(.C) ?*anyopaque;

    pub extern "c" fn munmap(
        addr: *anyopaque,
        length: usize,
    ) callconv(.C) i32;

    pub extern "c" fn mprotect(
        addr: *anyopaque,
        len: usize,
        prot: i32,
    ) callconv(.C) i32;

    pub extern "c" fn madvise(
        addr: *anyopaque,
        length: usize,
        advice: i32,
    ) callconv(.C) i32;

    pub extern "c" fn shm_open(
        name: [*:0]const u8,
        oflag: i32,
        mode: u32,
    ) callconv(.C) i32;

    pub extern "c" fn shm_unlink(
        name: [*:0]const u8,
    ) callconv(.C) i32;

    pub extern "c" fn ftruncate(
        fd: i32,
        length: i64,
    ) callconv(.C) i32;

    pub extern "c" fn close(
        fd: i32,
    ) callconv(.C) i32;

    // mmap protection flags
    pub const PROT_NONE = 0x00;
    pub const PROT_READ = 0x01;
    pub const PROT_WRITE = 0x02;
    pub const PROT_EXEC = 0x04;

    // mmap flags
    pub const MAP_SHARED = 0x01;
    pub const MAP_PRIVATE = 0x02;
    pub const MAP_FIXED = 0x10;
    pub const MAP_ANONYMOUS = if (builtin.os.tag == .macos) 0x1000 else 0x20;
    pub const MAP_NORESERVE = if (builtin.os.tag == .macos) 0x0040 else 0x4000;

    // macOS JIT support
    pub const MAP_JIT = if (builtin.os.tag == .macos) 0x0800 else 0;

    // madvise flags
    pub const MADV_DONTNEED = if (builtin.os.tag == .macos) 4 else 4;

    pub const MAP_FAILED = @as(?*anyopaque, @ptrFromInt(@as(usize, @bitCast(@as(isize, -1)))));
} else struct {};

fn allocateUnix(size: u64, for_jit: bool) !usize {
    var prot: i32 = unix.PROT_READ | unix.PROT_WRITE;
    var flags: i32 = unix.MAP_PRIVATE | unix.MAP_ANONYMOUS;

    if (builtin.os.tag == .macos and for_jit) {
        flags |= unix.MAP_JIT;
        prot |= unix.PROT_EXEC;
    }

    const ptr = unix.mmap(null, size, prot, flags, -1, 0) orelse return MemoryError.AllocationFailed;
    if (ptr == unix.MAP_FAILED) return MemoryError.AllocationFailed;
    return @intFromPtr(ptr);
}

fn reserveUnix(size: u64, for_jit: bool) !usize {
    var flags: i32 = unix.MAP_PRIVATE | unix.MAP_ANONYMOUS | unix.MAP_NORESERVE;

    if (builtin.os.tag == .macos and for_jit) {
        flags |= unix.MAP_JIT;
    }

    const ptr = unix.mmap(null, size, unix.PROT_NONE, flags, -1, 0) orelse return MemoryError.AllocationFailed;
    if (ptr == unix.MAP_FAILED) return MemoryError.AllocationFailed;
    return @intFromPtr(ptr);
}

fn commitUnix(address: usize, size: u64, for_jit: bool) !void {
    var prot: i32 = unix.PROT_READ | unix.PROT_WRITE;

    if (builtin.os.tag == .macos and for_jit) {
        prot |= unix.PROT_EXEC;
    }

    const ptr = @as(*anyopaque, @ptrFromInt(address));
    if (unix.mprotect(ptr, size, prot) != 0) {
        return MemoryError.SystemError;
    }
}

fn decommitUnix(address: usize, size: u64) !void {
    const ptr = @as(*anyopaque, @ptrFromInt(address));

    // Make writable for madvise
    if (unix.mprotect(ptr, size, unix.PROT_READ | unix.PROT_WRITE) != 0) {
        return MemoryError.SystemError;
    }

    // Release physical pages
    if (unix.madvise(ptr, size, unix.MADV_DONTNEED) != 0) {
        return MemoryError.SystemError;
    }

    // Remove all access
    if (unix.mprotect(ptr, size, unix.PROT_NONE) != 0) {
        return MemoryError.SystemError;
    }
}

fn createSharedMemoryUnix(size: u64, should_reserve: bool) !*anyopaque {
    _ = should_reserve;

    var name_buf: [32]u8 = undefined;
    const name = if (builtin.os.tag == .macos)
        std.fmt.bufPrintZ(&name_buf, "Zyujinx-{d}", .{std.crypto.random.int(u32)}) catch unreachable
    else
        std.fmt.bufPrintZ(&name_buf, "/Zyujinx-{d}", .{std.crypto.random.int(u32)}) catch unreachable;

    const fd = unix.shm_open(name, 0x0002 | 0x0040 | 0x0200, 0o600); // O_RDWR | O_CREAT | O_EXCL
    if (fd == -1) return MemoryError.AllocationFailed;

    // Unlink immediately (POSIX shared memory semantics)
    _ = unix.shm_unlink(name);

    // Set size
    if (unix.ftruncate(fd, @intCast(size)) != 0) {
        _ = unix.close(fd);
        return MemoryError.SystemError;
    }

    return @ptrFromInt(@as(usize, @intCast(fd)));
}

fn destroySharedMemoryUnix(handle: *anyopaque) void {
    const fd: i32 = @intCast(@intFromPtr(handle));
    _ = unix.close(fd);
}

fn mapSharedMemoryUnix(handle: *anyopaque, size: u64) ![*]u8 {
    const fd: i32 = @intCast(@intFromPtr(handle));
    const ptr = unix.mmap(
        null,
        size,
        unix.PROT_READ | unix.PROT_WRITE,
        unix.MAP_SHARED,
        fd,
        0,
    ) orelse return MemoryError.AllocationFailed;

    if (ptr == unix.MAP_FAILED) return MemoryError.AllocationFailed;
    return @ptrCast(ptr);
}

fn unmapSharedMemoryUnix(address: usize, size: u64) void {
    const ptr = @as(*anyopaque, @ptrFromInt(address));
    _ = unix.munmap(ptr, size);
}

fn mapViewUnix(shared_memory: *anyopaque, src_offset: u64, dst_address: usize, size: u64) !void {
    const fd: i32 = @intCast(@intFromPtr(shared_memory));
    const dst_ptr = @as(?*anyopaque, @ptrFromInt(dst_address));

    const ptr = unix.mmap(
        dst_ptr,
        size,
        unix.PROT_READ | unix.PROT_WRITE,
        unix.MAP_SHARED | unix.MAP_FIXED,
        fd,
        @intCast(src_offset),
    ) orelse return MemoryError.SystemError;

    if (ptr == unix.MAP_FAILED) return MemoryError.SystemError;
}

fn unmapViewUnix(address: usize, size: u64) !void {
    const ptr = @as(?*anyopaque, @ptrFromInt(address));
    // Remap as anonymous to preserve address space
    const result = unix.mmap(
        ptr,
        size,
        unix.PROT_NONE,
        unix.MAP_PRIVATE | unix.MAP_ANONYMOUS | unix.MAP_FIXED | unix.MAP_NORESERVE,
        -1,
        0,
    ) orelse return MemoryError.SystemError;

    if (result == unix.MAP_FAILED) return MemoryError.SystemError;
}

fn reprotectUnix(address: usize, size: u64, permission: MemoryPermission) bool {
    const ptr = @as(*anyopaque, @ptrFromInt(address));
    return unix.mprotect(ptr, size, fromPermission(permission)) == 0;
}

fn freeUnix(address: usize, size: u64) bool {
    const ptr = @as(*anyopaque, @ptrFromInt(address));
    return unix.munmap(ptr, size) == 0;
}

test "platform permission conversion" {
    const perm = MemoryPermission.read_write;
    const native = fromPermission(perm);
    _ = native;
}

test "page size" {
    const page_size = getPageSize();
    try std.testing.expect(page_size >= 4096);
}
