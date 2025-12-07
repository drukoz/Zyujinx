using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Diag;
using LibHac.Fs.Fsa;
using LibHac.Fs.Shim;
using LibHac.FsSrv.Sf;
using LibHac.Os;
using LibHac.Util;

namespace LibHac.Fs.Impl;

/// <summary>
/// Provides access to a mounted <see cref="T:LibHac.Fs.Fsa.IFileSystem" /> and contains metadata and objects related to it.
/// This data includes the mount name, open files and directories, whether the access log is enabled for this file
/// system, whether caching is being used, how to get a save file system's <see cref="T:LibHac.Fs.SaveDataAttribute" /> and
/// the target used to include a save file system in a multi-commit operation.
/// </summary>
/// <remarks>Based on nnSdk 13.4.0 (FS 13.1.0)</remarks>
internal class FileSystemAccessor : global::System.IDisposable
{
	private const string EmptyMountNameMessage = "Error: Mount failed because the mount name was empty.\n";

	private const string TooLongMountNameMessage = "Error: Mount failed because the mount name was too long. The mount name was \"{0}\".\n";

	private const string FileNotClosedMessage = "Error: Unmount failed because not all files were closed.\n";

	private const string DirectoryNotClosedMessage = "Error: Unmount failed because not all directories were closed.\n";

	private const string InvalidFsEntryObjectMessage = "Invalid file or directory object.";

	private MountName _mountName;

	private UniqueRef<LibHac.Fs.Fsa.IFileSystem> _fileSystem;

	private LinkedList<FileAccessor> _openFiles;

	private LinkedList<DirectoryAccessor> _openDirectories;

	private SdkMutexType _openListLock;

	private SdkMutexType _getFsAttributeLock;

	private UniqueRef<ICommonMountNameGenerator> _mountNameGenerator;

	private UniqueRef<ISaveDataAttributeGetter> _saveDataAttributeGetter;

	private bool _isAccessLogEnabled;

	private bool _isDataCacheAttachable;

	private bool _isPathCacheAttachable;

	private bool _isPathCacheAttached;

	private IMultiCommitTarget _multiCommitTarget;

	private PathFlags _pathFlags;

	private Optional<FileSystemAttribute> _fsAttribute;

	private IStorage _storageForPurgeFileDataCache;

	[field: CompilerGenerated]
	internal HorizonClient Hos
	{
		[CompilerGenerated]
		get;
	}

	/// <summary>"<c>$fs</c>"</summary>
	private static global::System.ReadOnlySpan<byte> LogFsModuleName => (global::System.ReadOnlySpan<byte>)new byte[3] { 36, 102, 115 };

	/// <summary>"<c>------ FS ERROR INFORMATION ------\n</c>"</summary>
	private static global::System.ReadOnlySpan<byte> LogFsErrorInfo => (global::System.ReadOnlySpan<byte>)new byte[35]
	{
		45, 45, 45, 45, 45, 45, 32, 70, 83, 32,
		69, 82, 82, 79, 82, 32, 73, 78, 70, 79,
		82, 77, 65, 84, 73, 79, 78, 32, 45, 45,
		45, 45, 45, 45, 10
	};

	/// <summary>"<c>Error: File not closed</c>"</summary>
	private static global::System.ReadOnlySpan<byte> LogFileNotClosed => (global::System.ReadOnlySpan<byte>)new byte[22]
	{
		69, 114, 114, 111, 114, 58, 32, 70, 105, 108,
		101, 32, 110, 111, 116, 32, 99, 108, 111, 115,
		101, 100
	};

	/// <summary>"<c>Error: Directory not closed</c>"</summary>
	private static global::System.ReadOnlySpan<byte> LogDirectoryNotClosed => (global::System.ReadOnlySpan<byte>)new byte[27]
	{
		69, 114, 114, 111, 114, 58, 32, 68, 105, 114,
		101, 99, 116, 111, 114, 121, 32, 110, 111, 116,
		32, 99, 108, 111, 115, 101, 100
	};

	/// <summary>"<c> (mount_name: "</c>"</summary>
	private static global::System.ReadOnlySpan<byte> LogMountName => (global::System.ReadOnlySpan<byte>)new byte[15]
	{
		32, 40, 109, 111, 117, 110, 116, 95, 110, 97,
		109, 101, 58, 32, 34
	};

