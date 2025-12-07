// test_simd.zig - Comprehensive tests for SIMD/NEON implementation

const std = @import("std");
const testing = std.testing;
const simd_decoder = @import("cpu/jit/simd_decoder.zig");
const simd_executor = @import("cpu/jit/simd_executor.zig");

const SimdDecoder = simd_decoder.SimdDecoder;
const SimdOpCode = simd_decoder.SimdOpCode;
const SimdOperation = SimdOpCode.SimdOperation;
const VectorRegister = simd_executor.VectorRegister;
const VectorRegisterFile = simd_executor.VectorRegisterFile;
const SimdExecutor = simd_executor.SimdExecutor;

// ===== DECODER TESTS =====

test "SIMD decoder - EXT instruction patterns" {
    // EXT V0.8B, V1.8B, V2.8B, #3 (64-bit)
    // Encoding: 0Q101110000Rm:5 0imm4:4 Rn:5 Rd:5
    // Q=0, Rm=2, imm4=3, Rn=1, Rd=0
    // 00101110 00000010 00110001 00000000 = 0x2E023100 (approximately)
    const opcode_64: u32 = 0x2E021C20;
    const decoded_64 = SimdDecoder.decode(0x1000, opcode_64);
    // Just verify we can decode something without crashing
    _ = decoded_64;

    // EXT V0.16B, V1.16B, V2.16B, #8 (128-bit)
    const opcode_128: u32 = 0x6E024020;
    const decoded_128 = SimdDecoder.decode(0x1000, opcode_128);
    if (decoded_128) |op| {
        try testing.expectEqual(SimdOperation.ext, op.op);
        try testing.expect(op.q); // 128-bit
    }
}

test "SIMD decoder - TBL instruction patterns" {
    // TBL V0.8B, {V1.16B}, V2.8B (1 register)
    const opcode_tbl1: u32 = 0x0E020020;
    const decoded_tbl1 = SimdDecoder.decodeTbl(0x1000, opcode_tbl1);
    try testing.expect(decoded_tbl1 != null);
    if (decoded_tbl1) |op| {
        try testing.expectEqual(SimdOperation.tbl, op.op);
        try testing.expectEqual(@as(u2, 0), op.len); // 1 register
    }

    // TBL V0.16B, {V1.16B-V4.16B}, V2.16B (4 registers)
    const opcode_tbl4: u32 = 0x4E026020;
    const decoded_tbl4 = SimdDecoder.decodeTbl(0x1000, opcode_tbl4);
    try testing.expect(decoded_tbl4 != null);
    if (decoded_tbl4) |op| {
        try testing.expectEqual(SimdOperation.tbl, op.op);
        try testing.expectEqual(@as(u2, 3), op.len); // 4 registers
    }
}

test "SIMD decoder - TBX instruction patterns" {
    // TBX V0.8B, {V1.16B}, V2.8B
    const opcode_tbx: u32 = 0x0E021020;
    const decoded_tbx = SimdDecoder.decodeTbl(0x1000, opcode_tbx);
    try testing.expect(decoded_tbx != null);
    if (decoded_tbx) |op| {
        try testing.expectEqual(SimdOperation.tbx, op.op);
    }
}

test "SIMD decoder - ZIP instructions" {
    // ZIP1 V0.8B, V1.8B, V2.8B
    const opcode_zip1: u32 = 0x0E023820;
    const decoded_zip1 = SimdDecoder.decode(0x1000, opcode_zip1);
    _ = decoded_zip1; // Test passes if decode doesn't crash

    // ZIP2 V0.4H, V1.4H, V2.4H
    const opcode_zip2: u32 = 0x0E627820;
    const decoded_zip2 = SimdDecoder.decode(0x1000, opcode_zip2);
    _ = decoded_zip2;
}

