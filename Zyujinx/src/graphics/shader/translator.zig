const std = @import("std");
const maxwell = @import("maxwell_decoder.zig");
const ir = @import("ir.zig");
const glsl = @import("glsl.zig");
const types = @import("types.zig");

/// Shader translation pipeline: Maxwell bytecode → IR → GLSL
pub const ShaderTranslator = struct {
    allocator: std.mem.Allocator,
    stage: types.ShaderStage,

    pub fn init(allocator: std.mem.Allocator, stage: types.ShaderStage) ShaderTranslator {
        return .{
            .allocator = allocator,
            .stage = stage,
        };
    }

    pub fn deinit(self: *ShaderTranslator) void {
        _ = self;
    }

    /// Translate Maxwell GPU shader bytecode to GLSL
    pub fn translate(self: *ShaderTranslator, bytecode: []const u8) ![]const u8 {
        // Step 1: Decode Maxwell bytecode to IR
        var decoder = try maxwell.MaxwellDecoder.init(self.allocator, bytecode);
        defer decoder.deinit();

        const function = try decoder.decode();
        defer {
            function.deinit(self.allocator);
            self.allocator.destroy(function);
        }

        // Step 2: Optimize IR (future enhancement)
        try self.optimizeIR(function);

        // Step 3: Generate GLSL from IR
        var generator = glsl.GlslGenerator.init(self.allocator, self.stage);
        defer generator.deinit();

        const glsl_code = try generator.generate(function);
        // Generator.generate() already returns owned memory, just return it
        return glsl_code;
    }

    /// Optimize IR (placeholder for future optimizations)
    fn optimizeIR(self: *ShaderTranslator, function: *ir.Function) !void {
        _ = self;
        _ = function;

        // Future optimizations:
        // - Dead code elimination
        // - Constant folding
        // - Common subexpression elimination
        // - Register allocation optimization
        // - Control flow simplification
    }
};

/// Shader cache entry
pub const CachedShader = struct {
    bytecode_hash: u64,
    glsl_source: []const u8,
    stage: types.ShaderStage,
    compiled: bool,
    gl_program_id: u32,

    pub fn init(hash: u64, source: []const u8, stage: types.ShaderStage) CachedShader {
        return .{
            .bytecode_hash = hash,
            .glsl_source = source,
            .stage = stage,
            .compiled = false,
            .gl_program_id = 0,
        };
    }

    pub fn deinit(self: *CachedShader, allocator: std.mem.Allocator) void {
        allocator.free(self.glsl_source);
    }
};

