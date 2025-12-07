// simd_executor.zig - SIMD/NEON instruction execution
// Implements ext, tbl, shuffle and other NEON operations

const std = @import("std");
const simd_decoder = @import("simd_decoder.zig");
const SimdOpCode = simd_decoder.SimdOpCode;
const SimdOperation = SimdOpCode.SimdOperation;

/// 128-bit vector register (16 bytes)
pub const VectorRegister = struct {
    bytes: [16]u8 align(16),

    pub fn init() VectorRegister {
        return .{ .bytes = [_]u8{0} ** 16 };
    }

    pub fn fromBytes(data: []const u8) VectorRegister {
        var result = init();
        const len = @min(data.len, 16);
        @memcpy(result.bytes[0..len], data[0..len]);
        return result;
    }

    /// Get as different element types
    pub fn asU8(self: *const VectorRegister) *const [16]u8 {
        return &self.bytes;
    }

    pub fn asU16(self: *const VectorRegister) *const [8]u16 {
        return @ptrCast(&self.bytes);
    }

    pub fn asU32(self: *const VectorRegister) *const [4]u32 {
        return @ptrCast(&self.bytes);
    }

    pub fn asU64(self: *const VectorRegister) *const [2]u64 {
        return @ptrCast(&self.bytes);
    }

    /// Mutable accessors
    pub fn asU8Mut(self: *VectorRegister) *[16]u8 {
        return &self.bytes;
    }

    pub fn asU16Mut(self: *VectorRegister) *[8]u16 {
        return @ptrCast(&self.bytes);
    }

    pub fn asU32Mut(self: *VectorRegister) *[4]u32 {
        return @ptrCast(&self.bytes);
    }

    pub fn asU64Mut(self: *VectorRegister) *[2]u64 {
        return @ptrCast(&self.bytes);
    }

    /// Get low 64 bits
    pub fn getLow64(self: *const VectorRegister) u64 {
        return self.asU64()[0];
    }

    /// Get high 64 bits
    pub fn getHigh64(self: *const VectorRegister) u64 {
        return self.asU64()[1];
    }

    /// Set low 64 bits
    pub fn setLow64(self: *VectorRegister, value: u64) void {
        self.asU64Mut()[0] = value;
    }

    /// Set high 64 bits
    pub fn setHigh64(self: *VectorRegister, value: u64) void {
        self.asU64Mut()[1] = value;
    }
};

/// Vector register file (V0-V31)
pub const VectorRegisterFile = struct {
    regs: [32]VectorRegister,

    pub fn init() VectorRegisterFile {
        return .{
            .regs = [_]VectorRegister{VectorRegister.init()} ** 32,
        };
    }

    pub fn get(self: *const VectorRegisterFile, index: u5) *const VectorRegister {
        return &self.regs[index];
    }

    pub fn getMut(self: *VectorRegisterFile, index: u5) *VectorRegister {
        return &self.regs[index];
    }

    /// Read register as 64-bit scalar (for D register operations)
    pub fn readD(self: *const VectorRegisterFile, index: u5) u64 {
        return self.regs[index].getLow64();
    }

    /// Write register as 64-bit scalar (for D register operations)
    pub fn writeD(self: *VectorRegisterFile, index: u5, value: u64) void {
        self.regs[index].setLow64(value);
        self.regs[index].setHigh64(0); // Clear upper bits
    }

    /// Read register as 128-bit vector (for Q register operations)
    pub fn readQ(self: *const VectorRegisterFile, index: u5) VectorRegister {
        return self.regs[index];
    }

    /// Write register as 128-bit vector (for Q register operations)
    pub fn writeQ(self: *VectorRegisterFile, index: u5, value: VectorRegister) void {
        self.regs[index] = value;
    }
};

