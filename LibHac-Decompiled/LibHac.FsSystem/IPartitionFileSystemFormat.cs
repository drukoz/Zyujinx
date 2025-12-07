using System;

namespace LibHac.FsSystem;

/// <summary>
/// Contains values used by <see cref="T:LibHac.FsSystem.PartitionFileSystemMetaCore`3" /> for reading
/// and building the metadata of a partition file system.
/// </summary>
public interface IPartitionFileSystemFormat
{
	/// <summary>The signature bytes that are expected to be at the start of the partition file system.</summary>
	static abstract global::System.ReadOnlySpan<byte> VersionSignature { get; }

	/// <summary>The maximum length of file names inside the partition file system.</summary>
	static abstract uint EntryNameLengthMax { get; }

	/// <summary>The alignment that the start of the data for each file must be aligned to.</summary>
	static abstract uint FileDataAlignmentSize { get; }

	/// <summary>The <see cref="T:LibHac.Result" /> returned when the <see cref="P:LibHac.FsSystem.IPartitionFileSystemFormat.VersionSignature" /> is incorrect.</summary>
	static abstract Result ResultSignatureVerificationFailed { get; }
}
