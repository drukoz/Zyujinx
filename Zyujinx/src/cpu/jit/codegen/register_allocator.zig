// register_allocator.zig - Linear scan register allocation

const std = @import("std");
const IR = @import("../ir.zig");
const x86 = @import("x86_assembler.zig");

/// Register type classification
pub const RegisterClass = enum {
    general_purpose, // Integer/general purpose registers
    xmm, // SSE/XMM registers for FP and SIMD
};

/// Register allocation result
pub const Allocation = struct {
    register: ?x86.Register,
    xmm_register: ?x86.XmmRegister,
    spill_slot: ?i32, // Stack offset if spilled
    reg_class: RegisterClass,
};

/// Live interval for a virtual register
const LiveInterval = struct {
    vreg: u32,
    start: u32,
    end: u32,
    allocation: Allocation,
    use_positions: std.ArrayList(u32),
    reg_class: RegisterClass, // Which register class this interval requires

    pub fn init(allocator: std.mem.Allocator, vreg: u32, start: u32, reg_class: RegisterClass) LiveInterval {
        return .{
            .vreg = vreg,
            .start = start,
            .end = start,
            .allocation = .{
                .register = null,
                .xmm_register = null,
                .spill_slot = null,
                .reg_class = reg_class,
            },
            .use_positions = std.ArrayList(u32).init(allocator),
            .reg_class = reg_class,
        };
    }

    pub fn deinit(self: *LiveInterval) void {
        self.use_positions.deinit();
    }

    pub fn addUse(self: *LiveInterval, position: u32) !void {
        try self.use_positions.append(position);
        if (position > self.end) {
            self.end = position;
        }
    }

    pub fn overlaps(self: LiveInterval, other: LiveInterval) bool {
        return !(self.end < other.start or other.end < self.start);
    }
};

/// Physical register state
const PhysicalRegister = struct {
    reg: ?x86.Register,
    xmm_reg: ?x86.XmmRegister,
    reg_class: RegisterClass,
    allocated_to: ?u32, // Virtual register it's assigned to
    free_at: u32, // Position when it becomes free

    pub fn initGPR(reg: x86.Register) PhysicalRegister {
        return .{
            .reg = reg,
            .xmm_reg = null,
            .reg_class = .general_purpose,
            .allocated_to = null,
            .free_at = 0,
        };
    }

    pub fn initXMM(xmm: x86.XmmRegister) PhysicalRegister {
        return .{
            .reg = null,
            .xmm_reg = xmm,
            .reg_class = .xmm,
            .allocated_to = null,
            .free_at = 0,
        };
    }

    pub fn isFree(self: PhysicalRegister, position: u32) bool {
        return self.allocated_to == null or self.free_at <= position;
    }
};

