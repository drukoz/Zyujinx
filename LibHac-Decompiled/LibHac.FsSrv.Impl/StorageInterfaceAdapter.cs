using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.FsSrv.Sf;
using LibHac.FsSystem;
using LibHac.Sf;

namespace LibHac.FsSrv.Impl;

/// <summary>
/// Wraps an <see cref="T:LibHac.Fs.IStorage" /> to allow interfacing with it via the <see cref="T:LibHac.FsSrv.Sf.IStorage" /> interface over IPC.
/// </summary>
/// <remarks>Based on nnSdk 13.4.0 (FS 13.1.0)</remarks>
public class StorageInterfaceAdapter : LibHac.FsSrv.Sf.IStorage, global::System.IDisposable
{
	private SharedRef<LibHac.Fs.IStorage> _baseStorage;

	public StorageInterfaceAdapter([In][RequiresLocation] ref SharedRef<LibHac.Fs.IStorage> baseStorage)
	{
		_baseStorage = SharedRef<LibHac.Fs.IStorage>.CreateCopy(ref baseStorage);
	}

	public void Dispose()
	{
		_baseStorage.Destroy();
	}

	public Result Read(long offset, OutBuffer destination, long size)
	{
		if (offset < 0)
		{
			return ResultFs.InvalidOffset.Log();
		}
		if (size < 0)
		{
			return ResultFs.InvalidSize.Log();
		}
		if (destination.Size < size)
		{
			return ResultFs.InvalidSize.Log();
		}
		Result result = Result.Success;
		for (int i = 0; i < 2; i++)
		{
			result = _baseStorage.Get.Read(offset, destination.Buffer.Slice(0, (int)size));
			if (!ResultFs.DataCorrupted.Includes(result))
			{
				break;
			}
		}
		return result;
	}

	public Result Write(long offset, InBuffer source, long size)
	{
		if (offset < 0)
		{
			return ResultFs.InvalidOffset.Log();
		}
		if (size < 0)
		{
			return ResultFs.InvalidSize.Log();
		}
		if (source.Size < size)
		{
			return ResultFs.InvalidSize.Log();
		}
		using (new ScopedThreadPriorityChangerByAccessPriority(ScopedThreadPriorityChangerByAccessPriority.AccessMode.Write))
		{
			return _baseStorage.Get.Write(offset, source.Buffer.Slice(0, (int)size));
		}
	}

	public Result Flush()
	{
		return _baseStorage.Get.Flush();
	}

	public Result SetSize(long size)
	{
		return _baseStorage.Get.SetSize(size);
	}

	public Result GetSize(out long size)
	{
		return _baseStorage.Get.GetSize(out size);
	}

	public Result OperateRange(out QueryRangeInfo rangeInfo, int operationId, long offset, long size)
	{
		UnsafeHelpers.SkipParamInit<QueryRangeInfo>(out rangeInfo);
		rangeInfo.Clear();
		switch (operationId)
		{
		case 3:
		{
			QueryRangeInfo reference = default(QueryRangeInfo);
			global::System.Runtime.CompilerServices.Unsafe.SkipInit<QueryRangeInfo>(ref reference);
			Result result2 = _baseStorage.Get.OperateRange(SpanHelpers.AsByteSpan(ref reference), OperationId.QueryRange, offset, size, global::System.ReadOnlySpan<byte>.Empty);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			rangeInfo.Merge(in reference);
			break;
		}
		case 2:
		{
			Result result = _baseStorage.Get.OperateRange(global::System.Span<byte>.Empty, OperationId.InvalidateCache, offset, size, global::System.ReadOnlySpan<byte>.Empty);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			break;
		}
		}
		return Result.Success;
	}
}
