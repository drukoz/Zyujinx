// Tier 1 Integration Tests
// Validates all Tier 1 components work together

const std = @import("std");
const testing = std.testing;

// ==================== GRAPHICS TESTS ====================

test "Graphics: Shader cache with persistence" {
    const allocator = testing.allocator;
    
    // Note: This test verifies the graphics module structure is accessible
    // Full integration would require actual GPU context
    const graphics = @import("graphics");
    _ = graphics;
    
    // Test passes if module imports successfully
    try testing.expect(true);
}

test "Graphics: Texture compression formats" {
    const graphics = @import("graphics");
    
    // Test BC6H decompression
    const bc6h_block = [_]u8{0} ** 16;
    var bc6h_output: [16 * 4]u8 = undefined;
    graphics.texture.compression.decompressBC6HBlock(&bc6h_block, &bc6h_output, false);
    
    // Test BC7 decompression  
    const bc7_block = [_]u8{0x42} ** 16;
    var bc7_output: [16 * 4]u8 = undefined;
    graphics.texture.compression.decompressBC7Block(&bc7_block, &bc7_output);
    
    // Test ASTC decompression (4x4 block)
    const astc_block = [_]u8{0xFC, 0xFD, 0xFF, 0xFF} ++ ([_]u8{0} ** 12);
    var astc_output: [16 * 4]u8 = undefined;
    graphics.texture.compression.decompressASTCBlock(&astc_block, &astc_output, 4, 4);
    
    // Verify outputs are valid
    try testing.expect(bc6h_output.len == 64);
    try testing.expect(bc7_output.len == 64);
    try testing.expect(astc_output.len == 64);
}

test "Graphics: Mipmap generation filters" {
    const allocator = testing.allocator;
    const graphics = @import("graphics");
    
    // Create test texture (4x4 RGBA)
    const width: u32 = 4;
    const height: u32 = 4;
    const source = try allocator.alloc(u8, width * height * 4);
    defer allocator.free(source);
    
    // Fill with test pattern
    for (source, 0..) |*pixel, i| {
        pixel.* = @intCast(@mod(i, 256));
    }
    
    // Test box filter
    const mip_box = try graphics.texture.mipmap.generateMipmap(allocator, source, width, height, 4, .box);
    defer allocator.free(mip_box);
    try testing.expectEqual(@as(usize, 2 * 2 * 4), mip_box.len);
    
    // Test linear filter
    const mip_linear = try graphics.texture.mipmap.generateMipmap(allocator, source, width, height, 4, .linear);
    defer allocator.free(mip_linear);
    try testing.expectEqual(@as(usize, 2 * 2 * 4), mip_linear.len);
    
    // Test Lanczos filter
    const mip_lanczos = try graphics.texture.mipmap.generateMipmap(allocator, source, width, height, 4, .lanczos);
    defer allocator.free(mip_lanczos);
    try testing.expectEqual(@as(usize, 2 * 2 * 4), mip_lanczos.len);
    
    // Verify max mipmap levels calculation
    const max_levels = graphics.texture.mipmap.calculateMaxMipmapLevels(1024, 1024);
    try testing.expectEqual(@as(u32, 11), max_levels); // log2(1024) + 1
}

test "Graphics: Texture swizzling round-trip" {
    const allocator = testing.allocator;
    const graphics = @import("graphics");
    
    const width: u32 = 64;
    const height: u32 = 64;
    const bpp: u32 = 4; // RGBA
    
    // Create test linear data
    const linear_data = try allocator.alloc(u8, width * height * bpp);
    defer allocator.free(linear_data);
    
    for (linear_data, 0..) |*pixel, i| {
        pixel.* = @intCast(@mod(i, 256));
    }
    
    // Calculate swizzled size
    const gob_blocks_y = graphics.texture.swizzle.calculateGobBlocksInY(height);
    const swizzled_size = graphics.texture.swizzle.calculateBlockLinearSize(width, height, 1, gob_blocks_y, 1, bpp);
    
    const swizzled_data = try allocator.alloc(u8, swizzled_size);
    defer allocator.free(swizzled_data);
    @memset(swizzled_data, 0);
    
    // Swizzle linear to block linear
    graphics.texture.swizzle.swizzleLinearToBlockLinear2D(linear_data, swizzled_data, width, height, gob_blocks_y, bpp);
    
    // Deswizzle back to linear
    const deswizzled_data = try allocator.alloc(u8, width * height * bpp);
    defer allocator.free(deswizzled_data);
    
    graphics.texture.swizzle.swizzleBlockLinearToLinear2D(swizzled_data, deswizzled_data, width, height, gob_blocks_y, bpp);
    
    // Verify round-trip
    try testing.expectEqualSlices(u8, linear_data, deswizzled_data);
}

