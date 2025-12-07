// GPU Virtual Memory Manager
// Manages the GPU's virtual address space with 2-level page table
// Based on Ryujinx.Graphics.Gpu.Memory.MemoryManager

const std = @import("std");
const Allocator = std.mem.Allocator;

// Page table constants (matching Maxwell GPU architecture)
pub const PT_LVL0_BITS = 14;
pub const PT_LVL1_BITS = 14;
pub const PT_PAGE_BITS = 12;

pub const PT_LVL0_SIZE = 1 << PT_LVL0_BITS; // 16384
pub const PT_LVL1_SIZE = 1 << PT_LVL1_BITS; // 16384
pub const PAGE_SIZE = 1 << PT_PAGE_BITS; // 4096

pub const PT_LVL0_MASK = PT_LVL0_SIZE - 1;
pub const PT_LVL1_MASK = PT_LVL1_SIZE - 1;
pub const PAGE_MASK = PAGE_SIZE - 1;

pub const PT_LVL0_BIT = PT_PAGE_BITS + PT_LVL1_BITS;
pub const PT_LVL1_BIT = PT_PAGE_BITS;
pub const ADDRESS_SPACE_BITS = PT_PAGE_BITS + PT_LVL1_BITS + PT_LVL0_BITS; // 40 bits

pub const PTE_UNMAPPED: u64 = std.math.maxInt(u64);

/// PTE (Page Table Entry) kind
pub const PteKind = enum(u8) {
    Invalid = 0,
    Pitch = 1,
    Z16 = 2,
    Z24S8 = 3,
    X8Z24 = 4,
    S8Z24 = 5,
    ZF32 = 6,
    X8Z24_X16V8S8 = 7,
    ZF32_X24S8 = 8,
    Generic_16BX2 = 9,
    Generic_16BX2_64K = 10,
    Generic_Memory = 0xFE,
};

/// Unmap event arguments
pub const UnmapEventArgs = struct {
    gpu_va: u64,
    size: u64,
};

