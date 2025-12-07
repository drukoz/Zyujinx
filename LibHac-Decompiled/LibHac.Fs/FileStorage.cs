using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs.Fsa;

namespace LibHac.Fs;

/// <summary>
/// Allows interacting with an <see cref="T:LibHac.Fs.Fsa.IFile" /> via an <see cref="T:LibHac.Fs.IStorage" /> interface.
/// </summary>
/// <remarks>Based on nnSdk 14.3.0 (FS 14.1.0)</remarks>
public class FileStorage : IStorage
{
	private const long InvalidSize = -1L;

	private SharedRef<IFile> _baseFileShared;

	private IFile _baseFile;

	private long _fileSize;

	protected FileStorage()
	{
		_fileSize = -1L;
	}

	public FileStorage(IFile baseFile)
	{
		_baseFile = baseFile;
		_fileSize = -1L;
	}

	public FileStorage([In][RequiresLocation] ref SharedRef<IFile> baseFile)
	{
		_baseFile = baseFile.Get;
		_baseFileShared = SharedRef<IFile>.CreateCopy(ref baseFile);
		_fileSize = -1L;
	}

	public override void Dispose()
	{
		_baseFileShared.Destroy();
		base.Dispose();
	}

	protected void SetFile(IFile file)
	{
		_baseFile = file;
	}

	public override Result Read(long offset, global::System.Span<byte> destination)
	{
		if (destination.Length == 0)
		{
			return Result.Success;
		}
		Result result = UpdateSize();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = IStorage.CheckAccessRange(offset, destination.Length, _fileSize);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		IFile baseFile = _baseFile;
		global::System.Span<byte> destination2 = destination;
		ReadOption option = ReadOption.None;
		long bytesRead;
		return baseFile.Read(out bytesRead, offset, destination2, in option);
	}

	public override Result Write(long offset, global::System.ReadOnlySpan<byte> source)
	{
		if (source.Length == 0)
		{
			return Result.Success;
		}
		Result result = UpdateSize();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = IStorage.CheckAccessRange(offset, source.Length, _fileSize);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		IFile baseFile = _baseFile;
		global::System.ReadOnlySpan<byte> source2 = source;
		WriteOption option = WriteOption.None;
		return baseFile.Write(offset, source2, in option);
	}

	public override Result Flush()
	{
		return _baseFile.Flush();
	}

	public override Result GetSize(out long size)
	{
		UnsafeHelpers.SkipParamInit<long>(out size);
		Result result = UpdateSize();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		size = _fileSize;
		return Result.Success;
	}

	public override Result SetSize(long size)
	{
		_fileSize = -1L;
		return _baseFile.SetSize(size);
	}

	public override Result OperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
	{
		switch (operationId)
		{
		case OperationId.InvalidateCache:
		{
			Result result2 = _baseFile.OperateRange(OperationId.InvalidateCache, offset, size);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			return Result.Success;
		}
		case OperationId.QueryRange:
		{
			if (size == 0L)
			{
				if (outBuffer.Length != global::System.Runtime.CompilerServices.Unsafe.SizeOf<QueryRangeInfo>())
				{
					return ResultFs.InvalidSize.Log();
				}
				SpanHelpers.AsStruct<QueryRangeInfo>(outBuffer).Clear();
				return Result.Success;
			}
			Result result = UpdateSize();
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = IStorage.CheckOffsetAndSize(offset, size);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return _baseFile.OperateRange(outBuffer, operationId, offset, size, inBuffer);
		}
		default:
			return ResultFs.UnsupportedOperateRangeForFileStorage.Log();
		}
	}

	private Result UpdateSize()
	{
		if (_fileSize != -1)
		{
			return Result.Success;
		}
		long size;
		Result size2 = _baseFile.GetSize(out size);
		if (size2.IsFailure())
		{
			return size2.Miss();
		}
		_fileSize = size;
		return Result.Success;
	}
}
