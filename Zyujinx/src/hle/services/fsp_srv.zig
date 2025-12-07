/// fsp-srv: File System Proxy Service
/// Handles all file system operations for games
/// Based on Nintendo Switch IPC commands
const std = @import("std");
const ipc = @import("../ipc.zig");
const vfs = @import("../filesystem/vfs.zig");
const romfs = @import("../filesystem/romfs.zig");
const save_data = @import("../filesystem/save_data.zig");
const content = @import("../filesystem/content.zig");

pub const FspSrvService = struct {
    allocator: std.mem.Allocator,
    save_data_manager: *save_data.SaveDataManager,
    content_manager: *content.ContentManager,
    sd_card_mounted: bool,

    pub fn init(
        allocator: std.mem.Allocator,
        save_data_manager: *save_data.SaveDataManager,
        content_manager: *content.ContentManager,
    ) !*FspSrvService {
        const self = try allocator.create(FspSrvService);
        self.* = .{
            .allocator = allocator,
            .save_data_manager = save_data_manager,
            .content_manager = content_manager,
            .sd_card_mounted = false,
        };
        return self;
    }

    pub fn deinit(self: *FspSrvService) void {
        self.allocator.destroy(self);
    }

    /// IPC command dispatcher
    pub fn handleCommand(self: *FspSrvService, cmd_id: u32, ctx: *ipc.Context) !void {
        switch (cmd_id) {
            1 => try self.setCurrentProcess(ctx),
            18 => try self.openSdCardFileSystem(ctx),
            51 => try self.openSaveDataFileSystem(ctx),
            52 => try self.openSaveDataFileSystemBySystemSaveDataId(ctx),
            58 => try self.openDataStorageByCurrentProcess(ctx),
            61 => try self.openDataStorageByApplicationId(ctx),
            80 => try self.openDataStorageWithProgramIndex(ctx),
            200 => try self.openDataStorageByDataId(ctx),
            201 => try self.openPatchDataStorageByCurrentProcess(ctx),
            202 => try self.openDataFileSystemByDataId(ctx),
            203 => try self.openDataFileSystemByApplicationId(ctx),
            400 => try self.openDeviceOperator(ctx),
            500 => try self.openSdCardDetectionEventNotifier(ctx),
            501 => try self.openGameCardDetectionEventNotifier(ctx),
            510 => try self.openSystemDataUpdateEventNotifier(ctx),
            511 => try self.notifySystemDataUpdateEvent(ctx),
            600 => try self.setCurrentPosixTime(ctx),
            601 => try self.queryCurrentTime(ctx),
            602 => try self.querySaveDataTotalSize(ctx),
            603 => try self.verifySaveDataFileSystem(ctx),
            604 => try self.corruptSaveDataFileSystem(ctx),
            605 => try self.createSaveDataFileSystem(ctx),
            606 => try self.deleteSaveDataFileSystem(ctx),
            607 => try self.readSaveDataFileSystemExtraData(ctx),
            608 => try self.writeSaveDataFileSystemExtraData(ctx),
            609 => try self.openSaveDataInfoReader(ctx),
            610 => try self.openSaveDataInfoReaderBySaveDataSpaceId(ctx),
            620 => try self.openSaveDataMetaFile(ctx),
            630 => try self.openSaveDataTransferManager(ctx),
            631 => try self.openSaveDataTransferManagerVersion2(ctx),
            640 => try self.openSaveDataTransferProhibiter(ctx),
            810 => try self.openSaveDataMover(ctx),
            820 => try self.openSaveDataMultiCommitManager(ctx),
            1000 => try self.openImageDirectoryFileSystem(ctx),
            1001 => try self.openBaseFileSystem(ctx),
            1002 => try self.openContentStorageFileSystem(ctx),
            1003 => try self.openCustomStorageFileSystem(ctx),
            1004 => try self.openBisWiper(ctx),
            1005 => try self.openCloudBackupWorkStorageFileSystem(ctx),
            else => {
                std.log.warn("[fsp-srv] Unknown command: {}", .{cmd_id});
                return error.UnknownCommand;
            },
        }
    }

    /// Command 1: Set current process
    fn setCurrentProcess(self: *FspSrvService, ctx: *ipc.Context) !void {
        _ = self;
        const pid = ctx.request.send_pid;
        std.log.info("[fsp-srv] SetCurrentProcess: PID = {}", .{pid});
        ctx.response.* = .{};
    }

    /// Command 18: Open SD card file system
    fn openSdCardFileSystem(self: *FspSrvService, ctx: *ipc.Context) !void {
        std.log.info("[fsp-srv] OpenSdCardFileSystem", .{});

        // Return IFileSystem interface handle
        // In a real implementation, we'd create an IFileSystem object
        const handle = try self.createFileSystemHandle("sdmc:/");

        ctx.response.* = .{
            .move_handles = &[_]u32{handle},
        };

        self.sd_card_mounted = true;
    }

    /// Command 51: Open save data file system
    fn openSaveDataFileSystem(self: *FspSrvService, ctx: *ipc.Context) !void {
        const space_id: u8 = @intCast(ctx.request.data[0] & 0xFF);
        const save_data_id: u64 = ctx.request.data[1];

        std.log.info("[fsp-srv] OpenSaveDataFileSystem: space_id={}, save_data_id=0x{X:0>16}", .{
            space_id,
            save_data_id,
        });

        // Mount the save data
        const fs = try self.save_data_manager.mountSaveData(save_data_id);
        _ = fs;

        // Return IFileSystem handle
        const handle = try self.createFileSystemHandle("save:/");

        ctx.response.* = .{
            .move_handles = &[_]u32{handle},
        };
    }

    /// Command 52: Open save data file system by system save data ID
    fn openSaveDataFileSystemBySystemSaveDataId(self: *FspSrvService, ctx: *ipc.Context) !void {
        const space_id: u8 = @intCast(ctx.request.data[0] & 0xFF);
        const system_save_data_id: u64 = ctx.request.data[1];

        std.log.info("[fsp-srv] OpenSaveDataFileSystemBySystemSaveDataId: space_id={}, id=0x{X:0>16}", .{
            space_id,
            system_save_data_id,
        });

        const handle = try self.createFileSystemHandle("save:/");

        ctx.response.* = .{
            .move_handles = &[_]u32{handle},
        };
    }

    /// Command 58: Open data storage by current process
    fn openDataStorageByCurrentProcess(self: *FspSrvService, ctx: *ipc.Context) !void {
        std.log.info("[fsp-srv] OpenDataStorageByCurrentProcess", .{});

        // Return IStorage handle (RomFS data)
        const handle = try self.createStorageHandle(0);

        ctx.response.* = .{
            .move_handles = &[_]u32{handle},
        };
    }

    /// Command 61: Open data storage by application ID
    fn openDataStorageByApplicationId(self: *FspSrvService, ctx: *ipc.Context) !void {
        const app_id: u64 = ctx.request.data[0];

        std.log.info("[fsp-srv] OpenDataStorageByApplicationId: app_id=0x{X:0>16}", .{app_id});

        const handle = try self.createStorageHandle(app_id);

        ctx.response.* = .{
            .move_handles = &[_]u32{handle},
        };
    }

    /// Command 80: Open data storage with program index
    fn openDataStorageWithProgramIndex(self: *FspSrvService, ctx: *ipc.Context) !void {
        const program_index: u8 = @intCast(ctx.request.data[0] & 0xFF);

        std.log.info("[fsp-srv] OpenDataStorageWithProgramIndex: index={}", .{program_index});

        const handle = try self.createStorageHandle(0);

        ctx.response.* = .{
            .move_handles = &[_]u32{handle},
        };
    }

    /// Command 200: Open data storage by data ID
    fn openDataStorageByDataId(self: *FspSrvService, ctx: *ipc.Context) !void {
        const data_id: u64 = ctx.request.data[0];
        const storage_id: u8 = @intCast(ctx.request.data[1] & 0xFF);

        std.log.info("[fsp-srv] OpenDataStorageByDataId: data_id=0x{X:0>16}, storage_id={}", .{
            data_id,
            storage_id,
        });

        const handle = try self.createStorageHandle(data_id);

        ctx.response.* = .{
            .move_handles = &[_]u32{handle},
        };
    }

    /// Command 201: Open patch data storage by current process
    fn openPatchDataStorageByCurrentProcess(self: *FspSrvService, ctx: *ipc.Context) !void {
        std.log.info("[fsp-srv] OpenPatchDataStorageByCurrentProcess", .{});

        const handle = try self.createStorageHandle(0);

        ctx.response.* = .{
            .move_handles = &[_]u32{handle},
        };
    }

    /// Command 202: Open data file system by data ID
    fn openDataFileSystemByDataId(self: *FspSrvService, ctx: *ipc.Context) !void {
        const data_id: u64 = ctx.request.data[0];
        const storage_id: u8 = @intCast(ctx.request.data[1] & 0xFF);

        std.log.info("[fsp-srv] OpenDataFileSystemByDataId: data_id=0x{X:0>16}, storage_id={}", .{
            data_id,
            storage_id,
        });

        const handle = try self.createFileSystemHandle("data:/");

        ctx.response.* = .{
            .move_handles = &[_]u32{handle},
        };
    }

    /// Command 203: Open data file system by application ID
    fn openDataFileSystemByApplicationId(self: *FspSrvService, ctx: *ipc.Context) !void {
        const app_id: u64 = ctx.request.data[0];

        std.log.info("[fsp-srv] OpenDataFileSystemByApplicationId: app_id=0x{X:0>16}", .{app_id});

        const handle = try self.createFileSystemHandle("data:/");

        ctx.response.* = .{
            .move_handles = &[_]u32{handle},
        };
    }

    /// Command 400: Open device operator
    fn openDeviceOperator(self: *FspSrvService, ctx: *ipc.Context) !void {
        _ = self;
        std.log.info("[fsp-srv] OpenDeviceOperator", .{});

        // Return IDeviceOperator handle
        ctx.response.* = .{
            .move_handles = &[_]u32{0x1000}, // Dummy handle
        };
    }

    /// Command 500: Open SD card detection event notifier
    fn openSdCardDetectionEventNotifier(self: *FspSrvService, ctx: *ipc.Context) !void {
        _ = self;
        std.log.info("[fsp-srv] OpenSdCardDetectionEventNotifier", .{});

        ctx.response.* = .{
            .copy_handles = &[_]u32{0x2000}, // Dummy event handle
        };
    }

    /// Command 501: Open game card detection event notifier
    fn openGameCardDetectionEventNotifier(self: *FspSrvService, ctx: *ipc.Context) !void {
        _ = self;
        std.log.info("[fsp-srv] OpenGameCardDetectionEventNotifier", .{});

        ctx.response.* = .{
            .copy_handles = &[_]u32{0x2001}, // Dummy event handle
        };
    }

    /// Command 510: Open system data update event notifier
    fn openSystemDataUpdateEventNotifier(self: *FspSrvService, ctx: *ipc.Context) !void {
        _ = self;
        std.log.info("[fsp-srv] OpenSystemDataUpdateEventNotifier", .{});

        ctx.response.* = .{
            .copy_handles = &[_]u32{0x2002}, // Dummy event handle
        };
    }

    /// Command 511: Notify system data update event
    fn notifySystemDataUpdateEvent(self: *FspSrvService, ctx: *ipc.Context) !void {
        _ = self;
        std.log.info("[fsp-srv] NotifySystemDataUpdateEvent", .{});
        ctx.response.* = .{};
    }

    /// Command 600: Set current POSIX time
    fn setCurrentPosixTime(self: *FspSrvService, ctx: *ipc.Context) !void {
        _ = self;
        const posix_time: i64 = @bitCast(ctx.request.data[0]);
        std.log.info("[fsp-srv] SetCurrentPosixTime: {}", .{posix_time});
        ctx.response.* = .{};
    }

    /// Command 601: Query current time
    fn queryCurrentTime(self: *FspSrvService, ctx: *ipc.Context) !void {
        _ = self;
        std.log.info("[fsp-srv] QueryCurrentTime", .{});

        const current_time: i64 = std.time.timestamp();
        ctx.response.* = .{
            .data = &[_]u64{@bitCast(current_time)},
        };
    }

    /// Command 602: Query save data total size
    fn querySaveDataTotalSize(self: *FspSrvService, ctx: *ipc.Context) !void {
        _ = self;
        const save_size: u64 = ctx.request.data[0];
        const journal_size: u64 = ctx.request.data[1];

        std.log.info("[fsp-srv] QuerySaveDataTotalSize: save={}, journal={}", .{
            save_size,
            journal_size,
        });

        // Return total size (aligned)
        const total_size = save_size + journal_size;
        ctx.response.* = .{
            .data = &[_]u64{total_size},
        };
    }

    /// Command 603: Verify save data file system
    fn verifySaveDataFileSystem(self: *FspSrvService, ctx: *ipc.Context) !void {
        _ = self;
        const save_data_id: u64 = ctx.request.data[0];
        std.log.info("[fsp-srv] VerifySaveDataFileSystem: id=0x{X:0>16}", .{save_data_id});
        ctx.response.* = .{};
    }

    /// Command 604: Corrupt save data file system
    fn corruptSaveDataFileSystem(self: *FspSrvService, ctx: *ipc.Context) !void {
        _ = self;
        const save_data_id: u64 = ctx.request.data[0];
        std.log.info("[fsp-srv] CorruptSaveDataFileSystem: id=0x{X:0>16}", .{save_data_id});
        ctx.response.* = .{};
    }

    /// Command 605: Create save data file system
    fn createSaveDataFileSystem(self: *FspSrvService, ctx: *ipc.Context) !void {
        // Parse save data attribute and creation info from buffers
        std.log.info("[fsp-srv] CreateSaveDataFileSystem", .{});

        // Create default save data
        const attribute = save_data.SaveDataAttribute{
            .program_id = ctx.request.data[0],
            .user_id = @as(u128, ctx.request.data[1]) | (@as(u128, ctx.request.data[2]) << 64),
            .save_data_id = ctx.request.data[3],
            .save_type = .account,
            .rank = 0,
            .index = 0,
        };

        const creation_info = save_data.SaveDataCreationInfo{
            .save_data_size = 1024 * 1024 * 16, // 16MB
            .journal_size = 1024 * 1024 * 4, // 4MB
            .available_size = 1024 * 1024 * 16,
            .owner_id = 0,
            .flags = .{},
            .space_id = .user,
        };

        _ = try self.save_data_manager.createSaveData(attribute, creation_info);

        ctx.response.* = .{};
    }

    /// Command 606: Delete save data file system
    fn deleteSaveDataFileSystem(self: *FspSrvService, ctx: *ipc.Context) !void {
        const save_data_id: u64 = ctx.request.data[0];

        std.log.info("[fsp-srv] DeleteSaveDataFileSystem: id=0x{X:0>16}", .{save_data_id});

        try self.save_data_manager.deleteSaveData(save_data_id);

        ctx.response.* = .{};
    }

    /// Command 607: Read save data file system extra data
    fn readSaveDataFileSystemExtraData(self: *FspSrvService, ctx: *ipc.Context) !void {
        const save_data_id: u64 = ctx.request.data[0];

        std.log.info("[fsp-srv] ReadSaveDataFileSystemExtraData: id=0x{X:0>16}", .{save_data_id});

        const extra_data = try self.save_data_manager.readExtraData(save_data_id);

        // Copy extra data to output buffer
        _ = extra_data;
        ctx.response.* = .{};
    }

    /// Command 608: Write save data file system extra data
    fn writeSaveDataFileSystemExtraData(self: *FspSrvService, ctx: *ipc.Context) !void {
        _ = self;
        const save_data_id: u64 = ctx.request.data[0];

        std.log.info("[fsp-srv] WriteSaveDataFileSystemExtraData: id=0x{X:0>16}", .{save_data_id});

        // Parse extra data from input buffer
        // For now, just acknowledge
        ctx.response.* = .{};
    }

    /// Command 609: Open save data info reader
    fn openSaveDataInfoReader(self: *FspSrvService, ctx: *ipc.Context) !void {
        _ = self;
        std.log.info("[fsp-srv] OpenSaveDataInfoReader", .{});

        ctx.response.* = .{
            .move_handles = &[_]u32{0x3000}, // Dummy handle
        };
    }

    /// Command 610: Open save data info reader by save data space ID
    fn openSaveDataInfoReaderBySaveDataSpaceId(self: *FspSrvService, ctx: *ipc.Context) !void {
        _ = self;
        const space_id: u8 = @intCast(ctx.request.data[0] & 0xFF);

        std.log.info("[fsp-srv] OpenSaveDataInfoReaderBySaveDataSpaceId: space_id={}", .{space_id});

        ctx.response.* = .{
            .move_handles = &[_]u32{0x3001}, // Dummy handle
        };
    }

    /// Command 620: Open save data meta file
    fn openSaveDataMetaFile(self: *FspSrvService, ctx: *ipc.Context) !void {
        _ = self;
        std.log.info("[fsp-srv] OpenSaveDataMetaFile", .{});

        ctx.response.* = .{
            .move_handles = &[_]u32{0x4000}, // Dummy handle
        };
    }

    // Stubs for remaining commands
    fn openSaveDataTransferManager(self: *FspSrvService, ctx: *ipc.Context) !void {
        _ = self;
        std.log.info("[fsp-srv] OpenSaveDataTransferManager (stub)", .{});
        ctx.response.* = .{ .move_handles = &[_]u32{0x5000} };
    }

    fn openSaveDataTransferManagerVersion2(self: *FspSrvService, ctx: *ipc.Context) !void {
        _ = self;
        std.log.info("[fsp-srv] OpenSaveDataTransferManagerVersion2 (stub)", .{});
        ctx.response.* = .{ .move_handles = &[_]u32{0x5001} };
    }

    fn openSaveDataTransferProhibiter(self: *FspSrvService, ctx: *ipc.Context) !void {
        _ = self;
        std.log.info("[fsp-srv] OpenSaveDataTransferProhibiter (stub)", .{});
        ctx.response.* = .{ .move_handles = &[_]u32{0x5002} };
    }

    fn openSaveDataMover(self: *FspSrvService, ctx: *ipc.Context) !void {
        _ = self;
        std.log.info("[fsp-srv] OpenSaveDataMover (stub)", .{});
        ctx.response.* = .{ .move_handles = &[_]u32{0x6000} };
    }

    fn openSaveDataMultiCommitManager(self: *FspSrvService, ctx: *ipc.Context) !void {
        _ = self;
        std.log.info("[fsp-srv] OpenSaveDataMultiCommitManager (stub)", .{});
        ctx.response.* = .{ .move_handles = &[_]u32{0x6001} };
    }

    fn openImageDirectoryFileSystem(self: *FspSrvService, ctx: *ipc.Context) !void {
        _ = self;
        std.log.info("[fsp-srv] OpenImageDirectoryFileSystem (stub)", .{});
        ctx.response.* = .{ .move_handles = &[_]u32{0x7000} };
    }

    fn openBaseFileSystem(self: *FspSrvService, ctx: *ipc.Context) !void {
        _ = self;
        std.log.info("[fsp-srv] OpenBaseFileSystem (stub)", .{});
        ctx.response.* = .{ .move_handles = &[_]u32{0x7001} };
    }

    fn openContentStorageFileSystem(self: *FspSrvService, ctx: *ipc.Context) !void {
        _ = self;
        std.log.info("[fsp-srv] OpenContentStorageFileSystem (stub)", .{});
        ctx.response.* = .{ .move_handles = &[_]u32{0x7002} };
    }

    fn openCustomStorageFileSystem(self: *FspSrvService, ctx: *ipc.Context) !void {
        _ = self;
        std.log.info("[fsp-srv] OpenCustomStorageFileSystem (stub)", .{});
        ctx.response.* = .{ .move_handles = &[_]u32{0x7003} };
    }

    fn openBisWiper(self: *FspSrvService, ctx: *ipc.Context) !void {
        _ = self;
        std.log.info("[fsp-srv] OpenBisWiper (stub)", .{});
        ctx.response.* = .{ .move_handles = &[_]u32{0x8000} };
    }

    fn openCloudBackupWorkStorageFileSystem(self: *FspSrvService, ctx: *ipc.Context) !void {
        _ = self;
        std.log.info("[fsp-srv] OpenCloudBackupWorkStorageFileSystem (stub)", .{});
        ctx.response.* = .{ .move_handles = &[_]u32{0x8001} };
    }

    // Helper functions

    fn createFileSystemHandle(self: *FspSrvService, path: []const u8) !u32 {
        _ = self;
        _ = path;
        // In a real implementation, this would create an IFileSystem object
        // and return its handle. For now, return a dummy handle.
        return 0x1000 + @as(u32, @intCast(std.time.milliTimestamp() & 0xFFF));
    }

    fn createStorageHandle(self: *FspSrvService, id: u64) !u32 {
        _ = self;
        _ = id;
        // In a real implementation, this would create an IStorage object
        // and return its handle. For now, return a dummy handle.
        return 0x2000 + @as(u32, @intCast(std.time.milliTimestamp() & 0xFFF));
    }
};
