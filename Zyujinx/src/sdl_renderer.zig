/// SDL2 Renderer - Displays emulator framebuffer to SDL2 window
/// Simple renderer that presents the emulator's framebuffer to screen

const std = @import("std");
const emulator = @import("emulator.zig");
const graphics = @import("graphics/graphics.zig");
const sdl2 = @import("ui/sdl2.zig");

pub const SdlRenderer = struct {
    allocator: std.mem.Allocator,
    window: sdl2.Window,
    renderer: *sdl2.c.SDL_Renderer,
    texture: *sdl2.c.SDL_Texture,
    width: u32,
    height: u32,
    emu: *emulator.Emulator,
    running: bool = true,

    pub fn init(allocator: std.mem.Allocator, emu_instance: *emulator.Emulator, title: []const u8) !*SdlRenderer {
        const display_size = emu_instance.getDisplaySize();

        const window_config = sdl2.WindowConfig{
            .title = title,
            .width = @intCast(display_size.width),
            .height = @intCast(display_size.height),
            .resizable = true,
            .vsync = true,
            .opengl = false, // Use SDL2 renderer instead of OpenGL for simplicity
        };

        const window = try sdl2.Window.create(window_config);

        // Create SDL2 renderer
        const renderer = sdl2.c.SDL_CreateRenderer(
            window.handle,
            -1,
            sdl2.c.SDL_RENDERER_ACCELERATED | sdl2.c.SDL_RENDERER_PRESENTVSYNC,
        ) orelse {
            window.destroy();
            return error.SDL_CreateRendererFailed;
        };

        // Create texture for framebuffer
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

        const self = try allocator.create(SdlRenderer);
        self.* = .{
            .allocator = allocator,
            .window = window,
            .renderer = renderer,
            .texture = texture,
            .width = display_size.width,
            .height = display_size.height,
            .emu = emu_instance,
        };

        return self;
    }

    pub fn deinit(self: *SdlRenderer) void {
        sdl2.c.SDL_DestroyTexture(self.texture);
        sdl2.c.SDL_DestroyRenderer(self.renderer);
        self.window.destroy();
        self.allocator.destroy(self);
    }

    /// Process events and return false if should quit
    pub fn processEvents(self: *SdlRenderer) !bool {
        while (sdl2.Event.poll()) |event| {
            switch (event.type) {
                .quit => {
                    self.running = false;
                    return false;
                },
                .key_down => {
                    if (event.key.keysym.sym == sdl2.c.SDLK_ESCAPE) {
                        self.running = false;
                        return false;
                    }
                },
                else => {},
            }
        }
        return self.running;
    }

    /// Present the current emulator framebuffer to the screen
    pub fn present(self: *SdlRenderer) !void {
        // Get framebuffer from emulator
        if (self.emu.getPresentFramebuffer()) |fb| {
            const fb_data = fb.getData();
            
            // Update SDL texture with framebuffer data
            const result = sdl2.c.SDL_UpdateTexture(
                self.texture,
                null, // Update entire texture
                fb_data.ptr,
                @intCast(self.width * 4), // pitch (bytes per row)
            );
            
            if (result != 0) {
                std.debug.print("SDL_UpdateTexture failed: {s}\n", .{sdl2.c.SDL_GetError()});
                return error.SDL_UpdateTextureFailed;
            }
        }

        // Clear renderer
        _ = sdl2.c.SDL_SetRenderDrawColor(self.renderer, 0, 0, 0, 255);
        _ = sdl2.c.SDL_RenderClear(self.renderer);

        // Copy texture to renderer
        _ = sdl2.c.SDL_RenderCopy(self.renderer, self.texture, null, null);

        // Present to screen
        sdl2.c.SDL_RenderPresent(self.renderer);
    }

    /// Main rendering loop
    pub fn run(self: *SdlRenderer) !void {
        while (try self.processEvents()) {
            // Run one frame of emulation
            try self.emu.runFrame();

            // Present the rendered frame
            try self.present();

            // Small delay to prevent 100% CPU usage
            sdl2.delay(1);
        }
    }
};