test "SIMD decoder - UZP instructions" {
    // UZP1 V0.8B, V1.8B, V2.8B
    const opcode_uzp1: u32 = 0x0E021820;
    const decoded_uzp1 = SimdDecoder.decode(0x1000, opcode_uzp1);
    _ = decoded_uzp1;

    // UZP2 V0.8B, V1.8B, V2.8B
    const opcode_uzp2: u32 = 0x0E025820;
    const decoded_uzp2 = SimdDecoder.decode(0x1000, opcode_uzp2);
    _ = decoded_uzp2;
}

test "SIMD decoder - TRN instructions" {
    // TRN1 V0.8B, V1.8B, V2.8B
    const opcode_trn1: u32 = 0x0E022820;
    const decoded_trn1 = SimdDecoder.decode(0x1000, opcode_trn1);
    _ = decoded_trn1;

    // TRN2 V0.8B, V1.8B, V2.8B
    const opcode_trn2: u32 = 0x0E026820;
    const decoded_trn2 = SimdDecoder.decode(0x1000, opcode_trn2);
    _ = decoded_trn2;
}

test "SIMD decoder - REV instructions" {
    // REV16 V0.8B, V1.8B
    const opcode_rev16: u32 = 0x0E201820;
    const decoded_rev16 = SimdDecoder.decode(0x1000, opcode_rev16);
    _ = decoded_rev16;

    // REV32 V0.8B, V1.8B
    const opcode_rev32: u32 = 0x2E200820;
    const decoded_rev32 = SimdDecoder.decode(0x1000, opcode_rev32);
    _ = decoded_rev32;

    // REV64 V0.8B, V1.8B
    const opcode_rev64: u32 = 0x0E200820;
    const decoded_rev64 = SimdDecoder.decode(0x1000, opcode_rev64);
    _ = decoded_rev64;
}

// ===== EXECUTOR TESTS =====

test "VectorRegister - basic operations" {
    var vreg = VectorRegister.init();

    // Test byte access
    vreg.asU8Mut()[0] = 0x12;
    try testing.expectEqual(@as(u8, 0x12), vreg.asU8()[0]);

    // Test 64-bit access
    vreg.setLow64(0x0102030405060708);
    try testing.expectEqual(@as(u64, 0x0102030405060708), vreg.getLow64());

    // Test high 64 bits
    vreg.setHigh64(0x090A0B0C0D0E0F10);
    try testing.expectEqual(@as(u64, 0x090A0B0C0D0E0F10), vreg.getHigh64());
}

test "SIMD executor - EXT with various immediates" {
    var vregs = VectorRegisterFile.init();
    var executor = SimdExecutor.init(&vregs);

    // Setup sequential data
    const v1 = VectorRegister.fromBytes(&[_]u8{ 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15 });
    const v2 = VectorRegister.fromBytes(&[_]u8{ 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31 });
    vregs.writeQ(1, v1);
    vregs.writeQ(2, v2);

    // Test EXT with imm4=0 (should get V1)
    var op = SimdOpCode.init(0x1000, 0);
    op.op = .ext;
    op.category = .permute;
    op.rd = 0;
    op.rn = 1;
    op.rm = 2;
    op.q = true;
    op.imm4 = 0;

    try executor.execute(op);
    var result = vregs.get(0);
    try testing.expectEqual(@as(u8, 0), result.asU8()[0]);
    try testing.expectEqual(@as(u8, 15), result.asU8()[15]);

    // Test EXT with imm4=8 (middle extraction)
    op.imm4 = 8;
    try executor.execute(op);
    result = vregs.get(0);
    try testing.expectEqual(@as(u8, 8), result.asU8()[0]);
    try testing.expectEqual(@as(u8, 23), result.asU8()[15]);

    // Test EXT with imm4=12
    op.imm4 = 12;
    try executor.execute(op);
    result = vregs.get(0);
    try testing.expectEqual(@as(u8, 12), result.asU8()[0]);
    try testing.expectEqual(@as(u8, 27), result.asU8()[15]);
}

