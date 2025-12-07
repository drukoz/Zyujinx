// HLE memory type re-exports
// Provides Horizon-facing aliases for the shared memory permission definitions

const memory = @import("memory");

pub const MemoryPermission = memory.MemoryPermission;
pub const MemoryAllocationFlags = memory.MemoryAllocationFlags;
pub const MemoryMapFlags = memory.MemoryMapFlags;
pub const MemoryError = memory.MemoryError;
pub const MemoryConstants = memory.MemoryConstants;
pub const MemoryRange = memory.MemoryRange;
pub const HostMemoryRange = memory.HostMemoryRange;
