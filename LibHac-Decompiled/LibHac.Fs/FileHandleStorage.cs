using System;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Fs.Fsa;
using LibHac.Os;

namespace LibHac.Fs;

/// <summary>
/// Provides an <see cref="T:LibHac.Fs.IStorage" /> interface for interacting with an opened file from a mounted file system.
/// The caller may choose whether or not the file will be closed when the <see cref="T:LibHac.Fs.FileHandleStorage" /> is disposed.
/// </summary>
/// <remarks>Based on nnSdk 14.3.0 (FS 14.1.0)</remarks>
public class FileHandleStorage : IStorage
{
	private const long InvalidSize = -1L;

	private FileHandle _handle;

	private bool _closeFile;

	private long _size;

	private SdkMutexType _mutex;

	private FileSystemClient _fsClient;

	/// <summary>
	/// Initializes a new <see cref="T:LibHac.Fs.FileHandleStorage" /> with the provided <see cref="T:LibHac.Fs.FileHandle" />.
	/// The file will not be closed when this <see cref="T:LibHac.Fs.FileHandleStorage" /> is disposed.
	/// </summary>
	/// <param name="fsClient">The <see cref="T:LibHac.Fs.FileSystemClient" /> of the provided <see cref="T:LibHac.Fs.FileHandle" />.</param>
	/// <param name="handle">The handle of the file to use.</param>
	public FileHandleStorage(FileSystemClient fsClient, FileHandle handle)
		: this(fsClient, handle, closeFile: false)
	{
	}

	/// <summary>
	/// Initializes a new <see cref="T:LibHac.Fs.FileHandleStorage" /> with the provided <see cref="T:LibHac.Fs.FileHandle" />.
	/// </summary>
	/// <param name="fsClient">The <see cref="T:LibHac.Fs.FileSystemClient" /> of the provided <see cref="T:LibHac.Fs.FileHandle" />.</param>
	/// <param name="handle">The handle of the file to use.</param>
	/// <param name="closeFile">Should <paramref name="handle" /> be closed when this
	/// <see cref="T:LibHac.Fs.FileHandleStorage" /> is disposed?</param>
	public FileHandleStorage(FileSystemClient fsClient, FileHandle handle, bool closeFile)
	{
		_fsClient = fsClient;
		_handle = handle;
		_closeFile = closeFile;
		_size = -1L;
		_mutex = new SdkMutexType();
	}

	public override void Dispose()
	{
		if (_closeFile)
		{
			_fsClient.CloseFile(_handle);
			_closeFile = false;
			_handle = default(FileHandle);
		}
		base.Dispose();
	}

	public override Result Read(long offset, global::System.Span<byte> destination)
	{
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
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
			result = IStorage.CheckAccessRange(offset, destination.Length, _size);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			FileSystemClient fsClient = _fsClient;
			FileHandle handle = _handle;
			global::System.Span<byte> destination2 = destination;
			ReadOption option = ReadOption.None;
			return fsClient.ReadFile(handle, offset, destination2, in option);
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public override Result Write(long offset, global::System.ReadOnlySpan<byte> source)
	{
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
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
			result = IStorage.CheckAccessRange(offset, source.Length, _size);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			FileSystemClient fsClient = _fsClient;
			FileHandle handle = _handle;
			global::System.ReadOnlySpan<byte> source2 = source;
			WriteOption option = WriteOption.None;
			return fsClient.WriteFile(handle, offset, source2, in option);
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public override Result Flush()
	{
		return _fsClient.FlushFile(_handle);
	}

	public override Result GetSize(out long size)
	{
		UnsafeHelpers.SkipParamInit<long>(out size);
		Result result = UpdateSize();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		size = _size;
		return Result.Success;
	}

	public override Result SetSize(long size)
	{
		_size = -1L;
		return _fsClient.SetFileSize(_handle, size);
	}

	public override Result OperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
	{
		if (operationId != OperationId.QueryRange)
		{
			return ResultFs.UnsupportedOperateRangeForFileHandleStorage.Log();
		}
		if (outBuffer.Length != global::System.Runtime.CompilerServices.Unsafe.SizeOf<QueryRangeInfo>())
		{
			return ResultFs.InvalidSize.Log();
		}
		Result result = _fsClient.QueryRange(out SpanHelpers.AsStruct<QueryRangeInfo>(outBuffer), _handle, offset, size);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	private Result UpdateSize()
	{
		if (_size != -1)
		{
			return Result.Success;
		}
		long size;
		Result fileSize = _fsClient.GetFileSize(out size, _handle);
		if (fileSize.IsFailure())
		{
			return fileSize.Miss();
		}
		_size = size;
		return Result.Success;
	}
}
