using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace LibHac.Tools.FsSystem.NcaUtils;

public struct NcaFsIntegrityInfoSha256
{
	[StructLayout(2)]
	private struct Sha256Struct
	{
		public const int MasterHashOffset = 0;

		public const int MasterHashSize = 32;

		public const int Sha256LevelOffset = 40;

		[FieldOffset(32)]
		public int BlockSize;

		[FieldOffset(36)]
		public int LevelCount;
	}

	[StructLayout(2)]
	private struct Sha256Level
	{
		public const int Sha256LevelSize = 16;

		[FieldOffset(0)]
		public long Offset;

		[FieldOffset(8)]
		public long Size;
	}

	private readonly global::System.Memory<byte> _data;

	private ref Sha256Struct Data => ref global::System.Runtime.CompilerServices.Unsafe.As<byte, Sha256Struct>(ref _data.Span[0]);

	public int BlockSize
	{
		get
		{
			return Data.BlockSize;
		}
		set
		{
			Data.BlockSize = value;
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

	public global::System.Span<byte> MasterHash => _data.Span.Slice(0, 32);

	public NcaFsIntegrityInfoSha256(global::System.Memory<byte> data)
	{
		_data = data;
	}

	private ref Sha256Level GetLevelInfo(int index)
	{
		ValidateLevelIndex(index);
		int num = 40 + 16 * index;
		return ref global::System.Runtime.CompilerServices.Unsafe.As<byte, Sha256Level>(ref _data.Span[num]);
	}

	public ref long GetLevelOffset(int index)
	{
		return ref GetLevelInfo(index).Offset;
	}

	public ref long GetLevelSize(int index)
	{
		return ref GetLevelInfo(index).Size;
	}

	private static void ValidateLevelIndex(int index)
	{
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		if (index < 0 || index > 5)
		{
			throw new ArgumentOutOfRangeException($"IVFC level index must be between 0 and 5. Actual: {index}");
		}
	}
}
