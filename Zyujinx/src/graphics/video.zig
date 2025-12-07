const std = @import("std");
const common = @import("../common.zig");
const Allocator = std.mem.Allocator;

/// Video subsystem integrating NVDEC, VIC, and Host1x
pub const Video = struct {
    allocator: Allocator,

    pub fn init(allocator: Allocator) !*Video {
        const self = try allocator.create(Video);
        self.* = .{ .allocator = allocator };
        return self;
    }

    pub fn deinit(self: *Video) void {
        self.allocator.destroy(self);
    }
};

/// Video surface for decoded frames
pub const Surface = struct {
    allocator: Allocator,

    width: u32,
    height: u32,
    field: FrameField,

    // YUV plane data
    luma_data: []u8,
    chroma_data: []u8,
    luma_stride: usize,
    chroma_stride: usize,

    const Self = @This();

    pub fn init(allocator: Allocator, width: u32, height: u32) !*Self {
        const self = try allocator.create(Self);
        errdefer allocator.destroy(self);

        const luma_size = width * height;
        const chroma_size = width * height / 2; // NV12 format

        self.* = .{
            .allocator = allocator,
            .width = width,
            .height = height,
            .field = .Progressive,
            .luma_data = try allocator.alloc(u8, luma_size),
            .chroma_data = try allocator.alloc(u8, chroma_size),
            .luma_stride = width,
            .chroma_stride = width,
        };

        return self;
    }

    pub fn deinit(self: *Self) void {
        self.allocator.free(self.luma_data);
        self.allocator.free(self.chroma_data);
        self.allocator.destroy(self);
    }
};

/// Frame field type for interlaced video
pub const FrameField = enum {
    Progressive,
    TopField,
    BottomField,
    Frame,
};

/// Plane data for YUV formats
pub const Plane = struct {
    data: []u8,
    stride: usize,
    width: u32,
    height: u32,
};

/// Generic video decoder interface
pub const IDecoder = struct {
    decode_fn: *const fn (*anyopaque, []const u8, *Surface) anyerror!bool,
    flush_fn: *const fn (*anyopaque) void,
    ptr: *anyopaque,

    pub fn decode(self: *IDecoder, bitstream: []const u8, surface: *Surface) !bool {
        return self.decode_fn(self.ptr, bitstream, surface);
    }

    pub fn flush(self: *IDecoder) void {
        self.flush_fn(self.ptr);
    }
};

/// H.264 decoder interface
pub const IH264Decoder = struct {
    decode_fn: *const fn (*anyopaque, *const H264PictureInfo, *Surface, []const u8) anyerror!bool,
    ptr: *anyopaque,

    pub fn decode(self: *IH264Decoder, info: *const H264PictureInfo, surface: *Surface, bitstream: []const u8) !bool {
        return self.decode_fn(self.ptr, info, surface, bitstream);
    }
};

/// VP9 decoder interface
pub const IVp9Decoder = struct {
    decode_fn: *const fn (
        *anyopaque,
        *const Vp9PictureInfo,
        *Surface,
        []const u8,
        []const Vp9MvRef,
        []Vp9MvRef,
    ) anyerror!bool,
    is_hardware_accelerated: bool,
    ptr: *anyopaque,

    pub fn decode(
        self: *IVp9Decoder,
        info: *const Vp9PictureInfo,
        output: *Surface,
        bitstream: []const u8,
        mvs_in: []const Vp9MvRef,
        mvs_out: []Vp9MvRef,
    ) !bool {
        return self.decode_fn(self.ptr, info, output, bitstream, mvs_in, mvs_out);
    }
};

/// H.264 picture information
pub const H264PictureInfo = struct {
    // Picture parameters
    pic_width_in_mbs: u32,
    pic_height_in_mbs: u32,
    frame_num: u32,
    field_pic_flag: bool,
    bottom_field_flag: bool,

    // Reference frames
    ref_pic_list_0: [16]?*Surface,
    ref_pic_list_1: [16]?*Surface,

    // Quantization
    pic_init_qp: u8,
    chroma_qp_index_offset: i8,
    second_chroma_qp_index_offset: i8,

    // Flags
    entropy_coding_mode_flag: bool,
    weighted_pred_flag: bool,
    weighted_bipred_idc: u8,
    transform_8x8_mode_flag: bool,
    constrained_intra_pred_flag: bool,

    pub fn init() H264PictureInfo {
        return .{
            .pic_width_in_mbs = 0,
            .pic_height_in_mbs = 0,
            .frame_num = 0,
            .field_pic_flag = false,
            .bottom_field_flag = false,
            .ref_pic_list_0 = [_]?*Surface{null} ** 16,
            .ref_pic_list_1 = [_]?*Surface{null} ** 16,
            .pic_init_qp = 26,
            .chroma_qp_index_offset = 0,
            .second_chroma_qp_index_offset = 0,
            .entropy_coding_mode_flag = false,
            .weighted_pred_flag = false,
            .weighted_bipred_idc = 0,
            .transform_8x8_mode_flag = false,
            .constrained_intra_pred_flag = false,
        };
    }
};

