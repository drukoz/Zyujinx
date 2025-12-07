// crypto_executor.zig - Cryptographic instruction execution
// Implements AES, SHA1, and SHA256 crypto extensions

const std = @import("std");
const decoder = @import("decoder.zig");
const OpCodeCrypto = decoder.OpCodeCrypto;
const CryptoOp = OpCodeCrypto.CryptoOp;

/// 128-bit vector register for crypto operations
pub const CryptoRegister = struct {
    bytes: [16]u8 align(16),

    pub fn init() CryptoRegister {
        return .{ .bytes = [_]u8{0} ** 16 };
    }

    pub fn fromU32x4(values: [4]u32) CryptoRegister {
        var result = init();
        const ptr: *[4]u32 = @ptrCast(@alignCast(&result.bytes));
        ptr.* = values;
        return result;
    }

    pub fn asU32x4(self: *const CryptoRegister) [4]u32 {
        const ptr: *const [4]u32 = @ptrCast(@alignCast(&self.bytes));
        return ptr.*;
    }

    pub fn asU32x4Mut(self: *CryptoRegister) *[4]u32 {
        return @ptrCast(@alignCast(&self.bytes));
    }
};

/// Crypto instruction executor
pub const CryptoExecutor = struct {
    registers: [32]CryptoRegister,

    pub fn init() CryptoExecutor {
        return .{
            .registers = [_]CryptoRegister{CryptoRegister.init()} ** 32,
        };
    }

    /// Execute a crypto instruction
    pub fn execute(self: *CryptoExecutor, op_code: OpCodeCrypto) !void {
        switch (op_code.op) {
            .aese => try self.executeAESE(op_code),
            .aesd => try self.executeAESD(op_code),
            .aesmc => try self.executeAESMC(op_code),
            .aesimc => try self.executeAESIMC(op_code),
            .sha1c => try self.executeSHA1C(op_code),
            .sha1p => try self.executeSHA1P(op_code),
            .sha1m => try self.executeSHA1M(op_code),
            .sha1h => try self.executeSHA1H(op_code),
            .sha1su0 => try self.executeSHA1SU0(op_code),
            .sha1su1 => try self.executeSHA1SU1(op_code),
            .sha256h => try self.executeSHA256H(op_code),
            .sha256h2 => try self.executeSHA256H2(op_code),
            .sha256su0 => try self.executeSHA256SU0(op_code),
            .sha256su1 => try self.executeSHA256SU1(op_code),
        }
    }

    // ============================================
    // AES Operations
    // ============================================

    fn executeAESE(self: *CryptoExecutor, op_code: OpCodeCrypto) !void {
        // AES single round encryption
        // Vd = ShiftRows(SubBytes(Vd)) XOR Vn
        _ = self;
        _ = op_code;
        // TODO: Implement AES encryption round
    }

    fn executeAESD(self: *CryptoExecutor, op_code: OpCodeCrypto) !void {
        // AES single round decryption
        _ = self;
        _ = op_code;
        // TODO: Implement AES decryption round
    }

    fn executeAESMC(self: *CryptoExecutor, op_code: OpCodeCrypto) !void {
        // AES mix columns
        _ = self;
        _ = op_code;
        // TODO: Implement AES mix columns
    }

    fn executeAESIMC(self: *CryptoExecutor, op_code: OpCodeCrypto) !void {
        // AES inverse mix columns
        _ = self;
        _ = op_code;
        // TODO: Implement AES inverse mix columns
    }

    // ============================================
    // SHA1 Operations
    // ============================================

    fn executeSHA1C(self: *CryptoExecutor, op_code: OpCodeCrypto) !void {
        // SHA1 hash update (choose)
        // Qd = SHA1_Choose(Qd, Qn, Qm)
        const qd = &self.registers[op_code.rd];
        const qn = self.registers[op_code.rn];
        const qm = self.registers[op_code.rm];

        var result = qd.asU32x4();
        const n_vals = qn.asU32x4();
        const m_vals = qm.asU32x4();

        // SHA1 Choose function: (b AND c) XOR (NOT b AND d)
        // For each 32-bit word in the 128-bit vector
        var i: usize = 0;
        while (i < 4) : (i += 1) {
            const e = result[0]; // Current hash value
            const w = m_vals[i]; // Message schedule
            const k = n_vals[i]; // Round constant

            // SHA1 choose: (e AND k) XOR (NOT e AND w)
            const choose = (e & k) ^ (~e & w);
            result[i] = result[i] +% choose;
        }

        qd.* = CryptoRegister.fromU32x4(result);
    }

    fn executeSHA1P(self: *CryptoExecutor, op_code: OpCodeCrypto) !void {
        // SHA1 hash update (parity)
        // Qd = SHA1_Parity(Qd, Qn, Qm)
        const qd = &self.registers[op_code.rd];
        const qn = self.registers[op_code.rn];
        const qm = self.registers[op_code.rm];

        var result = qd.asU32x4();
        const n_vals = qn.asU32x4();
        const m_vals = qm.asU32x4();

        // SHA1 Parity function: b XOR c XOR d
        var i: usize = 0;
        while (i < 4) : (i += 1) {
            const parity = n_vals[i] ^ m_vals[i] ^ result[i];
            result[i] = result[i] +% parity;
        }

        qd.* = CryptoRegister.fromU32x4(result);
    }

    fn executeSHA1M(self: *CryptoExecutor, op_code: OpCodeCrypto) !void {
        // SHA1 hash update (majority)
        // Qd = SHA1_Majority(Qd, Qn, Qm)
        const qd = &self.registers[op_code.rd];
        const qn = self.registers[op_code.rn];
        const qm = self.registers[op_code.rm];

        var result = qd.asU32x4();
        const n_vals = qn.asU32x4();
        const m_vals = qm.asU32x4();

        // SHA1 Majority function: (b AND c) XOR (b AND d) XOR (c AND d)
        var i: usize = 0;
        while (i < 4) : (i += 1) {
            const majority = (n_vals[i] & m_vals[i]) ^ (n_vals[i] & result[i]) ^ (m_vals[i] & result[i]);
            result[i] = result[i] +% majority;
        }

        qd.* = CryptoRegister.fromU32x4(result);
    }

    fn executeSHA1H(self: *CryptoExecutor, op_code: OpCodeCrypto) !void {
        // SHA1 fixed rotate
        // Sd = RotateLeft(Sn, 30)
        const qd = &self.registers[op_code.rd];
        const qn = self.registers[op_code.rn];

        const n_val = qn.asU32x4()[0]; // Use first 32-bit word
        const rotated = std.math.rotl(u32, n_val, 30);

        const result = [_]u32{rotated} ++ [_]u32{0} ** 3;
        qd.* = CryptoRegister.fromU32x4(result);
    }

    fn executeSHA1SU0(self: *CryptoExecutor, op_code: OpCodeCrypto) !void {
        // SHA1 schedule update 0
        // Qd = Qd XOR Qn XOR Qm
        const qd = &self.registers[op_code.rd];
        const qn = self.registers[op_code.rn];
        const qm = self.registers[op_code.rm];

        var result = qd.asU32x4();
        const n_vals = qn.asU32x4();
        const m_vals = qm.asU32x4();

        var i: usize = 0;
        while (i < 4) : (i += 1) {
            result[i] ^= n_vals[i] ^ m_vals[i];
        }

        qd.* = CryptoRegister.fromU32x4(result);
    }

    fn executeSHA1SU1(self: *CryptoExecutor, op_code: OpCodeCrypto) !void {
        // SHA1 schedule update 1
        // Each word: Wd = RotateLeft(Wd XOR Wn[i], 1)
        const qd = &self.registers[op_code.rd];
        const qn = self.registers[op_code.rn];

        var result = qd.asU32x4();
        const n_vals = qn.asU32x4();

        var i: usize = 0;
        while (i < 4) : (i += 1) {
            const xor_val = result[i] ^ n_vals[i];
            result[i] = std.math.rotl(u32, xor_val, 1);
        }

        qd.* = CryptoRegister.fromU32x4(result);
    }

    // ============================================
    // SHA256 Operations
    // ============================================

    fn executeSHA256H(self: *CryptoExecutor, op_code: OpCodeCrypto) !void {
        // SHA256 hash update part 1
        // Qd = SHA256_H(Qd, Qn, Qm)
        const qd = &self.registers[op_code.rd];
        const qn = self.registers[op_code.rn];
        const qm = self.registers[op_code.rm];

        var result = qd.asU32x4();
        const n_vals = qn.asU32x4();
        const m_vals = qm.asU32x4();

        // SHA256 uses Sigma and Ch functions
        var i: usize = 0;
        while (i < 4) : (i += 1) {
            const e = result[i];
            const f = n_vals[i];
            const g = m_vals[i];

            // Σ1(e) = ROTR(e, 6) XOR ROTR(e, 11) XOR ROTR(e, 25)
            const sigma1 = std.math.rotr(u32, e, 6) ^ std.math.rotr(u32, e, 11) ^ std.math.rotr(u32, e, 25);

            // Ch(e, f, g) = (e AND f) XOR (NOT e AND g)
            const ch = (e & f) ^ (~e & g);

            result[i] = result[i] +% sigma1 +% ch;
        }

        qd.* = CryptoRegister.fromU32x4(result);
    }

    fn executeSHA256H2(self: *CryptoExecutor, op_code: OpCodeCrypto) !void {
        // SHA256 hash update part 2
        // Qd = SHA256_H2(Qd, Qn, Qm)
        const qd = &self.registers[op_code.rd];
        const qn = self.registers[op_code.rn];
        const qm = self.registers[op_code.rm];

        var result = qd.asU32x4();
        const n_vals = qn.asU32x4();
        const m_vals = qm.asU32x4();

        // SHA256 uses Sigma0 and Maj functions
        var i: usize = 0;
        while (i < 4) : (i += 1) {
            const a = result[i];
            const b = n_vals[i];
            const c = m_vals[i];

            // Σ0(a) = ROTR(a, 2) XOR ROTR(a, 13) XOR ROTR(a, 22)
            const sigma0 = std.math.rotr(u32, a, 2) ^ std.math.rotr(u32, a, 13) ^ std.math.rotr(u32, a, 22);

            // Maj(a, b, c) = (a AND b) XOR (a AND c) XOR (b AND c)
            const maj = (a & b) ^ (a & c) ^ (b & c);

            result[i] = result[i] +% sigma0 +% maj;
        }

        qd.* = CryptoRegister.fromU32x4(result);
    }

    fn executeSHA256SU0(self: *CryptoExecutor, op_code: OpCodeCrypto) !void {
        // SHA256 schedule update 0
        // For each word: Wd = Wd + σ0(Wd)
        // σ0(x) = ROTR(x, 7) XOR ROTR(x, 18) XOR (x >> 3)
        const qd = &self.registers[op_code.rd];
        const qn = self.registers[op_code.rn];

        var result = qd.asU32x4();
        const n_vals = qn.asU32x4();

        var i: usize = 0;
        while (i < 4) : (i += 1) {
            const w = result[i];
            const sigma0 = std.math.rotr(u32, w, 7) ^ std.math.rotr(u32, w, 18) ^ (w >> 3);
            result[i] = n_vals[i] +% sigma0;
        }

        qd.* = CryptoRegister.fromU32x4(result);
    }

    fn executeSHA256SU1(self: *CryptoExecutor, op_code: OpCodeCrypto) !void {
        // SHA256 schedule update 1
        // For each word: Wd = Wd + σ1(Wm) + Wn
        // σ1(x) = ROTR(x, 17) XOR ROTR(x, 19) XOR (x >> 10)
        const qd = &self.registers[op_code.rd];
        const qn = self.registers[op_code.rn];
        const qm = self.registers[op_code.rm];

        var result = qd.asU32x4();
        const n_vals = qn.asU32x4();
        const m_vals = qm.asU32x4();

        var i: usize = 0;
        while (i < 4) : (i += 1) {
            const w = m_vals[i];
            const sigma1 = std.math.rotr(u32, w, 17) ^ std.math.rotr(u32, w, 19) ^ (w >> 10);
            result[i] = result[i] +% sigma1 +% n_vals[i];
        }

        qd.* = CryptoRegister.fromU32x4(result);
    }
};