/// GPU Memory Manager
pub const MemoryManager = struct {
    allocator: Allocator,
    page_table: []?[]u64,
    physical_memory: *PhysicalMemory,
    virtual_range_cache: *VirtualRangeCache,
    counter_cache: *CounterCache,

    // Callbacks for memory unmapping
    unmap_callbacks: std.ArrayList(*const fn (UnmapEventArgs) void),

    pub fn init(allocator: Allocator, physical_memory: *PhysicalMemory, _: u64) !*MemoryManager {
        var self = try allocator.create(MemoryManager);
        errdefer allocator.destroy(self);

        // Allocate level 0 page table
        self.page_table = try allocator.alloc(?[]u64, PT_LVL0_SIZE);
        errdefer allocator.free(self.page_table);

        @memset(self.page_table, null);

        self.allocator = allocator;
        self.physical_memory = physical_memory;
        self.virtual_range_cache = try VirtualRangeCache.init(allocator, self);
        errdefer self.virtual_range_cache.deinit();

        self.counter_cache = try CounterCache.init(allocator);
        errdefer self.counter_cache.deinit();

        self.unmap_callbacks = std.ArrayList(*const fn (UnmapEventArgs) void).init(allocator);

        return self;
    }

    pub fn deinit(self: *MemoryManager) void {
        // Free all level 1 page tables
        for (self.page_table) |maybe_lvl1| {
            if (maybe_lvl1) |lvl1| {
                self.allocator.free(lvl1);
            }
        }
        self.allocator.free(self.page_table);

        self.virtual_range_cache.deinit();
        self.counter_cache.deinit();
        self.unmap_callbacks.deinit();

        self.allocator.destroy(self);
    }

    /// Get page table entry for a GPU virtual address
    pub fn getPte(self: *MemoryManager, gpu_va: u64) u64 {
        const lvl0_index = (gpu_va >> PT_LVL0_BIT) & PT_LVL0_MASK;
        const lvl1_index = (gpu_va >> PT_LVL1_BIT) & PT_LVL1_MASK;

        if (self.page_table[lvl0_index]) |lvl1_table| {
            return lvl1_table[lvl1_index];
        }

        return PTE_UNMAPPED;
    }

    /// Set page table entry for a GPU virtual address
    pub fn setPte(self: *MemoryManager, gpu_va: u64, pte: u64) !void {
        const lvl0_index = (gpu_va >> PT_LVL0_BIT) & PT_LVL0_MASK;
        const lvl1_index = (gpu_va >> PT_LVL1_BIT) & PT_LVL1_MASK;

        // Allocate level 1 table if needed
        if (self.page_table[lvl0_index] == null) {
            const lvl1_table = try self.allocator.alloc(u64, PT_LVL1_SIZE);
            @memset(lvl1_table, PTE_UNMAPPED);
            self.page_table[lvl0_index] = lvl1_table;
        }

        self.page_table[lvl0_index].?[lvl1_index] = pte;
    }

    /// Translate GPU virtual address to physical address
    pub fn translate(self: *MemoryManager, gpu_va: u64) ?u64 {
        const pte = self.getPte(gpu_va & ~@as(u64, PAGE_MASK));
        if (pte == PTE_UNMAPPED) {
            return null;
        }
        return pte + (gpu_va & PAGE_MASK);
    }

    /// Check if a GPU virtual address is mapped
    pub fn isMapped(self: *MemoryManager, gpu_va: u64) bool {
        return self.getPte(gpu_va & ~@as(u64, PAGE_MASK)) != PTE_UNMAPPED;
    }

    /// Check if a range is contiguous in physical memory
    pub fn isContiguous(self: *MemoryManager, gpu_va: u64, size: usize) bool {
        if (size == 0) return true;

        const start_page = gpu_va >> PT_PAGE_BITS;
        const end_page = (gpu_va + size - 1) >> PT_PAGE_BITS;

        if (start_page == end_page) {
            return self.isMapped(gpu_va);
        }

        const first_pte = self.getPte(gpu_va & ~@as(u64, PAGE_MASK));
        if (first_pte == PTE_UNMAPPED) {
            return false;
        }

        var expected_pa = first_pte + PAGE_SIZE;
        var page = start_page + 1;

        while (page <= end_page) : (page += 1) {
            const pte = self.getPte(page << PT_PAGE_BITS);
            if (pte != expected_pa) {
                return false;
            }
            expected_pa += PAGE_SIZE;
        }

        return true;
    }

    /// Map GPU virtual address to physical address
    pub fn map(self: *MemoryManager, gpu_va: u64, physical_addr: u64, size: u64, kind: PteKind) !void {
        _ = kind; // Reserved for future use

        var offset: u64 = 0;
        while (offset < size) : (offset += PAGE_SIZE) {
            const va = gpu_va + offset;
            const pa = physical_addr + offset;
            try self.setPte(va, pa);
        }

        // Update range cache
        try self.virtual_range_cache.addRange(gpu_va, physical_addr, size);
    }

    /// Unmap GPU virtual address range
    pub fn unmap(self: *MemoryManager, gpu_va: u64, size: u64) !void {
        var offset: u64 = 0;
        while (offset < size) : (offset += PAGE_SIZE) {
            const va = gpu_va + offset;
            try self.setPte(va, PTE_UNMAPPED);
        }

        // Update range cache
        try self.virtual_range_cache.removeRange(gpu_va, size);

        // Fire unmap event
        const event = UnmapEventArgs{ .gpu_va = gpu_va, .size = size };
        for (self.unmap_callbacks.items) |callback| {
            callback(event);
        }
    }

    /// Read data from GPU virtual memory
    pub fn read(self: *MemoryManager, comptime T: type, gpu_va: u64) !T {
        const size = @sizeOf(T);

        if (self.isContiguous(gpu_va, size)) {
            const pa = self.translate(gpu_va) orelse return error.Unmapped;
            return self.physical_memory.read(T, pa);
        } else {
            var buffer: [@sizeOf(T)]u8 = undefined;
            try self.readBytes(gpu_va, &buffer);
            return @as(*const T, @ptrCast(@alignCast(&buffer))).*;
        }
    }

    /// Read bytes from GPU virtual memory
    pub fn readBytes(self: *MemoryManager, gpu_va: u64, buffer: []u8) !void {
        var offset: usize = 0;
        var current_va = gpu_va;

        while (offset < buffer.len) {
            const page_offset = current_va & PAGE_MASK;
            const remaining = PAGE_SIZE - page_offset;
            const to_read = @min(remaining, buffer.len - offset);

            const pa = self.translate(current_va) orelse return error.Unmapped;
            try self.physical_memory.readBytes(pa, buffer[offset..][0..to_read]);

            offset += to_read;
            current_va += to_read;
        }
    }

    /// Write data to GPU virtual memory
    pub fn write(self: *MemoryManager, comptime T: type, gpu_va: u64, value: T) !void {
        const size = @sizeOf(T);

        if (self.isContiguous(gpu_va, size)) {
            const pa = self.translate(gpu_va) orelse return error.Unmapped;
            try self.physical_memory.write(T, pa, value);
        } else {
            const bytes = std.mem.asBytes(&value);
            try self.writeBytes(gpu_va, bytes);
        }
    }

    /// Write bytes to GPU virtual memory
    pub fn writeBytes(self: *MemoryManager, gpu_va: u64, data: []const u8) !void {
        var offset: usize = 0;
        var current_va = gpu_va;

        while (offset < data.len) {
            const page_offset = current_va & PAGE_MASK;
            const remaining = PAGE_SIZE - page_offset;
            const to_write = @min(remaining, data.len - offset);

            const pa = self.translate(current_va) orelse return error.Unmapped;
            try self.physical_memory.writeBytes(pa, data[offset..][0..to_write]);

            offset += to_write;
            current_va += to_write;
        }
    }

    /// Validate GPU virtual address
    pub fn validateAddress(_: *MemoryManager, gpu_va: u64) bool {
        return gpu_va < (@as(u64, 1) << ADDRESS_SPACE_BITS);
    }

    /// Get the physical address range for a GPU virtual range
    pub fn getPhysicalRange(self: *MemoryManager, gpu_va: u64, size: u64, out_ranges: *std.ArrayList(PhysicalRange)) !void {
        var offset: u64 = 0;
        var current_va = gpu_va;
        var current_pa: ?u64 = null;
        var range_start_va: u64 = gpu_va;
        var range_start_pa: u64 = 0;

        while (offset < size) {
            const page_offset = current_va & PAGE_MASK;
            const remaining_in_page = PAGE_SIZE - page_offset;
            const chunk_size = @min(remaining_in_page, size - offset);

            const pa = self.translate(current_va);
            if (pa == null) {
                // Gap in mapping - flush current range if any
                if (current_pa != null) {
                    try out_ranges.append(PhysicalRange{
                        .gpu_va = range_start_va,
                        .physical_addr = range_start_pa,
                        .size = offset - (range_start_va - gpu_va),
                    });
                    current_pa = null;
                }
            } else {
                if (current_pa == null) {
                    // Start new range
                    current_pa = pa;
                    range_start_va = current_va;
                    range_start_pa = pa.?;
                } else {
                    // Check if still contiguous
                    const expected_pa = range_start_pa + (current_va - range_start_va);
                    if (pa.? != expected_pa) {
                        // Not contiguous - flush and start new range
                        try out_ranges.append(PhysicalRange{
                            .gpu_va = range_start_va,
                            .physical_addr = range_start_pa,
                            .size = offset - (range_start_va - gpu_va),
                        });
                        range_start_va = current_va;
                        range_start_pa = pa.?;
                    }
                }
            }

            offset += chunk_size;
            current_va += chunk_size;
        }

        // Flush final range
        if (current_pa != null) {
            try out_ranges.append(PhysicalRange{
                .gpu_va = range_start_va,
                .physical_addr = range_start_pa,
                .size = offset - (range_start_va - gpu_va),
            });
        }
    }

    /// Physical address range
    pub const PhysicalRange = struct {
        gpu_va: u64,
        physical_addr: u64,
        size: u64,
    };

    /// Fill memory region with a value
    pub fn fill(self: *MemoryManager, gpu_va: u64, size: u64, value: u8) !void {
        var offset: u64 = 0;
        var current_va = gpu_va;

        while (offset < size) {
            const page_offset = current_va & PAGE_MASK;
            const remaining = PAGE_SIZE - page_offset;
            const to_fill = @min(remaining, size - offset);

            const pa = self.translate(current_va) orelse return error.Unmapped;

            // Fill this chunk
            var i: u64 = 0;
            while (i < to_fill) : (i += 1) {
                try self.physical_memory.write(u8, pa + i, value);
            }

            offset += to_fill;
            current_va += to_fill;
        }
    }

    /// Copy memory from one GPU address to another
    pub fn copy(self: *MemoryManager, dst_va: u64, src_va: u64, size: u64) !void {
        // Use a temporary buffer for the copy
        const buffer_size = @min(size, 4096);
        var buffer = try self.allocator.alloc(u8, buffer_size);
        defer self.allocator.free(buffer);

        var offset: u64 = 0;
        while (offset < size) {
            const chunk_size = @min(buffer_size, size - offset);
            try self.readBytes(src_va + offset, buffer[0..chunk_size]);
            try self.writeBytes(dst_va + offset, buffer[0..chunk_size]);
            offset += chunk_size;
        }
    }

    /// Compare memory regions
    pub fn compare(self: *MemoryManager, va1: u64, va2: u64, size: u64) !bool {
        var offset: u64 = 0;
        while (offset < size) {
            const byte1 = try self.read(u8, va1 + offset);
            const byte2 = try self.read(u8, va2 + offset);
            if (byte1 != byte2) {
                return false;
            }
            offset += 1;
        }
        return true;
    }

    /// Get total mapped size
    pub fn getTotalMappedSize(self: *MemoryManager) u64 {
        var total: u64 = 0;
        for (self.page_table) |maybe_lvl1| {
            if (maybe_lvl1) |lvl1_table| {
                for (lvl1_table) |pte| {
                    if (pte != PTE_UNMAPPED) {
                        total += PAGE_SIZE;
                    }
                }
            }
        }
        return total;
    }

    /// Unmap all memory
    pub fn unmapAll(self: *MemoryManager) !void {
        for (self.page_table, 0..) |maybe_lvl1, i| {
            if (maybe_lvl1) |lvl1_table| {
                for (lvl1_table, 0..) |pte, j| {
                    if (pte != PTE_UNMAPPED) {
                        const gpu_va = (@as(u64, i) << PT_LVL0_BIT) | (@as(u64, j) << PT_LVL1_BIT);
                        try self.unmap(gpu_va, PAGE_SIZE);
                    }
                }
            }
        }
        self.virtual_range_cache.clear();
    }

    /// Register a callback for unmap events
    pub fn registerUnmapCallback(self: *MemoryManager, callback: *const fn (UnmapEventArgs) void) !void {
        try self.unmap_callbacks.append(callback);
    }

    /// Unregister an unmap callback
    pub fn unregisterUnmapCallback(self: *MemoryManager, callback: *const fn (UnmapEventArgs) void) void {
        for (self.unmap_callbacks.items, 0..) |cb, i| {
            if (cb == callback) {
                _ = self.unmap_callbacks.swapRemove(i);
                return;
            }
        }
    }
};

