# Texture Integration Guide

This document explains how the texture system integrates with the Maxwell 3D GPU engine.

## Architecture Overview

```
GPU Command Stream
    ↓
Maxwell3D Engine
    ├─ TIC Pool Address (Texture Image Control)
    ├─ TSC Pool Address (Texture Sampler Control)
    └─ Texture Bindings [0-31]
        ↓
TextureDescriptorParser
    ├─ Parse TIC from GPU memory (32 bytes)
    ├─ Parse TSC from GPU memory (32 bytes)
    └─ Convert to TextureDescriptor
        ↓
TextureCache
    ├─ Upload texture data to GPU
    ├─ Cache by hash
    └─ Return OpenGL texture ID
        ↓
OpenGL Renderer
    └─ Bind texture for drawing
```

## Key Components

### 1. Maxwell3D Engine (maxwell3d.zig)

Manages GPU state including texture descriptor pools:

```zig
// Set descriptor pool addresses
engine.callMethod(Method.TIC_POOL_ADDRESS_HIGH, high_bits, false);
engine.callMethod(Method.TIC_POOL_ADDRESS_LOW, low_bits, false);
engine.callMethod(Method.TSC_POOL_ADDRESS_HIGH, high_bits, false);
engine.callMethod(Method.TSC_POOL_ADDRESS_LOW, low_bits, false);

// Bind texture to slot
engine.bindTexture(slot, tic_index, tsc_index);

// Get descriptor addresses for reading
const desc = engine.getTextureDescriptor(slot);
const tic_address = desc.tic_address;
const tsc_address = desc.tsc_address;
```

### 2. Texture Descriptor Parser (texture_descriptor.zig)

Parses Maxwell GPU texture descriptors:

```zig
// Parse TIC (Texture Image Control) from memory
const tic = try TextureDescriptorParser.parseTICFromMemory(gpu_memory, tic_offset);

// Convert to generic descriptor
const descriptor = TextureDescriptorParser.ticToDescriptor(tic);

// Extract texture properties
std.debug.print("Width: {}, Height: {}\n", .{descriptor.width, descriptor.height});
std.debug.print("Format: {}\n", .{descriptor.format});
std.debug.print("Address: 0x{X}\n", .{descriptor.address});
```

### 3. Texture Binding Manager (texture_binding.zig)

Manages per-stage texture bindings:

```zig
var manager = TextureBindingManager.init(allocator, texture_cache);
defer manager.deinit();

// Set pool addresses for fragment shader stage
manager.setTICPoolAddress(.fragment, tic_pool_addr);
manager.setTSCPoolAddress(.fragment, tsc_pool_addr);

// Bind texture
try manager.bindTexture(.fragment, slot, tic_index, tsc_index, gpu_memory);

// Get binding state
const bindings = manager.getBindingState(.fragment);
const bound = bindings.getBoundTexture(slot);
```

## Data Structures

### TIC (Texture Image Control)

32-byte structure describing texture layout:

```
Word 0: Address bits [39:0]
Word 1: Format, component map, X/Y size
Word 2: Block height, header version
Word 3: Depth, mipmap levels, texture type
Words 4-7: Reserved/extended attributes
```

### TSC (Texture Sampler Control)

32-byte structure controlling sampling:

```
Word 0: Address mode U/V/W, filtering
Word 1: Min/mag filter, mipmap filter
Word 2: LOD bias, min LOD, max LOD
Word 3: Border color, anisotropy
Words 4-7: Reserved
```

## Integration Flow

1. **Setup Phase** (once per frame or when pools change):
   ```zig
   // Game/driver sets descriptor pool addresses
   maxwell3d.callMethod(Method.TIC_POOL_ADDRESS_HIGH, ...);
   maxwell3d.callMethod(Method.TIC_POOL_ADDRESS_LOW, ...);
   ```

2. **Binding Phase** (per draw call):
   ```zig
   // Game/driver binds textures to slots
   maxwell3d.bindTexture(0, tic_index, tsc_index);
   
   // Emulator reads descriptors
   const desc_info = maxwell3d.getTextureDescriptor(0);
   const tic = TextureDescriptorParser.parseTICFromMemory(mem, desc_info.tic_address);
   const descriptor = TextureDescriptorParser.ticToDescriptor(tic);
   ```

3. **Upload Phase** (if not cached):
   ```zig
   // Read texture data from guest memory
   const texture_data = guest_memory[descriptor.address..];
   
   // Upload to texture cache
   const host_id = try texture_cache.uploadTexture(descriptor, texture_data);
   ```

4. **Rendering Phase**:
   ```zig
   // OpenGL renderer binds host texture
   gl_state_cache.bindTexture(slot, host_id);
   
   // Execute draw call
   glDrawArrays(...);
   ```

## Format Support

The system supports 60+ Maxwell texture formats:

- **Color Formats**: R8, RG8, RGBA8, RGB10A2, RGB565, etc.
- **Compressed**: DXT1-5, BC1-7, ASTC
- **Depth/Stencil**: D16, D24, D32F, D24S8, D32FS8
- **Floating Point**: R16F, RGBA16F, R32F, RGBA32F

See `convertMaxwellFormat()` in `texture_descriptor.zig` for full mapping.

## Memory Layout

### Pitch Layout (Linear)
```
Row 0: [pixel 0][pixel 1][pixel 2]...[padding]
Row 1: [pixel 0][pixel 1][pixel 2]...[padding]
...
```

### Block Linear Layout (Swizzled)
```
Organized in tiles for cache efficiency
Requires deswizzling before upload to OpenGL
See texture_cache.zig for implementation
```

## Error Handling

```zig
// Invalid TIC address
if (tic_offset >= gpu_memory.len) return error.InvalidTICAddress;

// Unsupported format
const format = convertMaxwellFormat(maxwell_fmt);
if (format == .Unknown) {
    std.log.warn("Unsupported texture format: 0x{X}", .{maxwell_fmt});
    return error.UnsupportedFormat;
}

// Out of texture memory
const host_id = texture_cache.uploadTexture(desc, data) 
    catch |err| {
        std.log.err("Failed to upload texture: {}", .{err});
        return err;
    };
```

## Performance Considerations

1. **Caching**: Texture cache uses hash-based lookups to avoid redundant uploads
2. **Format Conversion**: Some formats require CPU-side conversion (compressed, block linear)
3. **Memory Bandwidth**: Large textures can impact frame time
4. **Descriptor Reads**: Parse descriptors only when bindings change

## Future Enhancements

- [ ] Lazy texture upload (defer until first use)
- [ ] Streaming for large textures
- [ ] Mipmap generation
- [ ] Texture view support (different formats/ranges of same data)
- [ ] Bindless textures (direct GPU memory access)
- [ ] Compressed texture direct upload (avoid decompression)

## Testing

Run texture integration tests:

```bash
zig test src/graphics/gpu/texture_descriptor.zig
zig test src/graphics/gpu/texture_binding.zig
zig test src/graphics/gpu/engine/maxwell3d.zig
```

All tests should pass with zero memory leaks.

## References

- [Maxwell GPU Architecture](https://developer.nvidia.com/maxwell-architecture)
- [Switch GPU Documentation](https://switchbrew.org/wiki/GPU)
- [Tegra X1 Technical Reference](https://developer.nvidia.com/embedded/tegra-x1)
