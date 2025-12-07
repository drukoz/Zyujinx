const std = @import("std");
const types = @import("types.zig");
const Thread = std.Thread;
const Mutex = std.Thread.Mutex;
const Condition = std.Thread.Condition;

/// Statistics for shader cache performance monitoring
pub const CacheStats = struct {
    entry_count: usize,
    total_size_bytes: usize,
    max_size_bytes: usize,
    total_accesses: u64,
    total_compilation_time_ns: u64,
    queue_size: usize,
};

pub const ShaderCacheKey = struct {
    stage: types.ShaderStage,
    code_hash: u64,
    flags: u32,
    specialization_constants: [8]u32, // Track up to 8 specialization constants

    pub fn init(stage: types.ShaderStage, code_hash: u64, flags: u32) ShaderCacheKey {
        return .{
            .stage = stage,
            .code_hash = code_hash,
            .flags = flags,
            .specialization_constants = [_]u32{0} ** 8,
        };
    }

    pub fn hash(self: ShaderCacheKey) u64 {
        var hasher = std.hash.Wyhash.init(0);
        hasher.update(std.mem.asBytes(&self.stage));
        hasher.update(std.mem.asBytes(&self.code_hash));
        hasher.update(std.mem.asBytes(&self.flags));
        hasher.update(std.mem.asBytes(&self.specialization_constants));
        return hasher.final();
    }

    pub fn eql(a: ShaderCacheKey, b: ShaderCacheKey) bool {
        return a.stage == b.stage and
            a.code_hash == b.code_hash and
            a.flags == b.flags and
            std.mem.eql(u32, &a.specialization_constants, &b.specialization_constants);
    }
};

pub const CachedShader = struct {
    glsl_source: ?[]const u8,
    spirv_binary: ?[]const u8,
    uniforms: std.ArrayList(types.BufferDescriptor),
    textures: std.ArrayList(types.TextureDescriptor),
    timestamp: i64,
    access_count: u64, // For LRU tracking
    compilation_time_ns: u64, // Performance tracking

    pub fn init(allocator: std.mem.Allocator) CachedShader {
        return .{
            .glsl_source = null,
            .spirv_binary = null,
            .uniforms = std.ArrayList(types.BufferDescriptor).init(allocator),
            .textures = std.ArrayList(types.TextureDescriptor).init(allocator),
            .timestamp = std.time.timestamp(),
            .access_count = 0,
            .compilation_time_ns = 0,
        };
    }

    pub fn deinit(self: *CachedShader, allocator: std.mem.Allocator) void {
        if (self.glsl_source) |glsl| {
            allocator.free(glsl);
        }
        if (self.spirv_binary) |spirv| {
            allocator.free(spirv);
        }
        self.uniforms.deinit();
        self.textures.deinit();
    }

    pub fn touch(self: *CachedShader) void {
        self.timestamp = std.time.timestamp();
        self.access_count += 1;
    }
};

/// Compilation job for async shader compilation
pub const CompilationJob = struct {
    key: ShaderCacheKey,
    source_code: []const u8,
    priority: u8,
    callback: ?*const fn (*CachedShader) void,
};

/// Async compilation queue with worker threads
pub const CompilationQueue = struct {
    allocator: std.mem.Allocator,
    queue: std.ArrayList(CompilationJob),
    mutex: Mutex,
    condition: Condition,
    workers: []Thread,
    running: bool,
    cache: *ShaderCache,

    pub fn init(allocator: std.mem.Allocator, worker_count: usize, cache: *ShaderCache) !CompilationQueue {
        var self = CompilationQueue{
            .allocator = allocator,
            .queue = std.ArrayList(CompilationJob).init(allocator),
            .mutex = .{},
            .condition = .{},
            .workers = try allocator.alloc(Thread, worker_count),
            .running = true,
            .cache = cache,
        };

        // Start worker threads
        for (self.workers, 0..) |*worker, i| {
            worker.* = try Thread.spawn(.{}, workerThread, .{ &self, i });
        }

        return self;
    }

    pub fn deinit(self: *CompilationQueue) void {
        // Signal shutdown
        {
            self.mutex.lock();
            defer self.mutex.unlock();
            self.running = false;
            self.condition.broadcast();
        }

        // Wait for workers to finish
        for (self.workers) |worker| {
            worker.join();
        }

        self.allocator.free(self.workers);

        // Clear remaining jobs
        for (self.queue.items) |job| {
            self.allocator.free(job.source_code);
        }
        self.queue.deinit();
    }

    pub fn enqueue(self: *CompilationQueue, job: CompilationJob) !void {
        self.mutex.lock();
        defer self.mutex.unlock();

        try self.queue.append(job);
        self.condition.signal();
    }

    pub fn getQueueSize(self: *CompilationQueue) usize {
        self.mutex.lock();
        defer self.mutex.unlock();
        return self.queue.items.len;
    }

    fn workerThread(self: *CompilationQueue, worker_id: usize) void {
        _ = worker_id;

        while (true) {
            // Get next job
            const job = blk: {
                self.mutex.lock();
                defer self.mutex.unlock();

                while (self.running and self.queue.items.len == 0) {
                    self.condition.wait(&self.mutex);
                }

                if (!self.running) break;

                if (self.queue.items.len > 0) {
                    // Sort by priority (higher priority first)
                    std.mem.sort(CompilationJob, self.queue.items, {}, compareJobPriority);
                    break :blk self.queue.pop();
                }

                continue;
            };

            // Compile shader (outside lock)
            self.compileShader(job) catch |err| {
                std.log.err("Shader compilation failed: {}", .{err});
            };

            self.allocator.free(job.source_code);
        }
    }

    fn compareJobPriority(_: void, a: CompilationJob, b: CompilationJob) bool {
        return a.priority > b.priority;
    }

    fn compileShader(self: *CompilationQueue, job: CompilationJob) !void {
        const start_time = std.time.nanoTimestamp();

        // TODO: Actual shader compilation
        // For now, just create a placeholder
        var cached = CachedShader.init(self.allocator);
        cached.glsl_source = try self.allocator.dupe(u8, job.source_code);
        cached.compilation_time_ns = @intCast(std.time.nanoTimestamp() - start_time);

        // Store in cache
        try self.cache.put(job.key, cached);

        // Call callback if provided
        if (job.callback) |callback| {
            callback(&cached);
        }
    }
};