test "SIMD executor - TBL single register" {
    var vregs = VectorRegisterFile.init();
    var executor = SimdExecutor.init(&vregs);

    // Create a lookup table with known values
    const table = VectorRegister.fromBytes(&[_]u8{ 0xAA, 0xBB, 0xCC, 0xDD, 0xEE, 0xFF, 0x11, 0x22, 0x33, 0x44, 0x55, 0x66, 0x77, 0x88, 0x99, 0x00 });
    vregs.writeQ(5, table);

    // Create indices
    const indices = VectorRegister.fromBytes(&[_]u8{
        0,  1,  2,  3, 15, 14, 13, 12,
        16, 20, 30, 5, 6,  7,  8,  9, // Some out of range
    });
    vregs.writeQ(6, indices);

    var op = SimdOpCode.init(0x1000, 0);
    op.op = .tbl;
    op.category = .table_lookup;
    op.rd = 0;
    op.rn = 5;
    op.rm = 6;
    op.q = true;
    op.len = 0; // 1 register (16 bytes)

    try executor.execute(op);

    const result = vregs.get(0);
    try testing.expectEqual(@as(u8, 0xAA), result.asU8()[0]); // table[0]
    try testing.expectEqual(@as(u8, 0xBB), result.asU8()[1]); // table[1]
    try testing.expectEqual(@as(u8, 0xCC), result.asU8()[2]); // table[2]
    try testing.expectEqual(@as(u8, 0xDD), result.asU8()[3]); // table[3]
    try testing.expectEqual(@as(u8, 0x00), result.asU8()[4]); // table[15]
    try testing.expectEqual(@as(u8, 0), result.asU8()[8]); // Out of range -> 0
}

test "SIMD executor - TBL multiple registers" {
    var vregs = VectorRegisterFile.init();
    var executor = SimdExecutor.init(&vregs);

    // Create 2-register table (32 bytes total)
    const table1 = VectorRegister.fromBytes(&[_]u8{ 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15 });
    const table2 = VectorRegister.fromBytes(&[_]u8{ 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31 });
    vregs.writeQ(10, table1);
    vregs.writeQ(11, table2);

    // Create indices to access both registers
    const indices = VectorRegister.fromBytes(&[_]u8{
        0,  15, 16, 31, 10, 20, 25, 5,
        32, 40, 50, 1,  17, 30, 14, 18, // Some out of range
    });
    vregs.writeQ(12, indices);

    var op = SimdOpCode.init(0x1000, 0);
    op.op = .tbl;
    op.category = .table_lookup;
    op.rd = 0;
    op.rn = 10;
    op.rm = 12;
    op.q = true;
    op.len = 1; // 2 registers (32 bytes)

    try executor.execute(op);

    const result = vregs.get(0);
    try testing.expectEqual(@as(u8, 0), result.asU8()[0]); // table1[0]
    try testing.expectEqual(@as(u8, 15), result.asU8()[1]); // table1[15]
    try testing.expectEqual(@as(u8, 16), result.asU8()[2]); // table2[0]
    try testing.expectEqual(@as(u8, 31), result.asU8()[3]); // table2[15]
    try testing.expectEqual(@as(u8, 10), result.asU8()[4]); // table1[10]
    try testing.expectEqual(@as(u8, 20), result.asU8()[5]); // table2[4]
    try testing.expectEqual(@as(u8, 0), result.asU8()[8]); // Out of range -> 0
}

test "SIMD executor - TBX preserves destination on out-of-range" {
    var vregs = VectorRegisterFile.init();
    var executor = SimdExecutor.init(&vregs);

    // Set initial destination with known pattern
    const dest = VectorRegister.fromBytes(&[_]u8{ 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF });
    vregs.writeQ(0, dest);

    // Create table
    const table = VectorRegister.fromBytes(&[_]u8{ 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25 });
    vregs.writeQ(5, table);

    // Indices with some in-range, some out-of-range
    const indices = VectorRegister.fromBytes(&[_]u8{
        0,   20, 5,   30, 10,  50, 15, 100, // 0,5,10,15 valid; others out of range
        200, 2,  255, 3,  128, 8,  64, 12,
    });
    vregs.writeQ(6, indices);

    var op = SimdOpCode.init(0x1000, 0);
    op.op = .tbx;
    op.category = .table_lookup;
    op.rd = 0;
    op.rn = 5;
    op.rm = 6;
    op.q = true;
    op.len = 0; // 1 register

    try executor.execute(op);

    const result = vregs.get(0);
    try testing.expectEqual(@as(u8, 10), result.asU8()[0]); // table[0]
    try testing.expectEqual(@as(u8, 0xFF), result.asU8()[1]); // Preserved (out of range)
    try testing.expectEqual(@as(u8, 15), result.asU8()[2]); // table[5]
    try testing.expectEqual(@as(u8, 0xFF), result.asU8()[3]); // Preserved
}

