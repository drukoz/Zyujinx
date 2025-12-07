/// Test threading SVCs without loading external ROMs
const std = @import("std");
const emulator = @import("emulator");
const cpu = @import("cpu");

pub fn main() !void {
    var gpa = std.heap.GeneralPurposeAllocator(.{}){};
    defer _ = gpa.deinit();
    const allocator = gpa.allocator();

    std.debug.print("\n=== Zyujinx Threading Test ===\n\n", .{});

    // Initialize emulator
    std.debug.print("[1/3] Creating emulator instance...\n", .{});
    var emu = try emulator.Emulator.init(allocator);
    defer emu.deinit();

    emu.config.graphics_backend = .opengl;
    emu.config.audio.enable_audio = false;

    std.debug.print("[2/3] Initializing emulator subsystems...\n", .{});
    try emu.initialize();

    std.debug.print("[3/3] Testing threading SVCs...\n\n", .{});

    // Get CPU context
    if (emu.cpu_context) |cpu_ctx| {
        if (emu.kernel_context) |kctx| {
            if (kctx.getPrimaryThread()) |thread| {
                if (thread.execution_context) |exec_ctx| {
                    std.debug.print("=== Manual SVC Tests ===\n\n", .{});

                    // Test 1: SleepThread (SVC 0x0B)
                    std.debug.print("Test 1: SleepThread(1000000ns)\n", .{});
                    exec_ctx.setX(0, 1000000); // 1ms
                    if (emu.svc_handler) |svc| {
                        svc.handleSvc(exec_ctx, 0x0B) catch |err| {
                            std.debug.print("  Error: {}\n", .{err});
                        };
                        const result = exec_ctx.getX(0);
                        std.debug.print("  Result: 0x{X} ({})\n\n", .{ result, if (result == 0) "Success" else "Error" });
                    }

                    // Test 2: CreateThread (SVC 0x08)
                    std.debug.print("Test 2: CreateThread(entry=0x10000000, priority=32)\n", .{});
                    exec_ctx.setX(0, 0); // handle_out ptr (we'll ignore for now)
                    exec_ctx.setX(1, 0x10000000); // entry point
                    exec_ctx.setX(2, 0x12345678); // arg
                    exec_ctx.setX(3, 0x80000000); // stack_top
                    exec_ctx.setX(4, 32); // priority
                    if (emu.svc_handler) |svc| {
                        svc.handleSvc(exec_ctx, 0x08) catch |err| {
                            std.debug.print("  Error: {}\n", .{err});
                        };
                        const result = exec_ctx.getX(0);
                        std.debug.print("  Result: 0x{X} ({})\n\n", .{ result, if (result == 0) "Success" else "Error" });
                    }

                    // Test 3: GetSystemTick (SVC 0x32)
                    std.debug.print("Test 3: GetSystemTick()\n", .{});
                    if (emu.svc_handler) |svc| {
                        svc.handleSvc(exec_ctx, 0x32) catch |err| {
                            std.debug.print("  Error: {}\n", .{err});
                        };
                        const ticks = exec_ctx.getX(0);
                        std.debug.print("  System ticks: {}\n\n", .{ticks});
                    }

                    // Test 4: WaitSynchronization (SVC 0x18)
                    std.debug.print("Test 4: WaitSynchronization(handles=[], timeout=1000000ns)\n", .{});
                    exec_ctx.setX(0, 0); // index_out
                    exec_ctx.setX(1, 0); // handles_ptr (null)
                    exec_ctx.setX(2, 0); // handle_count
                    exec_ctx.setX(3, 1000000); // timeout 1ms
                    if (emu.svc_handler) |svc| {
                        svc.handleSvc(exec_ctx, 0x18) catch |err| {
                            std.debug.print("  Error: {}\n", .{err});
                        };
                        const result = exec_ctx.getX(0);
                        std.debug.print("  Result: 0x{X} ({})\n\n", .{ result, if (result == 0) "Success" else "Error" });
                    }

                    std.debug.print("=== All SVC tests complete ===\n", .{});
                }
            }
        }
    }

    std.debug.print("\n=== Test Complete ===\n", .{});
}