pub const ShaderCache = struct {
    allocator: std.mem.Allocator,
    cache_dir: []const u8,
    cache_map: std.AutoHashMap(u64, CachedShader),
    max_cache_size: usize,
    current_size: usize,
    mutex: Mutex, // Thread safety
    compilation_queue: ?*CompilationQueue,
    cache_version: u32,

    const CACHE_VERSION = 2; // Increment when format changes
    const CACHE_MAGIC = 0x53484452; // "SHDR"

    pub fn init(allocator: std.mem.Allocator, cache_directory: []const u8, max_size: usize) !ShaderCache {
        // Ensure cache directory exists
        std.fs.cwd().makePath(cache_directory) catch |err| {
            if (err != error.PathAlreadyExists) return err;
        };

        var self = ShaderCache{
            .allocator = allocator,
            .cache_dir = try allocator.dupe(u8, cache_directory),
            .cache_map = std.AutoHashMap(u64, CachedShader).init(allocator),
            .max_cache_size = max_size,
            .current_size = 0,
            .mutex = .{},
            .compilation_queue = null,
            .cache_version = CACHE_VERSION,
        };

        // Try to load existing cache from disk
        self.loadAllFromDisk() catch |err| {
            std.log.warn("Failed to load shader cache: {}", .{err});
        };

        return self;
    }

    pub fn enableAsyncCompilation(self: *ShaderCache, worker_count: usize) !void {
        if (self.compilation_queue == null) {
            const queue = try self.allocator.create(CompilationQueue);
            queue.* = try CompilationQueue.init(self.allocator, worker_count, self);
            self.compilation_queue = queue;
        }
    }

    pub fn deinit(self: *ShaderCache) void {
        if (self.compilation_queue) |queue| {
            queue.deinit();
            self.allocator.destroy(queue);
        }

        var it = self.cache_map.valueIterator();
        while (it.next()) |cached| {
            var mutable = cached.*;
            mutable.deinit(self.allocator);
        }
        self.cache_map.deinit();
        self.allocator.free(self.cache_dir);
    }

    pub fn get(self: *ShaderCache, key: ShaderCacheKey) ?*CachedShader {
        self.mutex.lock();
        defer self.mutex.unlock();

        const hash_key = key.hash();
        if (self.cache_map.getPtr(hash_key)) |shader| {
            shader.touch();
            return shader;
        }
        return null;
    }

    pub fn getOrCompile(self: *ShaderCache, key: ShaderCacheKey, source_code: []const u8) !*CachedShader {
        // Try to get from cache first
        if (self.get(key)) |shader| {
            return shader;
        }

        // If async compilation is enabled, queue it
        if (self.compilation_queue) |queue| {
            const source_copy = try self.allocator.dupe(u8, source_code);
            try queue.enqueue(.{
                .key = key,
                .source_code = source_copy,
                .priority = 100, // Default priority
                .callback = null,
            });
            // Return null for now; shader will be available after compilation
            return error.ShaderPending;
        }

        // Otherwise compile synchronously
        return try self.compileAndCache(key, source_code);
    }

    pub fn compileAndCache(self: *ShaderCache, key: ShaderCacheKey, source_code: []const u8) !*CachedShader {
        const start_time = std.time.nanoTimestamp();

        // TODO: Actual shader compilation
        var cached = CachedShader.init(self.allocator);
        cached.glsl_source = try self.allocator.dupe(u8, source_code);
        cached.compilation_time_ns = @intCast(std.time.nanoTimestamp() - start_time);

        try self.put(key, cached);
        return self.get(key) orelse return error.CachePutFailed;
    }

    pub fn put(self: *ShaderCache, key: ShaderCacheKey, shader: CachedShader) !void {
        self.mutex.lock();
        defer self.mutex.unlock();

        const hash_key = key.hash();

        // Calculate size
        var size: usize = 0;
        if (shader.glsl_source) |glsl| size += glsl.len;
        if (shader.spirv_binary) |spirv| size += spirv.len;

        // Evict if needed
        while (self.current_size + size > self.max_cache_size and self.cache_map.count() > 0) {
            try self.evictOldestLocked();
        }

        try self.cache_map.put(hash_key, shader);
        self.current_size += size;

        // Persist to disk (unlock before I/O)
        self.mutex.unlock();
        defer self.mutex.lock();
        try self.saveToDisk(hash_key, shader);
    }

    pub fn remove(self: *ShaderCache, key: ShaderCacheKey) void {
        self.mutex.lock();
        defer self.mutex.unlock();

        const hash_key = key.hash();
        if (self.cache_map.fetchRemove(hash_key)) |kv| {
            var mutable = kv.value;

            var size: usize = 0;
            if (mutable.glsl_source) |glsl| size += glsl.len;
            if (mutable.spirv_binary) |spirv| size += spirv.len;

            mutable.deinit(self.allocator);
            self.current_size -= size;

            // Remove from disk
            self.removeFromDisk(hash_key) catch {};
        }
    }

    pub fn clear(self: *ShaderCache) void {
        self.mutex.lock();
        defer self.mutex.unlock();

        var it = self.cache_map.valueIterator();
        while (it.next()) |cached| {
            var mutable = cached.*;
            mutable.deinit(self.allocator);
        }
        self.cache_map.clearRetainingCapacity();
        self.current_size = 0;

        // Clear disk cache
        self.clearDiskCache() catch {};
    }

    pub fn getStats(self: *ShaderCache) CacheStats {
        self.mutex.lock();
        defer self.mutex.unlock();

        var total_access_count: u64 = 0;
        var total_compilation_time: u64 = 0;
        var it = self.cache_map.valueIterator();
        while (it.next()) |cached| {
            total_access_count += cached.access_count;
            total_compilation_time += cached.compilation_time_ns;
        }

        return .{
            .entry_count = self.cache_map.count(),
            .total_size_bytes = self.current_size,
            .max_size_bytes = self.max_cache_size,
            .total_accesses = total_access_count,
            .total_compilation_time_ns = total_compilation_time,
            .queue_size = if (self.compilation_queue) |q| q.getQueueSize() else 0,
        };
    }

    fn evictOldestLocked(self: *ShaderCache) !void {
        var oldest_key: ?u64 = null;
        var oldest_score: i128 = std.math.maxInt(i128);

        // Use LRU with access count weighting
        // Score = timestamp - (access_count * weight)
        // Lower score = more likely to evict
        const access_weight: i64 = 3600; // 1 hour per access

        var it = self.cache_map.iterator();
        while (it.next()) |entry| {
            const score = entry.value_ptr.timestamp -
                (@as(i64, @intCast(entry.value_ptr.access_count)) * access_weight);
            if (score < oldest_score) {
                oldest_score = score;
                oldest_key = entry.key_ptr.*;
            }
        }

        if (oldest_key) |key| {
            if (self.cache_map.fetchRemove(key)) |kv| {
                var mutable = kv.value;

                var size: usize = 0;
                if (mutable.glsl_source) |glsl| size += glsl.len;
                if (mutable.spirv_binary) |spirv| size += spirv.len;

                mutable.deinit(self.allocator);
                self.current_size -= size;

                self.removeFromDisk(key) catch {};
            }
        }
    }

    fn getCachePath(self: *const ShaderCache, key: u64, allocator: std.mem.Allocator) ![]const u8 {
        return std.fmt.allocPrint(allocator, "{s}/shader_{x}.cache", .{ self.cache_dir, key });
    }

    fn saveToDisk(self: *const ShaderCache, key: u64, shader: CachedShader) !void {
        const path = try self.getCachePath(key, self.allocator);
        defer self.allocator.free(path);

        const file = try std.fs.cwd().createFile(path, .{});
        defer file.close();

        var buffered = std.io.bufferedWriter(file.writer());
        const writer = buffered.writer();

        // Write header with version
        try writer.writeInt(u32, CACHE_MAGIC, .little);
        try writer.writeInt(u32, self.cache_version, .little);

        // Write metadata
        try writer.writeInt(u64, shader.access_count, .little);
        try writer.writeInt(u64, shader.compilation_time_ns, .little);

        // Write GLSL source length and data
        if (shader.glsl_source) |glsl| {
            try writer.writeInt(u64, glsl.len, .little);
            try writer.writeAll(glsl);
        } else {
            try writer.writeInt(u64, 0, .little);
        }

        // Write SPIR-V binary length and data
        if (shader.spirv_binary) |spirv| {
            try writer.writeInt(u64, spirv.len, .little);
            try writer.writeAll(spirv);
        } else {
            try writer.writeInt(u64, 0, .little);
        }

        // Write hash for validation
        const glsl_len = if (shader.glsl_source) |glsl| glsl.len else 0;
        const spirv_len = if (shader.spirv_binary) |spirv| spirv.len else 0;
        const content_hash = std.hash.Wyhash.hash(0, std.mem.asBytes(&glsl_len) ++ std.mem.asBytes(&spirv_len));
        try writer.writeInt(u64, content_hash, .little);

        try buffered.flush();
    }

    fn loadFromDisk(self: *ShaderCache, key: u64) !CachedShader {
        const path = try self.getCachePath(key, self.allocator);
        defer self.allocator.free(path);

        const file = try std.fs.cwd().openFile(path, .{});
        defer file.close();

        var buffered = std.io.bufferedReader(file.reader());
        const reader = buffered.reader();

        // Read and validate header
        const magic = try reader.readInt(u32, .little);
        if (magic != CACHE_MAGIC) return error.InvalidCacheFile;

        const version = try reader.readInt(u32, .little);
        if (version != self.cache_version) {
            // Version mismatch, invalidate cache entry
            std.log.info("Cache version mismatch: {d} != {d}, invalidating", .{ version, self.cache_version });
            return error.UnsupportedVersion;
        }

        var cached = CachedShader.init(self.allocator);

        // Read metadata
        cached.access_count = try reader.readInt(u64, .little);
        cached.compilation_time_ns = try reader.readInt(u64, .little);

        // Read GLSL source
        const glsl_len = try reader.readInt(u64, .little);
        if (glsl_len > 0) {
            const glsl_data = try self.allocator.alloc(u8, glsl_len);
            try reader.readNoEof(glsl_data);
            cached.glsl_source = glsl_data;
        }

        // Read SPIR-V binary
        const spirv_len = try reader.readInt(u64, .little);
        if (spirv_len > 0) {
            const spirv_data = try self.allocator.alloc(u8, spirv_len);
            try reader.readNoEof(spirv_data);
            cached.spirv_binary = spirv_data;
        }

        // Validate hash
        const stored_hash = try reader.readInt(u64, .little);
        _ = stored_hash; // TODO: Validate against computed hash

        return cached;
    }

    fn loadAllFromDisk(self: *ShaderCache) !void {
        var dir = std.fs.cwd().openDir(self.cache_dir, .{ .iterate = true }) catch |err| {
            if (err == error.FileNotFound) return;
            return err;
        };
        defer dir.close();

        var it = dir.iterate();
        var loaded: usize = 0;
        var failed: usize = 0;

        while (try it.next()) |entry| {
            if (entry.kind == .file and std.mem.endsWith(u8, entry.name, ".cache")) {
                // Extract key from filename
                const key_str = entry.name[7 .. entry.name.len - 6]; // "shader_" and ".cache"
                const key = std.fmt.parseInt(u64, key_str, 16) catch {
                    failed += 1;
                    continue;
                };

                // Load shader
                const shader = self.loadFromDisk(key) catch |err| {
                    if (err == error.UnsupportedVersion or err == error.InvalidCacheFile) {
                        // Remove invalid cache file
                        self.removeFromDisk(key) catch {};
                    }
                    failed += 1;
                    continue;
                };

                // Add to memory cache
                try self.cache_map.put(key, shader);

                var size: usize = 0;
                if (shader.glsl_source) |glsl| size += glsl.len;
                if (shader.spirv_binary) |spirv| size += spirv.len;
                self.current_size += size;

                loaded += 1;
            }
        }

        std.log.info("Loaded {d} shaders from disk cache ({d} failed)", .{ loaded, failed });
    }

    fn removeFromDisk(self: *const ShaderCache, key: u64) !void {
        const path = try self.getCachePath(key, self.allocator);
        defer self.allocator.free(path);
        try std.fs.cwd().deleteFile(path);
    }

    fn clearDiskCache(self: *const ShaderCache) !void {
        var dir = try std.fs.cwd().openDir(self.cache_dir, .{ .iterate = true });
        defer dir.close();

        var it = dir.iterate();
        while (try it.next()) |entry| {
            if (entry.kind == .file and std.mem.endsWith(u8, entry.name, ".cache")) {
                try dir.deleteFile(entry.name);
            }
        }
    }
};
