// Texture Integration Test
// Tests the complete texture pipeline: TIC parsing -> descriptor conversion -> binding

const std = @import("std");
const maxwell3d = @import("src/graphics/gpu/engine/maxwell3d.zig");
const TextureDescriptorParser = @import("src/graphics/gpu/texture_descriptor.zig").TextureDescriptorParser;
const TIC = @import("src/graphics/gpu/texture_descriptor.zig").TIC;
const format = @import("src/graphics/texture/format.zig");

pub fn main() !void {
    var gpa = std.heap.GeneralPurposeAllocator(.{}){};
    defer _ = gpa.deinit();
    const allocator = gpa.allocator();

    std.debug.print("=== Texture Integration Test ===\n\n", .{});

    // 1. Create Maxwell 3D engine
    std.debug.print("[1/5] Creating Maxwell 3D engine...\n", .{});
    var engine = try maxwell3d.Maxwell3D.init(allocator);
    defer engine.deinit();
    std.debug.print("  ✓ Engine initialized\n", .{});

    // 2. Setup texture descriptor pools
    std.debug.print("\n[2/5] Setting up TIC/TSC pools...\n", .{});
    // Use offset 0 for TIC pool (descriptor at slot 5 will be at offset 5*32)
    const tic_pool_offset: u32 = 0;
    const tsc_pool_offset: u32 = 4096;

    try engine.callMethod(maxwell3d.Method.TIC_POOL_ADDRESS_HIGH, 0, false);
    try engine.callMethod(maxwell3d.Method.TIC_POOL_ADDRESS_LOW, tic_pool_offset, false);
    try engine.callMethod(maxwell3d.Method.TSC_POOL_ADDRESS_HIGH, 0, false);
    try engine.callMethod(maxwell3d.Method.TSC_POOL_ADDRESS_LOW, tsc_pool_offset, false);

    std.debug.print("  ✓ TIC pool at offset 0x{X}\n", .{engine.state.tic_pool_address});
    std.debug.print("  ✓ TSC pool at offset 0x{X}\n", .{engine.state.tsc_pool_address});

    // 3. Create mock GPU memory with a TIC descriptor
    std.debug.print("\n[3/5] Creating mock GPU memory with TIC...\n", .{});
    const gpu_mem_size = 256 * 1024 * 1024; // 256MB
    const gpu_memory = try allocator.alloc(u8, gpu_mem_size);
    defer allocator.free(gpu_memory);
    @memset(gpu_memory, 0);

    // Create a TIC descriptor for a 1024x1024 RGBA8 texture
    var tic = TIC{
        .address_low = 0x8000_0000,
        .address_high = 0x0000,
        .format_raw = 0x24, // RGBA8
        .r_type = 1,
        .g_type = 1,
        .b_type = 1,
        .a_type = 1,
        .layout = 0, // Pitch layout
        .target = 2, // 2D texture
        .gob_height = 0,
        .depth_minus_1 = 0,
        ._pad2 = 0,
        .width_minus_1 = 1023, // 1024 - 1
        .height_minus_1 = 1023, // 1024 - 1
        .array_size_minus_1 = 0,
        .mipmap_levels_minus_1 = 0,
        .msaa_mode = 0,
        ._pad4 = 0,
        .view_coherency_hash = 0,
        ._reserved = 0,
    };

    // Write TIC to slot 5 - use relative offset within our allocated memory
    const tic_slot_offset = 5 * 32; // Slot 5, TIC is 32 bytes
    const tic_bytes = std.mem.asBytes(&tic);
    @memcpy(gpu_memory[tic_slot_offset..][0..32], tic_bytes);
    std.debug.print("  ✓ TIC descriptor at offset 0x{X}\n", .{tic_slot_offset});
    std.debug.print("    - Size: 1024x1024\n", .{});
    std.debug.print("    - Format: RGBA8\n", .{});
    std.debug.print("    - Address: 0x{X:0>16}\n", .{tic.getAddress()});

    // 4. Bind texture to slot 0
    std.debug.print("\n[4/5] Binding texture...\n", .{});
    const tic_index: u32 = 5;
    const tsc_index: u32 = 10;
    engine.bindTexture(0, tic_index, tsc_index);
    std.debug.print("  ✓ Bound TIC[{}] + TSC[{}] to slot 0\n", .{ tic_index, tsc_index });

    // 5. Verify descriptor retrieval
    std.debug.print("\n[5/5] Verifying texture descriptor retrieval...\n", .{});
    const desc_info = engine.getTextureDescriptor(0);
    if (desc_info) |info| {
        std.debug.print("  ✓ Retrieved descriptor info:\n", .{});
        std.debug.print("    - TIC offset: 0x{X}\n", .{info.tic_address});
        std.debug.print("    - TSC offset: 0x{X}\n", .{info.tsc_address});

        // Parse the TIC from memory (using offset as index into our array)
        const parsed_tic = try TextureDescriptorParser.parseTICFromMemory(
            gpu_memory,
            @intCast(info.tic_address),
        );
        std.debug.print("  ✓ Parsed TIC from memory:\n", .{});
        std.debug.print("    - Width: {}\n", .{parsed_tic.getWidth()});
        std.debug.print("    - Height: {}\n", .{parsed_tic.getHeight()});
        std.debug.print("    - Format: 0x{X}\n", .{parsed_tic.format_raw});

        // Convert to generic descriptor
        const descriptor = TextureDescriptorParser.ticToDescriptor(parsed_tic);
        std.debug.print("  ✓ Converted to TextureDescriptor:\n", .{});
        std.debug.print("    - Address: 0x{X:0>16}\n", .{descriptor.address});
        std.debug.print("    - Size: {}x{}x{}\n", .{ descriptor.width, descriptor.height, descriptor.depth });
        std.debug.print("    - Format: {s}\n", .{@tagName(descriptor.format)});
        std.debug.print("    - Mip levels: {}\n", .{descriptor.mip_levels});
    } else {
        std.debug.print("  ✗ Failed to retrieve descriptor info\n", .{});
        return error.DescriptorRetrievalFailed;
    }

    std.debug.print("\n=== Integration Test Complete ===\n", .{});
    std.debug.print("✅ Texture pipeline verified:\n", .{});
    std.debug.print("   TIC setup → Binding → Parsing → Descriptor conversion\n", .{});
}
