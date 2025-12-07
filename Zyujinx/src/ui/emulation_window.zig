/// Emulation Window - SDL2 display window for showing emulator output
/// Displays the emulator's framebuffer and handles input during gameplay
const std = @import("std");
const sdl2 = @import("sdl2.zig");
const emulator_mod = @import("emulator"); // Use module import instead of relative path

pub const EmulationWindow = struct {
    allocator: std.mem.Allocator,
    window: sdl2.Window,
    renderer: *sdl2.c.SDL_Renderer,
    texture: *sdl2.c.SDL_Texture,
    width: u32,
    height: u32,
    emulator: *emulator_mod.Emulator,
    running: bool = true,
    paused: bool = false,

    pub const Action = enum {
        none,
        quit,
        toggle_pause,
    };

    pub fn init(allocator: std.mem.Allocator, emu: *emulator_mod.Emulator, title: []const u8) !*EmulationWindow {
        const display_size = emu.getDisplaySize();

        const window_config = sdl2.WindowConfig{
            .title = title,
            .width = @intCast(display_size.width),
            .height = @intCast(display_size.height),
            .resizable = true,
            .vsync = true,
            .opengl = false, // Use SDL2 renderer for simplicity
        };

        const window = try sdl2.Window.create(window_config);

        // Create SDL2 renderer with VSync
        const renderer = sdl2.c.SDL_CreateRenderer(
            window.handle,
            -1,
            sdl2.c.SDL_RENDERER_ACCELERATED | sdl2.c.SDL_RENDERER_PRESENTVSYNC,
        ) orelse {
            window.destroy();
            return error.SDL_CreateRendererFailed;
        };

        // Create streaming texture for framebuffer updates
        const texture = sdl2.c.SDL_CreateTexture(
            renderer,
            sdl2.c.SDL_PIXELFORMAT_RGBA32,
            sdl2.c.SDL_TEXTUREACCESS_STREAMING,
            @intCast(display_size.width),
            @intCast(display_size.height),
        ) orelse {
            sdl2.c.SDL_DestroyRenderer(renderer);
            window.destroy();
            return error.SDL_CreateTextureFailed;
        };

        const self = try allocator.create(EmulationWindow);
        self.* = .{
            .allocator = allocator,
            .window = window,
            .renderer = renderer,
            .texture = texture,
            .width = display_size.width,
            .height = display_size.height,
            .emulator = emu,
        };

        return self;
    }

    pub fn deinit(self: *EmulationWindow) void {
        sdl2.c.SDL_DestroyTexture(self.texture);
        sdl2.c.SDL_DestroyRenderer(self.renderer);
        self.window.destroy();
        self.allocator.destroy(self);
    }

    /// Process SDL events and return action
    pub fn handleInput(self: *EmulationWindow) !Action {
        while (sdl2.Event.poll()) |event| {
            switch (event.type) {
                .quit => {
                    return .quit;
                },
                .key_down => {
                    const key = event.key.keysym.sym;
                    if (key == sdl2.c.SDLK_ESCAPE) {
                        return .quit;
                    } else if (key == sdl2.c.SDLK_SPACE) {
                        if (self.paused) {
                            self.paused = false;
                            self.emulator.resumeEmulation();
                        } else {
                            self.paused = true;
                            self.emulator.pause();
                        }
                        return .toggle_pause;
                    }
                },
                else => {},
            }
        }
        return .none;
    }

    /// Update display with current emulator framebuffer
    pub fn present(self: *EmulationWindow) !void {
        // Get framebuffer from emulator
        if (self.emulator.getPresentFramebuffer()) |fb| {
            const fb_data = fb.getData();

            if (fb_data.len > 0) {
                // Update SDL texture with framebuffer data
                const result = sdl2.c.SDL_UpdateTexture(
                    self.texture,
                    null, // Update entire texture
                    fb_data.ptr,
                    @intCast(self.width * 4), // pitch (bytes per row, RGBA = 4 bytes)
                );

                if (result != 0) {
                    std.debug.print("SDL_UpdateTexture failed: {s}\n", .{sdl2.c.SDL_GetError()});
                    return error.SDL_UpdateTextureFailed;
                }
            }
        }

        // Clear renderer with black
        _ = sdl2.c.SDL_SetRenderDrawColor(self.renderer, 0, 0, 0, 255);
        _ = sdl2.c.SDL_RenderClear(self.renderer);

        // Copy texture to renderer
        _ = sdl2.c.SDL_RenderCopy(self.renderer, self.texture, null, null);

        // Draw pause overlay if paused
        if (self.paused) {
            // Semi-transparent dark overlay
            _ = sdl2.c.SDL_SetRenderDrawBlendMode(self.renderer, sdl2.c.SDL_BLENDMODE_BLEND);
            _ = sdl2.c.SDL_SetRenderDrawColor(self.renderer, 0, 0, 0, 128);
            _ = sdl2.c.SDL_RenderFillRect(self.renderer, null);

            // TODO: Draw "PAUSED" text
            // For now just the overlay is enough
        }

        // Present to screen
        sdl2.c.SDL_RenderPresent(self.renderer);
    }

    /// Run emulation loop for one frame
    pub fn runFrame(self: *EmulationWindow) !void {
        if (!self.paused) {
            try self.emulator.runFrame();
        }
        try self.present();
    }

    /// Main emulation loop - call this after creating the window
    pub fn run(self: *EmulationWindow) !void {
        while (self.running) {
            const action = try self.handleInput();
            switch (action) {
                .quit => {
                    self.running = false;
                    break;
                },
                .toggle_pause => {},
                .none => {},
            }

            // Run one frame
            try self.runFrame();

            // Small delay to prevent 100% CPU when paused
            if (self.paused) {
                sdl2.delay(16); // ~60 FPS even when paused
            }
        }
    }
};
