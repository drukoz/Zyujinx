using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.FsSrv.Sf;
using LibHac.FsSystem;
using LibHac.Sf;

namespace LibHac.FsSrv.Impl;

/// <summary>
/// Wraps an <see cref="T:LibHac.Fs.Fsa.IFile" /> to allow interfacing with it via the <see cref="T:LibHac.FsSrv.Sf.IFile" /> interface over IPC.
/// </summary>
/// <remarks>Based on nnSdk 13.4.0 (FS 13.1.0)</remarks>
public class FileInterfaceAdapter : LibHac.FsSrv.Sf.IFile, global::System.IDisposable
{
	private SharedRef<FileSystemInterfaceAdapter> _parentFs;

	private UniqueRef<LibHac.Fs.Fsa.IFile> _baseFile;

	private bool _allowAllOperations;

	public FileInterfaceAdapter(ref UniqueRef<LibHac.Fs.Fsa.IFile> baseFile, [In][RequiresLocation] ref SharedRef<FileSystemInterfaceAdapter> parentFileSystem, bool allowAllOperations)
	{
		_parentFs = SharedRef<FileSystemInterfaceAdapter>.CreateCopy(ref parentFileSystem);
		_baseFile = new UniqueRef<LibHac.Fs.Fsa.IFile>(ref baseFile);
		_allowAllOperations = allowAllOperations;
	}

	public void Dispose()
	{
		_baseFile.Destroy();
		_parentFs.Destroy();
	}

	public Result Read(out long bytesRead, long offset, OutBuffer destination, long size, ReadOption option)
	{
		UnsafeHelpers.SkipParamInit<long>(out bytesRead);
		if (offset < 0)
		{
			return ResultFs.InvalidOffset.Log();
		}
		if (size < 0)
		{
			return ResultFs.InvalidSize.Log();
		}
		if (destination.Size < (int)size)
		{
			return ResultFs.InvalidSize.Log();
		}
		Result result = Result.Success;
		long bytesRead2 = 0L;
		for (int i = 0; i < 2; i++)
		{
			result = _baseFile.Get.Read(out bytesRead2, offset, destination.Buffer.Slice(0, (int)size), in option);
			if (!ResultFs.DataCorrupted.Includes(result))
			{
				break;
			}
		}
		if (result.IsFailure())
		{
			return result.Miss();
		}
		bytesRead = bytesRead2;
		return Result.Success;
	}

	public Result Write(long offset, InBuffer source, long size, WriteOption option)
	{
		if (offset < 0)
		{
			return ResultFs.InvalidOffset.Log();
		}
		if (size < 0)
		{
			return ResultFs.InvalidSize.Log();
		}
		if (source.Size < (int)size)
		{
			return ResultFs.InvalidSize.Log();
		}
		using (new ScopedThreadPriorityChangerByAccessPriority(ScopedThreadPriorityChangerByAccessPriority.AccessMode.Write))
		{
			return _baseFile.Get.Write(offset, source.Buffer.Slice(0, (int)size), in option);
		}
	}

	public Result Flush()
	{
		return _baseFile.Get.Flush();
	}

	public Result SetSize(long size)
	{
		if (size < 0)
		{
			return ResultFs.InvalidSize.Log();
		}
		return _baseFile.Get.SetSize(size);
	}

	public Result GetSize(out long size)
	{
		UnsafeHelpers.SkipParamInit<long>(out size);
		Result result = Result.Success;
		long size2 = 0L;
		for (int i = 0; i < 2; i++)
		{
			result = _baseFile.Get.GetSize(out size2);
			if (!ResultFs.DataCorrupted.Includes(result))
			{
				break;
			}
		}
		if (result.IsFailure())
		{
			return result.Miss();
		}
		size = size2;
		return Result.Success;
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
			Result result2 = _baseFile.Get.OperateRange(SpanHelpers.AsByteSpan(ref reference), OperationId.QueryRange, offset, size, global::System.ReadOnlySpan<byte>.Empty);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			rangeInfo.Merge(in reference);
			break;
		}
		case 2:
		{
			Result result = _baseFile.Get.OperateRange(global::System.Span<byte>.Empty, OperationId.InvalidateCache, offset, size, global::System.ReadOnlySpan<byte>.Empty);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			break;
		}
		}
		return Result.Success;
	}

	public Result OperateRangeWithBuffer(OutBuffer outBuffer, InBuffer inBuffer, int operationId, long offset, long size)
	{
		Result result = PermissionCheck((OperationId)operationId, this);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = _baseFile.Get.OperateRange(outBuffer.Buffer, (OperationId)operationId, offset, size, inBuffer.Buffer);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
		[CompilerGenerated]
		static Result PermissionCheck(OperationId operationId, FileInterfaceAdapter fileAdapter)
		{
			if (operationId == OperationId.QueryUnpreparedRange || operationId == OperationId.QueryLazyLoadCompletionRate || operationId == OperationId.SetLazyLoadPriority)
			{
				return Result.Success;
			}
			if (!fileAdapter._allowAllOperations)
			{
				return ResultFs.PermissionDenied.Log();
			}
			return Result.Success;
		}
	}
}