/// Register allocator using linear scan algorithm
pub const RegisterAllocator = struct {
    allocator: std.mem.Allocator,
    intervals: std.ArrayList(LiveInterval),
    active: std.ArrayList(*LiveInterval),
    physical_regs: std.ArrayList(PhysicalRegister),
    vreg_to_interval: std.AutoHashMap(u32, usize),
    stack_slots: std.ArrayList(u32), // Available spill slots
    next_spill_slot: i32,

    // Callee-saved registers (System V AMD64 ABI)
    const callee_saved = [_]x86.Register{
        .rbx, .r12, .r13, .r14, .r15,
    };

    // Caller-saved registers (can be freely used)
    const caller_saved = [_]x86.Register{
        .rax, .rcx, .rdx, .rsi, .rdi, .r8, .r9, .r10, .r11,
    };

    // XMM registers for floating point and SIMD
    const xmm_regs = [_]x86.XmmRegister{
        .xmm0, .xmm1, .xmm2,  .xmm3,  .xmm4,  .xmm5,  .xmm6,  .xmm7,
        .xmm8, .xmm9, .xmm10, .xmm11, .xmm12, .xmm13, .xmm14, .xmm15,
    };

    pub fn init(allocator: std.mem.Allocator) RegisterAllocator {
        return .{
            .allocator = allocator,
            .intervals = std.ArrayList(LiveInterval).init(allocator),
            .active = std.ArrayList(*LiveInterval).init(allocator),
            .physical_regs = std.ArrayList(PhysicalRegister).init(allocator),
            .vreg_to_interval = std.AutoHashMap(u32, usize).init(allocator),
            .stack_slots = std.ArrayList(u32).init(allocator),
            .next_spill_slot = -8, // Stack grows down, start at -8
        };
    }

    pub fn deinit(self: *RegisterAllocator) void {
        for (self.intervals.items) |*interval| {
            interval.deinit();
        }
        self.intervals.deinit();
        self.active.deinit();
        self.physical_regs.deinit();
        self.vreg_to_interval.deinit();
        self.stack_slots.deinit();
    }

    /// Initialize available physical registers
    pub fn initPhysicalRegisters(self: *RegisterAllocator) !void {
        // Add caller-saved registers first (preferred for allocation)
        for (caller_saved) |reg| {
            try self.physical_regs.append(PhysicalRegister.initGPR(reg));
        }
        // Add callee-saved registers (will need prologue/epilogue saves)
        for (callee_saved) |reg| {
            try self.physical_regs.append(PhysicalRegister.initGPR(reg));
        }
        // Add XMM registers for FP/SIMD operations
        for (xmm_regs) |xmm| {
            try self.physical_regs.append(PhysicalRegister.initXMM(xmm));
        }
    }

    /// Build live intervals from control flow graph
    pub fn buildIntervals(self: *RegisterAllocator, cfg: *const IR.ControlFlowGraph) !void {
        // Process blocks in order to build live intervals
        // Position is a global counter that increases through the program
        var position: u32 = 0;

        for (cfg.blocks.items) |block| {
            for (block.operations.items) |op| {
                // Determine register class based on operation type
                const reg_class = getRegisterClassForOp(op.instruction);

                // Process source operands (uses)
                if (op.source1.isRegister()) {
                    try self.addUse(op.source1.getRegister(), position, reg_class);
                }
                if (op.source2.isRegister()) {
                    try self.addUse(op.source2.getRegister(), position, reg_class);
                }
                if (op.source3.isRegister()) {
                    try self.addUse(op.source3.getRegister(), position, reg_class);
                }

                // Process destination operand (definition)
                // Only if the instruction produces a result
                if (op.instruction.hasDestination() and op.destination.isRegister()) {
                    try self.addDef(op.destination.getRegister(), position, reg_class);
                }

                position += 1;
            }
        }
    }

    /// Determine register class for an instruction
    fn getRegisterClassForOp(inst: IR.Instruction) RegisterClass {
        return switch (inst) {
            // FP and vector operations use XMM registers
            .convert_to_fp,
            .convert_to_fp_ui,
            .convert_fp_to_i32,
            .convert_fp_to_i64,
            .convert_fp_to_ui32,
            .convert_fp_to_ui64,
            .convert_fp32_to_fp64,
            .convert_fp64_to_fp32,
            .fp_add,
            .fp_subtract,
            .fp_multiply,
            .fp_divide,
            .fp_sqrt,
            .fp_min,
            .fp_max,
            .fp_abs,
            .fp_negate,
            .fp_compare,
            .fp_add_scalar,
            .fp_sub_scalar,
            .fp_mul_scalar,
            .fp_div_scalar,
            .vector_create_scalar,
            .vector_extract,
            .vector_extract_8,
            .vector_extract_16,
            .vector_insert,
            .vector_insert_8,
            .vector_insert_16,
            .vector_one,
            .vector_zero,
            .vector_zero_upper_64,
            .vector_zero_upper_96,
            => .xmm,
            // Everything else uses general purpose registers
            else => .general_purpose,
        };
    }

    /// Add a use of a virtual register
    fn addUse(self: *RegisterAllocator, vreg: u32, position: u32, reg_class: RegisterClass) !void {
        if (self.vreg_to_interval.get(vreg)) |idx| {
            try self.intervals.items[idx].addUse(position);
        } else {
            // New interval
            var interval = LiveInterval.init(self.allocator, vreg, position, reg_class);
            try interval.addUse(position);
            const idx = self.intervals.items.len;
            try self.intervals.append(interval);
            try self.vreg_to_interval.put(vreg, idx);
        }
    }

    /// Add a definition of a virtual register
    fn addDef(self: *RegisterAllocator, vreg: u32, position: u32, reg_class: RegisterClass) !void {
        if (self.vreg_to_interval.get(vreg)) |idx| {
            if (position > self.intervals.items[idx].end) {
                self.intervals.items[idx].end = position;
            }
        } else {
            // New interval starting at definition
            var interval = LiveInterval.init(self.allocator, vreg, position, reg_class);
            interval.end = position;
            const idx = self.intervals.items.len;
            try self.intervals.append(interval);
            try self.vreg_to_interval.put(vreg, idx);
        }
    }

    /// Linear scan allocation algorithm
    pub fn allocate(self: *RegisterAllocator) !void {
        // Sort intervals by start position
        std.mem.sort(LiveInterval, self.intervals.items, {}, struct {
            fn lessThan(_: void, a: LiveInterval, b: LiveInterval) bool {
                return a.start < b.start;
            }
        }.lessThan);

        for (self.intervals.items) |*interval| {
            try self.expireOldIntervals(interval.start);

            if (try self.tryAllocateRegister(interval)) {
                // Successfully allocated to a register
                try self.active.append(interval);
            } else {
                // Need to spill
                try self.spillAtInterval(interval);
            }
        }
    }

    /// Remove expired intervals from active list
    fn expireOldIntervals(self: *RegisterAllocator, position: u32) !void {
        var i: usize = 0;
        while (i < self.active.items.len) {
            const interval = self.active.items[i];
            if (interval.end < position) {
                // Free the register (GPR or XMM)
                if (interval.allocation.register) |reg| {
                    for (self.physical_regs.items) |*preg| {
                        if (preg.reg_class == .general_purpose and
                            preg.reg != null and preg.reg.? == reg and
                            preg.allocated_to == interval.vreg)
                        {
                            preg.allocated_to = null;
                            preg.free_at = position;
                            break;
                        }
                    }
                } else if (interval.allocation.xmm_register) |xmm| {
                    for (self.physical_regs.items) |*preg| {
                        if (preg.reg_class == .xmm and
                            preg.xmm_reg != null and preg.xmm_reg.? == xmm and
                            preg.allocated_to == interval.vreg)
                        {
                            preg.allocated_to = null;
                            preg.free_at = position;
                            break;
                        }
                    }
                }
                _ = self.active.orderedRemove(i);
            } else {
                i += 1;
            }
        }
    }

    /// Try to allocate a physical register
    fn tryAllocateRegister(self: *RegisterAllocator, interval: *LiveInterval) !bool {
        // Find a free register of the appropriate class
        for (self.physical_regs.items) |*preg| {
            if (preg.reg_class == interval.reg_class and preg.isFree(interval.start)) {
                preg.allocated_to = interval.vreg;
                preg.free_at = interval.end;

                if (interval.reg_class == .general_purpose) {
                    interval.allocation.register = preg.reg;
                } else {
                    interval.allocation.xmm_register = preg.xmm_reg;
                }
                interval.allocation.reg_class = interval.reg_class;
                return true;
            }
        }
        return false;
    }

    /// Spill a virtual register to stack
    fn spillAtInterval(self: *RegisterAllocator, interval: *LiveInterval) !void {
        // Find interval in active with latest end point
        var spill_candidate: ?*LiveInterval = null;
        var latest_end: u32 = interval.end;

        for (self.active.items) |active_interval| {
            if (active_interval.end > latest_end) {
                latest_end = active_interval.end;
                spill_candidate = active_interval;
            }
        }

        if (spill_candidate) |candidate| {
            // Spill the candidate and take its register
            interval.allocation.register = candidate.allocation.register;
            candidate.allocation.register = null;
            candidate.allocation.spill_slot = self.allocateSpillSlot();

            // Update active list
            var i: usize = 0;
            while (i < self.active.items.len) {
                if (self.active.items[i] == candidate) {
                    _ = self.active.orderedRemove(i);
                    break;
                }
                i += 1;
            }
            try self.active.append(interval);
        } else {
            // Spill current interval
            interval.allocation.spill_slot = self.allocateSpillSlot();
        }
    }

    /// Allocate a spill slot on stack
    fn allocateSpillSlot(self: *RegisterAllocator) i32 {
        const slot = self.next_spill_slot;
        self.next_spill_slot -= 8; // 8 bytes per slot (64-bit)
        return slot;
    }

    /// Get allocation for a virtual register
    pub fn getAllocation(self: *RegisterAllocator, vreg: u32) ?Allocation {
        if (self.vreg_to_interval.get(vreg)) |idx| {
            return self.intervals.items[idx].allocation;
        }
        return null;
    }

    /// Get total stack space needed for spills
    pub fn getSpillStackSize(self: *RegisterAllocator) usize {
        if (self.next_spill_slot < -8) {
            return @intCast(-self.next_spill_slot - 8);
        }
        return 0;
    }
};

test "RegisterAllocator basic" {
    var allocator = RegisterAllocator.init(std.testing.allocator);
    defer allocator.deinit();

    try allocator.initPhysicalRegisters();
    try std.testing.expect(allocator.physical_regs.items.len > 0);
}

test "RegisterAllocator interval creation" {
    var allocator = RegisterAllocator.init(std.testing.allocator);
    defer allocator.deinit();

    // Manual interval creation for testing
    var interval = LiveInterval.init(std.testing.allocator, 0, 5);
    defer interval.deinit();

    try interval.addUse(10);
    try interval.addUse(20);

    try std.testing.expect(interval.start == 5);
    try std.testing.expect(interval.end == 20);
}
