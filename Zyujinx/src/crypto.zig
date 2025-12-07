// Cryptography module for Nintendo Switch emulation
// Handles encryption keys and NCA decryption

// Keys and basic structures
pub const KeyStore = @import("crypto/keys.zig").KeyStore;
pub const NcaHeader = @import("crypto/header.zig").NcaHeader;
pub const EncryptionType = @import("crypto/header.zig").EncryptionType;
pub const SectionInfo = @import("crypto/header.zig").SectionInfo;
pub const AesXtsContext = @import("crypto/aes_xts.zig").AesXtsContext;

// Main NCA handling
pub const Nca = @import("crypto/nca.zig").Nca;
pub const NcaDecryptor = @import("crypto/nca.zig").NcaDecryptor;

// FS headers and structures
pub const NcaFsHeader = @import("crypto/nca_fs_header.zig").NcaFsHeader;
pub const NcaHashType = @import("crypto/nca_fs_header.zig").NcaHashType;
pub const NcaFormatType = @import("crypto/nca_fs_header.zig").NcaFormatType;

// Storage abstraction
pub const IStorage = @import("crypto/storage.zig").IStorage;
pub const SubStorage = @import("crypto/storage.zig").SubStorage;
pub const MemoryStorage = @import("crypto/storage.zig").MemoryStorage;
pub const CachedStorage = @import("crypto/storage.zig").CachedStorage;
pub const FileStorage = @import("crypto/storage.zig").FileStorage;
pub const ConcatenationStorage = @import("crypto/storage.zig").ConcatenationStorage;

// Integrity verification
pub const IntegrityCheckLevel = @import("crypto/integrity.zig").IntegrityCheckLevel;
pub const HierarchicalIntegrityVerificationStorage = @import("crypto/integrity.zig").HierarchicalIntegrityVerificationStorage;

// BucketTree and sparse/compression
pub const BucketTree = @import("crypto/bucket_tree.zig").BucketTree;
pub const IndirectStorage = @import("crypto/bucket_tree.zig").IndirectStorage;
pub const SparseStorage = @import("crypto/bucket_tree.zig").SparseStorage;
pub const CompressedStorage = @import("crypto/compression.zig").CompressedStorage;

// File systems
pub const PartitionFileSystem = @import("crypto/filesystem.zig").PartitionFileSystem;
pub const RomFs = @import("crypto/filesystem.zig").RomFs;
