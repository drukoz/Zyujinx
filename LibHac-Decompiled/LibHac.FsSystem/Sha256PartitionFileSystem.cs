using LibHac.FsSystem.Impl;

namespace LibHac.FsSystem;

/// <summary>
/// Reads a hashed partition file system. These files start with "HFS0" and are typically found inside XCIs.
/// </summary>
/// <remarks>Based on nnSdk 16.2.0 (FS 16.0.0)</remarks>
public class Sha256PartitionFileSystem : PartitionFileSystemCore<Sha256PartitionFileSystemMeta, Sha256PartitionFileSystemFormat, PartitionFileSystemFormat.PartitionFileSystemHeaderImpl, Sha256PartitionFileSystemFormat.PartitionEntry>
{
}
