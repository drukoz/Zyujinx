const std = @import("std");

/// Audio effects processing
/// Includes reverb, delay, chorus, and equalizer

/// Simple delay effect
pub const Delay = struct {
    buffer: []f32,
    write_pos: usize,
    delay_samples: usize,
    feedback: f32, // 0.0 to 1.0
    mix: f32, // 0.0 to 1.0 (dry/wet)
    
    pub fn init(allocator: std.mem.Allocator, max_delay_samples: usize) !Delay {
        const buffer = try allocator.alloc(f32, max_delay_samples);
        @memset(buffer, 0.0);
        
        return .{
            .buffer = buffer,
            .write_pos = 0,
            .delay_samples = max_delay_samples / 2,
            .feedback = 0.3,
            .mix = 0.5,
        };
    }
    
    pub fn deinit(self: *Delay, allocator: std.mem.Allocator) void {
        allocator.free(self.buffer);
    }
    
    pub fn process(self: *Delay, input: []const f32, output: []f32) void {
        std.debug.assert(input.len == output.len);
        
        for (input, 0..) |sample, i| {
            // Read delayed sample
            const read_pos = (self.write_pos + self.buffer.len - self.delay_samples) % self.buffer.len;
            const delayed = self.buffer[read_pos];
            
            // Write to buffer with feedback
            self.buffer[self.write_pos] = sample + delayed * self.feedback;
            self.write_pos = (self.write_pos + 1) % self.buffer.len;
            
            // Mix dry and wet signals
            output[i] = sample * (1.0 - self.mix) + delayed * self.mix;
        }
    }
    
    pub fn setDelayTime(self: *Delay, samples: usize) void {
        self.delay_samples = @min(samples, self.buffer.len - 1);
    }
};

/// Simple reverb effect (Schroeder reverb)
pub const Reverb = struct {
    comb_filters: [4]CombFilter,
    allpass_filters: [2]AllpassFilter,
    mix: f32,
    
    const CombFilter = struct {
        buffer: []f32,
        write_pos: usize,
        feedback: f32,
        
        fn init(allocator: std.mem.Allocator, size: usize, feedback: f32) !CombFilter {
            const buffer = try allocator.alloc(f32, size);
            @memset(buffer, 0.0);
            
            return .{
                .buffer = buffer,
                .write_pos = 0,
                .feedback = feedback,
            };
        }
        
        fn deinit(self: *CombFilter, allocator: std.mem.Allocator) void {
            allocator.free(self.buffer);
        }
        
        fn process(self: *CombFilter, input: f32) f32 {
            const output = self.buffer[self.write_pos];
            self.buffer[self.write_pos] = input + output * self.feedback;
            self.write_pos = (self.write_pos + 1) % self.buffer.len;
            return output;
        }
    };
    
    const AllpassFilter = struct {
        buffer: []f32,
        write_pos: usize,
        
        fn init(allocator: std.mem.Allocator, size: usize) !AllpassFilter {
            const buffer = try allocator.alloc(f32, size);
            @memset(buffer, 0.0);
            
            return .{
                .buffer = buffer,
                .write_pos = 0,
            };
        }
        
        fn deinit(self: *AllpassFilter, allocator: std.mem.Allocator) void {
            allocator.free(self.buffer);
        }
        
        fn process(self: *AllpassFilter, input: f32) f32 {
            const delayed = self.buffer[self.write_pos];
            const output = -input + delayed;
            self.buffer[self.write_pos] = input + delayed * 0.5;
            self.write_pos = (self.write_pos + 1) % self.buffer.len;
            return output;
        }
    };
    
    pub fn init(allocator: std.mem.Allocator, sample_rate: u32) !Reverb {
        // Comb filter delays (in samples) - tuned for 48kHz
        const scale = @as(f32, @floatFromInt(sample_rate)) / 48000.0;
        const comb_sizes = [4]usize{
            @intFromFloat(1557.0 * scale),
            @intFromFloat(1617.0 * scale),
            @intFromFloat(1491.0 * scale),
            @intFromFloat(1422.0 * scale),
        };
        
        const allpass_sizes = [2]usize{
            @intFromFloat(225.0 * scale),
            @intFromFloat(556.0 * scale),
        };
        
        var comb_filters: [4]CombFilter = undefined;
        for (&comb_filters, 0..) |*filter, i| {
            filter.* = try CombFilter.init(allocator, comb_sizes[i], 0.84);
        }
        
        var allpass_filters: [2]AllpassFilter = undefined;
        for (&allpass_filters, 0..) |*filter, i| {
            filter.* = try AllpassFilter.init(allocator, allpass_sizes[i]);
        }
        
        return .{
            .comb_filters = comb_filters,
            .allpass_filters = allpass_filters,
            .mix = 0.3,
        };
    }
    
    pub fn deinit(self: *Reverb, allocator: std.mem.Allocator) void {
        for (&self.comb_filters) |*filter| {
            filter.deinit(allocator);
        }
        for (&self.allpass_filters) |*filter| {
            filter.deinit(allocator);
        }
    }
    
    pub fn process(self: *Reverb, input: []const f32, output: []f32) void {
        std.debug.assert(input.len == output.len);
        
        for (input, 0..) |sample, i| {
            // Parallel comb filters
            var comb_sum: f32 = 0.0;
            for (&self.comb_filters) |*filter| {
                comb_sum += filter.process(sample);
            }
            
            // Series allpass filters
            var allpass_out = comb_sum;
            for (&self.allpass_filters) |*filter| {
                allpass_out = filter.process(allpass_out);
            }
            
            // Mix dry and wet
            output[i] = sample * (1.0 - self.mix) + allpass_out * self.mix;
        }
    }
};

