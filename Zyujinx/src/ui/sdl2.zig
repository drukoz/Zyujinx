/// SDL2 bindings using zig translate-c
/// Wrapper around auto-generated bindings for cleaner API
const std = @import("std");

// Import the translated SDL2 bindings
pub const c = @import("sdl2_translated.zig");

pub const InitError = error{
    SDLInitFailed,
    WindowCreationFailed,
    RendererCreationFailed,
};

// Wrapper functions matching our interface
pub fn init(_: struct { video: bool = false, audio: bool = false, gamecontroller: bool = false }) !void {
    var flags: u32 = 0;
    flags |= c.SDL_INIT_VIDEO;
    flags |= c.SDL_INIT_AUDIO;
    flags |= c.SDL_INIT_GAMECONTROLLER;
    flags |= c.SDL_INIT_EVENTS;

    if (c.SDL_Init(flags) < 0) {
        return InitError.SDLInitFailed;
    }
}

pub fn quit() void {
    c.SDL_Quit();
}

pub const Window = struct {
    handle: *c.SDL_Window,
    renderer: *c.SDL_Renderer,
    texture: ?*c.SDL_Texture = null,
    width: c_int,
    height: c_int,

    pub fn create(title: [:0]const u8, width: c_int, height: c_int) !Window {
        const flags = c.SDL_WINDOW_SHOWN | c.SDL_WINDOW_RESIZABLE;
        const handle = c.SDL_CreateWindow(
            title.ptr,
            c.SDL_WINDOWPOS_CENTERED,
            c.SDL_WINDOWPOS_CENTERED,
            width,
            height,
            flags,
        ) orelse return InitError.WindowCreationFailed;

        const renderer = c.SDL_CreateRenderer(handle, -1, 0) orelse {
            c.SDL_DestroyWindow(handle);
            return InitError.RendererCreationFailed;
        };

        // Create texture for framebuffer rendering (RGBA8)
        const texture = c.SDL_CreateTexture(
            renderer,
            c.SDL_PIXELFORMAT_RGBA8888,
            c.SDL_TEXTUREACCESS_STREAMING,
            width,
            height,
        );

        return Window{
            .handle = handle,
            .renderer = renderer,
            .texture = texture,
            .width = width,
            .height = height,
        };
    }

    pub fn destroy(self: *Window) void {
        if (self.texture) |tex| {
            c.SDL_DestroyTexture(tex);
        }
        c.SDL_DestroyRenderer(self.renderer);
        c.SDL_DestroyWindow(self.handle);
    }

    pub fn clear(self: *Window, r: u8, g: u8, b: u8) void {
        _ = c.SDL_SetRenderDrawColor(self.renderer, r, g, b, 255);
        _ = c.SDL_RenderClear(self.renderer);
    }

    pub fn present(self: *Window) void {
        c.SDL_RenderPresent(self.renderer);
    }

    /// Update texture with framebuffer data (RGBA8 format expected)
    pub fn updateTexture(self: *Window, pixels: []const u8) void {
        if (self.texture) |tex| {
            _ = c.SDL_UpdateTexture(tex, null, pixels.ptr, self.width * 4);
        }
    }

    /// Render the texture to the window
    pub fn renderTexture(self: *Window) void {
        if (self.texture) |tex| {
            _ = c.SDL_RenderCopy(self.renderer, tex, null, null);
        }
    }
};

pub const EventType = enum {
    quit,
    key_down,
    key_up,
    unknown,
};

pub const Event = struct {
    type: EventType,

    pub fn poll() ?Event {
        var sdl_event: c.SDL_Event = undefined;
        if (c.SDL_PollEvent(&sdl_event) == 0) {
            return null;
        }

        const event_type: EventType = switch (sdl_event.type) {
            c.SDL_QUIT => .quit,
            c.SDL_KEYDOWN => .key_down,
            c.SDL_KEYUP => .key_up,
            else => .unknown,
        };

        return Event{ .type = event_type };
    }
};

pub fn delay(ms: u32) void {
    c.SDL_Delay(ms);
}

pub fn getTicks() u32 {
    return c.SDL_GetTicks();
}