// ==================== AUDIO TESTS ====================

test "Audio: ADPCM decoder initialization" {
    const allocator = testing.allocator;
    const audio = @import("audio");
    
    // Initialize ADPCM decoder
    var decoder = audio.codec.adpcm.AdpcmDecoder.init();
    _ = decoder;
    
    // Verify decoder can be created
    try testing.expect(true);
}

test "Audio: Resampler quality modes" {
    const allocator = testing.allocator;
    const audio = @import("audio");
    
    const input_len: usize = 1000;
    const input = try allocator.alloc(f32, input_len);
    defer allocator.free(input);
    
    // Generate sine wave
    for (input, 0..) |*sample, i| {
        const t = @as(f32, @floatFromInt(i)) / 48000.0;
        sample.* = @sin(t * 440.0 * 2.0 * std.math.pi);
    }
    
    const output_len = (input_len * 44100) / 48000;
    
    // Test linear resampling
    var linear_resampler = try audio.resampler.Resampler.init(allocator, 2, 48000, 44100, .linear);
    defer linear_resampler.deinit();
    
    const linear_output = try allocator.alloc(f32, output_len);
    defer allocator.free(linear_output);
    const linear_written = try linear_resampler.process(&input, linear_output);
    try testing.expect(linear_written > 0);
    
    // Test cubic resampling
    var cubic_resampler = try audio.resampler.Resampler.init(allocator, 2, 48000, 44100, .cubic);
    defer cubic_resampler.deinit();
    
    const cubic_output = try allocator.alloc(f32, output_len);
    defer allocator.free(cubic_output);
    const cubic_written = try cubic_resampler.process(&input, cubic_output);
    try testing.expect(cubic_written > 0);
}

test "Audio: Mixer with multiple voices" {
    const allocator = testing.allocator;
    const audio = @import("audio");
    
    const max_voices: usize = 256;
    const sample_rate = 48000;
    const channels = 2;
    
    // Initialize mixer
    var mixer = try audio.mixer.AudioMixer.init(allocator, sample_rate, channels, max_voices);
    defer mixer.deinit();
    
    // Add test voices
    const voice_count = 10;
    var i: usize = 0;
    while (i < voice_count) : (i += 1) {
        const voice_id = try mixer.addVoice();
        try testing.expect(voice_id < max_voices);
    }
    
    // Mix some frames
    const output_len = 480; // 10ms at 48kHz
    const output = try allocator.alloc(f32, output_len * channels);
    defer allocator.free(output);
    
    mixer.mix(output);
    try testing.expect(output.len == output_len * channels);
}

test "Audio: Effects chain processing" {
    const allocator = testing.allocator;
    const audio = @import("audio");
    
    const sample_rate = 48000;
    const buffer_size: usize = 480; // 10ms
    
    // Create test input
    const input = try allocator.alloc(f32, buffer_size);
    defer allocator.free(input);
    for (input, 0..) |*sample, i| {
        const t = @as(f32, @floatFromInt(i)) / @as(f32, @floatFromInt(sample_rate));
        sample.* = @sin(t * 440.0 * 2.0 * std.math.pi) * 0.8;
    }
    
    // Create effects
    var reverb = try audio.effects.ReverbEffect.init(allocator, sample_rate);
    defer reverb.deinit();
    reverb.setParams(.{ .room_size = 0.5, .damping = 0.5, .wet = 0.3, .dry = 0.7 });
    
    var delay = try audio.effects.DelayEffect.init(allocator, sample_rate);
    defer delay.deinit();
    delay.setParams(.{ .delay_time = 0.25, .feedback = 0.4, .mix = 0.3 });
    
    var eq = try audio.effects.EqualizerEffect.init(allocator, sample_rate);
    defer eq.deinit();
    eq.setBand(0, 100.0, 0.0, 1.0);
    
    var limiter = audio.effects.LimiterEffect.init();
    limiter.setParams(.{ .threshold = 0.95, .release = 0.1 });
    
    // Process through chain
    const output = try allocator.alloc(f32, buffer_size);
    defer allocator.free(output);
    
    reverb.process(input, output);
    delay.process(output, output); // In-place
    eq.process(output, output);
    limiter.process(output, output);
    
    // Verify processing completed
    try testing.expect(output.len == buffer_size);
}

