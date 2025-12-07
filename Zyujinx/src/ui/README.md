# Zyujinx UI Architecture

## Overview
Hybrid UI system combining TUI (Text User Interface) for the main launcher with GUI (Graphical User Interface) for settings, controller configuration, and emulation display.

## Design Philosophy

**TUI-First Approach**
- Terminal-based game library browser using ANSI escape codes
- Fast, lightweight, no GPU required for main interface
- Keyboard-driven navigation (vim-style keys supported)
- Perfect for remote access and headless systems
- Inspired by ranger, htop, and other TUI applications

**GUI Only Where Necessary**
- Controller Config: Visual mapping and testing with live input preview
- Emulation Window: Display game frames with proper rendering
- Everything else uses TUI for speed and efficiency
- GUI built using immediate-mode rendering on top of existing graphics backend

**Performance First**
- Zero-copy rendering from emulator to screen
- Minimal input latency (critical for gaming)
- No framework overhead or abstraction layers
- TUI has near-zero overhead

**Inspired by:**
- TUI: ranger, ncmpcpp, htop, vim
- GUI: Dear ImGui, RetroArch
- Emulator-first design patterns

---

## Module Structure

```
src/ui/
├── main.zig               # Main UI coordinator and state machine
├── tui.zig                # Terminal UI framework (ANSI escape codes)
├── input.zig              # Terminal input handling (keyboard events)
├── library.zig            # Game library browser (TUI)
├── settings.zig           # Settings interface (TUI)
├── window.zig             # GUI window system (SDL2-based)
├── gui/                   # GUI components (future)
│   ├── renderer.zig       # Immediate-mode GUI renderer
│   ├── font.zig           # Font loading and text rendering
│   ├── widgets.zig        # GUI widgets (button, slider, etc.)
│   ├── controller.zig     # Controller configuration (GUI)
│   └── emulation.zig      # Emulation window and HUD
└── README.md              # This file
```

---

## Rendering Architecture

### Rendering Pipeline
```
Application Frame Loop
  ├─> UI State Update (input, state machine)
  ├─> Emulator Update (if running)
  ├─> Begin Rendering
  │   ├─> Clear framebuffer
  │   ├─> [If emulation active] Render emulator output
  │   └─> Render UI overlays (launcher OR in-game HUD)
  └─> Present framebuffer
```

### Primitive Rendering API
```zig
// Low-level primitives in renderer.zig
pub fn drawRect(x: f32, y: f32, w: f32, h: f32, color: Color) void;
pub fn drawRectOutline(x: f32, y: f32, w: f32, h: f32, thickness: f32, color: Color) void;
pub fn drawTexture(texture: TextureHandle, x: f32, y: f32, w: f32, h: f32) void;
pub fn drawText(text: []const u8, x: f32, y: f32, size: f32, color: Color) void;
pub fn drawTriangle(...) void;
pub fn drawLine(...) void;
```

### GPU Integration
- Use existing Vulkan/OpenGL abstraction from `src/graphics/gal/`
- UI uses 2D orthographic projection
- Batched rendering for efficiency (group draws by texture/shader)
- Emulator viewport rendered to texture, composited with UI

---

## UI State Management

### Screen State Machine
```zig
pub const Screen = enum {
    launcher,      // Game library screen
    emulation,     // Emulator running (minimal HUD)
    settings,      // Settings overlay (can be over launcher or emulation)
    file_dialog,   // File picker modal
    error_dialog,  // Error message modal
};

pub const UIState = struct {
    current_screen: Screen,
    prev_screen: Screen,
    
    // Launcher state
    games: ArrayList(GameInfo),
    selected_game_index: ?usize,
    search_query: []const u8,
    
    // Settings state
    settings: Settings,
    
    // Emulation state
    show_fps: bool,
    show_debug_overlay: bool,
    paused: bool,
};
```