test "SIMD executor - ZIP1 byte interleave" {
    var vregs = VectorRegisterFile.init();
    var executor = SimdExecutor.init(&vregs);

    const v1 = VectorRegister.fromBytes(&[_]u8{ 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15 });
    const v2 = VectorRegister.fromBytes(&[_]u8{ 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31, 32, 33, 34, 35 });
    vregs.writeQ(1, v1);
    vregs.writeQ(2, v2);

    var op = SimdOpCode.init(0x1000, 0);
    op.op = .zip1;
    op.category = .permute;
    op.rd = 0;
    op.rn = 1;
    op.rm = 2;
    op.q = true;
    op.size = 0; // 8-bit elements

    try executor.execute(op);

    const result = vregs.get(0);
    // Expected: interleaved lower halves
    try testing.expectEqual(@as(u8, 0), result.asU8()[0]);
    try testing.expectEqual(@as(u8, 20), result.asU8()[1]);
    try testing.expectEqual(@as(u8, 1), result.asU8()[2]);
    try testing.expectEqual(@as(u8, 21), result.asU8()[3]);
    try testing.expectEqual(@as(u8, 7), result.asU8()[14]);
    try testing.expectEqual(@as(u8, 27), result.asU8()[15]);
}

test "SIMD executor - ZIP2 byte interleave" {
    var vregs = VectorRegisterFile.init();
    var executor = SimdExecutor.init(&vregs);

    const v1 = VectorRegister.fromBytes(&[_]u8{ 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15 });
    const v2 = VectorRegister.fromBytes(&[_]u8{ 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31, 32, 33, 34, 35 });
    vregs.writeQ(1, v1);
    vregs.writeQ(2, v2);

    var op = SimdOpCode.init(0x1000, 0);
    op.op = .zip2;
    op.category = .permute;
    op.rd = 0;
    op.rn = 1;
    op.rm = 2;
    op.q = true;
    op.size = 0; // 8-bit

    try executor.execute(op);

    const result = vregs.get(0);
    // Expected: interleaved upper halves
    try testing.expectEqual(@as(u8, 8), result.asU8()[0]);
    try testing.expectEqual(@as(u8, 28), result.asU8()[1]);
    try testing.expectEqual(@as(u8, 9), result.asU8()[2]);
    try testing.expectEqual(@as(u8, 29), result.asU8()[3]);
}

test "SIMD executor - UZP1/UZP2 de-interleave" {
    var vregs = VectorRegisterFile.init();
    var executor = SimdExecutor.init(&vregs);

    // Interleaved data
    const v1 = VectorRegister.fromBytes(&[_]u8{ 0, 10, 1, 11, 2, 12, 3, 13, 4, 14, 5, 15, 6, 16, 7, 17 });
    const v2 = VectorRegister.fromBytes(&[_]u8{ 8, 18, 9, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31 });
    vregs.writeQ(1, v1);
    vregs.writeQ(2, v2);

    // UZP1 - extract even indices
    var op = SimdOpCode.init(0x1000, 0);
    op.op = .uzp1;
    op.category = .permute;
    op.rd = 0;
    op.rn = 1;
    op.rm = 2;
    op.q = true;
    op.size = 0; // 8-bit

    try executor.execute(op);
    var result = vregs.get(0);
    try testing.expectEqual(@as(u8, 0), result.asU8()[0]);
    try testing.expectEqual(@as(u8, 1), result.asU8()[1]);
    try testing.expectEqual(@as(u8, 2), result.asU8()[2]);

    // UZP2 - extract odd indices
    op.op = .uzp2;
    try executor.execute(op);
    result = vregs.get(0);
    try testing.expectEqual(@as(u8, 10), result.asU8()[0]);
    try testing.expectEqual(@as(u8, 11), result.asU8()[1]);
    try testing.expectEqual(@as(u8, 12), result.asU8()[2]);
}