/// Chorus effect
pub const Chorus = struct {
    delay_buffer: []f32,
    write_pos: usize,
    lfo_phase: f32,
    lfo_rate: f32,
    depth: f32,
    mix: f32,
    
    pub fn init(allocator: std.mem.Allocator, max_delay_samples: usize) !Chorus {
        const buffer = try allocator.alloc(f32, max_delay_samples);
        @memset(buffer, 0.0);
        
        return .{
            .delay_buffer = buffer,
            .write_pos = 0,
            .lfo_phase = 0.0,
            .lfo_rate = 2.0, // Hz
            .depth = 0.002, // seconds
            .mix = 0.5,
        };
    }
    
    pub fn deinit(self: *Chorus, allocator: std.mem.Allocator) void {
        allocator.free(self.delay_buffer);
    }
    
    pub fn process(self: *Chorus, input: []const f32, output: []f32, sample_rate: u32) void {
        std.debug.assert(input.len == output.len);
        
        const samples_per_cycle = @as(f32, @floatFromInt(sample_rate)) / self.lfo_rate;
        const max_delay = self.depth * @as(f32, @floatFromInt(sample_rate));
        
        for (input, 0..) |sample, i| {
            // Calculate modulated delay using LFO
            const lfo = @sin(self.lfo_phase * 2.0 * std.math.pi);
            const delay_samples = (1.0 + lfo) * max_delay * 0.5;
            
            // Read with interpolation
            const read_pos_f = @as(f32, @floatFromInt(self.write_pos)) - delay_samples;
            const read_pos = @as(usize, @intFromFloat(@mod(read_pos_f, @as(f32, @floatFromInt(self.delay_buffer.len)))));
            const next_pos = (read_pos + 1) % self.delay_buffer.len;
            const frac = read_pos_f - @floor(read_pos_f);
            
            const delayed = self.delay_buffer[read_pos] * (1.0 - frac) + 
                           self.delay_buffer[next_pos] * frac;
            
            // Write to buffer
            self.delay_buffer[self.write_pos] = sample;
            self.write_pos = (self.write_pos + 1) % self.delay_buffer.len;
            
            // Mix
            output[i] = sample * (1.0 - self.mix) + delayed * self.mix;
            
            // Advance LFO
            self.lfo_phase += 1.0 / samples_per_cycle;
            if (self.lfo_phase >= 1.0) self.lfo_phase -= 1.0;
        }
    }
};

