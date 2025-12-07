using System;
using System.Runtime.InteropServices;
using LibHac.Common.FixedArrays;
using LibHac.Fs;

namespace LibHac.FsSystem.Impl;

[StructLayout(0, Size = 1)]
public struct Sha256PartitionFileSystemFormat : IPartitionFileSystemFormat
{
	public struct PartitionEntry : IPartitionFileSystemEntry
	{
		public long Offset;

		public long Size;

		public int NameOffset;

		public int HashTargetSize;

		public long HashTargetOffset;

		public Array32<byte> Hash;

		readonly long IPartitionFileSystemEntry.Offset => Offset;

		readonly long IPartitionFileSystemEntry.Size => Size;

		readonly int IPartitionFileSystemEntry.NameOffset => NameOffset;
	}

	public static global::System.ReadOnlySpan<byte> VersionSignature => (global::System.ReadOnlySpan<byte>)new byte[4] { 72, 70, 83, 48 };

	public static uint EntryNameLengthMax => 768u;

	public static uint FileDataAlignmentSize => 512u;

	public static Result ResultSignatureVerificationFailed => ResultFs.Sha256PartitionSignatureVerificationFailed.Value;
}
