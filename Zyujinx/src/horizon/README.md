# Horizon OS Services Module

This module implements Nintendo Switch's Horizon OS services layer, replacing C# source generators with Zig's comptime-based approach.

## Structure

```
horizon/
├── horizon.zig          # Main module exports
├── common/              # Common types and utilities
│   ├── common.zig       # Re-exports
│   └── result.zig       # Result type system
├── ipc/                 # Inter-Process Communication
│   ├── ipc.zig          # IPC exports
│   └── hipc.zig         # HIPC protocol implementation
├── service_table.zig    # Service registration and management
└── handle_table.zig     # Handle-based object management
```

## Key Features

### 1. Result System (`common/result.zig`)

Implements Nintendo's Result type with module and description codes:

```zig
const result = horizon.Result.init(1, 100);  // Module 1, Description 100
if (result.isFailure()) {
    // Handle error
}
```

Predefined result codes:
- `KernelResult`: Kernel-level errors (memory, handles, state)
- `SfResult`: Service Framework errors (IPC, protocol)

### 2. HIPC Protocol (`ipc/hipc.zig`)

Horizon IPC protocol implementation with:
- CMIF (Command Interface) message headers
- Buffer descriptors (A, B, C, X types)
- Command serialization/deserialization
- Comptime command registration

**Comptime Command Registration:**

```zig
const commands = .{
    IpcCommand(1, handleCommand1),
    IpcCommand(2, handleCommand2),
};

const Dispatcher = IpcCommandDispatcher(commands);
const result = Dispatcher.dispatch(command_id, &context);
```

### 3. Service Table (`service_table.zig`)

Manages all Horizon services using comptime registration instead of C# generators:

```zig
// Define services at comptime
const services = .{
    Service("arp", arpMain),
    Service("audio", audioMain),
    Service("sm", smMain),
};

// Get service entries
var table = try ServiceTable.init(allocator);
const entries = try table.getServices(services);
```

### 4. Handle Table (`handle_table.zig`)

Type-safe handle management for kernel objects:

```zig
var table = HandleTable.init(allocator);
defer table.deinit();

// Generate handle for object
const handle = try table.generateHandle(&my_object);

// Retrieve object with type safety
if (table.getObject(MyType, handle)) |obj| {
    // Use obj
}

// Close handle
_ = table.closeHandle(handle);
```

## Comptime vs C# Generators

### C# Approach (Original)

```csharp
[Generator]
class HipcGenerator : ISourceGenerator {
    public void Execute(GeneratorExecutionContext context) {
        // Generate code at compile time
    }
}
```

### Zig Approach (New)

```zig
pub fn IpcCommandDispatcher(comptime commands: anytype) type {
    return struct {
        pub fn dispatch(command_id: u32, context: *CommandContext) Result {
            inline for (commands_info.fields) |field| {
                const cmd = @field(commands, field.name);
                if (cmd.id == command_id) {
                    return cmd.func(context);
                }
            }
            return SfResult.NotSupported;
        }
    };
}
```

**Benefits:**
- ✅ No runtime overhead - all dispatch logic resolved at compile time
- ✅ Type-safe command registration
- ✅ Zero-cost abstractions
- ✅ Better error messages
- ✅ Simpler codebase (no separate generator projects)

## Usage Example

```zig
const horizon = @import("horizon/horizon.zig");

// Service implementation
fn myServiceMain(table: *horizon.ServiceTable) void {
    // Setup service handlers
    const commands = .{
        horizon.IpcCommand(1, handleGetVersion),
        horizon.IpcCommand(2, handleInitialize),
    };
    
    const Dispatcher = horizon.IpcCommandDispatcher(commands);
    
    // Process requests
    while (true) {
        var context = getNextRequest();
        const result = Dispatcher.dispatch(context.command_id, &context);
        sendResponse(result);
    }
}

// Register service
const services = .{
    horizon.Service("my-service", myServiceMain),
};
```

## Implementation Status

- ✅ Result type system with kernel and SF results
- ✅ HIPC protocol structures and serialization
- ✅ Comptime-based IPC command dispatcher
- ✅ Service table with comptime registration
- ✅ Handle table for object management
- ⏳ Individual service implementations (ARP, Audio, BCAT, etc.)
- ⏳ Complete IPC buffer descriptor handling
- ⏳ Domain object management
- ⏳ Port management system

## Testing

All components include comprehensive tests:

```bash
zig build test
```

Tests cover:
- Result creation and error checking
- CMIF header parsing
- IPC command dispatching
- Service table registration
- Handle table operations

## Performance Characteristics

- **Zero runtime overhead**: All service dispatch resolved at compile time
- **Type safety**: Compile-time type checking for all IPC operations
- **Memory efficient**: No reflection or dynamic dispatch needed
- **Fast compilation**: Comptime evaluation cached by Zig compiler

## Future Work

1. Complete individual service implementations (20+ services)
2. Add domain object support for complex IPC scenarios
3. Implement full buffer descriptor handling (all types)
4. Add IPC request/response tracing for debugging
5. Port remaining Horizon.Sdk types and utilities
6. Create service testing framework using comptime mocks

## References

- Original C# Implementation: `ryujinx-master/src/Ryujinx.Horizon/`
- HIPC Generator: `ryujinx-master/src/Ryujinx.Horizon.Generators/`
- Kernel Generators: `ryujinx-master/src/Ryujinx.Horizon.Kernel.Generators/`
- Service Generators: `ryujinx-master/src/Ryujinx.HLE.Generators/`
