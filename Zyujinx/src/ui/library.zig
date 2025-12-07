/// TUI Game Library Browser
/// Shows list of games and allows selection/search
const std = @import("std");
const tui = @import("tui.zig");
const input = @import("input.zig");

pub const ActionResult = enum { none, launch, settings, quit };

pub const GameInfo = struct {
    title: []const u8,
    path: []const u8,
    title_id: []const u8,
    version: []const u8,
    publisher: []const u8,
    size: u64,
    last_played: ?i64,
    play_time: u64, // seconds

    pub fn formatPlayTime(self: GameInfo, allocator: std.mem.Allocator) ![]const u8 {
        const hours = self.play_time / 3600;
        const minutes = (self.play_time % 3600) / 60;
        return try std.fmt.allocPrint(allocator, "{}h {}m", .{ hours, minutes });
    }
};

pub const SortMode = enum {
    name_asc,
    name_desc,
    recent,
    play_time,
    size,

    pub fn name(self: SortMode) []const u8 {
        return switch (self) {
            .name_asc => "Name (A-Z)",
            .name_desc => "Name (Z-A)",
            .recent => "Recently Played",
            .play_time => "Play Time",
            .size => "Size",
        };
    }

    pub fn next(self: SortMode) SortMode {
        return switch (self) {
            .name_asc => .name_desc,
            .name_desc => .recent,
            .recent => .play_time,
            .play_time => .size,
            .size => .name_asc,
        };
    }
};