### Input Handling
```zig
pub const InputEvent = union(enum) {
    mouse_move: struct { x: f32, y: f32 },
    mouse_button: struct { button: MouseButton, pressed: bool },
    key: struct { key: Key, pressed: bool },
    scroll: struct { dx: f32, dy: f32 },
    gamepad_button: struct { button: GamepadButton, pressed: bool },
};

pub fn handleInput(state: *UIState, event: InputEvent) void {
    // Route to appropriate screen handler
    switch (state.current_screen) {
        .launcher => handleLauncherInput(state, event),
        .emulation => handleEmulationInput(state, event),
        .settings => handleSettingsInput(state, event),
        else => {},
    }
}
```

---

## Widget System

### Immediate-Mode Widget API
```zig
// Example button usage
if (ui.button("Start Game", .{ .x = 100, .y = 200, .width = 200, .height = 50 })) {
    // Button was clicked
    startGame();
}

// Example slider
const new_volume = ui.slider("Volume", current_volume, 0.0, 1.0, .{ .x = 100, .y = 300, .width = 300 });
if (new_volume != current_volume) {
    setVolume(new_volume);
}
```

### Widget Implementation Pattern
```zig
pub fn button(label: []const u8, rect: Rect) bool {
    const hovered = isMouseOver(rect);
    const pressed = hovered and isMouseButtonDown(.left);
    const clicked = hovered and wasMouseButtonReleased(.left);
    
    // Determine visual state
    const color = if (pressed) theme.button_pressed
                  else if (hovered) theme.button_hovered
                  else theme.button_normal;
    
    // Render button
    drawRect(rect.x, rect.y, rect.width, rect.height, color);
    drawText(label, rect.x + padding, rect.y + padding, theme.font_size, theme.text_color);
    
    return clicked;
}
```

---

## Screen Implementations

### Launcher Screen (Game Library)
**Layout:**
```
┌─────────────────────────────────────────────┐
│ [Search: ___________]  [⚙ Settings]         │
├─────────────────────────────────────────────┤
│ ┌───────┐ ┌───────┐ ┌───────┐ ┌───────┐    │
│ │ Game1 │ │ Game2 │ │ Game3 │ │ Game4 │    │
│ │ [Icon]│ │ [Icon]│ │ [Icon]│ │ [Icon]│    │
│ │ Title │ │ Title │ │ Title │ │ Title │    │
│ └───────┘ └───────┘ └───────┘ └───────┘    │
│ ┌───────┐ ┌───────┐ ┌───────┐              │
│ │ Game5 │ │ Game6 │ │ Game7 │              │
│ └───────┘ └───────┘ └───────┘              │
│                                              │
│ [Status: X games found]                     │
└─────────────────────────────────────────────┘
```

**Features:**
- Scrollable grid of game cards with icons/thumbnails
- Search bar with real-time filtering
- Sort options (name, play time, recent)
- Context menu on right-click (Play, Configure, Delete)
- Keyboard navigation (arrow keys, Enter to launch)
- Gamepad navigation support

### Emulation Screen (In-Game HUD)
**Minimal overlay mode:**
```
┌─────────────────────────────────────────────┐
│                                         FPS │ ← Top-right corner only
│                                         60  │
│                                             │
│        [Emulator Output - Full Screen]      │
│                                             │
│                                             │
└─────────────────────────────────────────────┘
```

**Debug overlay mode (toggled with hotkey):**
- Performance graphs (CPU, GPU, memory)
- Frame timing histogram
- Shader compilation queue
- Audio buffer status

**Pause menu (triggered with Esc or gamepad button):**
```
┌─────────────────────────────────────────────┐
│                                             │
│          [Emulator Output - Blurred]        │
│                                             │
│         ┌─────────────────────┐             │
│         │  Resume             │             │
│         │  Settings           │             │
│         │  Save State (TODO)  │             │
│         │  Load State (TODO)  │             │
│         │  Screenshot         │             │
│         │  Exit to Library    │             │
│         └─────────────────────┘             │
└─────────────────────────────────────────────┘
```

