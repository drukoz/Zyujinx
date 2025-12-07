// Result type for Horizon OS service calls
// Ported from Ryujinx.Horizon.Common.Result

const std = @import("std");

/// Result code with module and description
pub const Result = packed struct {
    const MODULE_BITS = 9;
    const DESCRIPTION_BITS = 13;
    const MODULE_MAX = 1 << MODULE_BITS;
    const DESCRIPTION_MAX = 1 << DESCRIPTION_BITS;

    error_code: u32,

    pub const Success = Result{ .error_code = 0 };

    /// Create a result from module and description
    pub fn init(module: u32, description: u32) Result {
        if (module >= MODULE_MAX) {
            @panic("Module out of range");
        }
        if (description >= DESCRIPTION_MAX) {
            @panic("Description out of range");
        }
        return Result{
            .error_code = module | (description << MODULE_BITS),
        };
    }

    /// Create a result from error code
    pub fn fromErrorCode(error_code: u32) Result {
        return Result{ .error_code = error_code };
    }

    /// Check if result is success
    pub fn isSuccess(self: Result) bool {
        return self.error_code == 0;
    }

    /// Check if result is failure
    pub fn isFailure(self: Result) bool {
        return self.error_code != 0;
    }

    /// Get module from result
    pub fn getModule(self: Result) u32 {
        return self.error_code & (MODULE_MAX - 1);
    }

    /// Get description from result
    pub fn getDescription(self: Result) u32 {
        return (self.error_code >> MODULE_BITS) & (DESCRIPTION_MAX - 1);
    }

    /// Get printable result string
    pub fn getPrintable(self: Result, buffer: []u8) ![]u8 {
        const module = self.getModule();
        const description = self.getDescription();
        return std.fmt.bufPrint(buffer, "{d:0>4}-{d:0>4}", .{ 2000 + module, description });
    }

    /// Check if description is in range
    pub fn inRange(self: Result, min_inclusive: u32, max_inclusive: u32) bool {
        const desc = self.getDescription();
        return (desc -% min_inclusive) <= (max_inclusive -% min_inclusive);
    }

    /// Abort if success
    pub fn abortOnSuccess(self: Result) void {
        if (self.isSuccess()) {
            @panic("Expected failure but got success");
        }
    }

    /// Abort if failure
    pub fn abortOnFailure(self: Result) void {
        if (self.isFailure()) {
            var buf: [32]u8 = undefined;
            const msg = self.getPrintable(&buf) catch "unknown";
            std.debug.panic("Result failed: {s}", .{msg});
        }
    }

    /// Abort unless matches expected result
    pub fn abortUnless(self: Result, expected: Result) void {
        if (self.error_code != expected.error_code) {
            @panic("Result does not match expected");
        }
    }

    /// Format for printing
    pub fn format(
        self: Result,
        comptime fmt: []const u8,
        options: std.fmt.FormatOptions,
        writer: anytype,
    ) !void {
        _ = fmt;
        _ = options;
        var buf: [32]u8 = undefined;
        const str = try self.getPrintable(&buf);
        try writer.writeAll(str);
    }
};

/// Kernel result codes
pub const KernelResult = struct {
    pub const Success = Result.Success;
    pub const ThreadTerminating = Result.init(1, 59);
    pub const OutOfMemory = Result.init(1, 104);
    pub const OutOfHandles = Result.init(1, 105);
    pub const InvalidHandle = Result.init(1, 114);
    pub const InvalidAddress = Result.init(1, 102);
    pub const InvalidState = Result.init(1, 125);
    pub const InvalidSize = Result.init(1, 101);
    pub const InvalidCurrentMemory = Result.init(1, 106);
    pub const InvalidPriority = Result.init(1, 112);
    pub const InvalidCoreId = Result.init(1, 113);
    pub const ResourceLimitExceeded = Result.init(1, 132);
    pub const NotFound = Result.init(1, 3);
    pub const TimedOut = Result.init(1, 117);
    pub const Cancelled = Result.init(1, 118);
    pub const InvalidCombination = Result.init(1, 108);
    pub const OutOfResource = Result.init(1, 103);
};

/// SF (Service Framework) result codes
pub const SfResult = struct {
    pub const Success = Result.Success;
    pub const InvalidHeaderSize = Result.init(10, 202);
    pub const InvalidInHeader = Result.init(10, 203);
    pub const InvalidOutRawSize = Result.init(10, 402);
    pub const NotSupported = Result.init(10, 1);
    pub const RequestDeferredByUser = Result.init(10, 812);
};

test "Result creation and checks" {
    const result = Result.init(1, 100);
    try std.testing.expectEqual(@as(u32, 1), result.getModule());
    try std.testing.expectEqual(@as(u32, 100), result.getDescription());
    try std.testing.expect(result.isFailure());
    try std.testing.expect(!result.isSuccess());
}

test "Result success" {
    const result = Result.Success;
    try std.testing.expect(result.isSuccess());
    try std.testing.expect(!result.isFailure());
}
