// Tests for HLE filesystem and SVC implementations

const std = @import("std");
const testing = std.testing;
const hle = @import("hle.zig");

// ============================================================================
// VFS Tests
// ============================================================================

test "VFS: HostFileSystem creation" {
    var gpa = std.heap.GeneralPurposeAllocator(.{}){};
    defer _ = gpa.deinit();
    const allocator = gpa.allocator();

    // Create a temporary directory for testing
    var tmp_dir = testing.tmpDir(.{});
    defer tmp_dir.cleanup();

    const tmp_path = try tmp_dir.dir.realpathAlloc(allocator, ".");
    defer allocator.free(tmp_path);

    const host_fs = try hle.filesystem.HostFileSystem.init(allocator, tmp_path);
    defer host_fs.deinit();

    const vfs = host_fs.toVFS();
    _ = vfs;
}

test "VFS: Create and delete file" {
    var gpa = std.heap.GeneralPurposeAllocator(.{}){};
    defer _ = gpa.deinit();
    const allocator = gpa.allocator();

    var tmp_dir = testing.tmpDir(.{});
    defer tmp_dir.cleanup();

    const tmp_path = try tmp_dir.dir.realpathAlloc(allocator, ".");
    defer allocator.free(tmp_path);

    const host_fs = try hle.filesystem.HostFileSystem.init(allocator, tmp_path);
    defer host_fs.deinit();

    const vfs = host_fs.toVFS();

    // Create a file
    try vfs.createFile("test.txt", 1024);

    // Verify it exists
    const entry_type = try vfs.getEntryType("test.txt");
    try testing.expectEqual(hle.filesystem.EntryType.file, entry_type);

    // Delete the file
    try vfs.deleteFile("test.txt");
}

test "VFS: Create and delete directory" {
    var gpa = std.heap.GeneralPurposeAllocator(.{}){};
    defer _ = gpa.deinit();
    const allocator = gpa.allocator();

    var tmp_dir = testing.tmpDir(.{});
    defer tmp_dir.cleanup();

    const tmp_path = try tmp_dir.dir.realpathAlloc(allocator, ".");
    defer allocator.free(tmp_path);

    const host_fs = try hle.filesystem.HostFileSystem.init(allocator, tmp_path);
    defer host_fs.deinit();

    const vfs = host_fs.toVFS();

    // Create a directory
    try vfs.createDirectory("testdir");

    // Verify it exists
    const entry_type = try vfs.getEntryType("testdir");
    try testing.expectEqual(hle.filesystem.EntryType.directory, entry_type);

    // Delete the directory
    try vfs.deleteDirectory("testdir");
}

// ============================================================================
// RomFS Tests
// ============================================================================

test "RomFS: Header parsing" {
    var gpa = std.heap.GeneralPurposeAllocator(.{}){};
    defer _ = gpa.deinit();
    const allocator = gpa.allocator();

    // Create minimal valid RomFS header
    var header_data: [@sizeOf(hle.filesystem.romfs.RomFsHeader)]u8 = undefined;
    @memset(&header_data, 0);

    const header = @as(*hle.filesystem.romfs.RomFsHeader, @ptrCast(@alignCast(&header_data)));
    header.header_size = @sizeOf(hle.filesystem.romfs.RomFsHeader);
    header.dir_hash_table_offset = @sizeOf(hle.filesystem.romfs.RomFsHeader);
    header.dir_hash_table_size = 0x100;
    header.dir_meta_table_offset = header.dir_hash_table_offset + header.dir_hash_table_size;
    header.dir_meta_table_size = 0x100;
    header.file_hash_table_offset = header.dir_meta_table_offset + header.dir_meta_table_size;
    header.file_hash_table_size = 0x100;
    header.file_meta_table_offset = header.file_hash_table_offset + header.file_hash_table_size;
    header.file_meta_table_size = 0x100;
    header.data_offset = header.file_meta_table_offset + header.file_meta_table_size;

    // Create full buffer with padding
    const total_size = header.data_offset + 0x1000;
    const buffer = try allocator.alloc(u8, total_size);
    defer allocator.free(buffer);
    @memset(buffer, 0);

    // Copy header to buffer
    @memcpy(buffer[0..header_data.len], &header_data);

    // Parse RomFS
    const romfs = try hle.filesystem.romfs.RomFs.init(allocator, buffer);
    defer romfs.deinit();

    try testing.expectEqual(header.header_size, romfs.header.header_size);
}

