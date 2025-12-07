using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.FsSystem;
using LibHac.Os;

namespace LibHac.FsSrv.Impl;

/// <summary>
/// Holds the <see cref="T:LibHac.FsSystem.ISaveDataExtraDataAccessor" />s for opened save data file systems.
/// </summary>
/// <remarks>Based on nnSdk 17.5.0 (FS 17.0.0)</remarks>
public class SaveDataExtraDataAccessorCacheManager : ISaveDataExtraDataAccessorObserver, global::System.IDisposable
{
	/// <summary>
	/// Holds a single cached extra data accessor identified by its save data ID and save data space ID.
	/// </summary>
	/// <remarks>Based on nnSdk 17.5.0 (FS 17.0.0)</remarks>
	[NonCopyable]
	private struct Cache : global::System.IDisposable
	{
		private WeakRef<ISaveDataExtraDataAccessor> _accessor;

		private readonly SaveDataSpaceId _spaceId;

		private readonly ulong _saveDataId;

		public Cache([In][RequiresLocation] ref SharedRef<ISaveDataExtraDataAccessor> accessor, SaveDataSpaceId spaceId, ulong saveDataId)
		{
			_accessor = new WeakRef<ISaveDataExtraDataAccessor>(ref accessor);
			_spaceId = spaceId;
			_saveDataId = saveDataId;
		}

		public void Dispose()
		{
			_accessor.Destroy();
		}

		public bool Contains(SaveDataSpaceId spaceId, ulong saveDataId)
		{
			if (_spaceId == spaceId)
			{
				return _saveDataId == saveDataId;
			}
			return false;
		}

		public SharedRef<ISaveDataExtraDataAccessor> Lock()
		{
			return _accessor.Lock();
		}
	}

	private LinkedList<Cache> _accessorList;

	private SdkRecursiveMutexType _mutex;

	public SaveDataExtraDataAccessorCacheManager()
	{
		_accessorList = new LinkedList<Cache>();
		_mutex = new SdkRecursiveMutexType();
	}

	public void Dispose()
	{
		ScopedLock<SdkRecursiveMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			for (LinkedListNode<Cache> first = _accessorList.First; first != null; first = _accessorList.First)
			{
				ref Cache valueRef = ref first.ValueRef;
				_accessorList.Remove(first);
				valueRef.Dispose();
			}
			_accessorList.Clear();
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public Result Register([In][RequiresLocation] ref SharedRef<ISaveDataExtraDataAccessor> accessor, SaveDataSpaceId spaceId, ulong saveDataId)
	{
		accessor.Get.RegisterExtraDataAccessorObserver(this, spaceId, saveDataId);
		LinkedListNode<Cache> val = new LinkedListNode<Cache>(new Cache(ref accessor, spaceId, saveDataId));
		ScopedLock<SdkRecursiveMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			UnregisterImpl(spaceId, saveDataId);
			_accessorList.AddLast(val);
			return Result.Success;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public void Unregister(SaveDataSpaceId spaceId, ulong saveDataId)
	{
		ScopedLock<SdkRecursiveMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			UnregisterImpl(spaceId, saveDataId);
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	private void UnregisterImpl(SaveDataSpaceId spaceId, ulong saveDataId)
	{
		for (LinkedListNode<Cache> val = _accessorList.First; val != null; val = val.Next)
		{
			if (val.ValueRef.Contains(spaceId, saveDataId))
			{
				_accessorList.Remove(val);
				break;
			}
		}
	}

	public Result GetCache(ref SharedRef<ISaveDataExtraDataAccessor> outAccessor, SaveDataSpaceId spaceId, ulong saveDataId)
	{
		ScopedLock<SdkRecursiveMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			LinkedListNode<Cache> val = _accessorList.First;
			while (true)
			{
				if (val == null)
				{
					return ResultFs.TargetNotFound.Log();
				}
				if (val.ValueRef.Contains(spaceId, saveDataId))
				{
					break;
				}
				val = val.Next;
			}
			using SharedRef<ISaveDataExtraDataAccessor> sharedRef = val.ValueRef.Lock();
			if (!sharedRef.HasValue)
			{
				return ResultFs.TargetNotFound.Log();
			}
			outAccessor.SetByMove(ref sharedRef.Ref);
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
}