/// Simple 3-band equalizer
pub const Equalizer = struct {
    low_gain: f32,
    mid_gain: f32,
    high_gain: f32,
    
    // Biquad filter coefficients
    low_filter: BiquadFilter,
    high_filter: BiquadFilter,
    
    const BiquadFilter = struct {
        b0: f32, b1: f32, b2: f32,
        a1: f32, a2: f32,
        x1: f32, x2: f32,
        y1: f32, y2: f32,
        
        fn init() BiquadFilter {
            return .{
                .b0 = 1.0, .b1 = 0.0, .b2 = 0.0,
                .a1 = 0.0, .a2 = 0.0,
                .x1 = 0.0, .x2 = 0.0,
                .y1 = 0.0, .y2 = 0.0,
            };
        }
        
        fn process(self: *BiquadFilter, input: f32) f32 {
            const output = self.b0 * input + self.b1 * self.x1 + self.b2 * self.x2 -
                          self.a1 * self.y1 - self.a2 * self.y2;
            
            self.x2 = self.x1;
            self.x1 = input;
            self.y2 = self.y1;
            self.y1 = output;
            
            return output;
        }
        
        fn setLowShelf(self: *BiquadFilter, freq: f32, sample_rate: f32, gain_db: f32) void {
            const a = std.math.pow(f32, 10.0, gain_db / 40.0);
            const w0 = 2.0 * std.math.pi * freq / sample_rate;
            const cos_w0 = @cos(w0);
            const sin_w0 = @sin(w0);
            const alpha = sin_w0 / 2.0 * @sqrt(2.0);
            
            const a0 = (a + 1.0) + (a - 1.0) * cos_w0 + 2.0 * @sqrt(a) * alpha;
            
            self.b0 = (a * ((a + 1.0) - (a - 1.0) * cos_w0 + 2.0 * @sqrt(a) * alpha)) / a0;
            self.b1 = (2.0 * a * ((a - 1.0) - (a + 1.0) * cos_w0)) / a0;
            self.b2 = (a * ((a + 1.0) - (a - 1.0) * cos_w0 - 2.0 * @sqrt(a) * alpha)) / a0;
            self.a1 = (-2.0 * ((a - 1.0) + (a + 1.0) * cos_w0)) / a0;
            self.a2 = ((a + 1.0) + (a - 1.0) * cos_w0 - 2.0 * @sqrt(a) * alpha) / a0;
        }
        
        fn setHighShelf(self: *BiquadFilter, freq: f32, sample_rate: f32, gain_db: f32) void {
            const a = std.math.pow(f32, 10.0, gain_db / 40.0);
            const w0 = 2.0 * std.math.pi * freq / sample_rate;
            const cos_w0 = @cos(w0);
            const sin_w0 = @sin(w0);
            const alpha = sin_w0 / 2.0 * @sqrt(2.0);
            
            const a0 = (a + 1.0) - (a - 1.0) * cos_w0 + 2.0 * @sqrt(a) * alpha;
            
            self.b0 = (a * ((a + 1.0) + (a - 1.0) * cos_w0 + 2.0 * @sqrt(a) * alpha)) / a0;
            self.b1 = (-2.0 * a * ((a - 1.0) + (a + 1.0) * cos_w0)) / a0;
            self.b2 = (a * ((a + 1.0) + (a - 1.0) * cos_w0 - 2.0 * @sqrt(a) * alpha)) / a0;
            self.a1 = (2.0 * ((a - 1.0) - (a + 1.0) * cos_w0)) / a0;
            self.a2 = ((a + 1.0) - (a - 1.0) * cos_w0 - 2.0 * @sqrt(a) * alpha) / a0;
        }
    };
    
    pub fn init(sample_rate: f32) Equalizer {
        var eq = Equalizer{
            .low_gain = 0.0,
            .mid_gain = 0.0,
            .high_gain = 0.0,
            .low_filter = BiquadFilter.init(),
            .high_filter = BiquadFilter.init(),
        };
        
        eq.low_filter.setLowShelf(250.0, sample_rate, 0.0);
        eq.high_filter.setHighShelf(4000.0, sample_rate, 0.0);
        
        return eq;
    }
    
    pub fn process(self: *Equalizer, input: []const f32, output: []f32) void {
        std.debug.assert(input.len == output.len);
        
        for (input, 0..) |sample, i| {
            // Apply filters
            const low = self.low_filter.process(sample) * self.low_gain;
            const high = self.high_filter.process(sample) * self.high_gain;
            const mid = sample * self.mid_gain;
            
            output[i] = low + mid + high;
        }
    }
    
    pub fn setBands(self: *Equalizer, low_db: f32, mid_db: f32, high_db: f32, sample_rate: f32) void {
        self.low_gain = std.math.pow(f32, 10.0, low_db / 20.0);
        self.mid_gain = std.math.pow(f32, 10.0, mid_db / 20.0);
        self.high_gain = std.math.pow(f32, 10.0, high_db / 20.0);
        
        self.low_filter.setLowShelf(250.0, sample_rate, low_db);
        self.high_filter.setHighShelf(4000.0, sample_rate, high_db);
    }
};

/// Limiter/Compressor
pub const Limiter = struct {
    threshold: f32,
    ratio: f32,
    attack: f32,
    release: f32,
    envelope: f32,
    
    pub fn init(threshold: f32, ratio: f32) Limiter {
        return .{
            .threshold = threshold,
            .ratio = ratio,
            .attack = 0.001,
            .release = 0.1,
            .envelope = 0.0,
        };
    }
    
    pub fn process(self: *Limiter, input: []const f32, output: []f32, sample_rate: f32) void {
        std.debug.assert(input.len == output.len);
        
        const attack_coeff = @exp(-1.0 / (self.attack * sample_rate));
        const release_coeff = @exp(-1.0 / (self.release * sample_rate));
        
        for (input, 0..) |sample, i| {
            const abs_sample = @abs(sample);
            
            // Update envelope
            if (abs_sample > self.envelope) {
                self.envelope = abs_sample + attack_coeff * (self.envelope - abs_sample);
            } else {
                self.envelope = abs_sample + release_coeff * (self.envelope - abs_sample);
            }
            
            // Calculate gain reduction
            var gain: f32 = 1.0;
            if (self.envelope > self.threshold) {
                const over = self.envelope - self.threshold;
                gain = self.threshold / self.envelope + over / (self.envelope * self.ratio);
            }
            
            output[i] = sample * gain;
        }
    }
};