// ============================================================================
// Save Data Tests
// ============================================================================

test "SaveData: Manager creation" {
    var gpa = std.heap.GeneralPurposeAllocator(.{}){};
    defer _ = gpa.deinit();
    const allocator = gpa.allocator();

    var tmp_dir = testing.tmpDir(.{});
    defer tmp_dir.cleanup();

    const tmp_path = try tmp_dir.dir.realpathAlloc(allocator, ".");
    defer allocator.free(tmp_path);

    const save_manager = try hle.filesystem.save_data.SaveDataManager.init(allocator, tmp_path);
    defer save_manager.deinit();
}

test "SaveData: Create and delete save" {
    var gpa = std.heap.GeneralPurposeAllocator(.{}){};
    defer _ = gpa.deinit();
    const allocator = gpa.allocator();

    var tmp_dir = testing.tmpDir(.{});
    defer tmp_dir.cleanup();

    const tmp_path = try tmp_dir.dir.realpathAlloc(allocator, ".");
    defer allocator.free(tmp_path);

    const save_manager = try hle.filesystem.save_data.SaveDataManager.init(allocator, tmp_path);
    defer save_manager.deinit();

    // Create save data
    const save_id = try save_manager.createSaveData(
        .{
            .program_id = 0x0100000000001000,
            .user_id = 0,
            .save_data_id = 0x8000000000000001,
            .save_type = .system,
            .rank = 0,
            .index = 0,
        },
        .{
            .save_data_size = 0x100000,
            .journal_size = 0x10000,
            .available_size = 0x100000,
            .owner_id = 0x0100000000001000,
            .flags = .{},
            .space_id = .system,
        },
    );

    try testing.expectEqual(@as(u64, 0x8000000000000001), save_id);

    // Delete save data
    try save_manager.deleteSaveData(save_id);
}

test "SaveData: Read and write extra data" {
    var gpa = std.heap.GeneralPurposeAllocator(.{}){};
    defer _ = gpa.deinit();
    const allocator = gpa.allocator();

    var tmp_dir = testing.tmpDir(.{});
    defer tmp_dir.cleanup();

    const tmp_path = try tmp_dir.dir.realpathAlloc(allocator, ".");
    defer allocator.free(tmp_path);

    const save_manager = try hle.filesystem.save_data.SaveDataManager.init(allocator, tmp_path);
    defer save_manager.deinit();

    const save_id = try save_manager.createSaveData(
        .{
            .program_id = 0x0100000000001000,
            .user_id = 0,
            .save_data_id = 0x8000000000000002,
            .save_type = .account,
            .rank = 0,
            .index = 0,
        },
        .{
            .save_data_size = 0x100000,
            .journal_size = 0x10000,
            .available_size = 0x100000,
            .owner_id = 0x0100000000001000,
            .flags = .{},
            .space_id = .user,
        },
    );
    defer save_manager.deleteSaveData(save_id) catch {};

    // Read extra data
    const extra_data = try save_manager.readExtraData(save_id);
    try testing.expectEqual(@as(u64, 0x0100000000001000), extra_data.attribute.program_id);
}

// ============================================================================
// Content Manager Tests
// ============================================================================

test "ContentManager: Creation" {
    var gpa = std.heap.GeneralPurposeAllocator(.{}){};
    defer _ = gpa.deinit();
    const allocator = gpa.allocator();

    var tmp_dir = testing.tmpDir(.{});
    defer tmp_dir.cleanup();

    const tmp_path = try tmp_dir.dir.realpathAlloc(allocator, ".");
    defer allocator.free(tmp_path);

    const content_manager = try hle.filesystem.content.ContentManager.init(allocator, tmp_path, null);
    defer content_manager.deinit();
}