/// VP8 picture information
pub const Vp8PictureInfo = struct {
    width: u32,
    height: u32,
    key_frame: bool,
    version: u8,
    show_frame: bool,

    pub fn init() Vp8PictureInfo {
        return .{
            .width = 0,
            .height = 0,
            .key_frame = false,
            .version = 0,
            .show_frame = true,
        };
    }
};

/// VP9 picture information
pub const Vp9PictureInfo = struct {
    // Frame parameters
    is_key_frame: bool,
    intra_only: bool,
    show_frame: bool,
    error_resilient_mode: bool,

    // Dimensions
    width: u32,
    height: u32,

    // Quantization
    base_qindex: u8,
    y_dc_delta_q: i8,
    uv_dc_delta_q: i8,
    uv_ac_delta_q: i8,

    // Transform
    transform_mode: u8,
    allow_high_precision_mv: bool,

    // Filtering
    interp_filter: u8,
    loop_filter_level: u8,
    loop_filter_sharpness_level: u8,
    mode_ref_delta_enabled: bool,
    ref_deltas: [4]i8,
    mode_deltas: [2]i8,

    // Reference frames
    use_prev_in_find_mv_refs: bool,
    ref_frame_sign_bias: [4]u8,
    last_reference: ?*Surface,
    golden_reference: ?*Surface,
    alt_reference: ?*Surface,

    // Prediction
    reference_mode: u8,
    comp_fixed_ref: u8,
    comp_var_ref: [2]u8,

    // Segmentation
    segment_enabled: bool,
    segment_map_update: bool,
    segment_map_temporal_update: bool,
    segment_abs_delta: u8,
    segment_feature_enable: [8]u8,
    segment_feature_data: [8][4]i16,

    // Tiles
    log2_tile_cols: u8,
    log2_tile_rows: u8,

    // Lossless
    lossless: bool,

    pub fn init() Vp9PictureInfo {
        return .{
            .is_key_frame = false,
            .intra_only = false,
            .show_frame = true,
            .error_resilient_mode = false,
            .width = 0,
            .height = 0,
            .base_qindex = 0,
            .y_dc_delta_q = 0,
            .uv_dc_delta_q = 0,
            .uv_ac_delta_q = 0,
            .transform_mode = 0,
            .allow_high_precision_mv = false,
            .interp_filter = 0,
            .loop_filter_level = 0,
            .loop_filter_sharpness_level = 0,
            .mode_ref_delta_enabled = false,
            .ref_deltas = [_]i8{0} ** 4,
            .mode_deltas = [_]i8{0} ** 2,
            .use_prev_in_find_mv_refs = false,
            .ref_frame_sign_bias = [_]u8{0} ** 4,
            .last_reference = null,
            .golden_reference = null,
            .alt_reference = null,
            .reference_mode = 0,
            .comp_fixed_ref = 0,
            .comp_var_ref = [_]u8{0} ** 2,
            .segment_enabled = false,
            .segment_map_update = false,
            .segment_map_temporal_update = false,
            .segment_abs_delta = 0,
            .segment_feature_enable = [_]u8{0} ** 8,
            .segment_feature_data = [_][4]i16{[_]i16{0} ** 4} ** 8,
            .log2_tile_cols = 0,
            .log2_tile_rows = 0,
            .lossless = false,
        };
    }
};

/// VP9 motion vector reference
pub const Vp9MvRef = struct {
    mv: [2]Vp9Mv,
    ref_frame: [2]i8,
};

/// VP9 motion vector
pub const Vp9Mv = struct {
    row: i16,
    col: i16,
};