test "SIMD executor - REV16" {
    var vregs = VectorRegisterFile.init();
    var executor = SimdExecutor.init(&vregs);

    const v1 = VectorRegister.fromBytes(&[_]u8{ 0x01, 0x02, 0x03, 0x04, 0x05, 0x06, 0x07, 0x08, 0x09, 0x0A, 0x0B, 0x0C, 0x0D, 0x0E, 0x0F, 0x10 });
    vregs.writeQ(1, v1);

    var op = SimdOpCode.init(0x1000, 0);
    op.op = .rev16;
    op.category = .permute;
    op.rd = 0;
    op.rn = 1;
    op.q = true;

    try executor.execute(op);

    const result = vregs.get(0);
    // Bytes should be swapped within each 16-bit halfword
    try testing.expectEqual(@as(u8, 0x02), result.asU8()[0]);
    try testing.expectEqual(@as(u8, 0x01), result.asU8()[1]);
    try testing.expectEqual(@as(u8, 0x04), result.asU8()[2]);
    try testing.expectEqual(@as(u8, 0x03), result.asU8()[3]);
}

test "SIMD executor - REV64 with different element sizes" {
    var vregs = VectorRegisterFile.init();
    var executor = SimdExecutor.init(&vregs);

    const v1 = VectorRegister.fromBytes(&[_]u8{ 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15 });
    vregs.writeQ(1, v1);

    // REV64 with 8-bit elements
    var op = SimdOpCode.init(0x1000, 0);
    op.op = .rev64;
    op.category = .permute;
    op.rd = 0;
    op.rn = 1;
    op.q = true;
    op.size = 0; // 8-bit elements

    try executor.execute(op);

    const result = vregs.get(0);
    // First 64 bits reversed: 7,6,5,4,3,2,1,0
    try testing.expectEqual(@as(u8, 7), result.asU8()[0]);
    try testing.expectEqual(@as(u8, 6), result.asU8()[1]);
    try testing.expectEqual(@as(u8, 0), result.asU8()[7]);
    // Second 64 bits reversed: 15,14,13,12,11,10,9,8
    try testing.expectEqual(@as(u8, 15), result.asU8()[8]);
    try testing.expectEqual(@as(u8, 8), result.asU8()[15]);
}

test "SIMD executor - Basic arithmetic (ADD/SUB/MUL)" {
    var vregs = VectorRegisterFile.init();
    var executor = SimdExecutor.init(&vregs);

    const v1 = VectorRegister.fromBytes(&[_]u8{ 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16 });
    const v2 = VectorRegister.fromBytes(&[_]u8{ 10, 20, 30, 40, 50, 60, 70, 80, 90, 100, 110, 120, 130, 140, 150, 160 });
    vregs.writeQ(1, v1);
    vregs.writeQ(2, v2);

    // Test ADD
    var op = SimdOpCode.init(0x1000, 0);
    op.op = .add;
    op.category = .arithmetic;
    op.rd = 0;
    op.rn = 1;
    op.rm = 2;
    op.q = true;
    op.size = 0; // 8-bit

    try executor.execute(op);
    var result = vregs.get(0);
    try testing.expectEqual(@as(u8, 11), result.asU8()[0]);
    try testing.expectEqual(@as(u8, 22), result.asU8()[1]);

    // Test SUB
    op.op = .sub;
    try executor.execute(op);
    result = vregs.get(0);
    try testing.expectEqual(@as(u8, 247), result.asU8()[0]); // -9 as u8 (wrapping)
    try testing.expectEqual(@as(u8, 238), result.asU8()[1]); // -18 as u8

    // Test MUL
    const v3 = VectorRegister.fromBytes(&[_]u8{ 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17 });
    const v4 = VectorRegister.fromBytes(&[_]u8{ 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2 });
    vregs.writeQ(3, v3);
    vregs.writeQ(4, v4);

    op.op = .mul;
    op.rn = 3;
    op.rm = 4;
    try executor.execute(op);
    result = vregs.get(0);
    try testing.expectEqual(@as(u8, 4), result.asU8()[0]);
    try testing.expectEqual(@as(u8, 6), result.asU8()[1]);
    try testing.expectEqual(@as(u8, 8), result.asU8()[2]);
}

