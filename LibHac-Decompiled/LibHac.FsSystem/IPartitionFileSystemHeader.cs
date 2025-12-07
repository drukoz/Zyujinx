using System;

namespace LibHac.FsSystem;

/// <summary>
/// The minimum fields needed for the header type in a <see cref="T:LibHac.FsSystem.PartitionFileSystemMetaCore`3" />.
/// </summary>
public interface IPartitionFileSystemHeader
{
	global::System.ReadOnlySpan<byte> Signature { get; }

	int EntryCount { get; }

	int NameTableSize { get; }
}
