using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.FsSystem;

namespace LibHac.Tools.FsSystem.NcaUtils;

public struct NcaFsHeader
{
	[StructLayout(2)]
	private struct FsHeaderStruct
	{
		public const int IntegrityInfoOffset = 8;

		public const int IntegrityInfoSize = 248;

		public const int PatchInfoOffset = 256;

		public const int PatchInfoSize = 64;

		public const int SparseInfoOffset = 328;

		public const int SparseInfoSize = 48;

		public const int CompressionInfoOffset = 376;

		public const int CompressionInfoSize = 40;

		[FieldOffset(0)]
		public short Version;

		[FieldOffset(2)]
		public byte FormatType;

		[FieldOffset(3)]
		public byte HashType;

		[FieldOffset(4)]
		public byte EncryptionType;

		[FieldOffset(320)]
		public ulong UpperCounter;

		[FieldOffset(320)]
		public int CounterType;

		[FieldOffset(324)]
		public int CounterVersion;
	}

	private readonly global::System.Memory<byte> _header;

	private ref FsHeaderStruct Header => ref global::System.Runtime.CompilerServices.Unsafe.As<byte, FsHeaderStruct>(ref _header.Span[0]);

	public short Version
	{
		get
		{
			return Header.Version;
		}
		set
		{
			Header.Version = value;
		}
	}

	public NcaFormatType FormatType
	{
		get
		{
			return (NcaFormatType)Header.FormatType;
		}
		set
		{
			Header.FormatType = (byte)value;
		}
	}

	public NcaHashType HashType
	{
		get
		{
			return (NcaHashType)Header.HashType;
		}
		set
		{
			Header.HashType = (byte)value;
		}
	}

	public NcaEncryptionType EncryptionType
	{
		get
		{
			return (NcaEncryptionType)Header.EncryptionType;
		}
		set
		{
			Header.EncryptionType = (byte)value;
		}
	}

	public ulong Counter
	{
		get
		{
			return Header.UpperCounter;
		}
		set
		{
			Header.UpperCounter = value;
		}
	}

	public int CounterType
	{
		get
		{
			return Header.CounterType;
		}
		set
		{
			Header.CounterType = value;
		}
	}

	public int CounterVersion
	{
		get
		{
			return Header.CounterVersion;
		}
		set
		{
			Header.CounterVersion = value;
		}
	}

	public NcaFsHeader(global::System.Memory<byte> headerData)
	{
		_header = headerData;
	}

	public NcaFsIntegrityInfoIvfc GetIntegrityInfoIvfc()
	{
		return new NcaFsIntegrityInfoIvfc(_header.Slice(8, 248));
	}

	public NcaFsIntegrityInfoSha256 GetIntegrityInfoSha256()
	{
		return new NcaFsIntegrityInfoSha256(_header.Slice(8, 248));
	}

	public NcaFsPatchInfo GetPatchInfo()
	{
		return new NcaFsPatchInfo(_header.Slice(256, 64));
	}

	public bool IsPatchSection()
	{
		return GetPatchInfo().RelocationTreeSize != 0;
	}

	public ref NcaSparseInfo GetSparseInfo()
	{
		return ref MemoryMarshal.Cast<byte, NcaSparseInfo>(_header.Span.Slice(328, 48))[0];
	}

	public bool ExistsSparseLayer()
	{
		return GetSparseInfo().Generation != 0;
	}

	public ref NcaCompressionInfo GetCompressionInfo()
	{
		return ref MemoryMarshal.Cast<byte, NcaCompressionInfo>(_header.Span.Slice(376, 40))[0];
	}

	public bool ExistsCompressionLayer()
	{
		if (GetCompressionInfo().TableOffset != 0L)
		{
			return GetCompressionInfo().TableSize != 0;
		}
		return false;
	}
}
