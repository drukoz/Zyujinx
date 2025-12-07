using System;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Diag;
using LibHac.Fs.Fsa;
using LibHac.Fs.Shim;
using LibHac.Os;

namespace LibHac.Fs.Impl;

/// <summary>
/// Provides access to a mount <see cref="T:LibHac.Fs.Fsa.IFile" /> and handles caching it.
/// </summary>
/// <remarks>Based on nnSdk 13.4.0 (FS 13.1.0)</remarks>
internal class FileAccessor : global::System.IDisposable
{
	private const string NeedFlushMessage = "Error: nn::fs::CloseFile() failed because the file was not flushed.\n";

	private UniqueRef<IFile> _file;

	private FileSystemAccessor _parentFileSystem;

	private WriteState _writeState;

	private Result _lastResult;

	private OpenMode _openMode;

	private Box<FilePathHash> _filePathHash;

	private int _pathHashIndex;

	[field: CompilerGenerated]
	internal HorizonClient Hos
	{
		[CompilerGenerated]
		get;
	}

	public FileAccessor(HorizonClient hosClient, ref UniqueRef<IFile> file, FileSystemAccessor parentFileSystem, OpenMode mode)
	{
		Hos = hosClient;
		_file = new UniqueRef<IFile>(ref file);
		_parentFileSystem = parentFileSystem;
		_writeState = WriteState.None;
		_lastResult = Result.Success;
		_openMode = mode;
	}

	public void Dispose()
	{
		if (_lastResult.IsSuccess() && _writeState == WriteState.NeedsFlush)
		{
			Hos.Fs.Impl.LogErrorMessage(ResultFs.NeedFlush.Value, "Error: nn::fs::CloseFile() failed because the file was not flushed.\n");
			Abort.DoAbort(ResultFs.NeedFlush.Value);
		}
		_parentFileSystem?.NotifyCloseFile(this);
		_file.Destroy();
	}

	public OpenMode GetOpenMode()
	{
		return _openMode;
	}

	public WriteState GetWriteState()
	{
		return _writeState;
	}

	public FileSystemAccessor GetParent()
	{
		return _parentFileSystem;
	}

	public void SetFilePathHash(Box<FilePathHash> filePathHash, int index)
	{
		_filePathHash = filePathHash;
		_pathHashIndex = index;
	}

	private Result UpdateLastResult(Result result)
	{
		if (!ResultFs.UsableSpaceNotEnough.Includes(result))
		{
			_lastResult = result;
		}
		return result;
	}

	private Result ReadWithCacheAccessLog(out long bytesRead, long offset, global::System.Span<byte> destination, in ReadOption option, bool usePathCache, bool useDataCache)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result ReadWithoutCacheAccessLog(out long bytesRead, long offset, global::System.Span<byte> destination, in ReadOption option)
	{
		return _file.Get.Read(out bytesRead, offset, destination, in option);
	}

	public Result Read(out long bytesRead, long offset, global::System.Span<byte> destination, in ReadOption option)
	{
		UnsafeHelpers.SkipParamInit<long>(out bytesRead);
		global::System.Span<byte> span = stackalloc byte[80];
		FileHandle handle = new FileHandle(this);
		Result lastResult;
		if (_lastResult.IsFailure())
		{
			if (Hos.Fs.Impl.IsEnabledAccessLog() && Hos.Fs.Impl.IsEnabledHandleAccessLog(handle))
			{
				Tick systemTick = Hos.Os.GetSystemTick();
				lastResult = _lastResult;
				Tick systemTick2 = Hos.Os.GetSystemTick();
				U8StringBuilder sb = new U8StringBuilder(span, autoExpand: true);
				_ = ref sb.Append(AccessLogStrings.LogOffset).AppendFormat(offset, 'G', 255).Append(AccessLogStrings.LogSize)
					.AppendFormat(destination.Length, 'G', 255)
					.Append(AccessLogStrings.LogReadSize)
					.AppendFormat(AccessLogImpl.DereferenceOutValue<long>(ref bytesRead, lastResult), 'G', 255);
				Hos.Fs.Impl.OutputAccessLog(lastResult, systemTick, systemTick2, handle, new U8Span(global::System.Span<byte>.op_Implicit(span)), "ReadFile");
			}
			return _lastResult;
		}
		bool flag = _parentFileSystem != null && _filePathHash != null;
		bool flag2 = Hos.Fs.Impl.IsGlobalFileDataCacheEnabled() && _parentFileSystem != null && _parentFileSystem.IsFileDataCacheAttachable();
		if (flag || flag2)
		{
			return ReadWithCacheAccessLog(out bytesRead, offset, destination, in option, flag, flag2);
		}
		if (Hos.Fs.Impl.IsEnabledAccessLog() && Hos.Fs.Impl.IsEnabledHandleAccessLog(handle))
		{
			Tick systemTick3 = Hos.Os.GetSystemTick();
			lastResult = ReadWithoutCacheAccessLog(out bytesRead, offset, destination, in option);
			Tick systemTick4 = Hos.Os.GetSystemTick();
			U8StringBuilder sb2 = new U8StringBuilder(span, autoExpand: true);
			_ = ref sb2.Append(AccessLogStrings.LogOffset).AppendFormat(offset, 'G', 255).Append(AccessLogStrings.LogSize)
				.AppendFormat(destination.Length, 'G', 255)
				.Append(AccessLogStrings.LogReadSize)
				.AppendFormat(AccessLogImpl.DereferenceOutValue<long>(ref bytesRead, lastResult), 'G', 255);
			Hos.Fs.Impl.OutputAccessLog(lastResult, systemTick3, systemTick4, handle, new U8Span(global::System.Span<byte>.op_Implicit(span)), "ReadFile");
		}
		else
		{
			lastResult = ReadWithoutCacheAccessLog(out bytesRead, offset, destination, in option);
		}
		return lastResult;
	}

