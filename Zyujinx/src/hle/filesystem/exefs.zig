/// ExeFS (Executable Filesystem) support
/// The ExeFS partition contains code, RomFS, and metadata for Switch applications
/// Typically found inside Program NCAs

const std = @import("std");

/// ExeFS header (PFS0 format)
pub const ExeFsHeader = struct {
    magic: [4]u8, // "PFS0"
    num_files: u32,
    string_table_size: u32,
    reserved: u32,
    
    pub fn validate(self: *const ExeFsHeader) bool {
        return std.mem.eql(u8, &self.magic, "PFS0");
    }
};

/// ExeFS file entry
pub const ExeFsFileEntry = struct {
    data_offset: u64, // Offset from end of string table
    data_size: u64,
    name_offset: u32, // Offset into string table
    reserved: u32,
};

/// Known ExeFS file names
pub const ExeFsFileType = enum {
    main, // Main executable
    main_npdm, // Main program descriptor metadata
    rtld, // Runtime linker
    subsdk, // Sub-SDK libraries
    sdk, // SDK libraries
    romfs, // Embedded RomFS
    unknown,
    
    pub fn fromName(name: []const u8) ExeFsFileType {
        if (std.mem.eql(u8, name, "main")) return .main;
        if (std.mem.eql(u8, name, "main.npdm")) return .main_npdm;
        if (std.mem.eql(u8, name, "rtld")) return .rtld;
        if (std.mem.startsWith(u8, name, "subsdk")) return .subsdk;
        if (std.mem.startsWith(u8, name, "sdk")) return .sdk;
        if (std.mem.eql(u8, name, "romfs")) return .romfs;
        return .unknown;
    }
};

/// ExeFS file information
pub const ExeFsFile = struct {
    name: []const u8,
    file_type: ExeFsFileType,
    offset: u64, // Absolute offset in the ExeFS data
    size: u64,
};

/// ExeFS parser
pub const ExeFs = struct {
    allocator: std.mem.Allocator,
    data: []const u8,
    header: ExeFsHeader,
    files: std.ArrayList(ExeFsFile),
    string_table: []const u8,
    data_offset: usize,
    
    pub fn init(allocator: std.mem.Allocator, data: []const u8) !*ExeFs {
        if (data.len < @sizeOf(ExeFsHeader)) {
            return error.InvalidExeFs;
        }
        
        // Parse header
        const header = @as(*const ExeFsHeader, @ptrCast(@alignCast(data.ptr))).*;
        
        if (!header.validate()) {
            return error.InvalidExeFsHeader;
        }
        
        const self = try allocator.create(ExeFs);
        errdefer allocator.destroy(self);
        
        self.* = .{
            .allocator = allocator,
            .data = data,
            .header = header,
            .files = std.ArrayList(ExeFsFile).init(allocator),
            .string_table = undefined, // Will be set below
            .data_offset = undefined, // Will be calculated
        };
        
        errdefer self.files.deinit();
        
        // Calculate offsets
        const file_entries_offset = @sizeOf(ExeFsHeader);
        const file_entries_size = header.num_files * @sizeOf(ExeFsFileEntry);
        const string_table_offset = file_entries_offset + file_entries_size;
        self.data_offset = string_table_offset + header.string_table_size;
        
        // Validate we have enough data
        if (data.len < self.data_offset) {
            return error.TruncatedExeFs;
        }
        
        // Store string table slice
        self.string_table = data[string_table_offset..][0..header.string_table_size];
        
        // Parse file entries
        var i: u32 = 0;
        while (i < header.num_files) : (i += 1) {
            const entry_offset = file_entries_offset + (i * @sizeOf(ExeFsFileEntry));
            const entry = @as(*const ExeFsFileEntry, @ptrCast(@alignCast(&data[entry_offset]))).*;
            
            // Get filename from string table
            if (entry.name_offset >= self.string_table.len) {
                return error.InvalidNameOffset;
            }
            
            const name_start = entry.name_offset;
            var name_end = name_start;
            while (name_end < self.string_table.len and self.string_table[name_end] != 0) {
                name_end += 1;
            }
            
            const name = self.string_table[name_start..name_end];
            const file_type = ExeFsFileType.fromName(name);
            
            // Calculate absolute offset
            const absolute_offset = self.data_offset + entry.data_offset;
            
            try self.files.append(.{
                .name = name,
                .file_type = file_type,
                .offset = absolute_offset,
                .size = entry.data_size,
            });
        }
        
        return self;
    }
    
    pub fn deinit(self: *ExeFs) void {
        self.files.deinit();
        self.allocator.destroy(self);
    }
    
    /// Get a file by name
    pub fn getFile(self: *const ExeFs, name: []const u8) ?ExeFsFile {
        for (self.files.items) |file| {
            if (std.mem.eql(u8, file.name, name)) {
                return file;
            }
        }
        return null;
    }
    
    /// Get a file by type
    pub fn getFileByType(self: *const ExeFs, file_type: ExeFsFileType) ?ExeFsFile {
        for (self.files.items) |file| {
            if (file.file_type == file_type) {
                return file;
            }
        }
        return null;
    }
    
    /// Read file data
    pub fn readFile(self: *const ExeFs, file: ExeFsFile, buffer: []u8) !usize {
        const end_offset = file.offset + file.size;
        
        if (end_offset > self.data.len) {
            return error.ReadBeyondEnd;
        }
        
        const bytes_to_read = @min(buffer.len, file.size);
        @memcpy(buffer[0..bytes_to_read], self.data[file.offset..][0..bytes_to_read]);
        
        return bytes_to_read;
    }
    
    /// Read file data and allocate buffer
    pub fn readFileAlloc(self: *const ExeFs, file: ExeFsFile) ![]u8 {
        const end_offset = file.offset + file.size;
        
        if (end_offset > self.data.len) {
            return error.ReadBeyondEnd;
        }
        
        const buffer = try self.allocator.alloc(u8, file.size);
        errdefer self.allocator.free(buffer);
        
        @memcpy(buffer, self.data[file.offset..][0..file.size]);
        
        return buffer;
    }
    
    /// Get slice of file data (zero-copy)
    pub fn getFileData(self: *const ExeFs, file: ExeFsFile) ![]const u8 {
        const end_offset = file.offset + file.size;
        
        if (end_offset > self.data.len) {
            return error.ReadBeyondEnd;
        }
        
        return self.data[file.offset..][0..file.size];
    }
    
    /// Extract main executable
    pub fn getMainExecutable(self: *const ExeFs) ![]const u8 {
        const main_file = self.getFileByType(.main) orelse return error.MainNotFound;
        return try self.getFileData(main_file);
    }
    
    /// Extract NPDM (Nintendo Program Descriptor Metadata)
    pub fn getNpdm(self: *const ExeFs) ![]const u8 {
        const npdm_file = self.getFileByType(.main_npdm) orelse return error.NpdmNotFound;
        return try self.getFileData(npdm_file);
    }
    
    /// Check if ExeFS contains embedded RomFS
    pub fn hasRomFs(self: *const ExeFs) bool {
        return self.getFileByType(.romfs) != null;
    }
    
    /// Get embedded RomFS data
    pub fn getRomFsData(self: *const ExeFs) ![]const u8 {
        const romfs_file = self.getFileByType(.romfs) orelse return error.RomFsNotFound;
        return try self.getFileData(romfs_file);
    }
    
    /// List all files
    pub fn listFiles(self: *const ExeFs) []const ExeFsFile {
        return self.files.items;
    }
    
    /// Get total data size of all files
    pub fn getTotalDataSize(self: *const ExeFs) u64 {
        var total: u64 = 0;
        for (self.files.items) |file| {
            total += file.size;
        }
        return total;
    }
};

