const std = @import("std");

// SPIR-V Magic Number
pub const SPIRV_MAGIC: u32 = 0x07230203;

// SPIR-V Op Codes (subset for basic functionality)
pub const Op = enum(u16) {
    op_nop = 0,
    op_source = 3,
    op_source_extension = 4,
    op_name = 5,
    op_member_name = 6,
    op_string = 7,
    op_line = 8,
    op_extension = 10,
    op_ext_inst_import = 11,
    op_ext_inst = 12,
    op_memory_model = 14,
    op_entry_point = 15,
    op_execution_mode = 16,
    op_capability = 17,
    op_type_void = 19,
    op_type_bool = 20,
    op_type_int = 21,
    op_type_float = 22,
    op_type_vector = 23,
    op_type_matrix = 24,
    op_type_image = 25,
    op_type_sampler = 26,
    op_type_sampled_image = 27,
    op_type_array = 28,
    op_type_runtime_array = 29,
    op_type_struct = 30,
    op_type_pointer = 32,
    op_type_function = 33,
    op_constant_true = 41,
    op_constant_false = 42,
    op_constant = 43,
    op_constant_composite = 44,
    op_function = 54,
    op_function_parameter = 55,
    op_function_end = 56,
    op_function_call = 57,
    op_variable = 59,
    op_load = 61,
    op_store = 62,
    op_access_chain = 65,
    op_decorate = 71,
    op_member_decorate = 72,
    op_vector_shuffle = 79,
    op_composite_construct = 80,
    op_composite_extract = 81,
    op_image_sample_implicit_lod = 87,
    op_image_sample_explicit_lod = 88,
    op_image_fetch = 95,
    op_image_read = 98,
    op_image_write = 99,
    op_convert_f_to_u = 109,
    op_convert_f_to_s = 110,
    op_convert_s_to_f = 111,
    op_convert_u_to_f = 112,
    op_u_convert = 113,
    op_s_convert = 114,
    op_f_convert = 115,
    op_bitcast = 124,
    op_s_negate = 126,
    op_f_negate = 127,
    op_i_add = 128,
    op_f_add = 129,
    op_i_sub = 130,
    op_f_sub = 131,
    op_i_mul = 132,
    op_f_mul = 133,
    op_u_div = 134,
    op_s_div = 135,
    op_f_div = 136,
    op_u_mod = 137,
    op_s_rem = 138,
    op_s_mod = 139,
    op_f_rem = 140,
    op_f_mod = 141,
    op_logical_equal = 164,
    op_logical_not_equal = 165,
    op_logical_or = 166,
    op_logical_and = 167,
    op_logical_not = 168,
    op_i_equal = 170,
    op_i_not_equal = 171,
    op_u_greater_than = 172,
    op_s_greater_than = 173,
    op_u_greater_than_equal = 174,
    op_s_greater_than_equal = 175,
    op_u_less_than = 176,
    op_s_less_than = 177,
    op_u_less_than_equal = 178,
    op_s_less_than_equal = 179,
    op_f_ord_equal = 180,
    op_f_ord_not_equal = 182,
    op_f_ord_less_than = 184,
    op_f_ord_greater_than = 186,
    op_f_ord_less_than_equal = 188,
    op_f_ord_greater_than_equal = 190,
    op_shift_right_logical = 194,
    op_shift_right_arithmetic = 195,
    op_shift_left_logical = 196,
    op_bitwise_or = 197,
    op_bitwise_xor = 198,
    op_bitwise_and = 199,
    op_not = 200,
    op_select = 169,
    op_label = 248,
    op_branch = 249,
    op_branch_conditional = 250,
    op_switch = 251,
    op_kill = 252,
    op_return = 253,
    op_return_value = 254,
};

pub const Capability = enum(u32) {
    matrix = 0,
    shader = 1,
    geometry = 3,
    tessellation = 4,
    addresses = 5,
    linkage = 6,
    kernel = 7,
    vector16 = 8,
    float16_buffer = 9,
    float16 = 10,
    float64 = 11,
    int64 = 12,
    int64_atomics = 13,
    image_basic = 14,
    image_read_write = 15,
    image_mipmap = 16,
    sampled_1d = 11,
    image_1d = 12,
    sampled_cube_array = 34,
    sampled_buffer = 36,
    image_buffer = 37,
    image_ms_array = 38,
    storage_image_extended_formats = 39,
    image_query = 40,
    derivative_control = 41,
    interpolation_function = 42,
    geometry_streams = 44,
    storage_image_read_without_format = 55,
    storage_image_write_without_format = 56,
};

pub const AddressingModel = enum(u32) {
    logical = 0,
    physical32 = 1,
    physical64 = 2,
};

pub const MemoryModel = enum(u32) {
    simple = 0,
    glsl450 = 1,
    opencl = 2,
};