pub const LibraryState = struct {
    games: std.ArrayList(GameInfo),
    filtered_indices: std.ArrayList(usize),
    selected_index: usize,
    scroll_offset: usize,
    search_query: std.ArrayList(u8),
    search_mode: bool,
    sort_mode: SortMode,
    visible_lines: usize,
    show_help: bool,
    allocator: std.mem.Allocator,

    pub fn init(allocator: std.mem.Allocator) !*LibraryState {
        const state = try allocator.create(LibraryState);
        state.* = .{
            .games = std.ArrayList(GameInfo).init(allocator),
            .filtered_indices = std.ArrayList(usize).init(allocator),
            .selected_index = 0,
            .scroll_offset = 0,
            .search_query = std.ArrayList(u8).init(allocator),
            .search_mode = false,
            .sort_mode = .name_asc,
            .visible_lines = 10,
            .show_help = false,
            .allocator = allocator,
        };
        return state;
    }

    pub fn deinit(self: *LibraryState) void {
        for (self.games.items) |game| {
            self.allocator.free(game.title);
            self.allocator.free(game.path);
            self.allocator.free(game.title_id);
            self.allocator.free(game.version);
            self.allocator.free(game.publisher);
        }
        self.games.deinit();
        self.filtered_indices.deinit();
        self.search_query.deinit();
        self.allocator.destroy(self);
    }

    pub fn addGame(self: *LibraryState, game: GameInfo) !void {
        try self.games.append(game);
        try self.updateFilter();
        self.sortGames();
    }

    pub fn updateFilter(self: *LibraryState) !void {
        self.filtered_indices.clearRetainingCapacity();

        if (self.search_query.items.len == 0) {
            // No filter - show all games
            for (self.games.items, 0..) |_, i| {
                try self.filtered_indices.append(i);
            }
        } else {
            // Filter by search query
            const query_lower = try std.ascii.allocLowerString(self.allocator, self.search_query.items);
            defer self.allocator.free(query_lower);

            for (self.games.items, 0..) |game, i| {
                const title_lower = try std.ascii.allocLowerString(self.allocator, game.title);
                defer self.allocator.free(title_lower);

                if (std.mem.indexOf(u8, title_lower, query_lower) != null) {
                    try self.filtered_indices.append(i);
                }
            }
        }

        // Adjust selection if needed
        if (self.selected_index >= self.filtered_indices.items.len) {
            self.selected_index = if (self.filtered_indices.items.len > 0)
                self.filtered_indices.items.len - 1
            else
                0;
        }
    }

    pub fn sortGames(self: *LibraryState) void {
        const SortContext = struct {
            games: []GameInfo,
            mode: SortMode,

            pub fn lessThan(ctx: @This(), a_idx: usize, b_idx: usize) bool {
                const a = ctx.games[a_idx];
                const b = ctx.games[b_idx];

                return switch (ctx.mode) {
                    .name_asc => std.mem.lessThan(u8, a.title, b.title),
                    .name_desc => std.mem.lessThan(u8, b.title, a.title),
                    .recent => blk: {
                        const a_time = a.last_played orelse 0;
                        const b_time = b.last_played orelse 0;
                        break :blk a_time > b_time;
                    },
                    .play_time => a.play_time > b.play_time,
                    .size => a.size > b.size,
                };
            }
        };

        const ctx = SortContext{
            .games = self.games.items,
            .mode = self.sort_mode,
        };

        std.sort.pdq(usize, self.filtered_indices.items, ctx, SortContext.lessThan);
    }

    pub fn handleInput(self: *LibraryState, event: input.Event) !ActionResult {
        switch (event) {
            .key => |key| {
                if (self.search_mode) {
                    return try self.handleSearchInput(key);
                } else {
                    return try self.handleNormalInput(key);
                }
            },
            else => return .none,
        }
    }

    fn handleSearchInput(self: *LibraryState, key: input.Key) !ActionResult {
        switch (key) {
            .escape, .ctrl_c => {
                self.search_mode = false;
                return .none;
            },
            .enter => {
                self.search_mode = false;
                try self.updateFilter();
                return .none;
            },
            .backspace => {
                if (self.search_query.items.len > 0) {
                    _ = self.search_query.pop();
                    try self.updateFilter();
                }
                return .none;
            },
            .char => |c| {
                if (c >= 32 and c < 127) {
                    var buf: [4]u8 = undefined;
                    const len = try std.unicode.utf8Encode(c, &buf);
                    try self.search_query.appendSlice(buf[0..len]);
                    try self.updateFilter();
                }
                return .none;
            },
            else => return .none,
        }
    }

    fn handleNormalInput(self: *LibraryState, key: input.Key) !ActionResult {
        switch (key) {
            .char => |c| {
                switch (c) {
                    'q' => return .quit,
                    'j', 's' => self.moveDown(),
                    'k', 'w' => self.moveUp(),
                    'g' => self.moveToTop(),
                    'G' => self.moveToBottom(),
                    '/' => self.search_mode = true,
                    'l', ' ' => return .launch,
                    'S' => {
                        self.sort_mode = self.sort_mode.next();
                        self.sortGames();
                    },
                    'c' => return .settings,
                    '?' => self.show_help = !self.show_help,
                    else => {},
                }
            },
            .arrow_down => self.moveDown(),
            .arrow_up => self.moveUp(),
            .page_down => self.pageDown(),
            .page_up => self.pageUp(),
            .home => self.moveToTop(),
            .end => self.moveToBottom(),
            .enter => return .launch,
            .ctrl_c => return .quit,
            else => {},
        }
        return .none;
    }

    fn moveDown(self: *LibraryState) void {
        if (self.filtered_indices.items.len == 0) return;
        if (self.selected_index + 1 < self.filtered_indices.items.len) {
            self.selected_index += 1;
            self.adjustScroll();
        }
    }

    fn moveUp(self: *LibraryState) void {
        if (self.selected_index > 0) {
            self.selected_index -= 1;
            self.adjustScroll();
        }
    }

    fn pageDown(self: *LibraryState) void {
        if (self.filtered_indices.items.len == 0) return;
        self.selected_index = @min(
            self.selected_index + self.visible_lines,
            self.filtered_indices.items.len - 1,
        );
        self.adjustScroll();
    }

    fn pageUp(self: *LibraryState) void {
        if (self.selected_index >= self.visible_lines) {
            self.selected_index -= self.visible_lines;
        } else {
            self.selected_index = 0;
        }
        self.adjustScroll();
    }

    fn moveToTop(self: *LibraryState) void {
        self.selected_index = 0;
        self.adjustScroll();
    }

    fn moveToBottom(self: *LibraryState) void {
        if (self.filtered_indices.items.len > 0) {
            self.selected_index = self.filtered_indices.items.len - 1;
            self.adjustScroll();
        }
    }

    fn adjustScroll(self: *LibraryState) void {
        if (self.selected_index < self.scroll_offset) {
            self.scroll_offset = self.selected_index;
        } else if (self.selected_index >= self.scroll_offset + self.visible_lines) {
            self.scroll_offset = self.selected_index - self.visible_lines + 1;
        }
    }

    pub fn getSelectedGame(self: *LibraryState) ?*const GameInfo {
        if (self.filtered_indices.items.len == 0) return null;
        const game_idx = self.filtered_indices.items[self.selected_index];
        return &self.games.items[game_idx];
    }
};