/// Physical Memory implementation
/// Represents the actual physical memory backing for GPU virtual addresses
pub const PhysicalMemory = struct {
    allocator: Allocator,
    memory: std.AutoHashMap(u64, []u8),
    mutex: std.Thread.Mutex,
    block_size: usize,

    // Allocation tracking
    allocated_ranges: std.ArrayList(AllocatedRange),
    next_alloc_addr: u64,
    total_allocated: u64,
    total_freed: u64,
    peak_usage: u64,

    const AllocatedRange = struct {
        addr: u64,
        size: u64,
        in_use: bool,
    };

    pub fn init(allocator: Allocator) !*PhysicalMemory {
        var self = try allocator.create(PhysicalMemory);
        self.allocator = allocator;
        self.memory = std.AutoHashMap(u64, []u8).init(allocator);
        self.mutex = std.Thread.Mutex{};
        self.block_size = PAGE_SIZE;
        self.allocated_ranges = std.ArrayList(AllocatedRange).init(allocator);
        self.next_alloc_addr = 0x1000000; // Start at 16MB
        self.total_allocated = 0;
        self.total_freed = 0;
        self.peak_usage = 0;
        return self;
    }

    pub fn deinit(self: *PhysicalMemory) void {
        var it = self.memory.iterator();
        while (it.next()) |entry| {
            self.allocator.free(entry.value_ptr.*);
        }
        self.memory.deinit();
        self.allocated_ranges.deinit();
        self.allocator.destroy(self);
    }

    fn getBlock(self: *PhysicalMemory, addr: u64) ![]u8 {
        const block_addr = addr & ~@as(u64, self.block_size - 1);

        self.mutex.lock();
        defer self.mutex.unlock();

        if (self.memory.get(block_addr)) |block| {
            return block;
        }

        // Allocate new block
        const new_block = try self.allocator.alloc(u8, self.block_size);
        @memset(new_block, 0);
        try self.memory.put(block_addr, new_block);
        return new_block;
    }

    pub fn read(self: *PhysicalMemory, comptime T: type, addr: u64) T {
        const size = @sizeOf(T);
        const block = self.getBlock(addr) catch return std.mem.zeroes(T);
        const offset = addr & (self.block_size - 1);

        if (offset + size > self.block_size) {
            // Value spans multiple blocks - read byte by byte
            var buffer: [@sizeOf(T)]u8 = undefined;
            self.readBytes(addr, &buffer) catch return std.mem.zeroes(T);
            return @as(*const T, @ptrCast(@alignCast(&buffer))).*;
        }

        return @as(*const T, @ptrCast(@alignCast(&block[offset]))).*;
    }

    pub fn readBytes(self: *PhysicalMemory, addr: u64, buffer: []u8) !void {
        var offset: usize = 0;
        var current_addr = addr;

        while (offset < buffer.len) {
            const block = try self.getBlock(current_addr);
            const block_offset = current_addr & (self.block_size - 1);
            const remaining_in_block = self.block_size - block_offset;
            const to_read = @min(remaining_in_block, buffer.len - offset);

            @memcpy(buffer[offset..][0..to_read], block[block_offset..][0..to_read]);

            offset += to_read;
            current_addr += to_read;
        }
    }

    pub fn write(self: *PhysicalMemory, comptime T: type, addr: u64, value: T) !void {
        const size = @sizeOf(T);
        const block = try self.getBlock(addr);
        const offset = addr & (self.block_size - 1);

        if (offset + size > self.block_size) {
            // Value spans multiple blocks - write byte by byte
            const bytes = std.mem.asBytes(&value);
            try self.writeBytes(addr, bytes);
            return;
        }

        @as(*T, @ptrCast(@alignCast(&block[offset]))).* = value;
    }

    pub fn writeBytes(self: *PhysicalMemory, addr: u64, data: []const u8) !void {
        var offset: usize = 0;
        var current_addr = addr;

        while (offset < data.len) {
            const block = try self.getBlock(current_addr);
            const block_offset = current_addr & (self.block_size - 1);
            const remaining_in_block = self.block_size - block_offset;
            const to_write = @min(remaining_in_block, data.len - offset);

            @memcpy(block[block_offset..][0..to_write], data[offset..][0..to_write]);

            offset += to_write;
            current_addr += to_write;
        }
    }

    pub fn allocPhysical(self: *PhysicalMemory, size: u64) !u64 {
        self.mutex.lock();
        defer self.mutex.unlock();

        // Align size to block size
        const aligned_size = ((size + self.block_size - 1) / self.block_size) * self.block_size;

        // Try to find a free range in already tracked ranges
        for (self.allocated_ranges.items) |*range| {
            if (!range.in_use and range.size >= aligned_size) {
                // Reuse this range
                range.in_use = true;

                // Split if larger than needed
                if (range.size > aligned_size) {
                    const new_range = AllocatedRange{
                        .addr = range.addr + aligned_size,
                        .size = range.size - aligned_size,
                        .in_use = false,
                    };
                    range.size = aligned_size;
                    try self.allocated_ranges.append(new_range);
                }

                // Allocate physical blocks
                var allocated: u64 = 0;
                while (allocated < aligned_size) : (allocated += self.block_size) {
                    const block_addr = range.addr + allocated;
                    if (!self.memory.contains(block_addr)) {
                        const block = try self.allocator.alloc(u8, self.block_size);
                        @memset(block, 0);
                        try self.memory.put(block_addr, block);
                    }
                }

                self.total_allocated += aligned_size;
                self.updatePeakUsage();
                return range.addr;
            }
        }

        // Allocate new range
        const addr = self.next_alloc_addr;
        self.next_alloc_addr += aligned_size;

        // Check for address space overflow
        if (self.next_alloc_addr > 0x1000000000) { // 64GB limit
            return error.OutOfMemory;
        }

        const range = AllocatedRange{
            .addr = addr,
            .size = aligned_size,
            .in_use = true,
        };
        try self.allocated_ranges.append(range);

        // Allocate physical blocks
        var allocated: u64 = 0;
        while (allocated < aligned_size) : (allocated += self.block_size) {
            const block = try self.allocator.alloc(u8, self.block_size);
            @memset(block, 0);
            try self.memory.put(addr + allocated, block);
        }

        self.total_allocated += aligned_size;
        self.updatePeakUsage();
        return addr;
    }

    pub fn free(self: *PhysicalMemory, addr: u64, size: u64) void {
        self.mutex.lock();
        defer self.mutex.unlock();

        // Mark range as free
        for (self.allocated_ranges.items) |*range| {
            if (range.addr == addr and range.size >= size) {
                range.in_use = false;
                self.total_freed += range.size;
                break;
            }
        }

        // Optionally free physical blocks (keep them cached for now)
        // Uncomment to immediately free memory:
        // var offset: u64 = 0;
        // while (offset < size) : (offset += self.block_size) {
        //     const block_addr = addr + offset;
        //     if (self.memory.fetchRemove(block_addr)) |entry| {
        //         self.allocator.free(entry.value);
        //     }
        // }
    }

    fn updatePeakUsage(self: *PhysicalMemory) void {
        const current_usage = self.total_allocated - self.total_freed;
        if (current_usage > self.peak_usage) {
            self.peak_usage = current_usage;
        }
    }

    /// Get memory statistics
    pub fn getStats(self: *PhysicalMemory) MemoryStats {
        self.mutex.lock();
        defer self.mutex.unlock();

        return MemoryStats{
            .total_allocated = self.total_allocated,
            .total_freed = self.total_freed,
            .current_usage = self.total_allocated - self.total_freed,
            .peak_usage = self.peak_usage,
            .block_count = self.memory.count(),
        };
    }

    /// Memory statistics
    pub const MemoryStats = struct {
        total_allocated: u64,
        total_freed: u64,
        current_usage: u64,
        peak_usage: u64,
        block_count: u32,
    };

    /// Check if an address is allocated
    pub fn isAllocated(self: *PhysicalMemory, addr: u64) bool {
        self.mutex.lock();
        defer self.mutex.unlock();

        for (self.allocated_ranges.items) |range| {
            if (range.in_use and addr >= range.addr and addr < range.addr + range.size) {
                return true;
            }
        }
        return false;
    }

    /// Get the size of an allocated range
    pub fn getAllocatedSize(self: *PhysicalMemory, addr: u64) ?u64 {
        self.mutex.lock();
        defer self.mutex.unlock();

        for (self.allocated_ranges.items) |range| {
            if (range.addr == addr and range.in_use) {
                return range.size;
            }
        }
        return null;
    }

    /// Compact memory by merging adjacent free ranges
    pub fn compact(self: *PhysicalMemory) void {
        self.mutex.lock();
        defer self.mutex.unlock();

        // Sort ranges by address
        std.sort.insertion(AllocatedRange, self.allocated_ranges.items, {}, struct {
            fn lessThan(_: void, a: AllocatedRange, b: AllocatedRange) bool {
                return a.addr < b.addr;
            }
        }.lessThan);

        // Merge adjacent free ranges
        var i: usize = 0;
        while (i + 1 < self.allocated_ranges.items.len) {
            const current = &self.allocated_ranges.items[i];
            const next = self.allocated_ranges.items[i + 1];

            if (!current.in_use and !next.in_use and
                current.addr + current.size == next.addr)
            {
                // Merge
                current.size += next.size;
                _ = self.allocated_ranges.orderedRemove(i + 1);
            } else {
                i += 1;
            }
        }
    }
};

