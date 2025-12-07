namespace LibHac.FsSystem;

/// <summary>
/// The minimum fields needed for the file entry type in a <see cref="T:LibHac.FsSystem.PartitionFileSystemMetaCore`3" />.
/// </summary>
public interface IPartitionFileSystemEntry
{
	long Offset { get; }

	long Size { get; }

	int NameOffset { get; }
}
