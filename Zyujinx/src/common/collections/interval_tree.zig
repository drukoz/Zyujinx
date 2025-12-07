// Interval Tree - Augmented Red-Black Tree for fast overlap checking
// Equivalent to Ryujinx.Common.Collections.IntervalTree

const std = @import("std");

/// Range node for interval tree
pub fn RangeNode(comptime K: type, comptime V: type) type {
    return struct {
        start: K,
        end: K,
        value: V,
    };
}

/// Interval tree node
pub fn IntervalNode(comptime K: type, comptime V: type) type {
    return struct {
        const Self = @This();

        start: K,
        end: K,
        max_end: K, // Augmented field
        values: std.ArrayList(RangeNode(K, V)),
        left: ?*Self = null,
        right: ?*Self = null,
        parent: ?*Self = null,
        color: enum(u1) { red = 0, black = 1 } = .red,

        pub fn init(allocator: std.mem.Allocator, start: K, end: K, value: V) !Self {
            var values = std.ArrayList(RangeNode(K, V)).init(allocator);
            try values.append(.{ .start = start, .end = end, .value = value });

            return .{
                .start = start,
                .end = end,
                .max_end = end,
                .values = values,
            };
        }

        pub fn deinit(self: *Self) void {
            self.values.deinit();
        }
    };
}

