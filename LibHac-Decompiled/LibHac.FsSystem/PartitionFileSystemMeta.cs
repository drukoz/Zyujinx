using LibHac.FsSystem.Impl;

namespace LibHac.FsSystem;

/// <summary>
/// Reads the metadata for a <see cref="T:LibHac.FsSystem.PartitionFileSystem" />.
/// </summary>
/// <remarks>Based on nnSdk 16.2.0 (FS 16.0.0)</remarks>
public class PartitionFileSystemMeta : PartitionFileSystemMetaCore<PartitionFileSystemFormat, PartitionFileSystemFormat.PartitionFileSystemHeaderImpl, PartitionFileSystemFormat.PartitionEntry>
{
}
