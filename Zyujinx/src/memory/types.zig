// types.zig - Core memory types and enumerations for Zyujinx memory subsystem

const std = @import("std");

/// Memory access permission control flags
pub const MemoryPermission = packed struct(u8) {
    read: bool = false,
    write: bool = false,
    execute: bool = false,
    _padding: u5 = 0,

    /// No access allowed
    pub const none = MemoryPermission{};
    /// Read-only access
    pub const read_only = MemoryPermission{ .read = true };
    /// Read and write access
    pub const read_write = MemoryPermission{ .read = true, .write = true };
    /// Read and execute access
    pub const read_execute = MemoryPermission{ .read = true, .execute = true };
    /// Full access (read, write, execute)
    pub const read_write_execute = MemoryPermission{ .read = true, .write = true, .execute = true };

    /// Validates that the permission combination is legal
    /// Execute-only permissions are generally not allowed
    pub fn isValid(self: MemoryPermission) bool {
        if (self.execute and !self.read) {
            return false;
        }
        return true;
    }

    /// Converts to integer representation
    pub fn toInt(self: MemoryPermission) u8 {
        return @bitCast(self);
    }

    /// Creates from integer representation
    pub fn fromInt(value: u8) MemoryPermission {
        return @bitCast(value & 0x07); // Mask to only permission bits
    }
};

/// Memory allocation control flags
pub const MemoryAllocationFlags = packed struct(u16) {
    /// Reserve address space without committing physical memory
    reserve: bool = false,
    /// Enable read/write tracking (reserved for future use)
    tracked: bool = false,
    /// Enable mirroring through memory aliasing
    mirrorable: bool = false,
    /// Support mapping views from mirrorable blocks
    view_compatible: bool = false,
    /// Don't map memory (backing storage only)
    no_map: bool = false,
    /// Memory will contain JIT-generated code
    jit: bool = false,
    _padding: u10 = 0,

    /// No special allocation settings
    pub const none = MemoryAllocationFlags{};
};

/// Memory mapping control flags
pub const MemoryMapFlags = packed struct(u16) {
    /// Create private copy-on-write mapping
    private: bool = false,
    _padding: u15 = 0,

    /// Default mapping flags
    pub const none = MemoryMapFlags{};
};

/// Error types for memory operations
pub const MemoryError = error{
    /// Memory allocation failed
    AllocationFailed,
    /// Invalid memory region or parameters
    InvalidRegion,
    /// Memory protection operation failed
    ProtectionFailed,
    /// Operation not supported on this platform
    NotSupported,
    /// Memory is not contiguous
    NotContiguous,
    /// Memory block disposed/freed
    Disposed,
    /// System call failed
    SystemError,
    /// Out of memory
    OutOfMemory,
    /// Invalid permission
    InvalidPermission,
};

/// Memory constants
pub const MemoryConstants = struct {
    /// Default page size (4KB)
    pub const page_size: u64 = 4096;
    /// Maximum chunk size for operations
    pub const max_chunk_size: u64 = 1 << 24; // 16MB
};

/// Memory range structure
pub const MemoryRange = struct {
    address: u64,
    size: u64,

    pub fn init(address: u64, size: u64) MemoryRange {
        return .{ .address = address, .size = size };
    }

    pub fn endAddress(self: MemoryRange) u64 {
        return self.address + self.size;
    }

    pub fn contains(self: MemoryRange, address: u64) bool {
        return address >= self.address and address < self.endAddress();
    }

    pub fn overlaps(self: MemoryRange, other: MemoryRange) bool {
        return self.address < other.endAddress() and other.address < self.endAddress();
    }
};

/// Host memory range (physical address range)
pub const HostMemoryRange = struct {
    pointer: usize,
    size: u64,

    pub fn init(pointer: usize, size: u64) HostMemoryRange {
        return .{ .pointer = pointer, .size = size };
    }
};

test "MemoryPermission flags" {
    const testing = std.testing;

    try testing.expect(MemoryPermission.none.isValid());
    try testing.expect(MemoryPermission.read_only.isValid());
    try testing.expect(MemoryPermission.read_write.isValid());
    try testing.expect(MemoryPermission.read_execute.isValid());

    const exec_only = MemoryPermission{ .execute = true };
    try testing.expect(!exec_only.isValid());

    const rw = MemoryPermission.read_write;
    try testing.expect(rw.read);
    try testing.expect(rw.write);
    try testing.expect(!rw.execute);
}

test "MemoryAllocationFlags" {
    const testing = std.testing;

    const flags = MemoryAllocationFlags{
        .reserve = true,
        .jit = true,
    };

    try testing.expect(flags.reserve);
    try testing.expect(flags.jit);
    try testing.expect(!flags.mirrorable);
}

test "MemoryRange" {
    const testing = std.testing;

    const range = MemoryRange.init(0x1000, 0x1000);
    try testing.expectEqual(@as(u64, 0x2000), range.endAddress());
    try testing.expect(range.contains(0x1000));
    try testing.expect(range.contains(0x1500));
    try testing.expect(!range.contains(0x2000));

    const other = MemoryRange.init(0x1800, 0x1000);
    try testing.expect(range.overlaps(other));
}