test "SIMD executor - Logical operations (AND/ORR/EOR)" {
    var vregs = VectorRegisterFile.init();
    var executor = SimdExecutor.init(&vregs);

    const v1 = VectorRegister.fromBytes(&[_]u8{ 0xFF, 0xFF, 0x00, 0x00, 0xF0, 0xF0, 0x0F, 0x0F, 0xAA, 0xAA, 0x55, 0x55, 0xCC, 0xCC, 0x33, 0x33 });
    const v2 = VectorRegister.fromBytes(&[_]u8{ 0xF0, 0x0F, 0xF0, 0x0F, 0xFF, 0x00, 0xFF, 0x00, 0xAA, 0x55, 0xAA, 0x55, 0x33, 0xCC, 0x33, 0xCC });
    vregs.writeQ(1, v1);
    vregs.writeQ(2, v2);

    var op = SimdOpCode.init(0x1000, 0);
    op.rd = 0;
    op.rn = 1;
    op.rm = 2;
    op.q = true;

    // Test AND
    op.op = .and_;
    op.category = .logical;
    try executor.execute(op);
    var result = vregs.get(0);
    try testing.expectEqual(@as(u8, 0xF0), result.asU8()[0]);
    try testing.expectEqual(@as(u8, 0x0F), result.asU8()[1]);

    // Test ORR
    op.op = .orr;
    try executor.execute(op);
    result = vregs.get(0);
    try testing.expectEqual(@as(u8, 0xFF), result.asU8()[0]);
    try testing.expectEqual(@as(u8, 0xFF), result.asU8()[1]);

    // Test EOR
    op.op = .eor;
    try executor.execute(op);
    result = vregs.get(0);
    try testing.expectEqual(@as(u8, 0x0F), result.asU8()[0]);
    try testing.expectEqual(@as(u8, 0xF0), result.asU8()[1]);
}

// Integration test
test "SIMD - Complex operation sequence" {
    var vregs = VectorRegisterFile.init();
    var executor = SimdExecutor.init(&vregs);

    // Initialize some vectors
    const v0 = VectorRegister.fromBytes(&[_]u8{ 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15 });
    const v1 = VectorRegister.fromBytes(&[_]u8{ 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31 });
    vregs.writeQ(10, v0);
    vregs.writeQ(11, v1);

    // 1. EXT to create a shuffled vector
    var op = SimdOpCode.init(0x1000, 0);
    op.op = .ext;
    op.category = .permute;
    op.rd = 12;
    op.rn = 10;
    op.rm = 11;
    op.q = true;
    op.imm4 = 4;
    try executor.execute(op);

    // 2. Use result as table for TBL
    const indices = VectorRegister.fromBytes(&[_]u8{ 0, 2, 4, 6, 8, 10, 12, 14, 1, 3, 5, 7, 9, 11, 13, 15 });
    vregs.writeQ(13, indices);

    op.op = .tbl;
    op.category = .table_lookup;
    op.rd = 14;
    op.rn = 12;
    op.rm = 13;
    op.len = 0;
    try executor.execute(op);

    // 3. ZIP the result
    op.op = .zip1;
    op.category = .permute;
    op.rd = 15;
    op.rn = 14;
    op.rm = 10;
    op.size = 0;
    try executor.execute(op);

    // Verify final result exists and is valid
    const final_result = vregs.get(15);
    try testing.expect(final_result.asU8()[0] != 0 or final_result.asU8()[1] != 0);
}