/// Interval Tree for efficient range overlap queries
pub fn IntervalTree(comptime K: type, comptime V: type) type {
    return struct {
        const Self = @This();
        const Node = IntervalNode(K, V);
        const Range = RangeNode(K, V);

        root: ?*Node = null,
        allocator: std.mem.Allocator,
        size: usize = 0,

        pub fn init(allocator: std.mem.Allocator) Self {
            return .{ .allocator = allocator };
        }

        pub fn deinit(self: *Self) void {
            self.clear();
        }

        pub fn clear(self: *Self) void {
            self.clearRecursive(self.root);
            self.root = null;
            self.size = 0;
        }

        fn clearRecursive(self: *Self, node: ?*Node) void {
            if (node) |n| {
                self.clearRecursive(n.left);
                self.clearRecursive(n.right);
                n.deinit();
                self.allocator.destroy(n);
            }
        }

        /// Add a new interval to the tree
        pub fn add(self: *Self, start: K, end: K, value: V) !void {
            if (self.root == null) {
                const new_node = try self.allocator.create(Node);
                new_node.* = try Node.init(self.allocator, start, end, value);
                new_node.color = .black;
                self.root = new_node;
                self.size = 1;
                return;
            }

            // Find or create node for this start point
            var current = self.root;
            var parent: ?*Node = null;

            while (current != null) {
                parent = current;
                const order = std.math.order(start, current.?.start);

                if (order == .lt) {
                    current = current.?.left;
                } else if (order == .gt) {
                    current = current.?.right;
                } else {
                    // Found node with same start, add to its values
                    try current.?.values.append(.{ .start = start, .end = end, .value = value });
                    updateMaxEnd(current.?);
                    return;
                }
            }

            // Create new node
            const new_node = try self.allocator.create(Node);
            new_node.* = try Node.init(self.allocator, start, end, value);
            new_node.parent = parent;

            const order = std.math.order(start, parent.?.start);
            if (order == .lt) {
                parent.?.left = new_node;
            } else {
                parent.?.right = new_node;
            }

            self.size += 1;
            updateMaxEnd(new_node);
            self.insertFixup(new_node);
        }

        /// Get all values that overlap with the given range
        pub fn getOverlaps(self: Self, start: K, end: K, allocator: std.mem.Allocator) !std.ArrayList(V) {
            var results = std.ArrayList(V).init(allocator);
            try getOverlapsRecursive(self.root, start, end, &results);
            return results;
        }

        fn getOverlapsRecursive(
            node: ?*Node,
            start: K,
            end: K,
            results: *std.ArrayList(V),
        ) !void {
            if (node == null) return;

            const n = node.?;

            // Check if we should search left subtree
            if (n.left != null and std.math.order(n.left.?.max_end, start) != .lt) {
                try getOverlapsRecursive(n.left, start, end, results);
            }

            // Check if current node overlaps
            if (std.math.order(n.start, end) == .lt and std.math.order(start, n.end) == .lt) {
                for (n.values.items) |range| {
                    if (std.math.order(range.start, end) == .lt and
                        std.math.order(start, range.end) == .lt)
                    {
                        try results.append(range.value);
                    }
                }
            }

            // Check if we should search right subtree
            if (n.right != null and std.math.order(start, n.max_end) == .lt) {
                try getOverlapsRecursive(n.right, start, end, results);
            }
        }

        /// Get values at exact key
        pub fn get(self: Self, key: K, allocator: std.mem.Allocator) !std.ArrayList(V) {
            var results = std.ArrayList(V).init(allocator);

            var current = self.root;
            while (current) |node| {
                const order = std.math.order(key, node.start);

                if (order == .lt) {
                    current = node.left;
                } else if (order == .gt) {
                    current = node.right;
                } else {
                    for (node.values.items) |range| {
                        try results.append(range.value);
                    }
                    return results;
                }
            }

            return results;
        }

        fn updateMaxEnd(node: *Node) void {
            var max = node.end;

            if (node.left) |left| {
                if (std.math.order(left.max_end, max) == .gt) {
                    max = left.max_end;
                }
            }

            if (node.right) |right| {
                if (std.math.order(right.max_end, max) == .gt) {
                    max = right.max_end;
                }
            }

            node.max_end = max;

            // Update ancestors
            if (node.parent) |parent| {
                updateMaxEnd(parent);
            }
        }

        fn insertFixup(self: *Self, node_param: *Node) void {
            var node = node_param;

            while (node.parent != null and node.parent.?.color == .red) {
                const parent = node.parent.?;
                const grandparent = parent.parent orelse break;

                if (parent == grandparent.left) {
                    const uncle = grandparent.right;

                    if (uncle != null and uncle.?.color == .red) {
                        parent.color = .black;
                        uncle.?.color = .black;
                        grandparent.color = .red;
                        node = grandparent;
                    } else {
                        if (node == parent.right) {
                            node = parent;
                            self.rotateLeft(node);
                        }
                        const new_parent = node.parent.?;
                        new_parent.color = .black;
                        new_parent.parent.?.color = .red;
                        self.rotateRight(new_parent.parent.?);
                    }
                } else {
                    const uncle = grandparent.left;

                    if (uncle != null and uncle.?.color == .red) {
                        parent.color = .black;
                        uncle.?.color = .black;
                        grandparent.color = .red;
                        node = grandparent;
                    } else {
                        if (node == parent.left) {
                            node = parent;
                            self.rotateRight(node);
                        }
                        const new_parent = node.parent.?;
                        new_parent.color = .black;
                        new_parent.parent.?.color = .red;
                        self.rotateLeft(new_parent.parent.?);
                    }
                }
            }

            if (self.root) |root| {
                root.color = .black;
            }
        }

        fn rotateLeft(self: *Self, node: *Node) void {
            const right = node.right orelse return;

            node.right = right.left;
            if (right.left) |left| {
                left.parent = node;
            }

            right.parent = node.parent;
            if (node.parent == null) {
                self.root = right;
            } else if (node == node.parent.?.left) {
                node.parent.?.left = right;
            } else {
                node.parent.?.right = right;
            }

            right.left = node;
            node.parent = right;

            updateMaxEnd(node);
            updateMaxEnd(right);
        }

        fn rotateRight(self: *Self, node: *Node) void {
            const left = node.left orelse return;

            node.left = left.right;
            if (left.right) |right| {
                right.parent = node;
            }

            left.parent = node.parent;
            if (node.parent == null) {
                self.root = left;
            } else if (node == node.parent.?.right) {
                node.parent.?.right = left;
            } else {
                node.parent.?.left = left;
            }

            left.right = node;
            node.parent = left;

            updateMaxEnd(node);
            updateMaxEnd(left);
        }

        pub fn count(self: Self) usize {
            return self.size;
        }
    };
}

test "IntervalTree basic operations" {
    var tree = IntervalTree(i32, []const u8).init(std.testing.allocator);
    defer tree.deinit();

    try tree.add(0, 10, "a");
    try tree.add(5, 15, "b");
    try tree.add(20, 30, "c");

    var overlaps = try tree.getOverlaps(8, 12, std.testing.allocator);
    defer overlaps.deinit();

    try std.testing.expectEqual(@as(usize, 2), overlaps.items.len);
}
