using System;
using System.Runtime.InteropServices;
using LibHac.Common.FixedArrays;
using LibHac.Fs;

namespace LibHac.FsSystem.Impl;

[StructLayout(0, Size = 1)]
public struct PartitionFileSystemFormat : IPartitionFileSystemFormat
{
	public struct PartitionEntry : IPartitionFileSystemEntry
	{
		public long Offset;

		public long Size;

		public int NameOffset;

		public uint Reserved;

		readonly long IPartitionFileSystemEntry.Offset => Offset;

		readonly long IPartitionFileSystemEntry.Size => Size;

		readonly int IPartitionFileSystemEntry.NameOffset => NameOffset;
	}

	public struct PartitionFileSystemHeaderImpl : IPartitionFileSystemHeader
	{
		private Array4<byte> _signature;

		public int EntryCount;

		public int NameTableSize;

		public uint Reserved;

		public readonly global::System.ReadOnlySpan<byte> Signature
		{
			get
			{
				global::System.ReadOnlySpan<byte> readOnlySpan = _003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array4<byte>, byte>(in _signature, 4);
				return MemoryMarshal.CreateReadOnlySpan<byte>(ref MemoryMarshal.GetReference<byte>(readOnlySpan), readOnlySpan.Length);
			}
		}

		readonly int IPartitionFileSystemHeader.EntryCount => EntryCount;

		readonly int IPartitionFileSystemHeader.NameTableSize => NameTableSize;
	}

	public static global::System.ReadOnlySpan<byte> VersionSignature => (global::System.ReadOnlySpan<byte>)new byte[4] { 80, 70, 83, 48 };

	public static uint EntryNameLengthMax => 768u;

	public static uint FileDataAlignmentSize => 32u;

	public static Result ResultSignatureVerificationFailed => ResultFs.PartitionSignatureVerificationFailed.Value;
}
