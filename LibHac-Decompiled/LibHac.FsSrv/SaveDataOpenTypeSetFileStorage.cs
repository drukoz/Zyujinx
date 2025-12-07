using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Diag;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.Os;

namespace LibHac.FsSrv;

/// <summary>
/// Provides access to a save data file from the provided <see cref="T:LibHac.Fs.Fsa.IFileSystem" />
/// via an <see cref="T:LibHac.Fs.IStorage" /> interface.
/// This class keeps track of which types of save data file systems have been opened from the save data file.
/// Only one of each file system type can be opened at the same time.
/// </summary>
/// <remarks>Based on nnSdk 13.4.0 (FS 13.1.0)</remarks>
public class SaveDataOpenTypeSetFileStorage : FileStorageBasedFileSystem
{
	public enum OpenType
	{
		None,
		Normal,
		Internal
	}

	private bool _isNormalStorageOpened;

	private bool _isInternalStorageOpened;

	private bool _isInternalStorageInvalidated;

	private SaveDataSpaceId _spaceId;

	private ulong _saveDataId;

	private SdkMutexType _mutex;

	private FileSystemServer _fsServer;

	private ref SaveDataSharedFileStorageGlobals Globals => ref _fsServer.Globals.SaveDataSharedFileStorage;

	public SaveDataOpenTypeSetFileStorage(FileSystemServer fsServer, SaveDataSpaceId spaceId, ulong saveDataId)
	{
		_fsServer = fsServer;
		_spaceId = spaceId;
		_saveDataId = saveDataId;
		_mutex = new SdkMutexType();
	}

	public Result Initialize([In][RequiresLocation] ref SharedRef<IFileSystem> baseFileSystem, [In][RequiresLocation] ref Path path, OpenMode mode, OpenType type)
	{
		Result result = Initialize(ref baseFileSystem, ref path, mode);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return SetOpenType(type);
	}

	public Result SetOpenType(OpenType type)
	{
		switch (type)
		{
		case OpenType.Normal:
			if (_isNormalStorageOpened)
			{
				return ResultFs.TargetLocked.Log();
			}
			_isNormalStorageOpened = true;
			return Result.Success;
		case OpenType.Internal:
			if (_isInternalStorageOpened)
			{
				return ResultFs.TargetLocked.Log();
			}
			_isInternalStorageOpened = true;
			_isInternalStorageInvalidated = false;
			return Result.Success;
		default:
			Abort.UnexpectedDefault("SetOpenType");
			return Result.Success;
		}
	}

	public void UnsetOpenType(OpenType type)
	{
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref Globals.Mutex);
		try
		{
			switch (type)
			{
			case OpenType.Normal:
				_isNormalStorageOpened = false;
				break;
			case OpenType.Internal:
				_isInternalStorageOpened = false;
				break;
			}
			if (!IsOpened())
			{
				Globals.SaveDataFileStorageHolder.Unregister(_spaceId, _saveDataId);
			}
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public void InvalidateInternalStorage()
	{
		_isInternalStorageInvalidated = true;
	}

	public bool IsInternalStorageInvalidated()
	{
		return _isInternalStorageInvalidated;
	}

	public bool IsOpened()
	{
		if (!_isNormalStorageOpened)
		{
			return _isInternalStorageOpened;
		}
		return true;
	}

	public UniqueLockRef<SdkMutexType> GetLock()
	{
		return new UniqueLockRef<SdkMutexType>(ref _mutex);
	}
}
