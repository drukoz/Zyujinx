const std = @import("std");

/// Memory management module for Zyujinx
/// Handles virtual memory mapping, protection, and tracking

// Core memory types and interfaces
pub const MemoryBlock = @import("memory_block.zig").MemoryBlock;
pub const MemoryPermission = @import("types.zig").MemoryPermission;
pub const MemoryAllocationFlags = @import("types.zig").MemoryAllocationFlags;
pub const MemoryMapFlags = @import("types.zig").MemoryMapFlags;
pub const MemoryError = @import("types.zig").MemoryError;

// Memory managers
pub const MemoryManager = @import("memory_manager.zig").MemoryManager;
pub const VirtualMemoryManager = @import("virtual_memory_manager.zig").VirtualMemoryManager;

// Tier 3 additions - simplified memory for emulator core
pub const PhysicalMemory = @import("physical_memory.zig").PhysicalMemory;
pub const VirtualMemory = @import("virtual_memory.zig").VirtualMemory;

// Platform-specific implementations
pub const platform = @import("platform.zig");

// Memory tracking
pub const tracking = @import("tracking.zig");

test "memory module" {
    _ = @import("types.zig");
    _ = @import("memory_block.zig");
    _ = @import("memory_manager.zig");
    _ = @import("platform.zig");
}
