// Red-Black Tree implementation - foundation for IntervalTree and TreeDictionary
// Equivalent to IntrusiveRedBlackTreeImpl

const std = @import("std");

pub const Color = enum(u1) {
    red = 0,
    black = 1,
};

/// Red-Black Tree node
pub fn RBNode(comptime K: type, comptime V: type) type {
    return struct {
        const Self = @This();
        
        key: K,
        value: V,
        left: ?*Self = null,
        right: ?*Self = null,
        parent: ?*Self = null,
        color: Color = .red,
        
        pub fn init(key: K, value: V) Self {
            return .{
                .key = key,
                .value = value,
            };
        }
    };
}

/// Red-Black Tree implementation
pub fn RedBlackTree(comptime K: type, comptime V: type) type {
    return struct {
        const Self = @This();
        const Node = RBNode(K, V);
        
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
                self.allocator.destroy(n);
            }
        }
        
        pub fn insert(self: *Self, key: K, value: V) !void {
            const new_node = try self.allocator.create(Node);
            new_node.* = Node.init(key, value);
            
            if (self.root == null) {
                self.root = new_node;
                new_node.color = .black;
                self.size = 1;
                return;
            }
            
            var current = self.root;
            var parent: ?*Node = null;
            
            while (current != null) {
                parent = current;
                const order = self.compare(key, current.?.key);
                
                if (order == .lt) {
                    current = current.?.left;
                } else if (order == .gt) {
                    current = current.?.right;
                } else {
                    // Key already exists, update value
                    current.?.value = value;
                    self.allocator.destroy(new_node);
                    return;
                }
            }
            
            new_node.parent = parent;
            const order = self.compare(key, parent.?.key);
            if (order == .lt) {
                parent.?.left = new_node;
            } else {
                parent.?.right = new_node;
            }
            
            self.size += 1;
            self.insertFixup(new_node);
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
        }
        
        pub fn find(self: Self, key: K) ?*Node {
            var current = self.root;
            
            while (current) |node| {
                const order = self.compare(key, node.key);
                
                if (order == .lt) {
                    current = node.left;
                } else if (order == .gt) {
                    current = node.right;
                } else {
                    return node;
                }
            }
            
            return null;
        }
        
        pub fn get(self: Self, key: K) ?V {
            const node = self.find(key) orelse return null;
            return node.value;
        }
        
        fn compare(self: Self, a: K, b: K) std.math.Order {
            _ = self;
            return std.math.order(a, b);
        }
        
        pub fn count(self: Self) usize {
            return self.size;
        }
        
        pub fn isEmpty(self: Self) bool {
            return self.size == 0;
        }
    };
}

test "RedBlackTree insert and find" {
    var tree = RedBlackTree(i32, []const u8).init(std.testing.allocator);
    defer tree.deinit();
    
    try tree.insert(5, "five");
    try tree.insert(3, "three");
    try tree.insert(7, "seven");
    try tree.insert(1, "one");
    
    try std.testing.expectEqual(@as(usize, 4), tree.count());
    
    if (tree.get(3)) |value| {
        try std.testing.expectEqualStrings("three", value);
    } else {
        try std.testing.expect(false);
    }
    
    try std.testing.expect(tree.get(100) == null);
}