pub const ExecutionModel = enum(u32) {
    vertex = 0,
    tessellation_control = 1,
    tessellation_evaluation = 2,
    geometry = 3,
    fragment = 4,
    gl_compute = 5,
    kernel = 6,
};

pub const ExecutionMode = enum(u32) {
    invocations = 0,
    spacing_equal = 1,
    spacing_fractional_even = 2,
    spacing_fractional_odd = 3,
    vertex_order_cw = 4,
    vertex_order_ccw = 5,
    pixel_center_integer = 6,
    origin_upper_left = 7,
    origin_lower_left = 8,
    early_fragment_tests = 9,
    point_mode = 10,
    xfb = 11,
    depth_replacing = 12,
    depth_greater = 14,
    depth_less = 15,
    depth_unchanged = 16,
    local_size = 17,
    local_size_hint = 18,
    input_points = 19,
    input_lines = 20,
    input_lines_adjacency = 21,
    triangles = 22,
    input_triangles_adjacency = 23,
    quads = 24,
    isolines = 25,
    output_vertices = 26,
    output_points = 27,
    output_line_strip = 28,
    output_triangle_strip = 29,
};

pub const StorageClass = enum(u32) {
    uniform_constant = 0,
    input = 1,
    uniform = 2,
    output = 3,
    workgroup = 4,
    cross_workgroup = 5,
    private = 6,
    function = 7,
    generic = 8,
    push_constant = 9,
    atomic_counter = 10,
    image = 11,
};

pub const Decoration = enum(u32) {
    relaxed_precision = 0,
    spec_id = 1,
    block = 2,
    buffer_block = 3,
    row_major = 4,
    col_major = 5,
    array_stride = 6,
    matrix_stride = 7,
    glsl_shared = 8,
    glsl_packed = 9,
    c_packed = 10,
    builtin = 11,
    no_perspective = 13,
    flat = 14,
    patch = 15,
    centroid = 16,
    sample = 17,
    invariant = 18,
    restrict = 19,
    aliased = 20,
    volatile = 21,
    constant = 22,
    coherent = 23,
    non_writable = 24,
    non_readable = 25,
    uniform = 26,
    location = 30,
    component = 31,
    index = 32,
    binding = 33,
    descriptor_set = 34,
    offset = 35,
    xfb_buffer = 36,
    xfb_stride = 37,
    func_param_attr = 38,
    fp_rounding_mode = 39,
    fp_fast_math_mode = 40,
    linkage_attributes = 41,
    no_contraction = 42,
    input_attachment_index = 43,
    alignment = 44,
};

pub const Instruction = struct {
    opcode: Op,
    result_id: ?u32,
    result_type: ?u32,
    operands: std.ArrayList(u32),

    pub fn init(allocator: std.mem.Allocator, op: Op) Instruction {
        return .{
            .opcode = op,
            .result_id = null,
            .result_type = null,
            .operands = std.ArrayList(u32).init(allocator),
        };
    }

    pub fn deinit(self: *Instruction) void {
        self.operands.deinit();
    }

    pub fn addOperand(self: *Instruction, operand: u32) !void {
        try self.operands.append(operand);
    }

    pub fn addStringOperand(self: *Instruction, str: []const u8) !void {
        // SPIR-V strings are null-terminated and padded to 4 bytes
        var i: usize = 0;
        while (i < str.len) : (i += 4) {
            var word: u32 = 0;
            var j: usize = 0;
            while (j < 4 and i + j < str.len) : (j += 1) {
                word |= @as(u32, str[i + j]) << @intCast(j * 8);
            }
            try self.operands.append(word);
        }
        // Add null terminator if needed
        if (str.len % 4 != 0 or str.len == 0) {
            const last_idx = self.operands.items.len - 1;
            if (self.operands.items.len > 0) {
                // Already added, just ensure null termination
            } else {
                try self.operands.append(0);
            }
        }
    }

    pub fn encode(self: *const Instruction, writer: anytype) !void {
        const word_count: u16 = @intCast(1 + self.operands.items.len +
            (if (self.result_type != null) @as(u16, 1) else 0) +
            (if (self.result_id != null) @as(u16, 1) else 0));

        const first_word = (@as(u32, word_count) << 16) | @intFromEnum(self.opcode);
        try writer.writeInt(u32, first_word, .little);

        if (self.result_type) |rt| {
            try writer.writeInt(u32, rt, .little);
        }

        if (self.result_id) |rid| {
            try writer.writeInt(u32, rid, .little);
        }

        for (self.operands.items) |operand| {
            try writer.writeInt(u32, operand, .little);
        }
    }
};

