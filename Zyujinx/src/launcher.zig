/// Zyujinx TUI Launcher
/// Simple launcher to demonstrate the TUI interface
const std = @import("std");
const ui = @import("ui");

pub fn main() !void {
    var gpa = std.heap.GeneralPurposeAllocator(.{}){};
    defer _ = gpa.deinit();
    const allocator = gpa.allocator();

    // Initialize UI
    const state = try ui.UIState.init(allocator);
    defer state.deinit();

    // Run main loop
    state.run() catch |err| {
        // Terminal cleanup happens in state.deinit() via defer above
        // Print error to stderr after terminal is restored
        const stderr = std.io.getStdErr().writer();
        stderr.print("\nError: {}\n", .{err}) catch {};
        return err;
    };
}