/// VP9 entropy probabilities
pub const Vp9EntropyProbs = struct {
    // Partition probabilities [PARTITION_CONTEXTS][PARTITION_TYPES - 1]
    partition: [16][3]u8,

    // Coefficient token probabilities
    coef: [4][2][2][6][6][3]u8, // [tx_size][plane_type][ref][band][context][prob]

    // Skip probabilities [SKIP_CONTEXTS]
    skip: [3]u8,

    // Inter mode probabilities [INTER_MODE_CONTEXTS][INTER_MODES - 1]
    inter_mode: [7][3]u8,

    // Interp filter probabilities [SWITCHABLE_FILTER_CONTEXTS][SWITCHABLE_FILTERS - 1]
    interp_filter: [4][2]u8,

    // Intra inter probabilities [INTRA_INTER_CONTEXTS]
    is_inter: [4]u8,

    // Compound prediction probabilities [COMP_INTER_CONTEXTS]
    comp_mode: [5]u8,

    // Single ref probabilities [REF_CONTEXTS][2]
    single_ref: [5][2]u8,

    // Compound ref probabilities [REF_CONTEXTS]
    comp_ref: [5]u8,

    // Y mode probabilities [BLOCK_SIZE_GROUPS][INTRA_MODES - 1]
    y_mode: [4][9]u8,

    // UV mode probabilities [INTRA_MODES][INTRA_MODES - 1]
    uv_mode: [10][9]u8,

    // MV joint probabilities [MV_JOINTS - 1]
    mv_joint: [3]u8,

    // MV sign probabilities [2]
    mv_sign: [2]u8,

    // MV class probabilities [2][MV_CLASSES - 1]
    mv_class: [2][10]u8,

    // MV class 0 bit probabilities [2]
    mv_class0_bit: [2]u8,

    // MV bits probabilities [2][MV_OFFSET_BITS]
    mv_bits: [2][10]u8,

    // MV class 0 fractional bits [2][CLASS0_SIZE][MV_FP_SIZE - 1]
    mv_class0_fr: [2][1][3]u8,

    // MV fractional bits [2][MV_FP_SIZE - 1]
    mv_fr: [2][3]u8,

    // MV class 0 high precision [2]
    mv_class0_hp: [2]u8,

    // MV high precision [2]
    mv_hp: [2]u8,

    pub fn init() Vp9EntropyProbs {
        return .{
            .partition = [_][3]u8{[_]u8{128} ** 3} ** 16,
            .coef = [_][2][2][6][6][3]u8{[_][2][2][6][6][3]u8{[_][2][6][6][3]u8{[_][6][6][3]u8{[_][6][3]u8{[_][3]u8{[_]u8{128} ** 3} ** 6} ** 6} ** 2} ** 2} ** 2} ** 4,
            .skip = [_]u8{128} ** 3,
            .inter_mode = [_][3]u8{[_]u8{128} ** 3} ** 7,
            .interp_filter = [_][2]u8{[_]u8{128} ** 2} ** 4,
            .is_inter = [_]u8{128} ** 4,
            .comp_mode = [_]u8{128} ** 5,
            .single_ref = [_][2]u8{[_]u8{128} ** 2} ** 5,
            .comp_ref = [_]u8{128} ** 5,
            .y_mode = [_][9]u8{[_]u8{128} ** 9} ** 4,
            .uv_mode = [_][9]u8{[_]u8{128} ** 9} ** 10,
            .mv_joint = [_]u8{128} ** 3,
            .mv_sign = [_]u8{128} ** 2,
            .mv_class = [_][10]u8{[_]u8{128} ** 10} ** 2,
            .mv_class0_bit = [_]u8{128} ** 2,
            .mv_bits = [_][10]u8{[_]u8{128} ** 10} ** 2,
            .mv_class0_fr = [_][1][3]u8{[_][3]u8{[_]u8{128} ** 3} ** 1} ** 2,
            .mv_fr = [_][3]u8{[_]u8{128} ** 3} ** 2,
            .mv_class0_hp = [_]u8{128} ** 2,
            .mv_hp = [_]u8{128} ** 2,
        };
    }
};