/// SIMD instruction executor
pub const SimdExecutor = struct {
    vector_regs: *VectorRegisterFile,

    pub fn init(vector_regs: *VectorRegisterFile) SimdExecutor {
        return .{ .vector_regs = vector_regs };
    }

    /// Execute a SIMD instruction
    pub fn execute(self: *SimdExecutor, op_code: SimdOpCode) !void {
        switch (op_code.op) {
            // Table lookup operations
            .tbl => try self.executeTbl(op_code),
            .tbx => try self.executeTbx(op_code),

            // Permute/shuffle operations
            .ext => try self.executeExt(op_code),
            .zip1 => try self.executeZip1(op_code),
            .zip2 => try self.executeZip2(op_code),
            .uzp1 => try self.executeUzp1(op_code),
            .uzp2 => try self.executeUzp2(op_code),
            .trn1 => try self.executeTrn1(op_code),
            .trn2 => try self.executeTrn2(op_code),
            .rev16 => try self.executeRev16(op_code),
            .rev32 => try self.executeRev32(op_code),
            .rev64 => try self.executeRev64(op_code),

            // Arithmetic operations
            .add => try self.executeAdd(op_code),
            .sub => try self.executeSub(op_code),
            .mul => try self.executeMul(op_code),

            // Logical operations
            .and_ => try self.executeAnd(op_code),
            .orr => try self.executeOrr(op_code),
            .eor => try self.executeEor(op_code),

            // Data movement
            .mov => try self.executeMov(op_code),
            .dup => try self.executeDup(op_code),

            else => {
                std.log.warn("Unimplemented SIMD operation: {}", .{op_code.op});
                return error.UnimplementedOperation;
            },
        }
    }

    // ===== TABLE LOOKUP OPERATIONS =====

    /// TBL - Table vector Lookup
    /// Performs table lookup using indices from Vm to select bytes from table in Vn
    fn executeTbl(self: *SimdExecutor, op_code: SimdOpCode) !void {
        const index_reg = self.vector_regs.get(op_code.rm);
        var result = VectorRegister.init();

        // Build table from 1-4 consecutive registers starting at Vn
        const table_len = @as(usize, op_code.len) + 1; // len=0 means 1 reg, len=3 means 4 regs
        const table_bytes = table_len * 16;

        const vec_size: usize = if (op_code.q) 16 else 8;

        // Perform table lookup
        for (0..vec_size) |i| {
            const index = index_reg.asU8()[i];

            if (index < table_bytes) {
                // Calculate which register and byte offset
                const reg_idx = index / 16;
                const byte_offset = index % 16;
                const table_reg_num = (op_code.rn + @as(u5, @intCast(reg_idx))) & 0x1F;
                const table_reg = self.vector_regs.get(table_reg_num);
                result.asU8Mut()[i] = table_reg.asU8()[byte_offset];
            } else {
                // Out of range - set to 0
                result.asU8Mut()[i] = 0;
            }
        }

        // Write result
        if (op_code.q) {
            self.vector_regs.writeQ(op_code.rd, result);
        } else {
            self.vector_regs.writeD(op_code.rd, result.getLow64());
        }
    }

    /// TBX - Table vector lookup eXtension
    /// Like TBL but preserves destination bytes when index is out of range
    fn executeTbx(self: *SimdExecutor, op_code: SimdOpCode) !void {
        const index_reg = self.vector_regs.get(op_code.rm);
        const dest_reg = self.vector_regs.get(op_code.rd);
        var result = dest_reg.*; // Start with current destination value

        const table_len = @as(usize, op_code.len) + 1;
        const table_bytes = table_len * 16;
        const vec_size: usize = if (op_code.q) 16 else 8;

        for (0..vec_size) |i| {
            const index = index_reg.asU8()[i];

            if (index < table_bytes) {
                const reg_idx = index / 16;
                const byte_offset = index % 16;
                const table_reg_num = (op_code.rn + @as(u5, @intCast(reg_idx))) & 0x1F;
                const table_reg = self.vector_regs.get(table_reg_num);
                result.asU8Mut()[i] = table_reg.asU8()[byte_offset];
            }
            // else: preserve existing destination value (already in result)
        }

        if (op_code.q) {
            self.vector_regs.writeQ(op_code.rd, result);
        } else {
            self.vector_regs.writeD(op_code.rd, result.getLow64());
        }
    }

    // ===== PERMUTE/SHUFFLE OPERATIONS =====

    /// EXT - Extract vector from pair of vectors
    /// Concatenates Vn and Vm, then extracts vector starting at byte position imm4
    fn executeExt(self: *SimdExecutor, op_code: SimdOpCode) !void {
        const rn = self.vector_regs.get(op_code.rn);
        const rm = self.vector_regs.get(op_code.rm);
        var result = VectorRegister.init();

        const vec_size: usize = if (op_code.q) 16 else 8;
        const extract_pos = op_code.imm4;

        // Validate extract position
        if (extract_pos >= vec_size) {
            return error.InvalidExtractPosition;
        }

        // Build concatenated vector: [Vn | Vm]
        var concat: [32]u8 = undefined;
        @memcpy(concat[0..16], rn.asU8());
        @memcpy(concat[16..32], rm.asU8());

        // Extract from position
        @memcpy(result.asU8Mut()[0..vec_size], concat[extract_pos..][0..vec_size]);

        if (op_code.q) {
            self.vector_regs.writeQ(op_code.rd, result);
        } else {
            self.vector_regs.writeD(op_code.rd, result.getLow64());
        }
    }

    /// ZIP1 - Zip vectors (interleave lower halves)
    fn executeZip1(self: *SimdExecutor, op_code: SimdOpCode) !void {
        const rn = self.vector_regs.get(op_code.rn);
        const rm = self.vector_regs.get(op_code.rm);
        var result = VectorRegister.init();

        const elem_size = op_code.getElementByteSize();
        const vec_size: usize = if (op_code.q) 16 else 8;
        const half_size = vec_size / 2;

        // Interleave elements from lower halves
        var dest_pos: usize = 0;
        var src_pos: usize = 0;
        while (src_pos < half_size) : (src_pos += elem_size) {
            // Copy element from Vn
            @memcpy(result.asU8Mut()[dest_pos..][0..elem_size], rn.asU8()[src_pos..][0..elem_size]);
            dest_pos += elem_size;

            // Copy element from Vm
            @memcpy(result.asU8Mut()[dest_pos..][0..elem_size], rm.asU8()[src_pos..][0..elem_size]);
            dest_pos += elem_size;
        }

        if (op_code.q) {
            self.vector_regs.writeQ(op_code.rd, result);
        } else {
            self.vector_regs.writeD(op_code.rd, result.getLow64());
        }
    }

    /// ZIP2 - Zip vectors (interleave upper halves)
    fn executeZip2(self: *SimdExecutor, op_code: SimdOpCode) !void {
        const rn = self.vector_regs.get(op_code.rn);
        const rm = self.vector_regs.get(op_code.rm);
        var result = VectorRegister.init();

        const elem_size = op_code.getElementByteSize();
        const vec_size: usize = if (op_code.q) 16 else 8;
        const half_size = vec_size / 2;

        // Interleave elements from upper halves
        var dest_pos: usize = 0;
        var src_pos: usize = half_size;
        while (src_pos < vec_size) : (src_pos += elem_size) {
            @memcpy(result.asU8Mut()[dest_pos..][0..elem_size], rn.asU8()[src_pos..][0..elem_size]);
            dest_pos += elem_size;

            @memcpy(result.asU8Mut()[dest_pos..][0..elem_size], rm.asU8()[src_pos..][0..elem_size]);
            dest_pos += elem_size;
        }

        if (op_code.q) {
            self.vector_regs.writeQ(op_code.rd, result);
        } else {
            self.vector_regs.writeD(op_code.rd, result.getLow64());
        }
    }

    /// UZP1 - Unzip vectors (de-interleave, extract even-indexed elements)
    fn executeUzp1(self: *SimdExecutor, op_code: SimdOpCode) !void {
        const rn = self.vector_regs.get(op_code.rn);
        const rm = self.vector_regs.get(op_code.rm);
        var result = VectorRegister.init();

        const elem_size = op_code.getElementByteSize();
        const vec_size: usize = if (op_code.q) 16 else 8;

        // Extract even-indexed elements from both vectors
        var dest_pos: usize = 0;
        var src_pos: usize = 0;

        // Even elements from Vn
        while (src_pos < vec_size) : (src_pos += elem_size * 2) {
            @memcpy(result.asU8Mut()[dest_pos..][0..elem_size], rn.asU8()[src_pos..][0..elem_size]);
            dest_pos += elem_size;
        }

        // Even elements from Vm
        src_pos = 0;
        while (src_pos < vec_size and dest_pos < vec_size) : (src_pos += elem_size * 2) {
            @memcpy(result.asU8Mut()[dest_pos..][0..elem_size], rm.asU8()[src_pos..][0..elem_size]);
            dest_pos += elem_size;
        }

        if (op_code.q) {
            self.vector_regs.writeQ(op_code.rd, result);
        } else {
            self.vector_regs.writeD(op_code.rd, result.getLow64());
        }
    }

    /// UZP2 - Unzip vectors (de-interleave, extract odd-indexed elements)
    fn executeUzp2(self: *SimdExecutor, op_code: SimdOpCode) !void {
        const rn = self.vector_regs.get(op_code.rn);
        const rm = self.vector_regs.get(op_code.rm);
        var result = VectorRegister.init();

        const elem_size = op_code.getElementByteSize();
        const vec_size: usize = if (op_code.q) 16 else 8;

        var dest_pos: usize = 0;
        var src_pos: usize = elem_size; // Start at odd index

        // Odd elements from Vn
        while (src_pos < vec_size) : (src_pos += elem_size * 2) {
            @memcpy(result.asU8Mut()[dest_pos..][0..elem_size], rn.asU8()[src_pos..][0..elem_size]);
            dest_pos += elem_size;
        }

        // Odd elements from Vm
        src_pos = elem_size;
        while (src_pos < vec_size and dest_pos < vec_size) : (src_pos += elem_size * 2) {
            @memcpy(result.asU8Mut()[dest_pos..][0..elem_size], rm.asU8()[src_pos..][0..elem_size]);
            dest_pos += elem_size;
        }

        if (op_code.q) {
            self.vector_regs.writeQ(op_code.rd, result);
        } else {
            self.vector_regs.writeD(op_code.rd, result.getLow64());
        }
    }

    /// TRN1 - Transpose vectors (interleave even elements)
    fn executeTrn1(self: *SimdExecutor, op_code: SimdOpCode) !void {
        const rn = self.vector_regs.get(op_code.rn);
        const rm = self.vector_regs.get(op_code.rm);
        var result = VectorRegister.init();

        const elem_size = op_code.getElementByteSize();
        const vec_size: usize = if (op_code.q) 16 else 8;

        var dest_pos: usize = 0;
        var src_pos: usize = 0;

        while (src_pos < vec_size) : (src_pos += elem_size * 2) {
            // Even element from Vn
            @memcpy(result.asU8Mut()[dest_pos..][0..elem_size], rn.asU8()[src_pos..][0..elem_size]);
            dest_pos += elem_size;

            // Even element from Vm
            @memcpy(result.asU8Mut()[dest_pos..][0..elem_size], rm.asU8()[src_pos..][0..elem_size]);
            dest_pos += elem_size;
        }

        if (op_code.q) {
            self.vector_regs.writeQ(op_code.rd, result);
        } else {
            self.vector_regs.writeD(op_code.rd, result.getLow64());
        }
    }

    /// TRN2 - Transpose vectors (interleave odd elements)
    fn executeTrn2(self: *SimdExecutor, op_code: SimdOpCode) !void {
        const rn = self.vector_regs.get(op_code.rn);
        const rm = self.vector_regs.get(op_code.rm);
        var result = VectorRegister.init();

        const elem_size = op_code.getElementByteSize();
        const vec_size: usize = if (op_code.q) 16 else 8;

        var dest_pos: usize = 0;
        var src_pos: usize = elem_size; // Start at odd elements

        while (src_pos < vec_size) : (src_pos += elem_size * 2) {
            // Odd element from Vn
            @memcpy(result.asU8Mut()[dest_pos..][0..elem_size], rn.asU8()[src_pos..][0..elem_size]);
            dest_pos += elem_size;

            // Odd element from Vm
            @memcpy(result.asU8Mut()[dest_pos..][0..elem_size], rm.asU8()[src_pos..][0..elem_size]);
            dest_pos += elem_size;
        }

        if (op_code.q) {
            self.vector_regs.writeQ(op_code.rd, result);
        } else {
            self.vector_regs.writeD(op_code.rd, result.getLow64());
        }
    }

    /// REV16 - Reverse elements in 16-bit halfwords
    fn executeRev16(self: *SimdExecutor, op_code: SimdOpCode) !void {
        const rn = self.vector_regs.get(op_code.rn);
        var result = VectorRegister.init();

        const vec_size: usize = if (op_code.q) 16 else 8;

        // Reverse bytes within each 16-bit halfword
        var i: usize = 0;
        while (i < vec_size) : (i += 2) {
            result.asU8Mut()[i] = rn.asU8()[i + 1];
            result.asU8Mut()[i + 1] = rn.asU8()[i];
        }

        if (op_code.q) {
            self.vector_regs.writeQ(op_code.rd, result);
        } else {
            self.vector_regs.writeD(op_code.rd, result.getLow64());
        }
    }

    /// REV32 - Reverse elements in 32-bit words
    fn executeRev32(self: *SimdExecutor, op_code: SimdOpCode) !void {
        const rn = self.vector_regs.get(op_code.rn);
        var result = VectorRegister.init();

        const elem_size = op_code.getElementByteSize();
        const vec_size: usize = if (op_code.q) 16 else 8;

        // Reverse elements within each 32-bit word
        var i: usize = 0;
        while (i < vec_size) : (i += 4) {
            for (0..4) |j| {
                const src_idx = i + j * elem_size;
                const dst_idx = i + (3 - j) * elem_size;
                if (src_idx < vec_size and dst_idx < vec_size) {
                    result.asU8Mut()[dst_idx] = rn.asU8()[src_idx];
                }
            }
        }

        if (op_code.q) {
            self.vector_regs.writeQ(op_code.rd, result);
        } else {
            self.vector_regs.writeD(op_code.rd, result.getLow64());
        }
    }

    /// REV64 - Reverse elements in 64-bit words
    fn executeRev64(self: *SimdExecutor, op_code: SimdOpCode) !void {
        const rn = self.vector_regs.get(op_code.rn);
        var result = VectorRegister.init();

        const elem_size = op_code.getElementByteSize();
        const vec_size: usize = if (op_code.q) 16 else 8;

        // Reverse elements within each 64-bit doubleword
        for (0..2) |dword| {
            const base = dword * 8;
            if (base >= vec_size) break;

            const elems_per_dword = 8 / elem_size;
            for (0..elems_per_dword) |i| {
                const src_idx = base + i * elem_size;
                const dst_idx = base + (elems_per_dword - 1 - i) * elem_size;
                if (src_idx < vec_size and dst_idx < vec_size) {
                    @memcpy(result.asU8Mut()[dst_idx..][0..elem_size], rn.asU8()[src_idx..][0..elem_size]);
                }
            }
        }

        if (op_code.q) {
            self.vector_regs.writeQ(op_code.rd, result);
        } else {
            self.vector_regs.writeD(op_code.rd, result.getLow64());
        }
    }

    // ===== BASIC OPERATIONS =====

    fn executeAdd(self: *SimdExecutor, op_code: SimdOpCode) !void {
        const rn = self.vector_regs.get(op_code.rn);
        const rm = self.vector_regs.get(op_code.rm);
        var result = VectorRegister.init();

        switch (op_code.size) {
            0b00 => { // 8-bit
                for (0..16) |i| result.asU8Mut()[i] = rn.asU8()[i] +% rm.asU8()[i];
            },
            0b01 => { // 16-bit
                for (0..8) |i| result.asU16Mut()[i] = rn.asU16()[i] +% rm.asU16()[i];
            },
            0b10 => { // 32-bit
                for (0..4) |i| result.asU32Mut()[i] = rn.asU32()[i] +% rm.asU32()[i];
            },
            0b11 => { // 64-bit
                for (0..2) |i| result.asU64Mut()[i] = rn.asU64()[i] +% rm.asU64()[i];
            },
        }

        if (op_code.q) {
            self.vector_regs.writeQ(op_code.rd, result);
        } else {
            self.vector_regs.writeD(op_code.rd, result.getLow64());
        }
    }

    fn executeSub(self: *SimdExecutor, op_code: SimdOpCode) !void {
        const rn = self.vector_regs.get(op_code.rn);
        const rm = self.vector_regs.get(op_code.rm);
        var result = VectorRegister.init();

        switch (op_code.size) {
            0b00 => {
                for (0..16) |i| result.asU8Mut()[i] = rn.asU8()[i] -% rm.asU8()[i];
            },
            0b01 => {
                for (0..8) |i| result.asU16Mut()[i] = rn.asU16()[i] -% rm.asU16()[i];
            },
            0b10 => {
                for (0..4) |i| result.asU32Mut()[i] = rn.asU32()[i] -% rm.asU32()[i];
            },
            0b11 => {
                for (0..2) |i| result.asU64Mut()[i] = rn.asU64()[i] -% rm.asU64()[i];
            },
        }

        if (op_code.q) {
            self.vector_regs.writeQ(op_code.rd, result);
        } else {
            self.vector_regs.writeD(op_code.rd, result.getLow64());
        }
    }

    fn executeMul(self: *SimdExecutor, op_code: SimdOpCode) !void {
        const rn = self.vector_regs.get(op_code.rn);
        const rm = self.vector_regs.get(op_code.rm);
        var result = VectorRegister.init();

        switch (op_code.size) {
            0b00 => {
                for (0..16) |i| result.asU8Mut()[i] = rn.asU8()[i] *% rm.asU8()[i];
            },
            0b01 => {
                for (0..8) |i| result.asU16Mut()[i] = rn.asU16()[i] *% rm.asU16()[i];
            },
            0b10 => {
                for (0..4) |i| result.asU32Mut()[i] = rn.asU32()[i] *% rm.asU32()[i];
            },
            0b11 => return error.InvalidOperation, // 64-bit mul not supported in vector form
        }

        if (op_code.q) {
            self.vector_regs.writeQ(op_code.rd, result);
        } else {
            self.vector_regs.writeD(op_code.rd, result.getLow64());
        }
    }

    fn executeAnd(self: *SimdExecutor, op_code: SimdOpCode) !void {
        const rn = self.vector_regs.get(op_code.rn);
        const rm = self.vector_regs.get(op_code.rm);
        var result = VectorRegister.init();

        for (0..2) |i| {
            result.asU64Mut()[i] = rn.asU64()[i] & rm.asU64()[i];
        }

        if (op_code.q) {
            self.vector_regs.writeQ(op_code.rd, result);
        } else {
            self.vector_regs.writeD(op_code.rd, result.getLow64());
        }
    }

    fn executeOrr(self: *SimdExecutor, op_code: SimdOpCode) !void {
        const rn = self.vector_regs.get(op_code.rn);
        const rm = self.vector_regs.get(op_code.rm);
        var result = VectorRegister.init();

        for (0..2) |i| {
            result.asU64Mut()[i] = rn.asU64()[i] | rm.asU64()[i];
        }

        if (op_code.q) {
            self.vector_regs.writeQ(op_code.rd, result);
        } else {
            self.vector_regs.writeD(op_code.rd, result.getLow64());
        }
    }

    fn executeEor(self: *SimdExecutor, op_code: SimdOpCode) !void {
        const rn = self.vector_regs.get(op_code.rn);
        const rm = self.vector_regs.get(op_code.rm);
        var result = VectorRegister.init();

        for (0..2) |i| {
            result.asU64Mut()[i] = rn.asU64()[i] ^ rm.asU64()[i];
        }

        if (op_code.q) {
            self.vector_regs.writeQ(op_code.rd, result);
        } else {
            self.vector_regs.writeD(op_code.rd, result.getLow64());
        }
    }

    fn executeMov(self: *SimdExecutor, op_code: SimdOpCode) !void {
        const rn = self.vector_regs.get(op_code.rn);

        if (op_code.q) {
            self.vector_regs.writeQ(op_code.rd, rn.*);
        } else {
            self.vector_regs.writeD(op_code.rd, rn.getLow64());
        }
    }

    fn executeDup(self: *SimdExecutor, op_code: SimdOpCode) !void {
        const rn = self.vector_regs.get(op_code.rn);
        var result = VectorRegister.init();

        // Duplicate element 0 to all elements
        switch (op_code.size) {
            0b00 => { // Duplicate byte
                const val = rn.asU8()[0];
                for (0..16) |i| result.asU8Mut()[i] = val;
            },
            0b01 => { // Duplicate halfword
                const val = rn.asU16()[0];
                for (0..8) |i| result.asU16Mut()[i] = val;
            },
            0b10 => { // Duplicate word
                const val = rn.asU32()[0];
                for (0..4) |i| result.asU32Mut()[i] = val;
            },
            0b11 => { // Duplicate doubleword
                const val = rn.asU64()[0];
                for (0..2) |i| result.asU64Mut()[i] = val;
            },
        }

        if (op_code.q) {
            self.vector_regs.writeQ(op_code.rd, result);
        } else {
            self.vector_regs.writeD(op_code.rd, result.getLow64());
        }
    }
};

