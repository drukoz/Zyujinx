# Zyujinx Settings TUI Screenshots (ASCII Art Mock-up)

## Settings - General Tab

```
┌─────────────────────────────────────────────────────────────────────────────────┐
│ ZYUJINX SETTINGS                                                                 │
├─────────────────────────────────────────────────────────────────────────────────┤
│  General   Graphics   Audio   Input   System                                    │
────────────────────────────────────────────────────────────────────────────────────
│                                                                                  │
│ >  Enable Multicore CPU Emulation                                          [✓]  │
│    Enable PPTC (Profiled Persistent Translation Cache)                     [✓]  │
│                                                                                  │
│                                                                                  │
│                                                                                  │
│                                                                                  │
│                                                                                  │
│                                                                                  │
│                                                                                  │
│                                                                                  │
────────────────────────────────────────────────────────────────────────────────────
       ←/→/H/L: Switch Tab | ↑/↓: Navigate | Enter/Space: Toggle | S: Save | q/Esc: Back
```

## Settings - Graphics Tab

```
┌─────────────────────────────────────────────────────────────────────────────────┐
│ ZYUJINX SETTINGS                                                    [MODIFIED]   │
├─────────────────────────────────────────────────────────────────────────────────┤
│  General   Graphics   Audio   Input   System                                    │
────────────────────────────────────────────────────────────────────────────────────
│                                                                                  │
│ >  Enable VSync                                                             [✓]  │
│    Graphics Backend: Vulkan                                                      │
│    Resolution Scale: 2x                                                          │
│                                                                                  │
│                                                                                  │
│                                                                                  │
│                                                                                  │
│                                                                                  │
│                                                                                  │
│                                                                                  │
────────────────────────────────────────────────────────────────────────────────────
       ←/→/H/L: Switch Tab | ↑/↓: Navigate | Enter/Space: Toggle | S: Save | q/Esc: Back
```

## Settings - Audio Tab

```
┌─────────────────────────────────────────────────────────────────────────────────┐
│ ZYUJINX SETTINGS                                                                 │
├─────────────────────────────────────────────────────────────────────────────────┤
│  General   Graphics   Audio   Input   System                                    │
────────────────────────────────────────────────────────────────────────────────────
│                                                                                  │
│    Enable Audio                                                             [✓]  │
│ >  Volume: 80%                   ████████████████████████████████░░░░░░░░       │
│                                                                                  │
│                                                                                  │
│                                                                                  │
│                                                                                  │
│                                                                                  │
│                                                                                  │
│                                                                                  │
────────────────────────────────────────────────────────────────────────────────────
       ←/→/H/L: Switch Tab | ↑/↓: Navigate | Enter/Space: Toggle | S: Save | q/Esc: Back
```

## Settings - Input Tab

```
┌─────────────────────────────────────────────────────────────────────────────────┐
│ ZYUJINX SETTINGS                                                                 │
├─────────────────────────────────────────────────────────────────────────────────┤
│  General   Graphics   Audio   Input   System                                    │
────────────────────────────────────────────────────────────────────────────────────
│                                                                                  │
│    Controller Configuration                                                      │
│    Keyboard Mapping                                                              │
│    Mouse Settings                                                                │
│                                                                                  │
│    Press 'c' to open Controller Configuration (GUI)                             │
│                                                                                  │
│                                                                                  │
│                                                                                  │
│                                                                                  │
────────────────────────────────────────────────────────────────────────────────────
       ←/→/H/L: Switch Tab | ↑/↓: Navigate | Enter/Space: Toggle | S: Save | q/Esc: Back
```

## Settings - System Tab

```
┌─────────────────────────────────────────────────────────────────────────────────┐
│ ZYUJINX SETTINGS                                                                 │
├─────────────────────────────────────────────────────────────────────────────────┤
│  General   Graphics   Audio   Input   System                                    │
────────────────────────────────────────────────────────────────────────────────────
│                                                                                  │
│    System Language: English                                                      │
│    System Region: USA                                                            │
│                                                                                  │
│                                                                                  │
│                                                                                  │
│                                                                                  │
│                                                                                  │
│                                                                                  │
│                                                                                  │
────────────────────────────────────────────────────────────────────────────────────
       ←/→/H/L: Switch Tab | ↑/↓: Navigate | Enter/Space: Toggle | S: Save | q/Esc: Back
```

## Features Highlighted

### Visual Elements
- **Header Bar**: Blue background with emulator name
- **Modified Indicator**: Yellow [MODIFIED] tag when settings changed
- **Tab Bar**: Active tab highlighted with cyan background
- **Selection Indicator**: Yellow arrow (>) for selected option
- **Checkboxes**: [✓] for enabled, [ ] for disabled
- **Progress Bars**: Block characters (█░) for volume display
- **Color Coding**:
  - Enabled options: Bright green checkmarks
  - Disabled options: Gray checkmarks
  - Selected items: Bright yellow text
  - Normal items: Bright white text

### Tab Navigation
- **Arrow Keys**: ← → to switch tabs
- **Vim Keys**: H (left), L (right) for tab switching
- **Visual Feedback**: Active tab has cyan background

### Option Types

1. **Boolean Options**
   - Toggle with Enter/Space
   - Visual checkbox feedback
   - Examples: Enable VSync, Enable Multicore

2. **Choice Options**
   - Cycle through values with Enter/Space
   - Display current value
   - Examples: Graphics Backend, Resolution Scale

3. **Range Options**
   - Adjust with Enter/Space
   - Visual progress bar
   - Examples: Volume percentage

4. **Action Options**
   - Trigger external actions
   - Examples: Controller Configuration (opens GUI)

### Keyboard Shortcuts

- **Tab Switching**: ← → or H L
- **Navigation**: ↑ ↓ or k j
- **Toggle/Adjust**: Enter or Space
- **Save**: S
- **Cancel**: q or Esc

### State Management

- **Modified Indicator**: Shows [MODIFIED] in header when changes are unsaved
- **Save Confirmation**: Press 'S' to save all changes
- **Cancel**: Press 'q' or Esc to discard changes and return to library

### Integration Points

- **Input Tab**: Link to Controller Configuration GUI
  - Press 'c' when on Input tab to open graphical controller mapper
  - Seamless transition from TUI to GUI window

## Technical Implementation

### Tab System
- Enum-based tab selection
- Next/prev navigation
- Per-tab option count tracking

### Option Selection
- Index-based selection within each tab
- Boundary checking for navigation
- Context-sensitive option count

### Value Storage
- Struct fields for each setting
- Modified flag for save detection
- Type-safe value access

### Rendering
- Differential rendering (only changed cells)
- Tab-specific rendering functions
- Reusable option drawing helpers

## Future Enhancements

- **Searchable Settings**: Quick search across all tabs
- **Setting Descriptions**: Tooltip-style help text
- **Keyboard Shortcuts**: Custom keybinding configuration
- **Themes**: Light/dark mode toggle
- **Import/Export**: Settings backup and restore
- **Reset to Defaults**: Per-tab or global reset
- **Setting Validation**: Range checking and warnings
- **Dependency Handling**: Disable incompatible options