/// Virtual range for tracking mapped memory regions
pub const VirtualRange = struct {
    va_start: u64,
    va_end: u64,
    pa_start: u64,
    size: u64,

    pub fn contains(self: VirtualRange, va: u64) bool {
        return va >= self.va_start and va < self.va_end;
    }

    pub fn overlaps(self: VirtualRange, va: u64, size: u64) bool {
        const other_end = va + size;
        return !(other_end <= self.va_start or va >= self.va_end);
    }
};

/// Virtual range cache for optimized range queries
/// Maintains a sorted list of mapped ranges for fast lookups
pub const VirtualRangeCache = struct {
    allocator: Allocator,
    memory_manager: *MemoryManager,
    ranges: std.ArrayList(VirtualRange),
    mutex: std.Thread.Mutex,

    pub fn init(allocator: Allocator, mm: *MemoryManager) !*VirtualRangeCache {
        var self = try allocator.create(VirtualRangeCache);
        self.allocator = allocator;
        self.memory_manager = mm;
        self.ranges = std.ArrayList(VirtualRange).init(allocator);
        self.mutex = std.Thread.Mutex{};
        return self;
    }

    pub fn deinit(self: *VirtualRangeCache) void {
        self.ranges.deinit();
        self.allocator.destroy(self);
    }

    /// Add a new range to the cache
    pub fn addRange(self: *VirtualRangeCache, va: u64, pa: u64, size: u64) !void {
        self.mutex.lock();
        defer self.mutex.unlock();

        const range = VirtualRange{
            .va_start = va,
            .va_end = va + size,
            .pa_start = pa,
            .size = size,
        };

        // Insert in sorted order by va_start
        var insert_pos: usize = 0;
        for (self.ranges.items, 0..) |existing_range, i| {
            if (va < existing_range.va_start) {
                insert_pos = i;
                break;
            }
            insert_pos = i + 1;
        }

        try self.ranges.insert(insert_pos, range);
        try self.mergeRanges();
    }

    /// Remove a range from the cache
    pub fn removeRange(self: *VirtualRangeCache, va: u64, size: u64) !void {
        self.mutex.lock();
        defer self.mutex.unlock();

        const va_end = va + size;
        var i: usize = 0;

        while (i < self.ranges.items.len) {
            const range = self.ranges.items[i];

            if (range.overlaps(va, size)) {
                if (va <= range.va_start and va_end >= range.va_end) {
                    // Completely covered - remove
                    _ = self.ranges.orderedRemove(i);
                    continue;
                } else if (va > range.va_start and va_end < range.va_end) {
                    // Split range
                    const old_end = range.va_end;
                    const old_pa_start = range.pa_start;

                    // Update first part
                    self.ranges.items[i].va_end = va;
                    self.ranges.items[i].size = va - range.va_start;

                    // Add second part
                    const second_range = VirtualRange{
                        .va_start = va_end,
                        .va_end = old_end,
                        .pa_start = old_pa_start + (va_end - range.va_start),
                        .size = old_end - va_end,
                    };
                    try self.ranges.insert(i + 1, second_range);
                    i += 2;
                    continue;
                } else if (va <= range.va_start) {
                    // Trim start
                    const trim_amount = va_end - range.va_start;
                    self.ranges.items[i].va_start = va_end;
                    self.ranges.items[i].pa_start += trim_amount;
                    self.ranges.items[i].size -= trim_amount;
                } else {
                    // Trim end
                    self.ranges.items[i].va_end = va;
                    self.ranges.items[i].size = va - range.va_start;
                }
            }
            i += 1;
        }
    }

    /// Find range containing the given virtual address
    pub fn findRange(self: *VirtualRangeCache, va: u64) ?VirtualRange {
        self.mutex.lock();
        defer self.mutex.unlock();

        // Binary search
        var left: usize = 0;
        var right: usize = self.ranges.items.len;

        while (left < right) {
            const mid = (left + right) / 2;
            const range = self.ranges.items[mid];

            if (range.contains(va)) {
                return range;
            } else if (va < range.va_start) {
                right = mid;
            } else {
                left = mid + 1;
            }
        }

        return null;
    }

    /// Get all ranges overlapping with the given range
    pub fn getOverlappingRanges(self: *VirtualRangeCache, va: u64, size: u64, out: *std.ArrayList(VirtualRange)) !void {
        self.mutex.lock();
        defer self.mutex.unlock();

        for (self.ranges.items) |range| {
            if (range.overlaps(va, size)) {
                try out.append(range);
            }
        }
    }

    /// Merge adjacent and overlapping ranges
    fn mergeRanges(self: *VirtualRangeCache) !void {
        if (self.ranges.items.len <= 1) return;

        var i: usize = 0;
        while (i < self.ranges.items.len - 1) {
            const current = self.ranges.items[i];
            const next = self.ranges.items[i + 1];

            // Check if ranges are adjacent and contiguous in physical memory
            if (current.va_end == next.va_start and
                current.pa_start + current.size == next.pa_start)
            {
                // Merge ranges
                self.ranges.items[i].va_end = next.va_end;
                self.ranges.items[i].size += next.size;
                _ = self.ranges.orderedRemove(i + 1);
            } else {
                i += 1;
            }
        }
    }

    /// Clear all cached ranges
    pub fn clear(self: *VirtualRangeCache) void {
        self.mutex.lock();
        defer self.mutex.unlock();
        self.ranges.clearRetainingCapacity();
    }
};