pub const Module = struct {
    allocator: std.mem.Allocator,
    version: u32,
    bound: u32,
    capabilities: std.ArrayList(Capability),
    extensions: std.ArrayList([]const u8),
    ext_inst_imports: std.StringHashMap(u32),
    addressing_model: AddressingModel,
    memory_model: MemoryModel,
    entry_points: std.ArrayList(Instruction),
    execution_modes: std.ArrayList(Instruction),
    debug: std.ArrayList(Instruction),
    annotations: std.ArrayList(Instruction),
    types: std.ArrayList(Instruction),
    constants: std.ArrayList(Instruction),
    globals: std.ArrayList(Instruction),
    functions: std.ArrayList(Instruction),

    pub fn init(allocator: std.mem.Allocator, ver: u32) Module {
        return .{
            .allocator = allocator,
            .version = ver,
            .bound = 1,
            .capabilities = std.ArrayList(Capability).init(allocator),
            .extensions = std.ArrayList([]const u8).init(allocator),
            .ext_inst_imports = std.StringHashMap(u32).init(allocator),
            .addressing_model = .logical,
            .memory_model = .glsl450,
            .entry_points = std.ArrayList(Instruction).init(allocator),
            .execution_modes = std.ArrayList(Instruction).init(allocator),
            .debug = std.ArrayList(Instruction).init(allocator),
            .annotations = std.ArrayList(Instruction).init(allocator),
            .types = std.ArrayList(Instruction).init(allocator),
            .constants = std.ArrayList(Instruction).init(allocator),
            .globals = std.ArrayList(Instruction).init(allocator),
            .functions = std.ArrayList(Instruction).init(allocator),
        };
    }

    pub fn deinit(self: *Module) void {
        self.capabilities.deinit();
        self.extensions.deinit();
        self.ext_inst_imports.deinit();
        
        for (self.entry_points.items) |*inst| inst.deinit();
        self.entry_points.deinit();
        
        for (self.execution_modes.items) |*inst| inst.deinit();
        self.execution_modes.deinit();
        
        for (self.debug.items) |*inst| inst.deinit();
        self.debug.deinit();
        
        for (self.annotations.items) |*inst| inst.deinit();
        self.annotations.deinit();
        
        for (self.types.items) |*inst| inst.deinit();
        self.types.deinit();
        
        for (self.constants.items) |*inst| inst.deinit();
        self.constants.deinit();
        
        for (self.globals.items) |*inst| inst.deinit();
        self.globals.deinit();
        
        for (self.functions.items) |*inst| inst.deinit();
        self.functions.deinit();
    }

    pub fn getNewId(self: *Module) u32 {
        const id = self.bound;
        self.bound += 1;
        return id;
    }

    pub fn addCapability(self: *Module, cap: Capability) !void {
        try self.capabilities.append(cap);
    }

    pub fn addExtension(self: *Module, ext: []const u8) !void {
        try self.extensions.append(ext);
    }

    pub fn encode(self: *Module, writer: anytype) !void {
        // Header
        try writer.writeInt(u32, SPIRV_MAGIC, .little);
        try writer.writeInt(u32, self.version, .little);
        try writer.writeInt(u32, 0, .little); // Generator ID
        try writer.writeInt(u32, self.bound, .little);
        try writer.writeInt(u32, 0, .little); // Reserved

        // Capabilities
        for (self.capabilities.items) |cap| {
            var inst = Instruction.init(self.allocator, .op_capability);
            defer inst.deinit();
            try inst.addOperand(@intFromEnum(cap));
            try inst.encode(writer);
        }

        // Extensions
        for (self.extensions.items) |ext| {
            var inst = Instruction.init(self.allocator, .op_extension);
            defer inst.deinit();
            try inst.addStringOperand(ext);
            try inst.encode(writer);
        }

        // Memory model
        var mem_model = Instruction.init(self.allocator, .op_memory_model);
        defer mem_model.deinit();
        try mem_model.addOperand(@intFromEnum(self.addressing_model));
        try mem_model.addOperand(@intFromEnum(self.memory_model));
        try mem_model.encode(writer);

        // Entry points
        for (self.entry_points.items) |*inst| {
            try inst.encode(writer);
        }

        // Execution modes
        for (self.execution_modes.items) |*inst| {
            try inst.encode(writer);
        }

        // Debug
        for (self.debug.items) |*inst| {
            try inst.encode(writer);
        }

        // Annotations
        for (self.annotations.items) |*inst| {
            try inst.encode(writer);
        }

        // Types and constants
        for (self.types.items) |*inst| {
            try inst.encode(writer);
        }

        for (self.constants.items) |*inst| {
            try inst.encode(writer);
        }

        // Globals
        for (self.globals.items) |*inst| {
            try inst.encode(writer);
        }

        // Functions
        for (self.functions.items) |*inst| {
            try inst.encode(writer);
        }
    }
};