	/// <summary>"<c>", count: </c>"</summary>
	private static global::System.ReadOnlySpan<byte> LogCount => (global::System.ReadOnlySpan<byte>)new byte[10] { 34, 44, 32, 99, 111, 117, 110, 116, 58, 32 };

	/// <summary>"<c>)\n</c>"</summary>
	public static global::System.ReadOnlySpan<byte> LogLineEnd => (global::System.ReadOnlySpan<byte>)new byte[2] { 41, 10 };

	/// <summary>"<c> | </c>"</summary>
	public static global::System.ReadOnlySpan<byte> LogOrOperator => (global::System.ReadOnlySpan<byte>)new byte[3] { 32, 124, 32 };

	/// <summary>"<c>OpenMode_Read</c>"</summary>
	private static global::System.ReadOnlySpan<byte> LogOpenModeRead => (global::System.ReadOnlySpan<byte>)new byte[13]
	{
		79, 112, 101, 110, 77, 111, 100, 101, 95, 82,
		101, 97, 100
	};

	/// <summary>"<c>OpenMode_Write</c>"</summary>
	private static global::System.ReadOnlySpan<byte> LogOpenModeWrite => (global::System.ReadOnlySpan<byte>)new byte[14]
	{
		79, 112, 101, 110, 77, 111, 100, 101, 95, 87,
		114, 105, 116, 101
	};

	/// <summary>"<c>OpenMode_AllowAppend</c>"</summary>
	private static global::System.ReadOnlySpan<byte> LogOpenModeAppend => (global::System.ReadOnlySpan<byte>)new byte[20]
	{
		79, 112, 101, 110, 77, 111, 100, 101, 95, 65,
		108, 108, 111, 119, 65, 112, 112, 101, 110, 100
	};

	/// <summary>"<c>     handle: 0x</c>"</summary>
	private static global::System.ReadOnlySpan<byte> LogHandle => (global::System.ReadOnlySpan<byte>)new byte[15]
	{
		32, 32, 32, 32, 32, 104, 97, 110, 100, 108,
		101, 58, 32, 48, 120
	};

	/// <summary>"<c>, open_mode: </c>"</summary>
	private static global::System.ReadOnlySpan<byte> LogOpenMode => (global::System.ReadOnlySpan<byte>)new byte[13]
	{
		44, 32, 111, 112, 101, 110, 95, 109, 111, 100,
		101, 58, 32
	};

	/// <summary>"<c>, size: </c>"</summary>
	private static global::System.ReadOnlySpan<byte> LogSize => (global::System.ReadOnlySpan<byte>)new byte[8] { 44, 32, 115, 105, 122, 101, 58, 32 };

	public FileSystemAccessor(HorizonClient hosClient, U8Span name, IMultiCommitTarget multiCommitTarget, ref UniqueRef<LibHac.Fs.Fsa.IFileSystem> fileSystem, ref UniqueRef<ICommonMountNameGenerator> mountNameGenerator, ref UniqueRef<ISaveDataAttributeGetter> saveAttributeGetter)
	{
		Hos = hosClient;
		_fileSystem = new UniqueRef<LibHac.Fs.Fsa.IFileSystem>(ref fileSystem);
		_openFiles = new LinkedList<FileAccessor>();
		_openDirectories = new LinkedList<DirectoryAccessor>();
		_openListLock = new SdkMutexType();
		_getFsAttributeLock = new SdkMutexType();
		_mountNameGenerator = new UniqueRef<ICommonMountNameGenerator>(ref mountNameGenerator);
		_saveDataAttributeGetter = new UniqueRef<ISaveDataAttributeGetter>(ref saveAttributeGetter);
		_multiCommitTarget = multiCommitTarget;
		if (name.IsEmpty())
		{
			Hos.Fs.Impl.LogErrorMessage(ResultFs.InvalidMountName.Value, "Error: Mount failed because the mount name was empty.\n");
			Abort.DoAbort(ResultFs.InvalidMountName.Value);
		}
		if (StringUtils.Copy(_mountName.Name, name, 16) > 15)
		{
			Hos.Fs.Impl.LogErrorMessage(ResultFs.InvalidMountName.Value, "Error: Mount failed because the mount name was too long. The mount name was \"{0}\".\n", ((object)name).ToString());
			Abort.DoAbort(ResultFs.InvalidMountName.Value);
		}
		if (StringUtils.Compare(global::System.Span<byte>.op_Implicit(_mountName.Name), CommonMountNames.HostRootFileSystemMountName) == 0)
		{
			_pathFlags.AllowWindowsPath();
		}
	}

