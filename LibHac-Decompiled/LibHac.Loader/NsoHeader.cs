using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Common.FixedArrays;

namespace LibHac.Loader;

public struct NsoHeader
{
	[Flags]
	public enum Flag
	{
		TextCompress = 1,
		RoCompress = 2,
		DataCompress = 4,
		TextHash = 8,
		RoHash = 0x10,
		DataHash = 0x20
	}

	public struct SegmentHeader
	{
		public uint FileOffset;

		public uint MemoryOffset;

		public uint Size;

		private int _unused;
	}

	public static readonly int SegmentCount = 3;

	public uint Magic;

	public uint Version;

	public uint Reserved08;

	public Flag Flags;

	public uint TextFileOffset;

	public uint TextMemoryOffset;

	public uint TextSize;

	public uint ModuleNameOffset;

	public uint RoFileOffset;

	public uint RoMemoryOffset;

	public uint RoSize;

	public uint ModuleNameSize;

	public uint DataFileOffset;

	public uint DataMemoryOffset;

	public uint DataSize;

	public uint BssSize;

	public Array32<byte> ModuleId;

	public uint TextFileSize;

	public uint RoFileSize;

	public uint DataFileSize;

	public Array28<byte> Reserved6C;

	public uint ApiInfoOffset;

	public uint ApiInfoSize;

	public uint DynStrOffset;

	public uint DynStrSize;

	public uint DynSymOffset;

	public uint DynSymSize;

	public Array32<byte> TextHash;

	public Array32<byte> RoHash;

	public Array32<byte> DataHash;

	[UnscopedRef]
	public global::System.Span<SegmentHeader> Segments => SpanHelpers.CreateSpan(ref global::System.Runtime.CompilerServices.Unsafe.As<uint, SegmentHeader>(ref TextFileOffset), SegmentCount);

	[UnscopedRef]
	public global::System.Span<uint> CompressedSizes => SpanHelpers.CreateSpan(ref TextFileSize, SegmentCount);

	[UnscopedRef]
	public global::System.Span<Array32<byte>> SegmentHashes => SpanHelpers.CreateSpan(ref TextHash, SegmentCount);
}
