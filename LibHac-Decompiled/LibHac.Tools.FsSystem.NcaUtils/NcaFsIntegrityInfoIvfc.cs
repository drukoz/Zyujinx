using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace LibHac.Tools.FsSystem.NcaUtils;

public struct NcaFsIntegrityInfoIvfc
{
	[StructLayout(2)]
	private struct IvfcStruct
	{
		public const int IvfcLevelsOffset = 16;

		public const int SaltSourceOffset = 160;

		public const int SaltSourceSize = 32;

		public const int MasterHashOffset = 192;

		[FieldOffset(0)]
		public uint Magic;

		[FieldOffset(4)]
		public int Version;

		[FieldOffset(8)]
		public int MasterHashSize;

		[FieldOffset(12)]
		public int LevelCount;
	}

	[StructLayout(2, Size = 24)]
	private struct IvfcLevel
	{
		public const int IvfcLevelSize = 24;

		[FieldOffset(0)]
		public long Offset;

		[FieldOffset(8)]
		public long Size;

		[FieldOffset(16)]
		public int BlockSize;
	}

	private readonly global::System.Memory<byte> _data;

	private ref IvfcStruct Data => ref global::System.Runtime.CompilerServices.Unsafe.As<byte, IvfcStruct>(ref _data.Span[0]);

	public uint Magic
	{
		get
		{
			return Data.Magic;
		}
		set
		{
			Data.Magic = value;
		}
	}

	public int Version
	{
		get
		{
			return Data.Version;
		}
		set
		{
			Data.Version = value;
		}
	}

	public int MasterHashSize
	{
		get
		{
			return Data.MasterHashSize;
		}
		set
		{
			Data.MasterHashSize = value;
		}
	}

	public int LevelCount
	{
		get
		{
			return Data.LevelCount;
		}
		set
		{
			Data.LevelCount = value;
		}
	}

	public global::System.Span<byte> SaltSource => _data.Span.Slice(160, 32);

	public global::System.Span<byte> MasterHash => _data.Span.Slice(192, MasterHashSize);

	public NcaFsIntegrityInfoIvfc(global::System.Memory<byte> data)
	{
		_data = data;
	}

	private ref IvfcLevel GetLevelInfo(int index)
	{
		ValidateLevelIndex(index);
		int num = 16 + 24 * index;
		return ref global::System.Runtime.CompilerServices.Unsafe.As<byte, IvfcLevel>(ref _data.Span[num]);
	}

	public ref long GetLevelOffset(int index)
	{
		return ref GetLevelInfo(index).Offset;
	}

	public ref long GetLevelSize(int index)
	{
		return ref GetLevelInfo(index).Size;
	}

	public ref int GetLevelBlockSize(int index)
	{
		return ref GetLevelInfo(index).BlockSize;
	}

	private static void ValidateLevelIndex(int index)
	{
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		if (index < 0 || index > 6)
		{
			throw new ArgumentOutOfRangeException($"IVFC level index must be between 0 and 6. Actual: {index}");
		}
	}
}