	public void Dispose()
	{
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _openListLock);
		try
		{
			DumpUnclosedAccessorList(OpenMode.All, OpenDirectoryMode.All);
			if (_openFiles.Count != 0)
			{
				Hos.Fs.Impl.LogErrorMessage(ResultFs.FileNotClosed.Value, "Error: Unmount failed because not all files were closed.\n");
				Abort.DoAbort(ResultFs.FileNotClosed.Value);
			}
			if (_openDirectories.Count != 0)
			{
				Hos.Fs.Impl.LogErrorMessage(ResultFs.DirectoryNotClosed.Value, "Error: Unmount failed because not all directories were closed.\n");
				Abort.DoAbort(ResultFs.DirectoryNotClosed.Value);
			}
			if (_isPathCacheAttached)
			{
				using (Hos.Fs.Impl.LockPathBasedFileDataCacheEntries())
				{
					Hos.Fs.Impl.InvalidatePathBasedFileDataCacheEntries(this);
				}
			}
		}
		finally
		{
			scopedLock.Dispose();
		}
		_saveDataAttributeGetter.Destroy();
		_mountNameGenerator.Destroy();
		_fileSystem.Destroy();
	}

	private static void Remove<T>(LinkedList<T> list, T item)
	{
		LinkedListNode<T> val = list.Find(item);
		if (val != null)
		{
			list.Remove(val);
		}
	}

	public void SetAccessLog(bool isEnabled)
	{
		_isAccessLogEnabled = isEnabled;
	}

	public void SetFileDataCacheAttachable(bool isAttachable, IStorage storageForPurgeFileDataCache)
	{
		_isDataCacheAttachable = isAttachable;
		_storageForPurgeFileDataCache = storageForPurgeFileDataCache;
	}

	public void SetPathBasedFileDataCacheAttachable(bool isAttachable)
	{
		_isPathCacheAttachable = isAttachable;
	}

	public bool IsEnabledAccessLog()
	{
		return _isAccessLogEnabled;
	}

	public bool IsFileDataCacheAttachable()
	{
		return _isDataCacheAttachable;
	}

	public bool IsPathBasedFileDataCacheAttachable()
	{
		return _isPathCacheAttachable;
	}

	public void AttachPathBasedFileDataCache()
	{
		if (_isPathCacheAttachable)
		{
			_isPathCacheAttached = true;
		}
	}

	private Result SetUpPath(ref Path path, U8Span pathBuffer)
	{
		if (PathFormatter.IsNormalized(out var isNormalized, out var _, pathBuffer, _pathFlags).IsSuccess() && isNormalized)
		{
			path.SetShallowBuffer(pathBuffer);
		}
		else
		{
			Result result;
			if (_pathFlags.IsWindowsPathAllowed())
			{
				result = path.InitializeWithReplaceForwardSlashes(pathBuffer);
				if (result.IsFailure())
				{
					return result.Miss();
				}
			}
			else
			{
				result = path.InitializeWithReplaceBackslash(pathBuffer);
				if (result.IsFailure())
				{
					return result.Miss();
				}
			}
			result = path.Normalize(_pathFlags);
			if (result.IsFailure())
			{
				return result.Miss();
			}
		}
		if (path.GetLength() > 768)
		{
			return ResultFs.TooLongPath.Log();
		}
		return Result.Success;
	}

	public Result CreateFile(U8Span path, long size, CreateFileOptions option)
	{
		Path path2 = new Path();
		try
		{
			Result result = SetUpPath(ref path2.Ref(), path);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			if (_isPathCacheAttached)
			{
				using (Hos.Fs.Impl.LockPathBasedFileDataCacheEntries())
				{
					result = _fileSystem.Get.CreateFile(ref path2, size, option);
					if (result.IsFailure())
					{
						return result.Miss();
					}
					Hos.Fs.Impl.InvalidatePathBasedFileDataCacheEntry(this, ref path2);
				}
			}
			else
			{
				result = _fileSystem.Get.CreateFile(ref path2, size, option);
				if (result.IsFailure())
				{
					return result.Miss();
				}
			}
			return Result.Success;
		}
		finally
		{
			path2.Dispose();
		}
	}

	public Result DeleteFile(U8Span path)
	{
		Path path2 = new Path();
		try
		{
			Result result = SetUpPath(ref path2.Ref(), path);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = _fileSystem.Get.DeleteFile(ref path2);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return Result.Success;
		}
		finally
		{
			path2.Dispose();
		}
	}

	public Result CreateDirectory(U8Span path)
	{
		Path path2 = new Path();
		try
		{
			Result result = SetUpPath(ref path2.Ref(), path);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = _fileSystem.Get.CreateDirectory(ref path2);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return Result.Success;
		}
		finally
		{
			path2.Dispose();
		}
	}

	public Result DeleteDirectory(U8Span path)
	{
		Path path2 = new Path();
		try
		{
			Result result = SetUpPath(ref path2.Ref(), path);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = _fileSystem.Get.CreateDirectory(ref path2);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return Result.Success;
		}
		finally
		{
			path2.Dispose();
		}
	}

	public Result DeleteDirectoryRecursively(U8Span path)
	{
		Path path2 = new Path();
		try
		{
			Result result = SetUpPath(ref path2.Ref(), path);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = _fileSystem.Get.DeleteDirectoryRecursively(ref path2);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return Result.Success;
		}
		finally
		{
			path2.Dispose();
		}
	}

	public Result CleanDirectoryRecursively(U8Span path)
	{
		Path path2 = new Path();
		try
		{
			Result result = SetUpPath(ref path2.Ref(), path);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = _fileSystem.Get.CleanDirectoryRecursively(ref path2);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return Result.Success;
		}
		finally
		{
			path2.Dispose();
		}
	}

	public Result RenameFile(U8Span currentPath, U8Span newPath)
	{
		Path path = new Path();
		try
		{
			Result result = SetUpPath(ref path.Ref(), currentPath);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			Path path2 = new Path();
			try
			{
				result = SetUpPath(ref path2.Ref(), newPath);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				if (_isPathCacheAttached)
				{
					using (Hos.Fs.Impl.LockPathBasedFileDataCacheEntries())
					{
						result = _fileSystem.Get.RenameFile(ref path, ref path2);
						if (result.IsFailure())
						{
							return result.Miss();
						}
						Hos.Fs.Impl.InvalidatePathBasedFileDataCacheEntry(this, ref path2);
					}
				}
				else
				{
					result = _fileSystem.Get.RenameFile(ref path, ref path2);
					if (result.IsFailure())
					{
						return result.Miss();
					}
				}
				return Result.Success;
			}
			finally
			{
				path2.Dispose();
			}
		}
		finally
		{
			path.Dispose();
		}
	}

	public Result RenameDirectory(U8Span currentPath, U8Span newPath)
	{
		Path path = new Path();
		try
		{
			Result result = SetUpPath(ref path.Ref(), currentPath);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			Path path2 = new Path();
			try
			{
				result = SetUpPath(ref path2.Ref(), newPath);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				if (_isPathCacheAttached)
				{
					using (Hos.Fs.Impl.LockPathBasedFileDataCacheEntries())
					{
						result = _fileSystem.Get.RenameDirectory(ref path, ref path2);
						if (result.IsFailure())
						{
							return result.Miss();
						}
						Hos.Fs.Impl.InvalidatePathBasedFileDataCacheEntries(this);
					}
				}
				else
				{
					result = _fileSystem.Get.RenameDirectory(ref path, ref path2);
					if (result.IsFailure())
					{
						return result.Miss();
					}
				}
				return Result.Success;
			}
			finally
			{
				path2.Dispose();
			}
		}
		finally
		{
			path.Dispose();
		}
	}

	public Result GetEntryType(out DirectoryEntryType entryType, U8Span path)
	{
		UnsafeHelpers.SkipParamInit<DirectoryEntryType>(out entryType);
		Path path2 = new Path();
		try
		{
			Result result = SetUpPath(ref path2.Ref(), path);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = _fileSystem.Get.GetEntryType(out entryType, ref path2);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return Result.Success;
		}
		finally
		{
			path2.Dispose();
		}
	}

	public Result GetFreeSpaceSize(out long freeSpace, U8Span path)
	{
		UnsafeHelpers.SkipParamInit<long>(out freeSpace);
		Path path2 = new Path();
		try
		{
			Result result = SetUpPath(ref path2.Ref(), path);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = _fileSystem.Get.GetFreeSpaceSize(out freeSpace, ref path2);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return Result.Success;
		}
		finally
		{
			path2.Dispose();
		}
	}

	public Result GetTotalSpaceSize(out long totalSpace, U8Span path)
	{
		UnsafeHelpers.SkipParamInit<long>(out totalSpace);
		Path path2 = new Path();
		try
		{
			Result result = SetUpPath(ref path2.Ref(), path);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = _fileSystem.Get.GetTotalSpaceSize(out totalSpace, ref path2);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return Result.Success;
		}
		finally
		{
			path2.Dispose();
		}
	}

	public Result OpenFile(ref UniqueRef<FileAccessor> outFile, U8Span path, OpenMode mode)
	{
		Path path2 = new Path();
		try
		{
			Result result = SetUpPath(ref path2.Ref(), path);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			using UniqueRef<LibHac.Fs.Fsa.IFile> uniqueRef = default(UniqueRef<LibHac.Fs.Fsa.IFile>);
			result = _fileSystem.Get.OpenFile(ref uniqueRef.Ref, ref path2, mode);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			FileAccessor fileAccessor = new FileAccessor(Hos, ref uniqueRef.Ref, this, mode);
			ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _openListLock);
			try
			{
				_openFiles.AddLast(fileAccessor);
			}
			finally
			{
				scopedLock.Dispose();
			}
			if (_isPathCacheAttached)
			{
				if (((global::System.Enum)mode).HasFlag((global::System.Enum)OpenMode.AllowAppend))
				{
					using (Hos.Fs.Impl.LockPathBasedFileDataCacheEntries())
					{
						Hos.Fs.Impl.InvalidatePathBasedFileDataCacheEntry(this, ref path2);
					}
				}
				else
				{
					Box<FilePathHash> box = new Box<FilePathHash>();
					if (Hos.Fs.Impl.FindPathBasedFileDataCacheEntry(out box.Value, out var outHashIndex, this, ref path2))
					{
						fileAccessor.SetFilePathHash(box, outHashIndex);
					}
				}
			}
			outFile.Reset(fileAccessor);
			return Result.Success;
		}
		finally
		{
			path2.Dispose();
		}
	}

	public Result OpenDirectory(ref UniqueRef<DirectoryAccessor> outDirectory, U8Span path, OpenDirectoryMode mode)
	{
		Path path2 = new Path();
		try
		{
			Result result = SetUpPath(ref path2.Ref(), path);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			using UniqueRef<LibHac.Fs.Fsa.IDirectory> uniqueRef = default(UniqueRef<LibHac.Fs.Fsa.IDirectory>);
			result = _fileSystem.Get.OpenDirectory(ref uniqueRef.Ref, ref path2, mode);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			DirectoryAccessor directoryAccessor = new DirectoryAccessor(ref uniqueRef.Ref, this);
			ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _openListLock);
			try
			{
				_openDirectories.AddLast(directoryAccessor);
			}
			finally
			{
				scopedLock.Dispose();
			}
			outDirectory.Reset(directoryAccessor);
			return Result.Success;
		}
		finally
		{
			path2.Dispose();
		}
	}

	public Result Commit()
	{
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _openListLock);
		try
		{
			DumpUnclosedAccessorList(OpenMode.Write, (OpenDirectoryMode)0);
			if (HasOpenWriteModeFiles(_openFiles))
			{
				return ResultFs.WriteModeFileNotClosed.Log();
			}
		}
		finally
		{
			scopedLock.Dispose();
		}
		return _fileSystem.Get.Commit();
		[CompilerGenerated]
		static bool HasOpenWriteModeFiles(LinkedList<FileAccessor> list)
		{
			for (LinkedListNode<FileAccessor> val = list.First; val != null; val = val.Next)
			{
				if (((global::System.Enum)val.Value.GetOpenMode()).HasFlag((global::System.Enum)OpenMode.Write))
				{
					return true;
				}
			}
			return false;
		}
	}

	public Result GetFileTimeStampRaw(out FileTimeStampRaw timeStamp, U8Span path)
	{
		UnsafeHelpers.SkipParamInit<FileTimeStampRaw>(out timeStamp);
		Path path2 = new Path();
		try
		{
			Result result = SetUpPath(ref path2.Ref(), path);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = _fileSystem.Get.GetFileTimeStampRaw(out timeStamp, ref path2);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return Result.Success;
		}
		finally
		{
			path2.Dispose();
		}
	}

	public Result GetFileSystemAttribute(out FileSystemAttribute outAttribute)
	{
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _getFsAttributeLock);
		try
		{
			if (_fsAttribute.HasValue)
			{
				outAttribute = _fsAttribute.Value;
			}
			else
			{
				Result fileSystemAttribute = _fileSystem.Get.GetFileSystemAttribute(out outAttribute);
				if (fileSystemAttribute.IsFailure())
				{
					return fileSystemAttribute.Miss();
				}
				_fsAttribute.Set(in outAttribute);
			}
			return Result.Success;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public Result QueryEntry(global::System.Span<byte> outBuffer, global::System.ReadOnlySpan<byte> inBuffer, QueryId queryId, U8Span path)
	{
		Path path2 = new Path();
		try
		{
			Result result = SetUpPath(ref path2.Ref(), path);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = _fileSystem.Get.QueryEntry(outBuffer, inBuffer, queryId, ref path2);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return Result.Success;
		}
		finally
		{
			path2.Dispose();
		}
	}

	public void PurgeFileDataCache(FileDataCacheAccessor accessor)
	{
		accessor.Purge(_storageForPurgeFileDataCache);
	}

	public U8Span GetName()
	{
		return new U8Span(global::System.Span<byte>.op_Implicit(_mountName.Name));
	}

	public Result GetCommonMountName(global::System.Span<byte> nameBuffer)
	{
		if (!_mountNameGenerator.HasValue)
		{
			return ResultFs.PreconditionViolation.Log();
		}
		return _mountNameGenerator.Get.GenerateCommonMountName(nameBuffer);
	}

	public Result GetSaveDataAttribute(out SaveDataAttribute attribute)
	{
		UnsafeHelpers.SkipParamInit<SaveDataAttribute>(out attribute);
		if (!_saveDataAttributeGetter.HasValue)
		{
			return ResultFs.PreconditionViolation.Log();
		}
		Result saveDataAttribute = _saveDataAttributeGetter.Get.GetSaveDataAttribute(out attribute);
		if (saveDataAttribute.IsFailure())
		{
			return saveDataAttribute.Miss();
		}
		return Result.Success;
	}

	public SharedRef<LibHac.FsSrv.Sf.IFileSystem> GetMultiCommitTarget()
	{
		if (_multiCommitTarget != null)
		{
			return _multiCommitTarget.GetMultiCommitTarget();
		}
		return default(SharedRef<LibHac.FsSrv.Sf.IFileSystem>);
	}

	internal void NotifyCloseFile(FileAccessor file)
	{
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _openListLock);
		try
		{
			Remove(_openFiles, file);
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	internal void NotifyCloseDirectory(DirectoryAccessor directory)
	{
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _openListLock);
		try
		{
			Remove(_openDirectories, directory);
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	private void DumpUnclosedAccessorList(OpenMode fileOpenModeMask, OpenDirectoryMode directoryOpenModeMask)
	{
		global::System.Span<byte> buffer = stackalloc byte[160];
		global::System.Span<byte> buffer2 = stackalloc byte[64];
		int num = GetOpenFileCount(_openFiles, fileOpenModeMask);
		if (num > 0 || (directoryOpenModeMask != 0 && _openDirectories.Count != 0))
		{
			Hos.Diag.Impl.LogImpl(LogFsModuleName, LogSeverity.Error, LogFsErrorInfo, 615, "/_/src/LibHac/Fs/Fsa/FileSystemAccessor.cs", "DumpUnclosedAccessorList");
		}
		U8Span value;
		if (num > 0)
		{
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			ref U8StringBuilder sb2 = ref sb.Append(LogFileNotClosed).Append(LogMountName);
			value = GetName();
			_ = ref sb2.Append(value).Append(LogCount).AppendFormat(num, 'G', 255)
				.Append(LogLineEnd);
			Hos.Diag.Impl.LogImpl(LogFsModuleName, LogSeverity.Error, global::System.Span<byte>.op_Implicit(sb.Buffer), 624, "/_/src/LibHac/Fs/Fsa/FileSystemAccessor.cs", "DumpUnclosedAccessorList");
			sb.Dispose();
			for (LinkedListNode<FileAccessor> val = _openFiles.First; val != null; val = val.Next)
			{
				OpenMode openMode = val.Value.GetOpenMode();
				if ((openMode & fileOpenModeMask) != 0)
				{
					if (val.Value.GetSize(out var size).IsFailure())
					{
						size = -1L;
					}
					U8StringBuilder sb3 = new U8StringBuilder(buffer2);
					global::System.ReadOnlySpan<byte> value2 = (((global::System.Enum)openMode).HasFlag((global::System.Enum)OpenMode.Read) ? LogOpenModeRead : default(global::System.ReadOnlySpan<byte>));
					_ = ref sb3.Append(value2);
					if (((global::System.Enum)openMode).HasFlag((global::System.Enum)OpenMode.Write))
					{
						if (sb3.Length > 0)
						{
							_ = ref sb.Append(LogOrOperator);
						}
						_ = ref sb3.Append(LogOpenModeWrite);
					}
					if (((global::System.Enum)openMode).HasFlag((global::System.Enum)OpenMode.AllowAppend))
					{
						if (sb3.Length > 0)
						{
							_ = ref sb.Append(LogOrOperator);
						}
						_ = ref sb3.Append(LogOpenModeAppend);
					}
					U8StringBuilder sb4 = new U8StringBuilder(buffer, autoExpand: true);
					_ = ref sb4.Append(LogHandle).AppendFormat(((object)val.Value).GetHashCode(), 'x', 16).Append(LogOpenMode)
						.Append(global::System.Span<byte>.op_Implicit(sb3.Buffer))
						.Append(LogSize)
						.AppendFormat(size, 'G', 255)
						.Append(10);
					Hos.Diag.Impl.LogImpl(LogFsModuleName, LogSeverity.Error, global::System.Span<byte>.op_Implicit(sb4.Buffer), 666, "/_/src/LibHac/Fs/Fsa/FileSystemAccessor.cs", "DumpUnclosedAccessorList");
					sb4.Dispose();
				}
			}
		}
		if (directoryOpenModeMask != 0 && _openDirectories.Count != 0)
		{
			U8StringBuilder sb5 = new U8StringBuilder(buffer, autoExpand: true);
			ref U8StringBuilder sb6 = ref sb5.Append(LogDirectoryNotClosed).Append(LogMountName);
			value = GetName();
			_ = ref sb6.Append(value).Append(LogCount).AppendFormat(_openDirectories.Count, 'G', 255)
				.Append(LogLineEnd);
			Hos.Diag.Impl.LogImpl(LogFsModuleName, LogSeverity.Error, global::System.Span<byte>.op_Implicit(sb5.Buffer), 677, "/_/src/LibHac/Fs/Fsa/FileSystemAccessor.cs", "DumpUnclosedAccessorList");
			sb5.Dispose();
			for (LinkedListNode<DirectoryAccessor> val2 = _openDirectories.First; val2 != null; val2 = val2.Next)
			{
				U8StringBuilder sb7 = new U8StringBuilder(buffer, autoExpand: true);
				_ = ref sb7.Append(LogHandle).AppendFormat(((object)val2.Value).GetHashCode(), 'x', 16).Append(10);
				Hos.Diag.Impl.LogImpl(LogFsModuleName, LogSeverity.Error, global::System.Span<byte>.op_Implicit(sb7.Buffer), 685, "/_/src/LibHac/Fs/Fsa/FileSystemAccessor.cs", "DumpUnclosedAccessorList");
				sb7.Dispose();
			}
		}
		[CompilerGenerated]
		static int GetOpenFileCount(LinkedList<FileAccessor> list, OpenMode mask)
		{
			int num2 = 0;
			for (LinkedListNode<FileAccessor> val3 = list.First; val3 != null; val3 = val3.Next)
			{
				if ((val3.Value.GetOpenMode() & mask) != 0)
				{
					num2++;
				}
			}
			return num2;
		}
	}
}
