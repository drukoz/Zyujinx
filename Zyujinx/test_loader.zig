const std = @import("std");
const hle = @import("src/hle/hle.zig");

pub fn main() !void {
    var gpa = std.heap.GeneralPurposeAllocator(.{}){};
    defer _ = gpa.deinit();
    const allocator = gpa.allocator();

    const args = try std.process.argsAlloc(allocator);
    defer std.process.argsFree(allocator, args);

    if (args.len < 2) {
        std.debug.print("Usage: {s} <path-to-nro-or-nsp>\n", .{args[0]});
        return;
    }

    const game_path = args[1];
    std.debug.print("Loading game: {s}\n", .{game_path});

    // Detect format
    const format = hle.game_loader.GameLoader.detectFormat(game_path) catch |err| {
        std.debug.print("Failed to detect format: {}\n", .{err});
        return err;
    };

    std.debug.print("Detected format: {s}\n", .{@tagName(format)});

    // Create loader
    var loader = hle.game_loader.GameLoader.init(allocator);

    // Load based on format
    const game = switch (format) {
        .NRO => blk: {
            std.debug.print("Loading NRO homebrew...\n", .{});
            const loaded = loader.loadNro(game_path) catch |err| {
                std.debug.print("Failed to load NRO: {}\n", .{err});
                return err;
            };
            break :blk loaded;
        },
        .NSP => {
            std.debug.print("NSP format detected but not yet implemented\n", .{});
            return error.NotImplemented;
        },
        .Unknown => {
            std.debug.print("Unknown file format\n", .{});
            return error.UnknownFormat;
        },
    };
    var game_mut = game;
    defer game_mut.deinit();

    std.debug.print("\n=== Game Loaded Successfully ===\n", .{});
    std.debug.print("Name: {s}\n", .{game.name});
    std.debug.print("Entry Point: 0x{x:0>16}\n", .{game.entry_point});
    std.debug.print("Version: {}\n", .{game.version});
    std.debug.print("Is Homebrew: {}\n", .{game.is_homebrew});
    std.debug.print("\nMemory Sections:\n", .{});
    std.debug.print("  .text: {} bytes (code)\n", .{game.text_section.len});
    std.debug.print("  .ro:   {} bytes (read-only data)\n", .{game.ro_section.len});
    std.debug.print("  .data: {} bytes (read-write data)\n", .{game.data_section.len});
    std.debug.print("  .bss:  {} bytes (zero-initialized)\n", .{game.bss_section.len});

    const total_size = game.text_section.len + game.ro_section.len + game.data_section.len + game.bss_section.len;
    std.debug.print("\nTotal memory required: {} bytes ({d:.2} MB)\n", .{ total_size, @as(f64, @floatFromInt(total_size)) / 1024.0 / 1024.0 });
}
