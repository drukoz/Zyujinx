// Common types and utilities for Horizon OS
// Ported from Ryujinx.Horizon.Common

pub const result = @import("result.zig");

pub const Result = result.Result;
pub const KernelResult = result.KernelResult;
pub const SfResult = result.SfResult;

test {
    _ = result;
}
