using System;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;

namespace LibHac.FsSystem;

/// <summary>
/// Allows interacting with an <see cref="T:LibHac.Fs.IStorage" /> via an <see cref="T:LibHac.Fs.Fsa.IFile" /> interface.
/// </summary>
/// <remarks>Based on nnSdk 13.4.0 (FS 13.1.0)</remarks>
public class StorageFile : IFile
{
	private IStorage _baseStorage;

	private OpenMode _mode;

	public StorageFile(IStorage baseStorage, OpenMode mode)
	{
		_baseStorage = baseStorage;
		_mode = mode;
	}

	protected override Result DoRead(out long bytesRead, long offset, global::System.Span<byte> destination, in ReadOption option)
	{
		UnsafeHelpers.SkipParamInit<long>(out bytesRead);
		Result result = DryRead(out var outReadSize, offset, destination.Length, in option, _mode);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (outReadSize == 0L)
		{
			bytesRead = 0L;
			return Result.Success;
		}
		result = _baseStorage.Read(offset, destination.Slice(0, (int)outReadSize));
		if (result.IsFailure())
		{
			return result.Miss();
		}
		bytesRead = outReadSize;
		return Result.Success;
	}

	protected override Result DoWrite(long offset, global::System.ReadOnlySpan<byte> source, in WriteOption option)
	{
		Result result = DryWrite(out var needsAppend, offset, source.Length, in option, _mode);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (needsAppend)
		{
			result = DoSetSize(offset + source.Length);
			if (result.IsFailure())
			{
				return result.Miss();
			}
		}
		result = _baseStorage.Write(offset, source);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (option.HasFlushFlag())
		{
			result = Flush();
			if (result.IsFailure())
			{
				return result.Miss();
			}
		}
		return Result.Success;
	}

	protected override Result DoFlush()
	{
		if (!((global::System.Enum)_mode).HasFlag((global::System.Enum)OpenMode.Write))
		{
			return Result.Success;
		}
		return _baseStorage.Flush();
	}

	protected override Result DoGetSize(out long size)
	{
		return _baseStorage.GetSize(out size);
	}

	protected override Result DoSetSize(long size)
	{
		Result result = DrySetSize(size, _mode);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return _baseStorage.SetSize(size);
	}

	protected override Result DoOperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
	{
		switch (operationId)
		{
		case OperationId.InvalidateCache:
		{
			if (!((global::System.Enum)_mode).HasFlag((global::System.Enum)OpenMode.Read))
			{
				return ResultFs.ReadUnpermitted.Log();
			}
			Result result = _baseStorage.OperateRange(OperationId.InvalidateCache, offset, size);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			break;
		}
		case OperationId.QueryRange:
		{
			if (offset < 0)
			{
				return ResultFs.InvalidOffset.Log();
			}
			Result size3 = GetSize(out var size2);
			if (size3.IsFailure())
			{
				return size3.Miss();
			}
			long size4 = Math.Min(Math.Max(0L, size2 - offset), size);
			size3 = _baseStorage.OperateRange(outBuffer, operationId, offset, size4, inBuffer);
			if (size3.IsFailure())
			{
				return size3.Miss();
			}
			break;
		}
		default:
			return ResultFs.UnsupportedOperateRangeForStorageFile.Log();
		}
		return Result.Success;
	}
}
