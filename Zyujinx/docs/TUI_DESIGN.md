# Zyujinx TUI Screenshots (ASCII Art Mock-up)

## Game Library View (Main Screen)

```
┌─────────────────────────────────────────────────────────────────────────────────┐
│ ZYUJINX - Nintendo Switch Emulator                                              │
├─────────────────────────────────────────────────────────────────────────────────┤
│ Games: 5 | Sort: Name (A-Z) | Press ? for help                                  │
────────────────────────────────────────────────────────────────────────────────────
>  Animal Crossing: New Horizons          01006F8002326000  v2.0.6      60h 0m    
   Pokemon Sword                           0100ABF008968000  v1.3.2      40h 0m    
   Splatoon 2                              01003BC0000A0000  v5.5.1      0h 0m     
   Super Mario Odyssey                     0100000000010000  v1.3.0      10h 0m    
   The Legend of Zelda: Breath of the Wild 01007EF00011E000  v1.6.0      20h 0m    ▼
                                                                                    
                                                                                    
                                                                                    
────────────────────────────────────────────────────────────────────────────────────
       Enter/Space: Launch | /: Search | S: Sort | c: Settings | q: Quit | ?: Help
```

## Search Mode

```
┌─────────────────────────────────────────────────────────────────────────────────┐
│ ZYUJINX - Nintendo Switch Emulator                                              │
├─────────────────────────────────────────────────────────────────────────────────┤
│ Search: zelda▊                                                                   │
────────────────────────────────────────────────────────────────────────────────────
>  The Legend of Zelda: Breath of the Wild 01007EF00011E000  v1.6.0      20h 0m    
                                                                                    
                                                                                    
                                                                                    
                                                                                    
                                                                                    
                                                                                    
                                                                                    
────────────────────────────────────────────────────────────────────────────────────
       Enter/Space: Launch | /: Search | S: Sort | c: Settings | q: Quit | ?: Help
```

## Help Overlay

```
┌─────────────────────────────────────────────────────────────────────────────────┐
│ ZYUJINX - Nintendo Switch Emulator                                              │
├─────────────────────────────────────────────────────────────────────────────────┤
│ Games: 5 | Sort: Name (A-Z) | Press ? for help                                  │
────────────────────────────────────────────────────────────────────────────────────
   Animal Crossing: New Horizons          01006F8002326000  v2.0.6      60h 0m    
   Pokemon Sword        ╭──────────────────────────────────────────────────────╮   
   Splatoon 2           │ Help                                                 │   
   Super Mario Odyssey  │                                                      │   
   The Legend of Zelda: │ Navigation:                                          │   
                        │   ↑/k/w      - Move up                               │   
                        │   ↓/j/s      - Move down                             │   
                        │   PgUp/PgDn  - Page up/down                          │   
                        │   Home/g     - First game                            │   
                        │   End/G      - Last game                             │   
                        │                                                      │   
                        │ Actions:                                             │   
                        │   Enter/l    - Launch game                           │   
                        │   /          - Search games                          │   
                        │   S          - Change sort mode                      │   
                        │   c          - Open settings                         │   
                        │   q/Ctrl+C   - Quit                                  │   
                        │                                                      │   
                        │ Press ? to close this help                           │   
                        ╰──────────────────────────────────────────────────────╯   
────────────────────────────────────────────────────────────────────────────────────
       Enter/Space: Launch | /: Search | S: Sort | c: Settings | q: Quit | ?: Help
```

## Sort Mode: Recently Played

```
┌─────────────────────────────────────────────────────────────────────────────────┐
│ ZYUJINX - Nintendo Switch Emulator                                              │
├─────────────────────────────────────────────────────────────────────────────────┤
│ Games: 5 | Sort: Recently Played | Press ? for help                             │
────────────────────────────────────────────────────────────────────────────────────
>  The Legend of Zelda: Breath of the Wild 01007EF00011E000  v1.6.0      20h 0m    
   Super Mario Odyssey                     0100000000010000  v1.3.0      10h 0m    
   Animal Crossing: New Horizons           01006F8002326000  v2.0.6      60h 0m    
   Pokemon Sword                           0100ABF008968000  v1.3.2      40h 0m    
   Splatoon 2                              01003BC0000A0000  v5.5.1      0h 0m     
                                                                                    
                                                                                    
                                                                                    
────────────────────────────────────────────────────────────────────────────────────
       Enter/Space: Launch | /: Search | S: Sort | c: Settings | q: Quit | ?: Help
```

## Features Highlighted

### Visual Elements
- **Header Bar**: Blue background with white text showing emulator name
- **Status Line**: Shows game count, current sort mode, and help hint
- **Separator Lines**: Unicode box drawing characters (─)
- **Selection Highlight**: Cyan background for selected game (shown with >)
- **Scroll Indicators**: Up/Down arrows (▲/▼) when more games exist
- **Search Cursor**: Blinking block (▊) in search mode
- **Help Modal**: Box with rounded corners (╭╮╰╯)

### Color Scheme
- Header: White on Blue (bold)
- Status: Bright White on Default
- Selected Row: Black on Cyan
- Normal Row: Bright White on Default  
- Separators: Bright Black (gray)
- Search Text: Bright Yellow
- Help Box: Bright White on Black

### Information Display
- **Title**: Game name (truncated to fit)
- **Title ID**: 16-character hex identifier
- **Version**: Game version number
- **Play Time**: Hours and minutes played

### Interaction
- Vim-style keys (h/j/k/l) work in addition to arrow keys
- Forward slash (/) for search (like vim)
- Single-key commands for common actions
- Modal help overlay (toggle with ?)

## Technical Notes

- Terminal size requirement: Minimum 80x24
- Color support: 256-color ANSI
- Character encoding: UTF-8 for box drawing
- Input: Raw terminal mode for responsive controls
- Rendering: Optimized differential updates (only changed cells)

## Future Enhancements

- Game icons (using half-block characters for ASCII art)
- Multiple columns for grid view
- Preview pane showing game details
- Controller button indicators
- Progress bars for loading
- Toast notifications
- Color themes (light/dark mode)