test "ContentManager: Register and find content" {
    var gpa = std.heap.GeneralPurposeAllocator(.{}){};
    defer _ = gpa.deinit();
    const allocator = gpa.allocator();

    var tmp_dir = testing.tmpDir(.{});
    defer tmp_dir.cleanup();

    const tmp_path = try tmp_dir.dir.realpathAlloc(allocator, ".");
    defer allocator.free(tmp_path);

    const content_manager = try hle.filesystem.content.ContentManager.init(allocator, tmp_path, null);
    defer content_manager.deinit();

    const title_id: u64 = 0x0100000000001000;
    const content_id = [_]u8{0} ** 16;

    // Register content
    try content_manager.registerContent(
        title_id,
        content_id,
        .program,
        "/fake/path/to/content.nca",
    );

    // Check if content exists
    try testing.expect(content_manager.hasContent(title_id, .program));
}

// ============================================================================
// SVC Memory Tests
// ============================================================================

test "SVC: Memory operations basic validation" {
    const Result = hle.svc.memory.Result;

    // Test alignment validation
    var address: u64 = 0;
    const result = hle.svc.memory.svcSetHeapSize(&address, 0x100000);
    try testing.expectEqual(Result.success, result);

    // Test invalid alignment
    const result2 = hle.svc.memory.svcSetMemoryPermission(0x123, 0x1000, .{});
    try testing.expectEqual(Result.invalid_address, result2);

    // Test invalid size
    const result3 = hle.svc.memory.svcSetMemoryPermission(0x1000, 0, .{});
    try testing.expectEqual(Result.invalid_size, result3);
}

test "SVC: Memory permission flags" {
    const MemoryPermission = hle.svc.memory.MemoryPermission;

    const perm_rw = MemoryPermission{ .read = true, .write = true };
    try testing.expect(perm_rw.read);
    try testing.expect(perm_rw.write);
    try testing.expect(!perm_rw.execute);
}

// ============================================================================
// SVC Threading Tests
// ============================================================================

test "SVC: Thread priority validation" {
    const Result = hle.svc.memory.Result;

    var handle: u32 = 0;

    // Valid priority
    const result1 = hle.svc.threading.svcCreateThread(&handle, 0x1000, 0, 0x10000, 32, 0);
    try testing.expectEqual(Result.success, result1);

    // Invalid priority (> 63)
    const result2 = hle.svc.threading.svcCreateThread(&handle, 0x1000, 0, 0x10000, 64, 0);
    try testing.expect(result2 != Result.success);
}

test "SVC: Sleep thread" {
    const Result = hle.svc.memory.Result;

    // Sleep for 0 nanoseconds (should succeed)
    const result1 = hle.svc.threading.svcSleepThread(0);
    try testing.expectEqual(Result.success, result1);

    // Yield (negative value)
    const result2 = hle.svc.threading.svcSleepThread(-1);
    try testing.expectEqual(Result.success, result2);
}

// ============================================================================
// SVC IPC Tests
// ============================================================================

test "SVC: IPC message header" {
    const MessageHeader = hle.svc.ipc.MessageHeader;

    const header = MessageHeader{
        .message_type = .request,
        .num_x_descriptors = 1,
        .num_a_descriptors = 2,
        .num_b_descriptors = 0,
        .num_w_descriptors = 0,
        .raw_data_size = 16,
        .c_descriptor_flags = 0,
        .reserved = 0,
        .has_special_header = true,
    };

    try testing.expectEqual(hle.svc.ipc.MessageType.request, header.message_type);
    try testing.expectEqual(@as(u4, 1), header.num_x_descriptors);
    try testing.expect(header.has_special_header);
}

// ============================================================================
// SVC Timer Tests
// ============================================================================

test "SVC: Timer operations" {
    const Result = hle.svc.memory.Result;

    var handle: u32 = 0;

    // Create timer
    const result1 = hle.svc.timers.svcCreateTimer(&handle, .one_shot);
    try testing.expectEqual(Result.success, result1);

    // Set timer
    const result2 = hle.svc.timers.svcSetTimer(handle, 1000000, 0);
    try testing.expectEqual(Result.success, result2);

    // Cancel timer
    const result3 = hle.svc.timers.svcCancelTimer(handle);
    try testing.expectEqual(Result.success, result3);
}

test "SVC: GetSystemTick" {
    const tick = hle.svc.timers.svcGetSystemTick();
    try testing.expect(tick > 0);
}
