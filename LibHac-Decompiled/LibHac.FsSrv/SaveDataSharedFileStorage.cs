using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Os;

namespace LibHac.FsSrv;

/// <summary>
/// Handles sharing a save data file storage between an internal save data file system
/// and a normal save data file system.
/// </summary>
/// <remarks>
/// During save data import/export a save data image is opened as an "internal file system".
/// This file system allows access to portions of a save data image via an emulated file system
/// with different portions being represented as individual files. This class allows simultaneous
/// read-only access to a save data image via a normal save data file system and an internal file system.
/// Once an internal file system is opened, it will be considered valid until the save data image is
/// written to via the normal file system, at which point any accesses via the internal file system will
/// return <see cref="P:LibHac.Fs.ResultFs.SaveDataPorterInvalidated" />
/// <para>Based on nnSdk 13.4.0 (FS 13.1.0)</para>
/// </remarks>
public class SaveDataSharedFileStorage : IStorage
{
	private SharedRef<SaveDataOpenTypeSetFileStorage> _baseStorage;

	private SaveDataOpenTypeSetFileStorage.OpenType _type;

	public SaveDataSharedFileStorage([In][RequiresLocation] ref SharedRef<SaveDataOpenTypeSetFileStorage> baseStorage, SaveDataOpenTypeSetFileStorage.OpenType type)
	{
		_baseStorage = SharedRef<SaveDataOpenTypeSetFileStorage>.CreateCopy(ref baseStorage);
		_type = type;
	}

	public override void Dispose()
	{
		if (_baseStorage.HasValue)
		{
			_baseStorage.Get.UnsetOpenType(_type);
		}
		_baseStorage.Destroy();
		base.Dispose();
	}

	private Result AccessCheck(bool isWriteAccess)
	{
		if (_type == SaveDataOpenTypeSetFileStorage.OpenType.Internal)
		{
			if (_baseStorage.Get.IsInternalStorageInvalidated())
			{
				return ResultFs.SaveDataPorterInvalidated.Log();
			}
		}
		else if (_type == SaveDataOpenTypeSetFileStorage.OpenType.Normal && isWriteAccess)
		{
			_baseStorage.Get.InvalidateInternalStorage();
		}
		return Result.Success;
	}

	public override Result Read(long offset, global::System.Span<byte> destination)
	{
		UniqueLockRef<SdkMutexType> @lock = _baseStorage.Get.GetLock();
		try
		{
			Result result = AccessCheck(isWriteAccess: false);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return _baseStorage.Get.Read(offset, destination);
		}
		finally
		{
			@lock.Dispose();
		}
	}

	public override Result Write(long offset, global::System.ReadOnlySpan<byte> source)
	{
		UniqueLockRef<SdkMutexType> @lock = _baseStorage.Get.GetLock();
		try
		{
			Result result = AccessCheck(isWriteAccess: true);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return _baseStorage.Get.Write(offset, source);
		}
		finally
		{
			@lock.Dispose();
		}
	}

	public override Result SetSize(long size)
	{
		UniqueLockRef<SdkMutexType> @lock = _baseStorage.Get.GetLock();
		try
		{
			Result result = AccessCheck(isWriteAccess: true);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return _baseStorage.Get.SetSize(size);
		}
		finally
		{
			@lock.Dispose();
		}
	}

	public override Result GetSize(out long size)
	{
		global::System.Runtime.CompilerServices.Unsafe.SkipInit<long>(ref size);
		UniqueLockRef<SdkMutexType> @lock = _baseStorage.Get.GetLock();
		try
		{
			Result result = AccessCheck(isWriteAccess: false);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return _baseStorage.Get.GetSize(out size);
		}
		finally
		{
			@lock.Dispose();
		}
	}

	public override Result Flush()
	{
		UniqueLockRef<SdkMutexType> @lock = _baseStorage.Get.GetLock();
		try
		{
			Result result = AccessCheck(isWriteAccess: true);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return _baseStorage.Get.Flush();
		}
		finally
		{
			@lock.Dispose();
		}
	}

	public override Result OperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
	{
		UniqueLockRef<SdkMutexType> @lock = _baseStorage.Get.GetLock();
		try
		{
			Result result = AccessCheck(isWriteAccess: true);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return _baseStorage.Get.OperateRange(outBuffer, operationId, offset, size, inBuffer);
		}
		finally
		{
			@lock.Dispose();
		}
	}
}