// ============================================
// Tests
// ============================================

test "SHA1 operations" {
    var executor = CryptoExecutor.init();

    // Test SHA1H - rotate left by 30
    executor.registers[1] = CryptoRegister.fromU32x4(.{ 0x12345678, 0, 0, 0 });
    const op_sha1h = OpCodeCrypto.init(0, 0, .sha1h);
    var modified = op_sha1h;
    modified.rd = 0;
    modified.rn = 1;
    try executor.execute(modified);

    const result_h = executor.registers[0].asU32x4()[0];
    const expected_h = std.math.rotl(u32, 0x12345678, 30);
    try std.testing.expectEqual(expected_h, result_h);
}

test "SHA256 operations" {
    var executor = CryptoExecutor.init();

    // Test SHA256SU0
    executor.registers[0] = CryptoRegister.fromU32x4(.{ 0x11111111, 0x22222222, 0x33333333, 0x44444444 });
    executor.registers[1] = CryptoRegister.fromU32x4(.{ 0x55555555, 0x66666666, 0x77777777, 0x88888888 });

    const op_su0 = OpCodeCrypto.init(0, 0, .sha256su0);
    var modified = op_su0;
    modified.rd = 0;
    modified.rn = 1;
    try executor.execute(modified);

    // Verify result is modified (actual values depend on sigma0 function)
    const result = executor.registers[0].asU32x4();
    try std.testing.expect(result[0] != 0x11111111);
}

test "CryptoExecutor initialization" {
    const executor = CryptoExecutor.init();
    for (executor.registers) |reg| {
        const vals = reg.asU32x4();
        try std.testing.expectEqual(@as(u32, 0), vals[0]);
        try std.testing.expectEqual(@as(u32, 0), vals[1]);
        try std.testing.expectEqual(@as(u32, 0), vals[2]);
        try std.testing.expectEqual(@as(u32, 0), vals[3]);
    }
}
