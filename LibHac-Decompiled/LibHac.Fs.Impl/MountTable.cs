using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Diag;
using LibHac.Os;
using LibHac.Util;

namespace LibHac.Fs.Impl;

/// <summary>
/// Holds a list of <see cref="T:LibHac.Fs.Impl.FileSystemAccessor" />s that are indexed by their name.
/// These may be retrieved or removed using their name as a key.
/// </summary>
/// <remarks>Based on nnSdk 13.4.0 (FS 13.1.0)</remarks>
internal class MountTable : global::System.IDisposable
{
	private LinkedList<FileSystemAccessor> _fileSystemList;

	private SdkMutexType _mutex;

	private FileSystemClient _fsClient;

	public MountTable(FileSystemClient fsClient)
	{
		_fileSystemList = new LinkedList<FileSystemAccessor>();
		_mutex = new SdkMutexType();
		_fsClient = fsClient;
	}

	public void Dispose()
	{
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			for (LinkedListNode<FileSystemAccessor> first = _fileSystemList.First; first != null; first = _fileSystemList.First)
			{
				FileSystemAccessor value = first.Value;
				_fileSystemList.Remove(first);
				value?.Dispose();
			}
			_fileSystemList = null;
			_fsClient = null;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	private static bool Matches(FileSystemAccessor accessor, U8Span name)
	{
		U8Span value = accessor.GetName();
		return StringUtils.Compare(value, name, global::System.Runtime.CompilerServices.Unsafe.SizeOf<MountName>()) == 0;
	}

	public Result Mount(ref UniqueRef<FileSystemAccessor> fileSystem)
	{
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			if (!CanAcceptMountName(fileSystem.Get.GetName()))
			{
				return ResultFs.MountNameAlreadyExists.Log();
			}
			_fileSystemList.AddLast(fileSystem.Release());
			return Result.Success;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public Result Find(out FileSystemAccessor accessor, U8Span name)
	{
		UnsafeHelpers.SkipParamInit<FileSystemAccessor>(out accessor);
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			for (LinkedListNode<FileSystemAccessor> val = _fileSystemList.First; val != null; val = val.Next)
			{
				if (Matches(val.Value, name))
				{
					accessor = val.Value;
					return Result.Success;
				}
			}
			return ResultFs.NotMounted.Log();
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public void Unmount(U8Span name)
	{
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			for (LinkedListNode<FileSystemAccessor> val = _fileSystemList.First; val != null; val = val.Next)
			{
				if (Matches(val.Value, name))
				{
					_fileSystemList.Remove(val);
					val.Value.Dispose();
					return;
				}
			}
			_fsClient.Impl.LogErrorMessage(ResultFs.NotMounted.Value, "Error: Unmount failed because the mount name was not mounted. The mount name is \"{0}\".\n", ((object)name).ToString());
			Abort.DoAbortUnlessSuccess(ResultFs.NotMounted.Value);
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	private bool CanAcceptMountName(U8Span name)
	{
		for (LinkedListNode<FileSystemAccessor> val = _fileSystemList.First; val != null; val = val.Next)
		{
			if (Matches(val.Value, name))
			{
				return false;
			}
		}
		return true;
	}
}