### Settings Overlay
**Tabbed interface:**
```
┌─────────────────────────────────────────────┐
│ [General] [Graphics] [Audio] [Input] [System]│
├─────────────────────────────────────────────┤
│                                             │
│  Graphics Settings                          │
│                                             │
│  Graphics API:  [Vulkan ▼]                  │
│  Resolution:    [Native ▼]                  │
│  Aspect Ratio:  [16:9 ▼]                    │
│  VSync:         [☑]                         │
│  Shader Cache:  [☑]                         │
│                                             │
│            [Apply]  [Cancel]                │
└─────────────────────────────────────────────┘
```

---

## Font Rendering

### Text Rendering Strategy
**Option 1: Bitmap Fonts (Simple)**
- Pre-rendered font atlas texture
- Fixed size, fast rendering
- Limited scalability

**Option 2: SDF Fonts (Better)**
- Signed Distance Field fonts
- Smooth scaling at any size
- Single texture atlas

**Option 3: FreeType (Most Flexible)**
- Link FreeType library
- Rasterize glyphs on-demand
- Full Unicode support, any font

**Recommendation:** Start with bitmap fonts, migrate to SDF for production.

### Font Atlas Layout
```
Texture Atlas (2048x2048):
┌──────────────────────────────────┐
│ A B C D E F G H I J K L M N O P │
│ Q R S T U V W X Y Z 0 1 2 3 4 5 │
│ 6 7 8 9 ! @ # $ % ^ & * ( ) - + │
│ [ ] { } | \ / < > ? . , ; : ' " │
│ ...                              │
└──────────────────────────────────┘
```

Store glyph metadata:
```zig
pub const Glyph = struct {
    char: u21,           // Unicode codepoint
    atlas_x: u16,        // Position in texture
    atlas_y: u16,
    width: u16,
    height: u16,
    offset_x: i16,       // Rendering offset
    offset_y: i16,
    advance: u16,        // Horizontal advance
};
```

---

## Asset Management

### Icon/Thumbnail Loading
```zig
pub const GameInfo = struct {
    title: []const u8,
    path: []const u8,
    icon_texture: ?TextureHandle,  // Loaded from game NACP
    play_time: u64,
    last_played: i64,
};

pub fn loadGameIcon(game_path: []const u8) !TextureHandle {
    // Extract icon from NSP/XCI/NRO
    // Decode JPEG/PNG
    // Upload to GPU texture
}
```