pub fn render(screen: *tui.Screen, state: *LibraryState) !void {
    screen.clear();

    const height = screen.width;

    // Calculate layout
    const header_height: u16 = 3;
    const footer_height: u16 = 2;
    const list_height = height - header_height - footer_height;

    state.visible_lines = list_height;

    // Draw header
    drawHeader(screen, state);

    // Draw game list
    drawGameList(screen, state, header_height, list_height);

    // Draw footer
    drawFooter(screen, state, height - footer_height);

    // Draw help overlay if active
    if (state.show_help) {
        drawHelp(screen);
    }

    try screen.flush();
}

fn drawHeader(screen: *tui.Screen, state: *LibraryState) void {
    // Title bar
    screen.fillRect(
        .{ .x = 0, .y = 0, .width = screen.width, .height = 1 },
        ' ',
        .white,
        .blue,
        .{ .bold = true },
    );
    screen.writeText(2, 0, "ZYUJINX - Nintendo Switch Emulator", .white, .blue, .{ .bold = true });

    // Search bar / status
    if (state.search_mode) {
        screen.writeText(0, 1, "Search: ", .bright_white, .default, .{});
        screen.writeText(8, 1, state.search_query.items, .bright_yellow, .default, .{});
        screen.set(8 + @as(u16, @intCast(state.search_query.items.len)), 1, .{
            .char = '▊',
            .fg = .bright_yellow,
            .bg = .default,
        });
    } else {
        var buf: [256]u8 = undefined;
        const status = std.fmt.bufPrint(&buf, "Games: {} | Sort: {s} | Press ? for help", .{
            state.filtered_indices.items.len,
            state.sort_mode.name(),
        }) catch "Games";
        screen.writeText(0, 1, status, .bright_white, .default, .{});
    }

    // Separator
    screen.fillRect(
        .{ .x = 0, .y = 2, .width = screen.width, .height = 1 },
        '─',
        .bright_black,
        .default,
        .{},
    );
}

