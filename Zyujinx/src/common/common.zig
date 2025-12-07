// Common module - Ryujinx.Common equivalent
// Exports all common utilities, data structures, and helpers

const std = @import("std");

// Core utilities
pub const Logger = @import("logger.zig").Logger;
pub const LogLevel = @import("logger.zig").LogLevel;
pub const LogClass = @import("logger.zig").LogClass;
pub const LogTarget = @import("logger.zig").LogTarget;
pub const ConsoleLogTarget = @import("logger.zig").ConsoleLogTarget;
pub const FileLogTarget = @import("logger.zig").FileLogTarget;
pub const Config = @import("config.zig").Config;

// Config utility functions
const config_module = @import("config.zig");
pub const getDefaultFirmwarePath = config_module.getDefaultFirmwarePath;
pub const getDefaultKeysPath = config_module.getDefaultKeysPath;
pub const isJitAvailable = config_module.isJitAvailable;

// Bit utilities
pub const bit_utils = @import("bit_utils.zig");
pub const alignUp = bit_utils.alignUp;
pub const alignDown = bit_utils.alignDown;
pub const divRoundUp = bit_utils.divRoundUp;
pub const pow2RoundUp = bit_utils.pow2RoundUp;
pub const pow2RoundDown = bit_utils.pow2RoundDown;
pub const reverseBits64 = bit_utils.reverseBits64;
pub const packBitFields = bit_utils.packBitFields;
pub const unpackBitFields = bit_utils.unpackBitFields;

// I/O utilities
pub const io = @import("io.zig");
pub const SpanReader = io.SpanReader;
pub const SpanWriter = io.SpanWriter;

// Memory utilities
pub const memory = @import("memory.zig");
pub const MemoryOwner = memory.MemoryOwner;
pub const SpanOwner = memory.SpanOwner;
pub const Box = memory.Box;
pub const ArrayPtr = memory.ArrayPtr;
pub const StructHelpers = memory.StructHelpers;
pub const CircularBuffer = memory.CircularBuffer;

// Pool utilities
pub const pools = @import("pools.zig");
pub const ObjectPool = pools.ObjectPool;
pub const MemoryPool = pools.MemoryPool;
pub const ThreadStaticArray = pools.ThreadStaticArray;

// General utilities
pub const utilities = @import("utilities.zig");
pub const HexUtils = utilities.HexUtils;
pub const StringUtils = utilities.StringUtils;
pub const BufferUtils = utilities.BufferUtils;
pub const Platform = utilities.Platform;

// Collections
pub const RedBlackTree = @import("collections/red_black_tree.zig").RedBlackTree;
pub const IntervalTree = @import("collections/interval_tree.zig").IntervalTree;

/// Common error types
pub const Error = error{
    OutOfMemory,
    InvalidArgument,
    NotImplemented,
    FileNotFound,
    AccessDenied,
    IoError,
    InvalidFormat,
    EndOfStream,
    BufferFull,
    BufferEmpty,
};

/// Result type for operations that may fail
pub fn Result(comptime T: type, comptime E: type) type {
    return union(enum) {
        ok: T,
        err: E,

        pub fn isOk(self: @This()) bool {
            return self == .ok;
        }

        pub fn isErr(self: @This()) bool {
            return self == .err;
        }

        pub fn unwrap(self: @This()) T {
            return switch (self) {
                .ok => |v| v,
                .err => @panic("called unwrap on an error result"),
            };
        }

        pub fn unwrapOr(self: @This(), default: T) T {
            return switch (self) {
                .ok => |v| v,
                .err => default,
            };
        }
    };
}

test "common module" {
    try std.testing.expect(true);
}

test {
    // Run all tests in sub-modules
    _ = @import("logger.zig");
    _ = @import("bit_utils.zig");
    _ = @import("io.zig");
    _ = @import("memory.zig");
    _ = @import("pools.zig");
    _ = @import("utilities.zig");
    _ = @import("collections/red_black_tree.zig");
    _ = @import("collections/interval_tree.zig");
}