/// GPU counter type
pub const CounterType = enum(u8) {
    SamplesPassed,
    PrimitivesGenerated,
    TransformFeedbackPrimitivesWritten,
    VerticesSubmitted,
    PrimitivesSubmitted,
    VertexShaderInvocations,
    TessControlShaderPatches,
    TessEvaluationShaderInvocations,
    GeometryShaderInvocations,
    GeometryShaderPrimitives,
    FragmentShaderInvocations,
    ComputeShaderInvocations,
};

/// GPU counter data
pub const Counter = struct {
    counter_type: CounterType,
    value: u64,
    active: bool,
    address: u64,

    pub fn init(counter_type: CounterType, address: u64) Counter {
        return .{
            .counter_type = counter_type,
            .value = 0,
            .active = false,
            .address = address,
        };
    }
};

/// GPU counter cache
/// Manages GPU performance counters and queries
pub const CounterCache = struct {
    allocator: Allocator,
    counters: std.AutoHashMap(u64, Counter),
    active_counters: std.ArrayList(u64),
    mutex: std.Thread.Mutex,

    pub fn init(allocator: Allocator) !*CounterCache {
        var self = try allocator.create(CounterCache);
        self.allocator = allocator;
        self.counters = std.AutoHashMap(u64, Counter).init(allocator);
        self.active_counters = std.ArrayList(u64).init(allocator);
        self.mutex = std.Thread.Mutex{};
        return self;
    }

    pub fn deinit(self: *CounterCache) void {
        self.counters.deinit();
        self.active_counters.deinit();
        self.allocator.destroy(self);
    }

    /// Add a new counter
    pub fn addCounter(self: *CounterCache, address: u64, counter_type: CounterType) !void {
        self.mutex.lock();
        defer self.mutex.unlock();

        const counter = Counter.init(counter_type, address);
        try self.counters.put(address, counter);
    }

    /// Remove a counter
    pub fn removeCounter(self: *CounterCache, address: u64) void {
        self.mutex.lock();
        defer self.mutex.unlock();

        _ = self.counters.remove(address);

        // Remove from active list if present
        for (self.active_counters.items, 0..) |active_addr, i| {
            if (active_addr == address) {
                _ = self.active_counters.swapRemove(i);
                break;
            }
        }
    }

    /// Start a counter query
    pub fn beginCounter(self: *CounterCache, address: u64) !void {
        self.mutex.lock();
        defer self.mutex.unlock();

        if (self.counters.getPtr(address)) |counter| {
            counter.active = true;
            counter.value = 0;
            try self.active_counters.append(address);
        } else {
            return error.CounterNotFound;
        }
    }

    /// End a counter query
    pub fn endCounter(self: *CounterCache, address: u64) !u64 {
        self.mutex.lock();
        defer self.mutex.unlock();

        if (self.counters.getPtr(address)) |counter| {
            counter.active = false;

            // Remove from active list
            for (self.active_counters.items, 0..) |active_addr, i| {
                if (active_addr == address) {
                    _ = self.active_counters.swapRemove(i);
                    break;
                }
            }

            return counter.value;
        }
        return error.CounterNotFound;
    }

    /// Increment a counter value
    pub fn incrementCounter(self: *CounterCache, address: u64, amount: u64) !void {
        self.mutex.lock();
        defer self.mutex.unlock();

        if (self.counters.getPtr(address)) |counter| {
            if (counter.active) {
                counter.value += amount;
            }
        }
    }

    /// Get counter value
    pub fn getCounterValue(self: *CounterCache, address: u64) ?u64 {
        self.mutex.lock();
        defer self.mutex.unlock();

        if (self.counters.get(address)) |counter| {
            return counter.value;
        }
        return null;
    }

    /// Check if counter is active
    pub fn isCounterActive(self: *CounterCache, address: u64) bool {
        self.mutex.lock();
        defer self.mutex.unlock();

        if (self.counters.get(address)) |counter| {
            return counter.active;
        }
        return false;
    }

    /// Get all active counters of a specific type
    pub fn getActiveCountersByType(self: *CounterCache, counter_type: CounterType, out: *std.ArrayList(u64)) !void {
        self.mutex.lock();
        defer self.mutex.unlock();

        for (self.active_counters.items) |addr| {
            if (self.counters.get(addr)) |counter| {
                if (counter.counter_type == counter_type and counter.active) {
                    try out.append(addr);
                }
            }
        }
    }

    /// Reset all counters
    pub fn reset(self: *CounterCache) void {
        self.mutex.lock();
        defer self.mutex.unlock();

        var it = self.counters.valueIterator();
        while (it.next()) |counter| {
            counter.value = 0;
            counter.active = false;
        }
        self.active_counters.clearRetainingCapacity();
    }
};