fn drawGameList(screen: *tui.Screen, state: *LibraryState, y_offset: u16, height: u16) void {
    if (state.filtered_indices.items.len == 0) {
        const msg = if (state.search_query.items.len > 0)
            "No games found matching your search"
        else
            "No games found. Add games to your library directory.";
        screen.writeText(2, y_offset + height / 2, msg, .bright_black, .default, .{});
        return;
    }

    const end = @min(state.scroll_offset + height, state.filtered_indices.items.len);

    var line: u16 = 0;
    var i = state.scroll_offset;
    while (i < end) : (i += 1) {
        const game_idx = state.filtered_indices.items[i];
        const game = state.games.items[game_idx];
        const y = y_offset + line;
        const is_selected = i == state.selected_index;

        // Selection indicator and background
        if (is_selected) {
            screen.fillRect(
                .{ .x = 0, .y = y, .width = screen.width, .height = 1 },
                ' ',
                .black,
                .cyan,
                .{},
            );
            screen.writeText(0, y, ">", .bright_yellow, .cyan, .{ .bold = true });
        } else {
            screen.writeText(0, y, " ", .default, .default, .{});
        }

        const fg = if (is_selected) tui.Color.black else tui.Color.bright_white;
        const bg = if (is_selected) tui.Color.cyan else tui.Color.default;

        // Game title
        const title_max_len = @min(game.title.len, screen.width - 50);
        screen.writeText(2, y, game.title[0..title_max_len], fg, bg, .{ .bold = is_selected });

        // Title ID
        if (screen.width > 60) {
            screen.writeText(screen.width - 48, y, game.title_id, fg, bg, .{});
        }

        // Version
        if (screen.width > 70) {
            var buf: [16]u8 = undefined;
            const version = std.fmt.bufPrint(&buf, "v{s}", .{game.version}) catch "";
            screen.writeText(screen.width - 32, y, version, fg, bg, .{});
        }

        // Play time
        if (screen.width > 80 and game.play_time > 0) {
            const hours = game.play_time / 3600;
            const minutes = (game.play_time % 3600) / 60;
            var buf: [16]u8 = undefined;
            const play_time = std.fmt.bufPrint(&buf, "{}h {}m", .{ hours, minutes }) catch "";
            screen.writeText(screen.width - 20, y, play_time, fg, bg, .{});
        }

        line += 1;
    }

    // Scroll indicators
    if (state.scroll_offset > 0) {
        screen.writeText(screen.width - 1, y_offset, "▲", .bright_yellow, .default, .{});
    }
    if (end < state.filtered_indices.items.len) {
        screen.writeText(screen.width - 1, y_offset + height - 1, "▼", .bright_yellow, .default, .{});
    }
}

fn drawFooter(screen: *tui.Screen, state: *LibraryState, y: u16) void {
    _ = state;
    screen.fillRect(
        .{ .x = 0, .y = y, .width = screen.width, .height = 1 },
        '─',
        .bright_black,
        .default,
        .{},
    );

    const help = "Enter/Space: Launch | /: Search | S: Sort | c: Settings | q: Quit | ?: Help";
    const x = if (screen.width > help.len)
        @as(u16, @intCast((screen.width - help.len) / 2))
    else
        0;
    screen.writeText(x, y + 1, help, .bright_cyan, .default, .{});
}

fn drawHelp(screen: *tui.Screen) void {
    const box_width: u16 = 60;
    const box_height: u16 = 16;
    const x = (screen.width - box_width) / 2;
    const y = (screen.height - box_height) / 2;

    // Draw semi-transparent background
    screen.fillRect(
        .{ .x = x, .y = y, .width = box_width, .height = box_height },
        ' ',
        .white,
        .black,
        .{},
    );

    // Draw box
    screen.drawBox(
        .{ .x = x, .y = y, .width = box_width, .height = box_height },
        .bright_white,
        .black,
        false,
    );

    // Title
    screen.writeText(x + 2, y, " Help ", .bright_yellow, .black, .{ .bold = true });

    // Help text
    const help_lines = [_][]const u8{
        "Navigation:",
        "  ↑/k/w      - Move up",
        "  ↓/j/s      - Move down",
        "  PgUp/PgDn  - Page up/down",
        "  Home/g     - First game",
        "  End/G      - Last game",
        "",
        "Actions:",
        "  Enter/l    - Launch game",
        "  /          - Search games",
        "  S          - Change sort mode",
        "  c          - Open settings",
        "  q/Ctrl+C   - Quit",
        "",
        "Press ? to close this help",
    };

    for (help_lines, 0..) |line, i| {
        screen.writeText(x + 2, y + 2 + @as(u16, @intCast(i)), line, .bright_white, .black, .{});
    }
}
