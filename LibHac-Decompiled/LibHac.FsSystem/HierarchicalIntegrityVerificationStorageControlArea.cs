using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.Fs;
using LibHac.Util;

namespace LibHac.FsSystem;

public class HierarchicalIntegrityVerificationStorageControlArea : global::System.IDisposable
{
	public struct InputParam
	{
		public Array6<int> LevelBlockSizes;
	}

	public const int HashSize = 32;

	private ValueSubStorage _storage;

	private HierarchicalIntegrityVerificationMetaInformation _meta;

	public HierarchicalIntegrityVerificationStorageControlArea()
	{
		_storage = new ValueSubStorage();
	}

	public void Dispose()
	{
		_storage.Dispose();
	}

	public unsafe static Result QuerySize(out HierarchicalIntegrityVerificationSizeSet outSizeSet, in InputParam inputParam, int layerCount, long dataSize)
	{
		UnsafeHelpers.SkipParamInit<HierarchicalIntegrityVerificationSizeSet>(out outSizeSet);
		for (int i = 0; i < layerCount - 1; i++)
		{
		}
		outSizeSet.ControlSize = global::System.Runtime.CompilerServices.Unsafe.SizeOf<HierarchicalIntegrityVerificationMetaInformation>();
		global::System.Span<long> span = stackalloc long[7];
		int num = layerCount - 1;
		span[num] = Alignment.AlignUp<long>(dataSize, (ulong)(*(uint*)_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array6<int>, int>(in inputParam.LevelBlockSizes, 6)[num - 1]));
		for (num--; num > 0; num--)
		{
			span[num] = Alignment.AlignUp<long>(span[num + 1] / *(int*)_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array6<int>, int>(in inputParam.LevelBlockSizes, 6)[num] * 32, (ulong)(*(uint*)_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array6<int>, int>(in inputParam.LevelBlockSizes, 6)[num - 1]));
		}
		span[0] = span[1] / _003CPrivateImplementationDetails_003E.InlineArrayFirstElementRefReadOnly<Array6<int>, int>(in inputParam.LevelBlockSizes) * 32;
		outSizeSet.MasterHashSize = span[0];
		for (num = 1; num < layerCount - 1; num++)
		{
			_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array5<long>, long>(ref outSizeSet.LayeredHashSizes, 5)[num - 1] = span[num];
		}
		return Result.Success;
	}

	public static Result Format([In][RequiresLocation] ref ValueSubStorage metaStorage, in HierarchicalIntegrityVerificationMetaInformation metaInfo)
	{
		Result size2 = metaStorage.GetSize(out var size);
		if (size2.IsFailure())
		{
			return size2.Miss();
		}
		if (size < global::System.Runtime.CompilerServices.Unsafe.SizeOf<HierarchicalIntegrityVerificationMetaInformation>())
		{
			return ResultFs.InvalidSize.Log();
		}
		if (metaInfo.Magic != 1128683081)
		{
			return ResultFs.IncorrectIntegrityVerificationMagicCode.Log();
		}
		if ((metaInfo.Version & 0xFFFF0000u) != 131072)
		{
			return ResultFs.UnsupportedVersion.Log();
		}
		size2 = metaStorage.Write(0L, SpanHelpers.AsReadOnlyByteSpan(ref metaInfo));
		if (size2.IsFailure())
		{
			return size2.Miss();
		}
		size2 = metaStorage.Flush();
		if (size2.IsFailure())
		{
			return size2.Miss();
		}
		return Result.Success;
	}

	public static Result Expand([In][RequiresLocation] ref ValueSubStorage metaStorage, in HierarchicalIntegrityVerificationMetaInformation newMeta)
	{
		Result size2 = metaStorage.GetSize(out var size);
		if (size2.IsFailure())
		{
			return size2.Miss();
		}
		if (size < global::System.Runtime.CompilerServices.Unsafe.SizeOf<HierarchicalIntegrityVerificationMetaInformation>())
		{
			return ResultFs.InvalidSize.Log();
		}
		HierarchicalIntegrityVerificationMetaInformation reference = default(HierarchicalIntegrityVerificationMetaInformation);
		size2 = metaStorage.Read(0L, SpanHelpers.AsByteSpan(ref reference));
		if (size2.IsFailure())
		{
			return size2.Miss();
		}
		if (newMeta.Magic != 1128683081 || newMeta.Magic != reference.Magic)
		{
			return ResultFs.IncorrectIntegrityVerificationMagicCode.Log();
		}
		if (newMeta.Version != 131072 || newMeta.Version != reference.Version)
		{
			return ResultFs.UnsupportedVersion.Log();
		}
		size2 = metaStorage.Write(0L, SpanHelpers.AsReadOnlyByteSpan(ref newMeta));
		if (size2.IsFailure())
		{
			return size2.Miss();
		}
		size2 = metaStorage.Flush();
		if (size2.IsFailure())
		{
			return size2.Miss();
		}
		return Result.Success;
	}

	public uint GetMasterHashSize()
	{
		return _meta.MasterHashSize;
	}

	public void GetLevelHashInfo(out HierarchicalIntegrityVerificationInformation outInfo)
	{
		outInfo = _meta.LevelHashInfo;
	}

	public Result Initialize([In][RequiresLocation] ref ValueSubStorage metaStorage)
	{
		Result size2 = metaStorage.GetSize(out var size);
		if (size2.IsFailure())
		{
			return size2.Miss();
		}
		if (size < global::System.Runtime.CompilerServices.Unsafe.SizeOf<HierarchicalIntegrityVerificationMetaInformation>())
		{
			return ResultFs.InvalidSize.Log();
		}
		_storage.Set(ref metaStorage);
		size2 = _storage.Read(0L, SpanHelpers.AsByteSpan(ref _meta));
		if (size2.IsFailure())
		{
			return size2.Miss();
		}
		if (_meta.Magic != 1128683081)
		{
			return ResultFs.IncorrectIntegrityVerificationMagicCode.Log();
		}
		if ((_meta.Version & 0xFFFF0000u) != 131072)
		{
			return ResultFs.UnsupportedVersion.Log();
		}
		return Result.Success;
	}

	public void FinalizeObject()
	{
		ValueSubStorage other = new ValueSubStorage();
		try
		{
			_storage.Set(ref other);
		}
		finally
		{
			((global::System.IDisposable)other).Dispose();
		}
	}
}