	public Result Write(long offset, global::System.ReadOnlySpan<byte> source, in WriteOption option)
	{
		if (_lastResult.IsFailure())
		{
			return _lastResult;
		}
		ScopedSetter<WriteState> scopedSetter = ScopedSetter<WriteState>.MakeScopedSetter(ref _writeState, WriteState.Failed);
		try
		{
			if (_filePathHash != null)
			{
				Result result = UpdateLastResult(Hos.Fs.Impl.WriteViaPathBasedFileDataCache(_file.Get, (int)GetOpenMode(), _parentFileSystem, in _filePathHash.Value, _pathHashIndex, offset, source, in option));
				if (result.IsFailure())
				{
					return result.Miss();
				}
			}
			else
			{
				Result result2 = UpdateLastResult(_file.Get.Write(offset, source, in option));
				if (result2.IsFailure())
				{
					return result2.Miss();
				}
			}
			scopedSetter.Set((!option.HasFlushFlag()) ? WriteState.NeedsFlush : WriteState.None);
			return Result.Success;
		}
		finally
		{
			scopedSetter.Dispose();
		}
	}

	public Result Flush()
	{
		if (_lastResult.IsFailure())
		{
			return _lastResult;
		}
		ScopedSetter<WriteState> scopedSetter = ScopedSetter<WriteState>.MakeScopedSetter(ref _writeState, WriteState.Failed);
		try
		{
			Result result = UpdateLastResult(_file.Get.Flush());
			if (result.IsFailure())
			{
				return result.Miss();
			}
			scopedSetter.Set(WriteState.None);
			return Result.Success;
		}
		finally
		{
			scopedSetter.Dispose();
		}
	}

	public Result SetSize(long size)
	{
		if (_lastResult.IsFailure())
		{
			return _lastResult;
		}
		WriteState writeState = _writeState;
		ScopedSetter<WriteState> scopedSetter = ScopedSetter<WriteState>.MakeScopedSetter(ref _writeState, WriteState.Failed);
		try
		{
			if (_filePathHash != null)
			{
				using (Hos.Fs.Impl.LockPathBasedFileDataCacheEntries())
				{
					Result result = UpdateLastResult(_file.Get.SetSize(size));
					if (result.IsFailure())
					{
						return result.Miss();
					}
					Hos.Fs.Impl.InvalidatePathBasedFileDataCacheEntry(_parentFileSystem, in _filePathHash.Value, _pathHashIndex);
					if (result.IsFailure())
					{
						return result.Miss();
					}
				}
			}
			else
			{
				Result result2 = UpdateLastResult(_file.Get.SetSize(size));
				if (result2.IsFailure())
				{
					return result2.Miss();
				}
			}
			scopedSetter.Set(writeState);
			return Result.Success;
		}
		finally
		{
			scopedSetter.Dispose();
		}
	}

	public Result GetSize(out long size)
	{
		UnsafeHelpers.SkipParamInit<long>(out size);
		if (_lastResult.IsFailure())
		{
			return _lastResult;
		}
		return _file.Get.GetSize(out size);
	}

	public Result OperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
	{
		return _file.Get.OperateRange(outBuffer, operationId, offset, size, inBuffer);
	}
}