// Tests
test "SIMD executor - EXT operation" {
    var vregs = VectorRegisterFile.init();
    var executor = SimdExecutor.init(&vregs);

    // Setup test vectors
    const v1 = VectorRegister.fromBytes(&[_]u8{ 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15 });
    const v2 = VectorRegister.fromBytes(&[_]u8{ 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31 });

    vregs.writeQ(1, v1);
    vregs.writeQ(2, v2);

    // EXT V0.16B, V1.16B, V2.16B, #4
    var op = SimdOpCode.init(0x1000, 0x6E022038); // Example encoding
    op.op = .ext;
    op.category = .permute;
    op.rd = 0;
    op.rn = 1;
    op.rm = 2;
    op.q = true;
    op.imm4 = 4;

    try executor.execute(op);

    // Verify result: should be bytes 4-19 from concatenated vector
    const result = vregs.get(0);
    try std.testing.expectEqual(@as(u8, 4), result.asU8()[0]);
    try std.testing.expectEqual(@as(u8, 5), result.asU8()[1]);
    try std.testing.expectEqual(@as(u8, 19), result.asU8()[15]);
}

test "SIMD executor - TBL operation" {
    var vregs = VectorRegisterFile.init();
    var executor = SimdExecutor.init(&vregs);

    // Setup table
    const table = VectorRegister.fromBytes(&[_]u8{ 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25 });
    vregs.writeQ(1, table);

    // Setup indices
    const indices = VectorRegister.fromBytes(&[_]u8{ 0, 2, 4, 6, 8, 10, 12, 14, 1, 3, 5, 7, 9, 11, 13, 15 });
    vregs.writeQ(2, indices);

    var op = SimdOpCode.init(0x1000, 0x4E020020);
    op.op = .tbl;
    op.category = .table_lookup;
    op.rd = 0;
    op.rn = 1;
    op.rm = 2;
    op.q = true;
    op.len = 0; // 1 register

    try executor.execute(op);

    // Verify results
    const result = vregs.get(0);
    try std.testing.expectEqual(@as(u8, 10), result.asU8()[0]); // table[0]
    try std.testing.expectEqual(@as(u8, 12), result.asU8()[1]); // table[2]
}

test "SIMD executor - ZIP1 operation" {
    var vregs = VectorRegisterFile.init();
    var executor = SimdExecutor.init(&vregs);

    const v1 = VectorRegister.fromBytes(&[_]u8{ 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15 });
    const v2 = VectorRegister.fromBytes(&[_]u8{ 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31 });

    vregs.writeQ(1, v1);
    vregs.writeQ(2, v2);

    var op = SimdOpCode.init(0x1000, 0x4E423820);
    op.op = .zip1;
    op.category = .permute;
    op.rd = 0;
    op.rn = 1;
    op.rm = 2;
    op.q = true;
    op.size = 0; // 8-bit elements

    try executor.execute(op);

    // Verify interleaved result
    const result = vregs.get(0);
    try std.testing.expectEqual(@as(u8, 0), result.asU8()[0]);
    try std.testing.expectEqual(@as(u8, 16), result.asU8()[1]);
    try std.testing.expectEqual(@as(u8, 1), result.asU8()[2]);
    try std.testing.expectEqual(@as(u8, 17), result.asU8()[3]);
}