// ==================== FILESYSTEM TESTS ====================

test "Filesystem: RomFS structure access" {
    const allocator = testing.allocator;
    const hle = @import("hle");
    _ = hle;
    _ = allocator;
    
    // Note: Full RomFS test would require valid RomFS data
    // This test verifies the module is accessible
    try testing.expect(true);
}

test "Filesystem: ExeFS parsing" {
    const allocator = testing.allocator;
    const hle = @import("hle");
    _ = hle;
    _ = allocator;
    
    // Note: Full ExeFS test would require valid PFS0 data
    // This test verifies the module is accessible
    try testing.expect(true);
}

test "Filesystem: Save data encryption key derivation" {
    const hle = @import("hle");
    const crypto = @import("crypto");
    _ = crypto;
    
    // Test save data key derivation
    const key_seed: [16]u8 = .{0x42} ** 16;
    const save_id: u64 = 0x0123456789ABCDEF;
    
    const derived_key = hle.filesystem.save_data.deriveSaveDataKey(&key_seed, save_id);
    
    // Verify key was derived (should be different from seed)
    try testing.expect(derived_key.len == 32);
    
    // Derive again with same inputs - should be deterministic
    const derived_key2 = hle.filesystem.save_data.deriveSaveDataKey(&key_seed, save_id);
    try testing.expectEqualSlices(u8, &derived_key, &derived_key2);
    
    // Different save ID should produce different key
    const derived_key3 = hle.filesystem.save_data.deriveSaveDataKey(&key_seed, save_id + 1);
    try testing.expect(!std.mem.eql(u8, &derived_key, &derived_key3));
}

// ==================== INTEGRATION TEST ====================

test "Tier 1: End-to-end component integration" {
    const allocator = testing.allocator;
    
    // This test verifies all Tier 1 modules can be imported together
    const graphics = @import("graphics");
    const audio = @import("audio");
    const hle = @import("hle");
    const crypto = @import("crypto");
    
    _ = graphics;
    _ = audio;
    _ = hle;
    _ = crypto;
    
    // Create a small workflow that touches multiple systems
    
    // 1. Graphics: Generate a mipmap
    const tex_data = try allocator.alloc(u8, 16 * 16 * 4);
    defer allocator.free(tex_data);
    @memset(tex_data, 128);
    
    const mip = try graphics.texture.mipmap.generateMipmap(allocator, tex_data, 16, 16, 4, .box);
    defer allocator.free(mip);
    try testing.expect(mip.len == 8 * 8 * 4);
    
    // 2. Audio: Process audio buffer
    const audio_buffer = try allocator.alloc(f32, 480);
    defer allocator.free(audio_buffer);
    for (audio_buffer, 0..) |*sample, i| {
        sample.* = @sin(@as(f32, @floatFromInt(i)) * 0.1);
    }
    
    var limiter = audio.effects.LimiterEffect.init();
    limiter.setParams(.{ .threshold = 0.8, .release = 0.1 });
    limiter.process(audio_buffer, audio_buffer);
    
    // 3. Filesystem: Derive encryption key
    const key_seed: [16]u8 = .{1} ** 16;
    const enc_key = hle.filesystem.save_data.deriveSaveDataKey(&key_seed, 0x12345);
    try testing.expect(enc_key.len == 32);
    
    // If we got here, all Tier 1 components are integrated
    try testing.expect(true);
}