/// NPDM (Nintendo Program Descriptor Metadata) header
pub const NpdmHeader = packed struct {
    magic: [4]u8, // "META"
    reserved_1: [8]u8,
    flags: u8,
    reserved_2: u8,
    main_thread_priority: u8,
    main_thread_cpu_id: u8,
    reserved_3: [4]u8,
    system_resource_size: u32,
    version: u32,
    main_thread_stack_size: u32,
    program_name: [16]u8,
    product_code: [16]u8,
    reserved_4: [48]u8,
    aci0_offset: u32,
    aci0_size: u32,
    acid_offset: u32,
    acid_size: u32,
};

/// Parse NPDM header
pub fn parseNpdm(data: []const u8) !NpdmHeader {
    if (data.len < @sizeOf(NpdmHeader)) {
        return error.InvalidNpdm;
    }
    
    const header = @as(*const NpdmHeader, @ptrCast(@alignCast(data.ptr))).*;
    
    if (!std.mem.eql(u8, &header.magic, "META")) {
        return error.InvalidNpdmMagic;
    }
    
    return header;
}

test "ExeFS parsing" {
    const allocator = std.testing.allocator;
    
    // Create a minimal PFS0 (ExeFS) structure
    var data = std.ArrayList(u8).init(allocator);
    defer data.deinit();
    
    // Header
    try data.appendSlice("PFS0"); // Magic
    try data.appendSlice(&std.mem.toBytes(@as(u32, 2))); // 2 files
    try data.appendSlice(&std.mem.toBytes(@as(u32, 15))); // String table size
    try data.appendSlice(&std.mem.toBytes(@as(u32, 0))); // Reserved
    
    // File entries
    // Entry 1: "main"
    try data.appendSlice(&std.mem.toBytes(@as(u64, 0))); // data_offset
    try data.appendSlice(&std.mem.toBytes(@as(u64, 4))); // data_size
    try data.appendSlice(&std.mem.toBytes(@as(u32, 0))); // name_offset
    try data.appendSlice(&std.mem.toBytes(@as(u32, 0))); // reserved
    
    // Entry 2: "main.npdm"
    try data.appendSlice(&std.mem.toBytes(@as(u64, 4))); // data_offset
    try data.appendSlice(&std.mem.toBytes(@as(u64, 4))); // data_size
    try data.appendSlice(&std.mem.toBytes(@as(u32, 5))); // name_offset
    try data.appendSlice(&std.mem.toBytes(@as(u32, 0))); // reserved
    
    // String table
    try data.appendSlice("main\x00main.npdm\x00");
    
    // File data
    try data.appendSlice("CODE"); // main file data
    try data.appendSlice("META"); // npdm file data
    
    // Parse
    const exefs = try ExeFs.init(allocator, data.items);
    defer exefs.deinit();
    
    // Verify
    try std.testing.expectEqual(@as(u32, 2), exefs.header.num_files);
    
    const main_file = exefs.getFileByType(.main) orelse return error.TestFailed;
    try std.testing.expectEqualStrings("main", main_file.name);
    try std.testing.expectEqual(@as(u64, 4), main_file.size);
    
    const npdm_file = exefs.getFileByType(.main_npdm) orelse return error.TestFailed;
    try std.testing.expectEqualStrings("main.npdm", npdm_file.name);
    try std.testing.expectEqual(@as(u64, 4), npdm_file.size);
}
