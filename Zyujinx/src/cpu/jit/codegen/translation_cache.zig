// translation_cache.zig - Cache for compiled native code

const std = @import("std");
const CodeGenerator = @import("code_generator.zig").CodeGenerator;
const CompiledFunction = @import("code_generator.zig").CompiledFunction;

/// Function pointer type for compiled code
pub const ExecutableFunction = *const fn (ctx: *anyopaque) callconv(.C) void;

/// Cache entry for a translated function
const CacheEntry = struct {
    guest_address: u64,
    compiled: CompiledFunction,
    executable: ?ExecutableFunction,
    hit_count: usize,
    last_used: i64,

    pub fn init(guest_address: u64, compiled: CompiledFunction) CacheEntry {
        return .{
            .guest_address = guest_address,
            .compiled = compiled,
            .executable = null,
            .hit_count = 0,
            .last_used = std.time.timestamp(),
        };
    }

    pub fn deinit(self: *CacheEntry, allocator: std.mem.Allocator) void {
        self.compiled.deinit(allocator);
    }
};

/// Translation cache with eviction policy
pub const TranslationCache = struct {
    allocator: std.mem.Allocator,
    entries: std.AutoHashMap(u64, *CacheEntry),
    max_entries: usize,
    total_hits: usize,
    total_misses: usize,

    const DEFAULT_MAX_ENTRIES = 4096;

    pub fn init(allocator: std.mem.Allocator) TranslationCache {
        return .{
            .allocator = allocator,
            .entries = std.AutoHashMap(u64, *CacheEntry).init(allocator),
            .max_entries = DEFAULT_MAX_ENTRIES,
            .total_hits = 0,
            .total_misses = 0,
        };
    }

    pub fn deinit(self: *TranslationCache) void {
        var it = self.entries.valueIterator();
        while (it.next()) |entry| {
            entry.*.deinit(self.allocator);
            self.allocator.destroy(entry.*);
        }
        self.entries.deinit();
    }

    /// Lookup compiled code for guest address
    pub fn lookup(self: *TranslationCache, guest_address: u64) ?ExecutableFunction {
        if (self.entries.get(guest_address)) |entry| {
            entry.hit_count += 1;
            entry.last_used = std.time.timestamp();
            self.total_hits += 1;
            return entry.executable;
        }
        self.total_misses += 1;
        return null;
    }

    /// Add compiled function to cache
    pub fn insert(self: *TranslationCache, guest_address: u64, compiled: CompiledFunction) !void {
        // Check if cache is full
        if (self.entries.count() >= self.max_entries) {
            try self.evict();
        }

        const entry = try self.allocator.create(CacheEntry);
        entry.* = CacheEntry.init(guest_address, compiled);

        // Make code executable
        entry.executable = try self.makeExecutable(entry.compiled.code);

        try self.entries.put(guest_address, entry);
    }

    /// Remove entry from cache
    pub fn remove(self: *TranslationCache, guest_address: u64) void {
        if (self.entries.fetchRemove(guest_address)) |kv| {
            kv.value.deinit(self.allocator);
            self.allocator.destroy(kv.value);
        }
    }

    /// Clear all entries
    pub fn clear(self: *TranslationCache) void {
        var it = self.entries.valueIterator();
        while (it.next()) |entry| {
            entry.*.deinit(self.allocator);
            self.allocator.destroy(entry.*);
        }
        self.entries.clearRetainingCapacity();
        self.total_hits = 0;
        self.total_misses = 0;
    }

    /// Evict least recently used entry
    fn evict(self: *TranslationCache) !void {
        var oldest_address: ?u64 = null;
        var oldest_time: i64 = std.math.maxInt(i64);

        var it = self.entries.iterator();
        while (it.next()) |entry| {
            if (entry.value_ptr.*.last_used < oldest_time) {
                oldest_time = entry.value_ptr.*.last_used;
                oldest_address = entry.key_ptr.*;
            }
        }

        if (oldest_address) |addr| {
            self.remove(addr);
        }
    }

    /// Make code buffer executable
    fn makeExecutable(self: *TranslationCache, code: []u8) !ExecutableFunction {
        _ = self;

        // Platform-specific memory protection
        if (@import("builtin").os.tag == .macos or @import("builtin").os.tag == .linux) {
            const c = @cImport({
                @cInclude("sys/mman.h");
            });

            const page_size: usize = 4096; // System page size
            const aligned_addr = @intFromPtr(code.ptr) & ~(page_size - 1);
            const aligned_size = std.mem.alignForward(usize, code.len, page_size);

            const result = c.mprotect(
                @ptrFromInt(aligned_addr),
                aligned_size,
                c.PROT_READ | c.PROT_EXEC,
            );

            if (result != 0) {
                return error.MemoryProtectFailed;
            }
        } else if (@import("builtin").os.tag == .windows) {
            const windows = std.os.windows;
            var old_protect: windows.DWORD = undefined;

            const result = windows.kernel32.VirtualProtect(
                code.ptr,
                code.len,
                windows.PAGE_EXECUTE_READ,
                &old_protect,
            );

            if (result == 0) {
                return error.MemoryProtectFailed;
            }
        }

        return @ptrCast(@alignCast(code.ptr));
    }

    /// Get cache statistics
    pub fn getStats(self: *TranslationCache) CacheStats {
        return .{
            .entries = self.entries.count(),
            .max_entries = self.max_entries,
            .total_hits = self.total_hits,
            .total_misses = self.total_misses,
            .hit_rate = if (self.total_hits + self.total_misses > 0)
                @as(f64, @floatFromInt(self.total_hits)) / @as(f64, @floatFromInt(self.total_hits + self.total_misses))
            else
                0.0,
        };
    }

    /// Invalidate entries in a range
    pub fn invalidateRange(self: *TranslationCache, start: u64, end: u64) void {
        var to_remove = std.ArrayList(u64).init(self.allocator);
        defer to_remove.deinit();

        var it = self.entries.iterator();
        while (it.next()) |entry| {
            const addr = entry.key_ptr.*;
            if (addr >= start and addr < end) {
                to_remove.append(addr) catch continue;
            }
        }

        for (to_remove.items) |addr| {
            self.remove(addr);
        }
    }

    /// Get total memory usage of cached code
    pub fn getMemoryUsage(self: *TranslationCache) usize {
        var total: usize = 0;
        var it = self.entries.valueIterator();
        while (it.next()) |entry| {
            total += entry.*.compiled.code.len;
        }
        return total;
    }

    /// Callback function for iterating cache entries
    pub const IteratorCallback = *const fn (address: u64, compiled: *const CompiledFunction, user_data: ?*anyopaque) anyerror!void;

    /// Iterate over all cache entries
    /// Calls the callback function for each entry with the guest address and compiled function
    pub fn iterate(self: *TranslationCache, callback: IteratorCallback, user_data: ?*anyopaque) !void {
        var it = self.entries.iterator();
        while (it.next()) |entry| {
            const address = entry.key_ptr.*;
            const cache_entry = entry.value_ptr.*;
            try callback(address, &cache_entry.compiled, user_data);
        }
    }
};

/// Cache statistics
pub const CacheStats = struct {
    entries: usize,
    max_entries: usize,
    total_hits: usize,
    total_misses: usize,
    hit_rate: f64,
};

test "TranslationCache basic operations" {
    var cache = TranslationCache.init(std.testing.allocator);
    defer cache.deinit();

    const stats = cache.getStats();
    try std.testing.expect(stats.entries == 0);
    try std.testing.expect(stats.hit_rate == 0.0);
}

test "TranslationCache lookup miss" {
    var cache = TranslationCache.init(std.testing.allocator);
    defer cache.deinit();

    const result = cache.lookup(0x1000);
    try std.testing.expect(result == null);

    const stats = cache.getStats();
    try std.testing.expect(stats.total_misses == 1);
}

test "TranslationCache clear" {
    var cache = TranslationCache.init(std.testing.allocator);
    defer cache.deinit();

    cache.clear();
    const stats = cache.getStats();
    try std.testing.expect(stats.entries == 0);
}