/// Shader cache manager
pub const ShaderCache = struct {
    allocator: std.mem.Allocator,
    cache: std.AutoHashMap(u64, CachedShader),
    translator: ShaderTranslator,

    pub fn init(allocator: std.mem.Allocator) ShaderCache {
        return .{
            .allocator = allocator,
            .cache = std.AutoHashMap(u64, CachedShader).init(allocator),
            .translator = ShaderTranslator.init(allocator, .vertex),
        };
    }

    pub fn deinit(self: *ShaderCache) void {
        // Free all cached shader sources
        var it = self.cache.iterator();
        while (it.next()) |entry| {
            self.allocator.free(entry.value_ptr.glsl_source);
        }
        self.cache.deinit();
        self.translator.deinit();
    }

    /// Get or translate shader
    pub fn getOrTranslate(self: *ShaderCache, bytecode: []const u8, stage: types.ShaderStage) !*CachedShader {
        const hash = self.hashBytecode(bytecode);

        // Check cache first
        if (self.cache.getPtr(hash)) |cached| {
            return cached;
        }

        // Translate shader
        self.translator.stage = stage;
        const glsl_source = try self.translator.translate(bytecode);

        // Cache the result
        const cached = CachedShader.init(hash, glsl_source, stage);
        try self.cache.put(hash, cached);

        return self.cache.getPtr(hash).?;
    }

    /// Hash shader bytecode
    fn hashBytecode(self: *ShaderCache, bytecode: []const u8) u64 {
        _ = self;
        var hasher = std.hash.Wyhash.init(0);
        hasher.update(bytecode);
        return hasher.final();
    }

    /// Mark shader as compiled with OpenGL program ID
    pub fn markCompiled(self: *ShaderCache, hash: u64, program_id: u32) !void {
        if (self.cache.getPtr(hash)) |cached| {
            cached.compiled = true;
            cached.gl_program_id = program_id;
        } else {
            return error.ShaderNotFound;
        }
    }

    /// Get compiled shader program ID
    pub fn getCompiledProgram(self: *ShaderCache, hash: u64) ?u32 {
        if (self.cache.get(hash)) |cached| {
            if (cached.compiled) {
                return cached.gl_program_id;
            }
        }
        return null;
    }

    /// Clear cache
    pub fn clear(self: *ShaderCache) void {
        // Free all cached shader sources
        var it = self.cache.iterator();
        while (it.next()) |entry| {
            self.allocator.free(entry.value_ptr.glsl_source);
        }
        self.cache.clearRetainingCapacity();
    }

    /// Get cache statistics
    pub fn getStats(self: *const ShaderCache) CacheStats {
        var compiled_count: u32 = 0;
        var it = self.cache.valueIterator();
        while (it.next()) |entry| {
            if (entry.compiled) {
                compiled_count += 1;
            }
        }

        return .{
            .total_shaders = @intCast(self.cache.count()),
            .compiled_shaders = compiled_count,
            .cache_size_bytes = self.estimateCacheSize(),
        };
    }

    fn estimateCacheSize(self: *const ShaderCache) usize {
        var total: usize = 0;
        var it = self.cache.valueIterator();
        while (it.next()) |entry| {
            total += entry.glsl_source.len;
        }
        return total;
    }
};

pub const CacheStats = struct {
    total_shaders: u32,
    compiled_shaders: u32,
    cache_size_bytes: usize,
};

// Tests
test "Shader translator - basic translation" {
    const allocator = std.testing.allocator;

    var translator = ShaderTranslator.init(allocator, .vertex);
    defer translator.deinit();

    // Simple program: FADD + EXIT
    const program = [_]u8{
        0x68, 0x5C, 0x01, 0x00, 0x02, 0x00, 0x00, 0x00, // FADD
        0xB0, 0x50, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, // EXIT
    };

    const glsl_code = try translator.translate(&program);
    defer allocator.free(glsl_code);

    try std.testing.expect(glsl_code.len > 0);
    try std.testing.expect(std.mem.indexOf(u8, glsl_code, "void main()") != null);
}

test "Shader cache - get or translate" {
    const allocator = std.testing.allocator;

    var cache = ShaderCache.init(allocator);
    defer cache.deinit();

    const program = [_]u8{
        0x68, 0x5C, 0x01, 0x00, 0x02, 0x00, 0x00, 0x00, // FADD
        0xB0, 0x50, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, // EXIT
    };

    // First translation - cache miss
    const shader1 = try cache.getOrTranslate(&program, .vertex);
    try std.testing.expect(shader1.glsl_source.len > 0);
    try std.testing.expect(!shader1.compiled);

    // Second translation - cache hit
    const shader2 = try cache.getOrTranslate(&program, .vertex);
    try std.testing.expect(shader2.bytecode_hash == shader1.bytecode_hash);

    // Mark as compiled
    try cache.markCompiled(shader1.bytecode_hash, 123);
    try std.testing.expect(cache.getCompiledProgram(shader1.bytecode_hash) == 123);
}

test "Shader cache - statistics" {
    const allocator = std.testing.allocator;

    var cache = ShaderCache.init(allocator);
    defer cache.deinit();

    const program1 = [_]u8{ 0xB0, 0x50, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00 };
    const program2 = [_]u8{ 0x68, 0x5C, 0x01, 0x00, 0x02, 0x00, 0x00, 0x00 };

    _ = try cache.getOrTranslate(&program1, .vertex);
    _ = try cache.getOrTranslate(&program2, .fragment);

    const stats = cache.getStats();
    try std.testing.expect(stats.total_shaders == 2);
    try std.testing.expect(stats.compiled_shaders == 0);
    try std.testing.expect(stats.cache_size_bytes > 0);
}
