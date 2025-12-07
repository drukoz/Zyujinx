using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.FsSystem;
using LibHac.Os;

namespace LibHac.FsSrv.Impl;

/// <summary>
/// Manages a list of cached save data file systems. Each file system is registered and retrieved
/// based on its save data ID and save data space ID.
/// </summary>
/// <remarks>Based on nnSdk 17.5.0 (FS 17.0.0)</remarks>
public class SaveDataFileSystemCacheManager : global::System.IDisposable
{
	[NonCopyable]
	private struct Cache
	{
		private SharedRef<ISaveDataFileSystem> _fileSystem;

		private ulong _saveDataId;

		private SaveDataSpaceId _spaceId;

		public void Dispose()
		{
			_fileSystem.Destroy();
		}

		public bool IsCached(SaveDataSpaceId spaceId, ulong saveDataId)
		{
			if (_fileSystem.HasValue && _spaceId == spaceId)
			{
				return _saveDataId == saveDataId;
			}
			return false;
		}

		public SharedRef<ISaveDataFileSystem> Move()
		{
			return SharedRef<ISaveDataFileSystem>.CreateMove(ref _fileSystem);
		}

		public void Register([In][RequiresLocation] ref SharedRef<ISaveDataFileSystem> fileSystem, SaveDataSpaceId spaceId, ulong saveDataId)
		{
			_fileSystem.SetByCopy(ref fileSystem);
			_spaceId = spaceId;
			_saveDataId = saveDataId;
		}

		public void Unregister()
		{
			_fileSystem.Reset();
		}
	}

	private SdkRecursiveMutexType _mutex;

	private Cache[] _cachedFileSystems;

	private int _maxCachedFileSystemCount;

	private int _nextCacheIndex;

	public SaveDataFileSystemCacheManager()
	{
		_mutex = new SdkRecursiveMutexType();
	}

	public void Dispose()
	{
		Cache[] array = Shared.Move(ref _cachedFileSystems);
		if (array != null)
		{
			for (int i = 0; i < array.Length; i++)
			{
				array[i].Dispose();
			}
		}
	}

	public Result Initialize(int maxCacheCount)
	{
		ScopedLock<SdkRecursiveMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			_maxCachedFileSystemCount = maxCacheCount;
			if (maxCacheCount > 0)
			{
				_cachedFileSystems = new Cache[maxCacheCount];
			}
			return Result.Success;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public UniqueLockRef<SdkRecursiveMutexType> GetScopedLock()
	{
		return new UniqueLockRef<SdkRecursiveMutexType>(ref _mutex);
	}

	public bool GetCache(ref SharedRef<ISaveDataFileSystem> outFileSystem, SaveDataSpaceId spaceId, ulong saveDataId)
	{
		ScopedLock<SdkRecursiveMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			for (int i = 0; i < _maxCachedFileSystemCount; i++)
			{
				if (_cachedFileSystems[i].IsCached(spaceId, saveDataId))
				{
					using (SharedRef<ISaveDataFileSystem> sharedRef = _cachedFileSystems[i].Move())
					{
						outFileSystem.SetByMove(ref sharedRef.Ref);
						return true;
					}
				}
			}
			return false;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public void Register(ref SharedRef<ISaveDataFileSystem> fileSystem, SaveDataSpaceId spaceId, ulong saveDataId)
	{
		if (_maxCachedFileSystemCount <= 0)
		{
			return;
		}
		if (!fileSystem.Get.IsSaveDataFileSystemCacheEnabled())
		{
			ScopedLock<SdkRecursiveMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
			try
			{
				fileSystem.Reset();
				return;
			}
			finally
			{
				scopedLock.Dispose();
			}
		}
		if (spaceId == SaveDataSpaceId.SdSystem)
		{
			ScopedLock<SdkRecursiveMutexType> scopedLock2 = ScopedLock.Lock(ref _mutex);
			try
			{
				fileSystem.Reset();
				return;
			}
			finally
			{
				scopedLock2.Dispose();
			}
		}
		if (!fileSystem.Get.RollbackOnlyModified().IsSuccess())
		{
			return;
		}
		ScopedLock<SdkRecursiveMutexType> scopedLock3 = ScopedLock.Lock(ref _mutex);
		try
		{
			_cachedFileSystems[_nextCacheIndex].Register(ref fileSystem, spaceId, saveDataId);
			_nextCacheIndex = (_nextCacheIndex + 1) % _maxCachedFileSystemCount;
		}
		finally
		{
			scopedLock3.Dispose();
		}
	}

	public void Unregister(SaveDataSpaceId spaceId, ulong saveDataId)
	{
		ScopedLock<SdkRecursiveMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			for (int i = 0; i < _maxCachedFileSystemCount; i++)
			{
				if (_cachedFileSystems[i].IsCached(spaceId, saveDataId))
				{
					_cachedFileSystems[i].Unregister();
				}
			}
		}
		finally
		{
			scopedLock.Dispose();
		}
	}
}