// Debugging and validation utilities
const MemoryManagerDebug = struct {
    /// Dump memory map for debugging
    pub fn dumpMemoryMap(mm: *MemoryManager, writer: anytype) !void {
        try writer.writeAll("=== GPU Memory Map ===\n");

        var mapped_count: u64 = 0;
        var total_size: u64 = 0;

        for (mm.page_table, 0..) |maybe_lvl1, i| {
            if (maybe_lvl1) |lvl1_table| {
                for (lvl1_table, 0..) |pte, j| {
                    if (pte != PTE_UNMAPPED) {
                        const gpu_va = (@as(u64, i) << PT_LVL0_BIT) | (@as(u64, j) << PT_LVL1_BIT);
                        try writer.print("VA: 0x{x:0>12} -> PA: 0x{x:0>12}\n", .{ gpu_va, pte });
                        mapped_count += 1;
                        total_size += PAGE_SIZE;
                    }
                }
            }
        }

        try writer.print("\nTotal mapped pages: {}\n", .{mapped_count});
        try writer.print("Total mapped size: {} bytes ({} KB)\n", .{ total_size, total_size / 1024 });
    }

    /// Validate memory manager state
    pub fn validate(mm: *MemoryManager) !void {
        // Check for invalid PTEs
        for (mm.page_table) |maybe_lvl1| {
            if (maybe_lvl1) |lvl1_table| {
                for (lvl1_table) |pte| {
                    if (pte != PTE_UNMAPPED) {
                        // PTE should be page-aligned
                        if ((pte & PAGE_MASK) != 0) {
                            return error.InvalidPTE;
                        }
                    }
                }
            }
        }

        // Validate virtual range cache consistency
        for (mm.virtual_range_cache.ranges.items) |range| {
            // Check that range is properly mapped
            var offset: u64 = 0;
            while (offset < range.size) : (offset += PAGE_SIZE) {
                if (!mm.isMapped(range.va_start + offset)) {
                    return error.CacheInconsistency;
                }
            }
        }
    }

    /// Get detailed statistics
    pub fn getDetailedStats(mm: *MemoryManager) DetailedStats {
        var stats = DetailedStats{
            .total_pages_mapped = 0,
            .level0_tables_allocated = 0,
            .level1_tables_allocated = 0,
            .virtual_ranges_cached = mm.virtual_range_cache.ranges.items.len,
            .active_counters = mm.counter_cache.active_counters.items.len,
            .unmap_callbacks = mm.unmap_callbacks.items.len,
        };

        for (mm.page_table) |maybe_lvl1| {
            if (maybe_lvl1) |lvl1_table| {
                stats.level1_tables_allocated += 1;
                for (lvl1_table) |pte| {
                    if (pte != PTE_UNMAPPED) {
                        stats.total_pages_mapped += 1;
                    }
                }
            }
        }
        stats.level0_tables_allocated = 1; // Always 1 for level 0

        return stats;
    }

    pub const DetailedStats = struct {
        total_pages_mapped: u64,
        level0_tables_allocated: u64,
        level1_tables_allocated: u64,
        virtual_ranges_cached: usize,
        active_counters: usize,
        unmap_callbacks: usize,
    };
};

