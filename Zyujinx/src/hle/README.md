# HLE (High-Level Emulation) Module

This module provides High-Level Emulation of the Nintendo Switch operating system services, including filesystem operations and supervisor calls (SVCs).

## Structure

```
src/hle/
├── hle.zig              # Root module, exports all HLE components
├── filesystem/          # Filesystem services
│   ├── vfs.zig         # Virtual File System abstraction
│   ├── romfs.zig       # Read-Only Memory File System
│   ├── save_data.zig   # Save data management
│   └── content.zig     # Content management (NCAs, titles)
└── svc/                # Supervisor Calls (syscalls)
    ├── memory.zig      # Memory management SVCs
    ├── threading.zig   # Threading and synchronization SVCs
    ├── ipc.zig         # Inter-Process Communication SVCs
    └── timers.zig      # Timer and timing SVCs
```

## Filesystem Services

### Virtual File System (vfs.zig)

Provides an abstraction layer for file and directory operations:

- **VirtualFileSystem**: Interface for filesystem operations
- **VirtualFile**: File handle abstraction
- **VirtualDirectory**: Directory iteration abstraction
- **HostFileSystem**: Implementation backed by the host OS filesystem

### RomFS (romfs.zig)

Implements the Nintendo Switch RomFS format:

- **RomFs**: Read-only filesystem parser
- **RomFsHeader**: Format header structure
- **DirectoryEntry**: Directory metadata
- **FileEntry**: File metadata
- Path resolution and file opening

### Save Data (save_data.zig)

Manages Nintendo Switch save data:

- **SaveDataManager**: Central save data manager
- **SaveDataInfo**: Save metadata
- **SaveDataCreationInfo**: Parameters for creating saves
- **SaveDataAttribute**: Save attributes (title ID, user ID, type)
- **SaveDataIterator**: Iteration over save data

### Content Management (content.zig)

Handles Nintendo Switch content (games, DLC, updates):

- **ContentManager**: Content installation and management
- **ContentMetaData**: Metadata for installed content
- **LocationEntry**: Content location tracking
- **ContentType**: Enum for different content types
- **TitleId**: Title identifier type

## Supervisor Calls (SVCs)

### Memory Operations (svc/memory.zig)

Memory management system calls:

- `svcSetHeapSize`: Allocate heap memory
- `svcSetMemoryPermission`: Change memory permissions
- `svcMapMemory`: Map memory regions
- `svcUnmapMemory`: Unmap memory regions
- `svcQueryMemory`: Query memory information
- `svcMapSharedMemory`: Map shared memory
- `svcCreateTransferMemory`: Create transfer memory objects
- `svcMapPhysicalMemory`: Map physical memory

### Threading Operations (svc/threading.zig)

Thread management and synchronization:

- `svcCreateThread`: Create new threads
- `svcStartThread`: Start thread execution
- `svcExitThread`: Exit current thread
- `svcSleepThread`: Sleep for specified duration
- `svcSetThreadPriority`: Adjust thread priority
- `svcSetThreadCoreMask`: Set CPU affinity
- `svcWaitSynchronization`: Wait on synchronization objects
- `svcArbitrateLock`/`svcArbitrateUnlock`: User-space mutex operations
- `svcWaitProcessWideKeyAtomic`: Condition variable wait
- `svcSignalProcessWideKey`: Condition variable signal

### IPC Operations (svc/ipc.zig)

Inter-Process Communication:

- `svcConnectToNamedPort`: Connect to service ports
- `svcSendSyncRequest`: Send synchronous IPC requests
- `svcCreateSession`: Create IPC sessions
- `svcAcceptSession`: Accept incoming connections
- `svcReplyAndReceive`: Server-side IPC handling
- `svcCreatePort`: Create server ports
- `IpcCommandContext`: Helper for parsing IPC messages
- **MessageType**: IPC message types
- **BufferDescriptor**: IPC buffer management

### Timer Operations (svc/timers.zig)

Timing and timer management:

- `svcGetSystemTick`: Get CPU tick counter
- `svcCreateEvent`: Create event objects
- `svcSignalEvent`/`svcClearEvent`: Event signaling
- `svcCreateTimer`: Create timer objects
- `svcSetTimer`: Configure timer
- `svcCancelTimer`: Cancel timer
- `svcGetInfo`: Query system information
- **TimeUtils**: Utilities for time conversion

## Implementation Status

### ✅ Completed

- VFS abstraction layer with host filesystem implementation
- RomFS parser and file access
- Save data manager with creation, deletion, and mounting
- Content manager structure
- All SVC stubs with proper signatures and parameter validation
- Result code system
- Build configuration in build.zig

### 🚧 In Progress / TODO

- Full VFS file/directory handle implementation
- RomFS directory iteration
- Save data integrity checks and journaling
- Content installation from NCA/NSP files
- Actual SVC implementations (currently stubs)
- Integration with memory and CPU modules
- Service implementations (filesystem services, applet services, etc.)

## Usage Example

```zig
const std = @import("std");
const hle = @import("hle");

pub fn main() !void {
    var gpa = std.heap.GeneralPurposeAllocator(.{}){};
    defer _ = gpa.deinit();
    const allocator = gpa.allocator();

    // Create save data manager
    const save_manager = try hle.SaveDataManager.init(
        allocator,
        "/path/to/save/data"
    );
    defer save_manager.deinit();

    // Create a save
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
        }
    );

    // Mount and use the save
    const save_fs = try save_manager.mountSaveData(save_id);
    _ = save_fs;
}
```

## Testing

Run HLE module tests:

```bash
zig build test-hle
```

Run all tests:

```bash
zig build test
```

## Notes

- All structures and enums match Nintendo Switch specifications
- SVCs currently return success stubs; implementation will be added in future tasks
- File paths use forward slashes following Nintendo conventions
- Memory alignment follows Switch requirements (typically 0x1000 = 4KB pages)
- Result codes follow Nintendo's error code format

## References

- Ryujinx C# implementation: `src/Ryujinx.HLE/`
- LibHac library (for file formats)
- Switch Brew documentation
- Official Nintendo Switch SDK documentation (where available)
