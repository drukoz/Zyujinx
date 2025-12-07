const std = @import("std");
const crypto = @import("crypto");
const FileStorage = crypto.FileStorage;
const Nca = crypto.Nca;
const KeyStore = crypto.KeyStore;

pub fn main() !void {
    var gpa = std.heap.GeneralPurposeAllocator(.{}){};
    defer _ = gpa.deinit();
    const allocator = gpa.allocator();

    std.debug.print("=== NCA Decryption Debug Test ===\n\n", .{});

    // Load keystore
    std.debug.print("[1/3] Loading keystore...\n", .{});
    var keystore = KeyStore.init(allocator);
    defer keystore.deinit();

    const keys_path = "system/keys/prod.keys";
    try keystore.loadFromFile(keys_path);
    std.debug.print("      ✓ Loaded keys from {s}\n\n", .{keys_path});

    // Open NCA file
    const nca_path = "system/firmware/0f03020000000000/458e66140ece7d956d826e1a5bd3dde3.nca";
    std.debug.print("[2/3] Opening NCA file...\n", .{});
    std.debug.print("      File: {s}\n", .{nca_path});

    const file = try std.fs.cwd().openFile(nca_path, .{});
    var file_storage = try FileStorage.init(file, true);
    var storage = file_storage.asStorage();
    // Note: storage ownership is transferred to Nca.init(), don't defer deinit here

    const file_size = try storage.getSize();
    std.debug.print("      Size: {} bytes\n\n", .{file_size});

    // Try to initialize NCA
    std.debug.print("[3/3] Initializing NCA (decrypting header)...\n", .{});
    var nca = Nca.init(allocator, &keystore, storage) catch |err| {
        std.debug.print("      ✗ Failed to initialize NCA: {}\n", .{err});
        return err;
    };
    defer nca.deinit(); // This will also clean up the storage

    std.debug.print("      ✓ NCA initialized successfully\n", .{});
    std.debug.print("      Magic: {s}\n", .{nca.header.magic});
    std.debug.print("      Title ID: 0x{X:0>16}\n", .{nca.header.title_id});
    std.debug.print("      NCA Size: {} bytes\n", .{nca.header.nca_size});
    std.debug.print("      Content type: {}\n", .{nca.header.content_type});
    std.debug.print("      Distribution type: {}\n", .{nca.header.distribution_type});

    // Test opening section 0 filesystem
    std.debug.print("\n[4/4] Testing section 0 filesystem access...\n", .{});
    if (nca.hasSection(0)) {
        std.debug.print("      ✓ Section 0 exists\n", .{});

        const fs = nca.openFileSystem(0, .none) catch |err| {
            std.debug.print("      ✗ Failed to open filesystem: {}\n", .{err});
            return err;
        };
        defer {
            var mutable_fs = fs;
            mutable_fs.deinit();
        }

        std.debug.print("      ✓ Filesystem opened successfully!\n", .{});

        switch (fs) {
            .pfs0 => |pfs| {
                std.debug.print("      Type: PFS0 (PartitionFS)\n", .{});
                std.debug.print("      Files: {}\n", .{pfs.header.file_count});
            },
            .romfs => {
                std.debug.print("      Type: RomFS\n", .{});
            },
        }
    } else {
        std.debug.print("      ✗ Section 0 does not exist\n", .{});
    }

    std.debug.print("\n=== Success! ===\n", .{});
}
