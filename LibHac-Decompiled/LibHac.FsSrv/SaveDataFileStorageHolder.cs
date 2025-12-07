using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.Os;
using LibHac.Util;

namespace LibHac.FsSrv;

/// <summary>
/// Holds references to any open shared save data image files.
/// </summary>
/// <remarks>Based on nnSdk 13.4.0 (FS 13.1.0)</remarks>
public class SaveDataFileStorageHolder
{
	[NonCopyable]
	private struct Entry
	{
		private SharedRef<SaveDataOpenTypeSetFileStorage> _storage;

		private SaveDataSpaceId _spaceId;

		private ulong _saveDataId;

		public Entry([In][RequiresLocation] ref SharedRef<SaveDataOpenTypeSetFileStorage> storage, SaveDataSpaceId spaceId, ulong saveDataId)
		{
			_storage = SharedRef<SaveDataOpenTypeSetFileStorage>.CreateCopy(ref storage);
			_spaceId = spaceId;
			_saveDataId = saveDataId;
		}

		public void Dispose()
		{
			_storage.Destroy();
		}

		public bool Contains(SaveDataSpaceId spaceId, ulong saveDataId)
		{
			if (_spaceId == spaceId)
			{
				return _saveDataId == saveDataId;
			}
			return false;
		}

		public SharedRef<SaveDataOpenTypeSetFileStorage> GetStorage()
		{
			return SharedRef<SaveDataOpenTypeSetFileStorage>.CreateCopy(ref _storage);
		}
	}

	private LinkedList<Entry> _entryList;

	private FileSystemServer _fsServer;

	private ref SaveDataSharedFileStorageGlobals Globals => ref _fsServer.Globals.SaveDataSharedFileStorage;

	public SaveDataFileStorageHolder(FileSystemServer fsServer)
	{
		_fsServer = fsServer;
		_entryList = new LinkedList<Entry>();
	}

	public void Dispose()
	{
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref Globals.Mutex);
		try
		{
			for (LinkedListNode<Entry> first = _entryList.First; first != null; first = _entryList.First)
			{
				ref Entry valueRef = ref first.ValueRef;
				_entryList.Remove(first);
				valueRef.Dispose();
			}
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public Result OpenSaveDataStorage(ref SharedRef<IStorage> outSaveDataStorage, [In][RequiresLocation] ref SharedRef<IFileSystem> baseFileSystem, SaveDataSpaceId spaceId, ulong saveDataId, OpenMode mode, Optional<SaveDataOpenTypeSetFileStorage.OpenType> type)
	{
		Array18<byte> buffer = default(Array18<byte>);
		global::System.Runtime.CompilerServices.Unsafe.SkipInit<Array18<byte>>(ref buffer);
		Path path = new Path();
		try
		{
			Result result = PathFunctions.SetUpFixedPathSaveId(ref path.Ref(), _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array18<byte>, byte>(ref buffer, 18), saveDataId);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			if (!type.HasValue)
			{
				using (SharedRef<FileStorageBasedFileSystem> sharedRef = new SharedRef<FileStorageBasedFileSystem>(new FileStorageBasedFileSystem()))
				{
					result = sharedRef.Get.Initialize(ref baseFileSystem, ref path, mode);
					if (result.IsFailure())
					{
						return result.Miss();
					}
					outSaveDataStorage.SetByMove(ref sharedRef.Ref);
					return Result.Success;
				}
			}
			ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref Globals.Mutex);
			try
			{
				SharedRef<SaveDataOpenTypeSetFileStorage> storage = GetStorage(spaceId, saveDataId);
				try
				{
					if (storage.HasValue)
					{
						result = storage.Get.SetOpenType(type.ValueRo);
						if (result.IsFailure())
						{
							return result.Miss();
						}
					}
					else
					{
						storage.Reset(new SaveDataOpenTypeSetFileStorage(_fsServer, spaceId, saveDataId));
						result = storage.Get.Initialize(ref baseFileSystem, ref path, mode, type.ValueRo);
						if (result.IsFailure())
						{
							return result.Miss();
						}
						result = Register(ref storage, spaceId, saveDataId);
						if (result.IsFailure())
						{
							return result.Miss();
						}
					}
					outSaveDataStorage.Reset(new SaveDataSharedFileStorage(ref storage, type.ValueRo));
					return Result.Success;
				}
				finally
				{
					((global::System.IDisposable)storage).Dispose();
				}
			}
			finally
			{
				scopedLock.Dispose();
			}
		}
		finally
		{
			path.Dispose();
		}
	}

	public Result Register([In][RequiresLocation] ref SharedRef<SaveDataOpenTypeSetFileStorage> storage, SaveDataSpaceId spaceId, ulong saveDataId)
	{
		_entryList.AddLast(new Entry(ref storage, spaceId, saveDataId));
		return Result.Success;
	}

	public SharedRef<SaveDataOpenTypeSetFileStorage> GetStorage(SaveDataSpaceId spaceId, ulong saveDataId)
	{
		for (LinkedListNode<Entry> val = _entryList.First; val != null; val = val.Next)
		{
			if (val.ValueRef.Contains(spaceId, saveDataId))
			{
				return val.ValueRef.GetStorage();
			}
		}
		return default(SharedRef<SaveDataOpenTypeSetFileStorage>);
	}

	public void Unregister(SaveDataSpaceId spaceId, ulong saveDataId)
	{
		for (LinkedListNode<Entry> val = _entryList.First; val != null; val = val.Next)
		{
			if (val.ValueRef.Contains(spaceId, saveDataId))
			{
				ref Entry valueRef = ref val.ValueRef;
				_entryList.Remove(val);
				valueRef.Dispose();
			}
		}
	}
}