// Tests
test "MemoryManager - basic allocation" {
    const testing = std.testing;

    var physical_memory = try PhysicalMemory.init(testing.allocator);
    defer physical_memory.deinit();
    var mm = try MemoryManager.init(testing.allocator, physical_memory, 4 * 1024 * 1024 * 1024);
    defer mm.deinit();

    // Initially unmapped
    try testing.expect(!mm.isMapped(0x1000));

    // Map a page
    try mm.map(0x1000, 0x10000, PAGE_SIZE, .Generic_Memory);

    // Now should be mapped
    try testing.expect(mm.isMapped(0x1000));

    // Translation should work
    const pa = mm.translate(0x1000);
    try testing.expectEqual(@as(?u64, 0x10000), pa);

    // Unmap
    try mm.unmap(0x1000, PAGE_SIZE);

    // Should be unmapped again
    try testing.expect(!mm.isMapped(0x1000));
}

test "MemoryManager - contiguous check" {
    const testing = std.testing;

    var physical_memory = try PhysicalMemory.init(testing.allocator);
    defer physical_memory.deinit();
    var mm = try MemoryManager.init(testing.allocator, physical_memory, 4 * 1024 * 1024 * 1024);
    defer mm.deinit();

    // Map contiguous pages
    try mm.map(0x1000, 0x10000, PAGE_SIZE * 2, .Generic_Memory);

    // Should be contiguous
    try testing.expect(mm.isContiguous(0x1000, PAGE_SIZE * 2));

    // Map non-contiguous
    try mm.map(0x3000, 0x30000, PAGE_SIZE, .Generic_Memory);

    // Should not be contiguous across gap
    try testing.expect(!mm.isContiguous(0x1000, PAGE_SIZE * 3));
}