### Icon Cache
- Cache icons on disk (`~/.config/zyujinx/icons/<title_id>.png`)
- Lazy load on scroll (don't load all icons at startup)
- Placeholder icon for missing/loading icons

---

## Theme System

### Color Palette
```zig
pub const Theme = struct {
    // Background colors
    bg_primary: Color,
    bg_secondary: Color,
    bg_tertiary: Color,
    
    // UI element colors
    button_normal: Color,
    button_hovered: Color,
    button_pressed: Color,
    button_disabled: Color,
    
    // Text colors
    text_primary: Color,
    text_secondary: Color,
    text_disabled: Color,
    
    // Accent colors
    accent: Color,
    error: Color,
    warning: Color,
    success: Color,
    
    // Transparency
    overlay_alpha: f32,
};

pub const dark_theme = Theme{
    .bg_primary = Color.fromRgb(0x1E, 0x1E, 0x1E),
    .bg_secondary = Color.fromRgb(0x2D, 0x2D, 0x2D),
    // ...
};

pub const light_theme = Theme{ /* ... */ };
```

---

## Performance Optimization

### Rendering Batching
```zig
pub const DrawBatch = struct {
    vertices: ArrayList(Vertex),
    indices: ArrayList(u16),
    texture: ?TextureHandle,
    
    pub fn flush(self: *DrawBatch) void {
        // Upload to GPU and draw
        // Clear buffers for next batch
    }
};

// Usage:
batch.begin(texture);
for (items) |item| {
    batch.addQuad(...);  // Accumulate
}
batch.flush();  // Single draw call
```

### Lazy Rendering
- Only redraw UI when state changes (not every frame)
- Cache rendered text as textures
- Dirty rectangles for partial updates (advanced)

### Input Debouncing
- Avoid processing same click multiple times
- Rate-limit hover events
- Smooth scrolling interpolation

---

## Integration with Emulator Core

### UI ↔ Emulator Communication
```zig
pub const EmulatorCommand = union(enum) {
    load_game: []const u8,
    pause,
    resume,
    stop,
    screenshot,
    set_setting: struct { key: []const u8, value: []const u8 },
};

pub const EmulatorStatus = struct {
    running: bool,
    paused: bool,
    fps: f32,
    frame_time_ms: f32,
    title: []const u8,
};

pub fn updateUI(state: *UIState, emu_status: EmulatorStatus) void {
    // Update UI based on emulator state
}

pub fn getCommand(state: *UIState) ?EmulatorCommand {
    // Check if UI generated any commands this frame
}
```

### Rendering Integration
```zig
pub fn renderFrame(state: *UIState, emu_output: ?TextureHandle) void {
    renderer.clear(theme.bg_primary);
    
    if (emu_output) |texture| {
        // Emulator is running - render game output
        renderer.drawTexture(texture, 0, 0, screen_width, screen_height);
        
        // Render HUD overlay
        if (state.show_fps) {
            drawFPS(state.fps);
        }
        
        if (state.paused) {
            drawPauseMenu(state);
        }
    } else {
        // No emulation - show launcher
        drawLauncher(state);
    }
    
    renderer.present();
}
```

---

## File Dialogs

Since we're not using a framework, file dialogs need special handling:

### Option 1: Native OS Dialogs
```zig
// Platform-specific implementations
pub fn openFileDialog(title: []const u8, filter: []const u8) ?[]const u8 {
    if (builtin.os.tag == .windows) {
        // Use Win32 GetOpenFileName
    } else if (builtin.os.tag == .macos) {
        // Use NSOpenPanel
    } else if (builtin.os.tag == .linux) {
        // Use xdg-desktop-portal or zenity fallback
    }
}
```

### Option 2: Custom File Browser Widget
- Implement custom directory browser
- More control, but more work
- Better for consistent cross-platform UX

**Recommendation:** Use native dialogs for simplicity.

---

## Implementation Phases

### Phase 1: Rendering Foundation (Week 1-2)
1. Set up renderer.zig with basic primitives (rect, line, triangle)
2. Implement font.zig with bitmap font loading
3. Create simple text rendering
4. Test with "Hello World" overlay on emulator output

### Phase 2: Basic Widgets (Week 3-4)
1. Implement button widget
2. Implement text input widget
3. Implement checkbox and slider
4. Test interactive demo screen

### Phase 3: Launcher Screen (Week 5-6)
1. Game scanning and metadata extraction
2. Game card grid rendering
3. Search and filter functionality
4. Launch integration with emulator core

### Phase 4: Settings System (Week 7-8)
1. Settings persistence (JSON config file)
2. Settings overlay UI with tabs
3. All settings categories implemented
4. Input mapping UI

### Phase 5: Emulation HUD (Week 9-10)
1. FPS and performance overlay
2. Pause menu
3. Screenshot functionality
4. Debug overlays (optional)

### Phase 6: Polish (Week 11-12)
1. Theme system with dark/light modes
2. Animations and transitions
3. Gamepad navigation throughout UI
4. Error handling and dialogs
5. Icons and visual assets

---

## Dependencies

**Minimal external dependencies:**
- Existing Vulkan/OpenGL backend (already in `src/graphics/`)
- Image loading library (stb_image or similar) for icons/fonts
- Optional: FreeType for advanced text rendering

**All in Zig, no heavy frameworks!**

---

## Testing Strategy

1. **Visual regression tests**: Screenshot comparison
2. **Input tests**: Simulate mouse/keyboard events
3. **Layout tests**: Verify positioning at different resolutions
4. **Performance tests**: Measure frame time with UI overhead
5. **Manual QA**: Test on all platforms (Linux, macOS, Windows)

---

## Next Steps

1. Create renderer.zig with Vulkan/OpenGL quad rendering
2. Implement bitmap font loading and text rendering
3. Build basic button widget and test interactivity
4. Create minimal launcher screen mockup
5. Integrate with emulator core for fullscreen testing