/// VP9 backward update counts
pub const Vp9BackwardUpdates = struct {
    // Partition counts [PARTITION_CONTEXTS][PARTITION_TYPES]
    partition: [16][4]u32,

    // Coefficient token counts
    coef: [4][2][2][6][6][4]u32, // [tx_size][plane_type][ref][band][context][token_type]

    // Skip counts [SKIP_CONTEXTS][2]
    skip: [3][2]u32,

    // Inter mode counts [INTER_MODE_CONTEXTS][INTER_MODES]
    inter_mode: [7][4]u32,

    // Interp filter counts [SWITCHABLE_FILTER_CONTEXTS][SWITCHABLE_FILTERS]
    interp_filter: [4][3]u32,

    // Intra inter counts [INTRA_INTER_CONTEXTS][2]
    is_inter: [4][2]u32,

    // Compound prediction counts [COMP_INTER_CONTEXTS][2]
    comp_mode: [5][2]u32,

    // Single ref counts [REF_CONTEXTS][2][2]
    single_ref: [5][2][2]u32,

    // Compound ref counts [REF_CONTEXTS][2]
    comp_ref: [5][2]u32,

    // Y mode counts [BLOCK_SIZE_GROUPS][INTRA_MODES]
    y_mode: [4][10]u32,

    // UV mode counts [INTRA_MODES][INTRA_MODES]
    uv_mode: [10][10]u32,

    // MV joint counts [MV_JOINTS]
    mv_joint: [4]u32,

    // MV sign counts [2][2]
    mv_sign: [2][2]u32,

    // MV class counts [2][MV_CLASSES]
    mv_class: [2][11]u32,

    // MV class 0 bit counts [2][2]
    mv_class0_bit: [2][2]u32,

    // MV bits counts [2][MV_OFFSET_BITS][2]
    mv_bits: [2][10][2]u32,

    // MV class 0 fractional bits [2][CLASS0_SIZE][MV_FP_SIZE]
    mv_class0_fr: [2][1][4]u32,

    // MV fractional bits [2][MV_FP_SIZE]
    mv_fr: [2][4]u32,

    // MV class 0 high precision [2][2]
    mv_class0_hp: [2][2]u32,

    // MV high precision [2][2]
    mv_hp: [2][2]u32,

    pub fn init() Vp9BackwardUpdates {
        return .{
            .partition = [_][4]u32{[_]u32{0} ** 4} ** 16,
            .coef = [_][2][2][6][6][4]u32{[_][2][2][6][6][4]u32{[_][2][6][6][4]u32{[_][6][6][4]u32{[_][6][4]u32{[_][4]u32{[_]u32{0} ** 4} ** 6} ** 6} ** 2} ** 2} ** 2} ** 4,
            .skip = [_][2]u32{[_]u32{0} ** 2} ** 3,
            .inter_mode = [_][4]u32{[_]u32{0} ** 4} ** 7,
            .interp_filter = [_][3]u32{[_]u32{0} ** 3} ** 4,
            .is_inter = [_][2]u32{[_]u32{0} ** 2} ** 4,
            .comp_mode = [_][2]u32{[_]u32{0} ** 2} ** 5,
            .single_ref = [_][2][2]u32{[_][2]u32{[_]u32{0} ** 2} ** 2} ** 5,
            .comp_ref = [_][2]u32{[_]u32{0} ** 2} ** 5,
            .y_mode = [_][10]u32{[_]u32{0} ** 10} ** 4,
            .uv_mode = [_][10]u32{[_]u32{0} ** 10} ** 10,
            .mv_joint = [_]u32{0} ** 4,
            .mv_sign = [_][2]u32{[_]u32{0} ** 2} ** 2,
            .mv_class = [_][11]u32{[_]u32{0} ** 11} ** 2,
            .mv_class0_bit = [_][2]u32{[_]u32{0} ** 2} ** 2,
            .mv_bits = [_][10][2]u32{[_][2]u32{[_]u32{0} ** 2} ** 10} ** 2,
            .mv_class0_fr = [_][1][4]u32{[_][4]u32{[_]u32{0} ** 4} ** 1} ** 2,
            .mv_fr = [_][4]u32{[_]u32{0} ** 4} ** 2,
            .mv_class0_hp = [_][2]u32{[_]u32{0} ** 2} ** 2,
            .mv_hp = [_][2]u32{[_]u32{0} ** 2} ** 2,
        };
    }

    /// Reset all counts to zero
    pub fn reset(self: *Vp9BackwardUpdates) void {
        self.* = init();
    }
};

/// Decoder implementations (re-exports)
pub const H264Decoder = @import("nvdec/ffmpeg.zig").H264Decoder;
pub const H265Decoder = @import("nvdec/ffmpeg.zig").H265Decoder;
pub const VP8Decoder = @import("nvdec/ffmpeg.zig").VP8Decoder;
pub const Vp9Decoder = @import("nvdec/vp9.zig").Vp9Decoder;