test "MemoryManager - read/write operations" {
    const testing = std.testing;

    var physical_memory = try PhysicalMemory.init(testing.allocator);
    defer physical_memory.deinit();
    var mm = try MemoryManager.init(testing.allocator, physical_memory, 4 * 1024 * 1024 * 1024);
    defer mm.deinit();

    // Allocate and map physical memory
    const pa = try physical_memory.allocPhysical(PAGE_SIZE);
    try mm.map(0x1000, pa, PAGE_SIZE, .Generic_Memory);

    // Test u32 write/read
    try mm.write(u32, 0x1000, 0xDEADBEEF);
    const value = try mm.read(u32, 0x1000);
    try testing.expectEqual(@as(u32, 0xDEADBEEF), value);

    // Test bytes write/read
    const test_data = "Hello GPU!";
    try mm.writeBytes(0x1100, test_data);
    var buffer: [10]u8 = undefined;
    try mm.readBytes(0x1100, &buffer);
    try testing.expectEqualStrings(test_data, &buffer);
}

test "MemoryManager - bulk operations" {
    const testing = std.testing;

    var physical_memory = try PhysicalMemory.init(testing.allocator);
    defer physical_memory.deinit();
    var mm = try MemoryManager.init(testing.allocator, physical_memory, 4 * 1024 * 1024 * 1024);
    defer mm.deinit();

    // Allocate and map physical memory
    const pa = try physical_memory.allocPhysical(PAGE_SIZE * 4);
    try mm.map(0x1000, pa, PAGE_SIZE * 4, .Generic_Memory);

    // Test fill
    try mm.fill(0x1000, 256, 0xAA);
    for (0..256) |i| {
        const val = try mm.read(u8, 0x1000 + i);
        try testing.expectEqual(@as(u8, 0xAA), val);
    }

    // Test copy
    try mm.fill(0x2000, 256, 0xBB);
    try mm.copy(0x3000, 0x2000, 256);
    try testing.expect(try mm.compare(0x2000, 0x3000, 256));
}

test "PhysicalMemory - allocation and reuse" {
    const testing = std.testing;

    var physical_memory = try PhysicalMemory.init(testing.allocator);
    defer physical_memory.deinit();

    // Allocate
    const addr1 = try physical_memory.allocPhysical(PAGE_SIZE * 4);
    try testing.expect(physical_memory.isAllocated(addr1));
    try testing.expectEqual(@as(?u64, PAGE_SIZE * 4), physical_memory.getAllocatedSize(addr1));

    // Free
    physical_memory.free(addr1, PAGE_SIZE * 4);

    // Should be able to reuse
    const addr2 = try physical_memory.allocPhysical(PAGE_SIZE * 2);
    try testing.expectEqual(addr1, addr2); // Should reuse the freed space

    // Stats
    const stats = physical_memory.getStats();
    try testing.expect(stats.total_allocated > 0);
}

test "VirtualRangeCache - range management" {
    const testing = std.testing;

    var physical_memory = try PhysicalMemory.init(testing.allocator);
    defer physical_memory.deinit();
    var mm = try MemoryManager.init(testing.allocator, physical_memory, 4 * 1024 * 1024 * 1024);
    defer mm.deinit();

    // Add ranges
    try mm.virtual_range_cache.addRange(0x1000, 0x10000, PAGE_SIZE);
    try mm.virtual_range_cache.addRange(0x2000, 0x20000, PAGE_SIZE);

    // Find range
    const range = mm.virtual_range_cache.findRange(0x1000);
    try testing.expect(range != null);
    try testing.expectEqual(@as(u64, 0x10000), range.?.pa_start);

    // Get overlapping ranges
    var overlapping = std.ArrayList(VirtualRange).init(testing.allocator);
    defer overlapping.deinit();
    try mm.virtual_range_cache.getOverlappingRanges(0x1000, PAGE_SIZE * 2, &overlapping);
    try testing.expectEqual(@as(usize, 2), overlapping.items.len);
}

test "CounterCache - counter management" {
    const testing = std.testing;

    var counter_cache = try CounterCache.init(testing.allocator);
    defer counter_cache.deinit();

    // Add counter
    try counter_cache.addCounter(0x1000, .SamplesPassed);

    // Begin counter
    try counter_cache.beginCounter(0x1000);
    try testing.expect(counter_cache.isCounterActive(0x1000));

    // Increment
    try counter_cache.incrementCounter(0x1000, 42);
    try counter_cache.incrementCounter(0x1000, 8);

    // End counter
    const value = try counter_cache.endCounter(0x1000);
    try testing.expectEqual(@as(u64, 50), value);
    try testing.expect(!counter_cache.isCounterActive(0x1000));
}
