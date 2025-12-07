// ROM Scanner - Scans a directory for Nintendo Switch ROM files
// Supports NSP, XCI, NCA, NSZ, and XCZ formats

const std = @import("std");

pub const RomScanner = struct {
    allocator: std.mem.Allocator,
    scan_path: []const u8,
    roms: std.ArrayList(RomInfo),
    last_scan_time: i64,

    pub const RomInfo = struct {
        path: []const u8,
        filename: []const u8,
        file_type: FileType,
        size: u64,
        modified_time: i64,

        pub const FileType = enum {
            nsp, // Nintendo Submission Package
            xci, // NX Card Image
            nca, // Nintendo Content Archive
            nsz, // Compressed NSP
            xcz, // Compressed XCI
            nro, // Homebrew executable
            unknown,

            pub fn fromExtension(ext: []const u8) FileType {
                if (std.ascii.eqlIgnoreCase(ext, ".nsp")) return .nsp;
                if (std.ascii.eqlIgnoreCase(ext, ".xci")) return .xci;
                if (std.ascii.eqlIgnoreCase(ext, ".nca")) return .nca;
                if (std.ascii.eqlIgnoreCase(ext, ".nsz")) return .nsz;
                if (std.ascii.eqlIgnoreCase(ext, ".xcz")) return .xcz;
                if (std.ascii.eqlIgnoreCase(ext, ".nro")) return .nro;
                return .unknown;
            }

            pub fn toString(self: FileType) []const u8 {
                return switch (self) {
                    .nsp => "NSP",
                    .xci => "XCI",
                    .nca => "NCA",
                    .nsz => "NSZ",
                    .xcz => "XCZ",
                    .nro => "NRO",
                    .unknown => "???",
                };
            }
        };

        pub fn deinit(self: *RomInfo, allocator: std.mem.Allocator) void {
            allocator.free(self.path);
            allocator.free(self.filename);
        }
    };

    pub fn init(allocator: std.mem.Allocator, scan_path: []const u8) !*RomScanner {
        const scanner = try allocator.create(RomScanner);
        scanner.* = .{
            .allocator = allocator,
            .scan_path = try allocator.dupe(u8, scan_path),
            .roms = std.ArrayList(RomInfo).init(allocator),
            .last_scan_time = 0,
        };
        return scanner;
    }

    pub fn deinit(self: *RomScanner) void {
        for (self.roms.items) |*rom| {
            rom.deinit(self.allocator);
        }
        self.roms.deinit();
        self.allocator.free(self.scan_path);
        self.allocator.destroy(self);
    }

    /// Scan the directory for ROM files
    pub fn scan(self: *RomScanner) !void {
        // Clear previous results
        for (self.roms.items) |*rom| {
            rom.deinit(self.allocator);
        }
        self.roms.clearRetainingCapacity();

        // Open the directory
        var dir = std.fs.cwd().openDir(self.scan_path, .{ .iterate = true }) catch |err| {
            std.debug.print("Failed to open ROM directory '{s}': {}\n", .{ self.scan_path, err });
            return err;
        };
        defer dir.close();

        // Iterate through files
        var iterator = dir.iterate();
        while (try iterator.next()) |entry| {
            // Only process regular files
            if (entry.kind != .file) continue;

            // Check if it's a ROM file by extension
            const ext = std.fs.path.extension(entry.name);
            const file_type = RomInfo.FileType.fromExtension(ext);

            if (file_type == .unknown) continue;

            // Get file stats
            const stat = try dir.statFile(entry.name);

            // Build full path
            const full_path = try std.fs.path.join(self.allocator, &[_][]const u8{ self.scan_path, entry.name });
            errdefer self.allocator.free(full_path);

            const rom_info = RomInfo{
                .path = full_path,
                .filename = try self.allocator.dupe(u8, entry.name),
                .file_type = file_type,
                .size = stat.size,
                .modified_time = @intCast(stat.mtime),
            };

            try self.roms.append(rom_info);
        }

        // Sort by filename
        std.mem.sort(RomInfo, self.roms.items, {}, compareRomsByName);

        self.last_scan_time = std.time.timestamp();
    }

    fn compareRomsByName(_: void, a: RomInfo, b: RomInfo) bool {
        return std.mem.lessThan(u8, a.filename, b.filename);
    }

    /// Get the list of scanned ROMs
    pub fn getRoms(self: *const RomScanner) []const RomInfo {
        return self.roms.items;
    }

    /// Get ROM count
    pub fn getCount(self: *const RomScanner) usize {
        return self.roms.items.len;
    }

    /// Check if a rescan is needed (e.g., every N seconds)
    pub fn needsRescan(self: *const RomScanner, interval_seconds: i64) bool {
        const now = std.time.timestamp();
        return (now - self.last_scan_time) >= interval_seconds;
    }
};

/// Get default ROMs path for the current platform
pub fn getDefaultRomsPath(allocator: std.mem.Allocator) ![]const u8 {
    const home = std.posix.getenv("HOME") orelse return error.NoHomeDirectory;

    return std.fs.path.join(allocator, &[_][]const u8{
        home,
        "Documents",
        "Zyujinx",
        "games",
    });
}

/// Create the ROMs directory if it doesn't exist
pub fn ensureRomsDirectory(path: []const u8) !void {
    std.fs.cwd().makePath(path) catch |err| {
        if (err != error.PathAlreadyExists) {
            return err;
        }
    };
}
