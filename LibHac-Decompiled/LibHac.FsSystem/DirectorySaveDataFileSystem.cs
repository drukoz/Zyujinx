using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.Os;

namespace LibHac.FsSystem;

/// <summary>
/// An <see cref="T:LibHac.Fs.Fsa.IFileSystem" /> that provides transactional commits for savedata on top of another base IFileSystem.
/// </summary>
/// <remarks>
/// Transactional commits should be atomic as long as the <see cref="M:LibHac.Fs.Fsa.IFileSystem.RenameDirectory(LibHac.Fs.Path@,LibHac.Fs.Path@)" /> function of the
/// underlying <see cref="T:LibHac.Fs.Fsa.IFileSystem" /> is atomic.
/// <para>Based on nnSdk 14.3.0 (FS 14.1.0)</para>
/// </remarks>
public class DirectorySaveDataFileSystem : ISaveDataFileSystem
{
	private class DirectorySaveDataFile : IFile
	{
		private UniqueRef<IFile> _baseFile;

		private DirectorySaveDataFileSystem _parentFs;

		private OpenMode _mode;

		public DirectorySaveDataFile(ref UniqueRef<IFile> baseFile, DirectorySaveDataFileSystem parentFs, OpenMode mode)
		{
			_baseFile = new UniqueRef<IFile>(ref baseFile);
			_parentFs = parentFs;
			_mode = mode;
		}

		public override void Dispose()
		{
			_baseFile.Destroy();
			if (((global::System.Enum)_mode).HasFlag((global::System.Enum)OpenMode.Write))
			{
				_parentFs.DecrementWriteOpenFileCount();
				_mode = (OpenMode)0;
			}
			base.Dispose();
		}

		protected override Result DoRead(out long bytesRead, long offset, global::System.Span<byte> destination, in ReadOption option)
		{
			return _baseFile.Get.Read(out bytesRead, offset, destination, in option);
		}

		protected override Result DoWrite(long offset, global::System.ReadOnlySpan<byte> source, in WriteOption option)
		{
			return _baseFile.Get.Write(offset, source, in option);
		}

		protected override Result DoFlush()
		{
			return _baseFile.Get.Flush();
		}

		protected override Result DoGetSize(out long size)
		{
			return _baseFile.Get.GetSize(out size);
		}

		protected override Result DoSetSize(long size)
		{
			return _baseFile.Get.SetSize(size);
		}

		protected override Result DoOperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
		{
			return _baseFile.Get.OperateRange(outBuffer, operationId, offset, size, inBuffer);
		}
	}

	[Obsolete("Types with embedded references are not supported in this version of your compiler.", true)]
	[CompilerFeatureRequired("RefStructs")]
	[NonCopyable]
	private ref struct RetryClosure
	{
		public DirectorySaveDataFileSystem This;

		public Path CommittedPath;

		public Path ModifiedPath;

		public Path SynchronizingPath;

		public RetryClosure(DirectorySaveDataFileSystem fs)
		{
			This = fs;
			CommittedPath = new Path();
			ModifiedPath = new Path();
			SynchronizingPath = new Path();
		}

		public void Dispose()
		{
			CommittedPath.Dispose();
			ModifiedPath.Dispose();
			SynchronizingPath.Dispose();
		}
	}

	private delegate Result RetryDelegate(in RetryClosure closure);

	private const int IdealWorkBufferSize = 1048576;

	private IFileSystem _baseFs;

	private SdkMutexType _mutex;

	private UniqueRef<IFileSystem> _uniqueBaseFs;

	private int _openWritableFileCount;

	private bool _isJournalingSupported;

	private bool _isMultiCommitSupported;

	private bool _isJournalingEnabled;

	private ISaveDataExtraDataAccessorObserver _cacheObserver;

	private ulong _saveDataId;

	private SaveDataSpaceId _spaceId;

	private ISaveDataCommitTimeStampGetter _timeStampGetter;

	private RandomDataGenerator _randomGenerator;

	private FileSystemClient _fsClient;

	private UniqueRef<IFile> _lockFile;

	private static global::System.ReadOnlySpan<byte> CommittedDirectoryName => (global::System.ReadOnlySpan<byte>)new byte[2] { 47, 48 };

	private static global::System.ReadOnlySpan<byte> ModifiedDirectoryName => (global::System.ReadOnlySpan<byte>)new byte[2] { 47, 49 };

	private static global::System.ReadOnlySpan<byte> SynchronizingDirectoryName => (global::System.ReadOnlySpan<byte>)new byte[2] { 47, 95 };

	private static global::System.ReadOnlySpan<byte> LockFileName => (global::System.ReadOnlySpan<byte>)new byte[6] { 47, 46, 108, 111, 99, 107 };

	private static global::System.ReadOnlySpan<byte> CommittedExtraDataName => (global::System.ReadOnlySpan<byte>)new byte[11]
	{
		47, 69, 120, 116, 114, 97, 68, 97, 116, 97,
		48
	};

	private static global::System.ReadOnlySpan<byte> ModifiedExtraDataName => (global::System.ReadOnlySpan<byte>)new byte[11]
	{
		47, 69, 120, 116, 114, 97, 68, 97, 116, 97,
		49
	};

	private static global::System.ReadOnlySpan<byte> SynchronizingExtraDataName => (global::System.ReadOnlySpan<byte>)new byte[11]
	{
		47, 69, 120, 116, 114, 97, 68, 97, 116, 97,
		95
	};

	/// <summary>
	/// Create an uninitialized <see cref="T:LibHac.FsSystem.DirectorySaveDataFileSystem" />.
	/// If a <see cref="T:LibHac.Fs.FileSystemClient" /> is provided a global mutex will be used when synchronizing directories.
	/// Running outside of a Horizon context doesn't require this mutex,
	/// and null can be passed to <paramref name="fsClient" />.
	/// </summary>
	/// <param name="baseFileSystem">The base <see cref="T:LibHac.Fs.Fsa.IFileSystem" /> to use.</param>
	/// <param name="fsClient">The <see cref="T:LibHac.Fs.FileSystemClient" /> to use. May be null.</param>
	public DirectorySaveDataFileSystem(IFileSystem baseFileSystem, FileSystemClient fsClient = null)
	{
		_baseFs = baseFileSystem;
		_mutex = new SdkMutexType();
		_fsClient = fsClient;
	}

	/// <summary>
	/// Create an uninitialized <see cref="T:LibHac.FsSystem.DirectorySaveDataFileSystem" />.
	/// If a <see cref="T:LibHac.Fs.FileSystemClient" /> is provided a global mutex will be used when synchronizing directories.
	/// Running outside of a Horizon context doesn't require this mutex,
	/// and null can be passed to <paramref name="fsClient" />.
	/// </summary>
	/// <param name="baseFileSystem">The base <see cref="T:LibHac.Fs.Fsa.IFileSystem" /> to use.</param>
	/// <param name="fsClient">The <see cref="T:LibHac.Fs.FileSystemClient" /> to use. May be null.</param>
	public DirectorySaveDataFileSystem(ref UniqueRef<IFileSystem> baseFileSystem, FileSystemClient fsClient = null)
	{
		_baseFs = baseFileSystem.Get;
		_mutex = new SdkMutexType();
		_uniqueBaseFs = new UniqueRef<IFileSystem>(ref baseFileSystem);
		_fsClient = fsClient;
	}

	public override void Dispose()
	{
		_lockFile.Destroy();
		_cacheObserver?.Unregister(_spaceId, _saveDataId);
		_uniqueBaseFs.Destroy();
		base.Dispose();
	}

	private Result RetryFinitelyForTargetLocked(in RetryClosure closure, RetryDelegate function)
	{
		int num = 10;
		Result result;
		while (true)
		{
			result = function(in closure);
			if (result.IsSuccess())
			{
				return result;
			}
			if (!ResultFs.TargetLocked.Includes(result))
			{
				return result;
			}
			if (num <= 0)
			{
				break;
			}
			num--;
			if (_fsClient != null)
			{
				_fsClient.Hos.Os.SleepThread(TimeSpan.FromMilliSeconds(100L));
			}
			else
			{
				Thread.Sleep(100);
			}
		}
		return result;
	}

	public Result Initialize(bool isJournalingSupported, bool isMultiCommitSupported, bool isJournalingEnabled, ISaveDataCommitTimeStampGetter timeStampGetter, RandomDataGenerator randomGenerator)
	{
		_isJournalingSupported = isJournalingSupported;
		_isMultiCommitSupported = isMultiCommitSupported;
		_isJournalingEnabled = isJournalingEnabled;
		_timeStampGetter = timeStampGetter;
		_randomGenerator = randomGenerator;
		Result result = AcquireLockFile();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		Path path = new Path();
		try
		{
			result = PathFunctions.SetUpFixedPath(ref path.Ref(), ModifiedDirectoryName);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			Path path2 = new Path();
			try
			{
				result = PathFunctions.SetUpFixedPath(ref path2.Ref(), CommittedDirectoryName);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				Path path3 = new Path();
				try
				{
					result = PathFunctions.SetUpFixedPath(ref path3.Ref(), SynchronizingDirectoryName);
					if (result.IsFailure())
					{
						return result.Miss();
					}
					result = _baseFs.GetEntryType(out var entryType, ref path);
					if (result.IsFailure())
					{
						if (!ResultFs.PathNotFound.Includes(result))
						{
							return result;
						}
						result = _baseFs.CreateDirectory(ref path);
						if (result.IsFailure())
						{
							return result.Miss();
						}
						if (_isJournalingSupported)
						{
							result = _baseFs.CreateDirectory(ref path2);
							if (result.IsFailure() && !ResultFs.PathAlreadyExists.Includes(result))
							{
								return result;
							}
						}
					}
					if (_isJournalingSupported)
					{
						result = _baseFs.GetEntryType(out entryType, ref path2);
						if (result.IsSuccess())
						{
							if (_isJournalingEnabled)
							{
								result = SynchronizeDirectory(ref path, ref path2);
								if (result.IsFailure())
								{
									return result.Miss();
								}
							}
						}
						else
						{
							if (!ResultFs.PathNotFound.Includes(result))
							{
								return result;
							}
							result = SynchronizeDirectory(ref path3, ref path);
							if (result.IsFailure())
							{
								return result.Miss();
							}
							result = _baseFs.RenameDirectory(ref path3, ref path2);
							if (result.IsFailure())
							{
								return result.Miss();
							}
						}
					}
					result = InitializeExtraData();
					if (result.IsFailure())
					{
						return result.Miss();
					}
					return Result.Success;
				}
				finally
				{
					path3.Dispose();
				}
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

	private Result AcquireLockFile()
	{
		if (_lockFile.HasValue)
		{
			return Result.Success;
		}
		Path path = new Path();
		try
		{
			Result result = PathFunctions.SetUpFixedPath(ref path.Ref(), LockFileName);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			using UniqueRef<IFile> uniqueRef = default(UniqueRef<IFile>);
			result = _baseFs.OpenFile(ref uniqueRef.Ref, ref path, OpenMode.ReadWrite);
			if (result.IsFailure())
			{
				if (!ResultFs.PathNotFound.Includes(result))
				{
					return result.Miss();
				}
				result = _baseFs.CreateFile(ref path, 0L);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				result = _baseFs.OpenFile(ref uniqueRef.Ref, ref path, OpenMode.ReadWrite);
				if (result.IsFailure())
				{
					return result.Miss();
				}
			}
			_lockFile.Set(ref uniqueRef.Ref);
			return Result.Success;
		}
		finally
		{
			path.Dispose();
		}
	}

	private Result ResolvePath(ref Path outFullPath, [In][RequiresLocation] ref Path path)
	{
		Path path2 = new Path();
		try
		{
			global::System.ReadOnlySpan<byte> pathBuffer = ((_isJournalingSupported && !_isJournalingEnabled) ? CommittedDirectoryName : ModifiedDirectoryName);
			Result result = PathFunctions.SetUpFixedPath(ref path2.Ref(), pathBuffer);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = outFullPath.Combine(ref path2, ref path);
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

	protected override Result DoCreateFile([In][RequiresLocation] ref Path path, long size, CreateFileOptions option)
	{
		Path path2 = new Path();
		try
		{
			Result result = ResolvePath(ref path2.Ref(), ref path);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
			try
			{
				result = _baseFs.CreateFile(ref path2, size, option);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				return Result.Success;
			}
			finally
			{
				scopedLock.Dispose();
			}
		}
		finally
		{
			path2.Dispose();
		}
	}

	protected override Result DoDeleteFile([In][RequiresLocation] ref Path path)
	{
		Path path2 = new Path();
		try
		{
			Result result = ResolvePath(ref path2.Ref(), ref path);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
			try
			{
				result = _baseFs.DeleteFile(ref path2);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				return Result.Success;
			}
			finally
			{
				scopedLock.Dispose();
			}
		}
		finally
		{
			path2.Dispose();
		}
	}

	protected override Result DoCreateDirectory([In][RequiresLocation] ref Path path)
	{
		Path path2 = new Path();
		try
		{
			Result result = ResolvePath(ref path2.Ref(), ref path);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
			try
			{
				result = _baseFs.CreateDirectory(ref path2);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				return Result.Success;
			}
			finally
			{
				scopedLock.Dispose();
			}
		}
		finally
		{
			path2.Dispose();
		}
	}

	protected override Result DoDeleteDirectory([In][RequiresLocation] ref Path path)
	{
		Path path2 = new Path();
		try
		{
			Result result = ResolvePath(ref path2.Ref(), ref path);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
			try
			{
				result = _baseFs.DeleteDirectory(ref path2);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				return Result.Success;
			}
			finally
			{
				scopedLock.Dispose();
			}
		}
		finally
		{
			path2.Dispose();
		}
	}

	protected override Result DoDeleteDirectoryRecursively([In][RequiresLocation] ref Path path)
	{
		Path path2 = new Path();
		try
		{
			Result result = ResolvePath(ref path2.Ref(), ref path);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
			try
			{
				result = _baseFs.DeleteDirectoryRecursively(ref path2);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				return Result.Success;
			}
			finally
			{
				scopedLock.Dispose();
			}
		}
		finally
		{
			path2.Dispose();
		}
	}

	protected override Result DoCleanDirectoryRecursively([In][RequiresLocation] ref Path path)
	{
		Path path2 = new Path();
		try
		{
			Result result = ResolvePath(ref path2.Ref(), ref path);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
			try
			{
				result = _baseFs.CleanDirectoryRecursively(ref path2);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				return Result.Success;
			}
			finally
			{
				scopedLock.Dispose();
			}
		}
		finally
		{
			path2.Dispose();
		}
	}

	protected override Result DoRenameFile([In][RequiresLocation] ref Path currentPath, [In][RequiresLocation] ref Path newPath)
	{
		Path path = new Path();
		try
		{
			Path path2 = new Path();
			try
			{
				Result result = ResolvePath(ref path.Ref(), ref currentPath);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				result = ResolvePath(ref path2.Ref(), ref newPath);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
				try
				{
					result = _baseFs.RenameFile(ref path, ref path2);
					if (result.IsFailure())
					{
						return result.Miss();
					}
					return Result.Success;
				}
				finally
				{
					scopedLock.Dispose();
				}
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

	protected override Result DoRenameDirectory([In][RequiresLocation] ref Path currentPath, [In][RequiresLocation] ref Path newPath)
	{
		Path path = new Path();
		try
		{
			Path path2 = new Path();
			try
			{
				Result result = ResolvePath(ref path.Ref(), ref currentPath);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				result = ResolvePath(ref path2.Ref(), ref newPath);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
				try
				{
					result = _baseFs.RenameDirectory(ref path, ref path2);
					if (result.IsFailure())
					{
						return result.Miss();
					}
					return Result.Success;
				}
				finally
				{
					scopedLock.Dispose();
				}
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

	protected override Result DoGetEntryType(out DirectoryEntryType entryType, [In][RequiresLocation] ref Path path)
	{
		UnsafeHelpers.SkipParamInit<DirectoryEntryType>(out entryType);
		Path path2 = new Path();
		try
		{
			Result result = ResolvePath(ref path2.Ref(), ref path);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
			try
			{
				result = _baseFs.GetEntryType(out entryType, ref path2);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				return Result.Success;
			}
			finally
			{
				scopedLock.Dispose();
			}
		}
		finally
		{
			path2.Dispose();
		}
	}

	protected override Result DoOpenFile(ref UniqueRef<IFile> outFile, [In][RequiresLocation] ref Path path, OpenMode mode)
	{
		Path path2 = new Path();
		try
		{
			Result result = ResolvePath(ref path2.Ref(), ref path);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
			try
			{
				using UniqueRef<IFile> uniqueRef = default(UniqueRef<IFile>);
				result = _baseFs.OpenFile(ref uniqueRef.Ref, ref path2, mode);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				using UniqueRef<IFile> uniqueRef2 = new UniqueRef<IFile>(new DirectorySaveDataFile(ref uniqueRef.Ref, this, mode));
				if (((global::System.Enum)mode).HasFlag((global::System.Enum)OpenMode.Write))
				{
					_openWritableFileCount++;
				}
				outFile.Set(ref uniqueRef2.Ref);
				return Result.Success;
			}
			finally
			{
				scopedLock.Dispose();
			}
		}
		finally
		{
			path2.Dispose();
		}
	}

	protected override Result DoOpenDirectory(ref UniqueRef<IDirectory> outDirectory, [In][RequiresLocation] ref Path path, OpenDirectoryMode mode)
	{
		Path path2 = new Path();
		try
		{
			Result result = ResolvePath(ref path2.Ref(), ref path);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
			try
			{
				result = _baseFs.OpenDirectory(ref outDirectory, ref path2, mode);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				return Result.Success;
			}
			finally
			{
				scopedLock.Dispose();
			}
		}
		finally
		{
			path2.Dispose();
		}
	}

	/// <summary>
	/// Creates the destination directory if needed and copies the source directory to it.
	/// </summary>
	/// <param name="destPath">The path of the destination directory.</param>
	/// <param name="sourcePath">The path of the source directory.</param>
	/// <returns>The <see cref="T:LibHac.Result" /> of the operation.</returns>
	private Result SynchronizeDirectory([In][RequiresLocation] ref Path destPath, [In][RequiresLocation] ref Path sourcePath)
	{
		Result result = _baseFs.DeleteDirectoryRecursively(ref destPath);
		if (result.IsFailure() && !ResultFs.PathNotFound.Includes(result))
		{
			return result;
		}
		result = _baseFs.CreateDirectory(ref destPath);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		DirectoryEntry dirEntry = default(DirectoryEntry);
		if (_fsClient != null)
		{
			ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _fsClient.Globals.DirectorySaveDataFileSystem.SynchronizeDirectoryMutex);
			try
			{
				RentedArray<byte> rentedArray = new RentedArray<byte>(1048576);
				try
				{
					return Utility.CopyDirectoryRecursively(_baseFs, ref destPath, ref sourcePath, ref dirEntry, rentedArray.Span);
				}
				finally
				{
					rentedArray.Dispose();
				}
			}
			finally
			{
				scopedLock.Dispose();
			}
		}
		RentedArray<byte> rentedArray2 = new RentedArray<byte>(1048576);
		try
		{
			return Utility.CopyDirectoryRecursively(_baseFs, ref destPath, ref sourcePath, ref dirEntry, rentedArray2.Span);
		}
		finally
		{
			rentedArray2.Dispose();
		}
	}

	private Result DoCommit(bool updateTimeStamp)
	{
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			if (!_isJournalingEnabled || !_isJournalingSupported)
			{
				return Result.Success;
			}
			RetryClosure closure = new RetryClosure(this);
			try
			{
				Result result = PathFunctions.SetUpFixedPath(ref closure.ModifiedPath.Ref(), ModifiedDirectoryName);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				result = PathFunctions.SetUpFixedPath(ref closure.CommittedPath.Ref(), CommittedDirectoryName);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				result = PathFunctions.SetUpFixedPath(ref closure.SynchronizingPath.Ref(), SynchronizingDirectoryName);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				if (_openWritableFileCount > 0)
				{
					return ResultFs.WriteModeFileNotClosed.Log();
				}
				result = RetryFinitelyForTargetLocked(in closure, delegate(in RetryClosure c)
				{
					return c.This._baseFs.RenameDirectory(ref c.CommittedPath, ref c.SynchronizingPath);
				});
				if (result.IsFailure())
				{
					return result.Miss();
				}
				if (updateTimeStamp && _timeStampGetter != null)
				{
					result = UpdateExtraDataTimeStamp();
					if (result.IsFailure())
					{
						return result.Miss();
					}
				}
				result = CommitExtraDataImpl();
				if (result.IsFailure())
				{
					return result.Miss();
				}
				result = RetryFinitelyForTargetLocked(in closure, delegate(in RetryClosure c)
				{
					return c.This.SynchronizeDirectory(ref c.SynchronizingPath, ref c.ModifiedPath);
				});
				if (result.IsFailure())
				{
					return result.Miss();
				}
				result = RetryFinitelyForTargetLocked(in closure, delegate(in RetryClosure c)
				{
					return c.This._baseFs.RenameDirectory(ref c.SynchronizingPath, ref c.CommittedPath);
				});
				if (result.IsFailure())
				{
					return result.Miss();
				}
				return Result.Success;
			}
			finally
			{
				closure.Dispose();
			}
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	protected override Result DoCommit()
	{
		Result result = DoCommit(updateTimeStamp: true);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	protected override Result DoCommitProvisionally(long counter)
	{
		if (!_isMultiCommitSupported)
		{
			return ResultFs.UnsupportedCommitProvisionallyForDirectorySaveDataFileSystem.Log();
		}
		return Result.Success;
	}

	protected override Result DoRollback()
	{
		if (_isJournalingSupported)
		{
			Result result = Initialize(_isJournalingSupported, _isMultiCommitSupported, _isJournalingEnabled, _timeStampGetter, _randomGenerator);
			if (result.IsFailure())
			{
				return result.Miss();
			}
		}
		return Result.Success;
	}

	protected override Result DoGetFreeSpaceSize(out long freeSpace, [In][RequiresLocation] ref Path path)
	{
		UnsafeHelpers.SkipParamInit<long>(out freeSpace);
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			Path path2 = new Path();
			try
			{
				Result result = PathFunctions.SetUpFixedPath(ref path2.Ref(), ModifiedDirectoryName);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				result = _baseFs.GetFreeSpaceSize(out freeSpace, ref path2);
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
		finally
		{
			scopedLock.Dispose();
		}
	}

	protected override Result DoGetTotalSpaceSize(out long totalSpace, [In][RequiresLocation] ref Path path)
	{
		UnsafeHelpers.SkipParamInit<long>(out totalSpace);
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			Path path2 = new Path();
			try
			{
				Result result = PathFunctions.SetUpFixedPath(ref path2.Ref(), ModifiedDirectoryName);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				result = _baseFs.GetTotalSpaceSize(out totalSpace, ref path2);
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
		finally
		{
			scopedLock.Dispose();
		}
	}

	protected override Result DoGetFileSystemAttribute(out FileSystemAttribute outAttribute)
	{
		Result fileSystemAttribute = _baseFs.GetFileSystemAttribute(out outAttribute);
		if (fileSystemAttribute.IsFailure())
		{
			return fileSystemAttribute.Miss();
		}
		Utility.SubtractAllPathLengthMax(ref outAttribute, 2);
		Utility.SubtractAllUtf16CountMax(ref outAttribute, 2);
		return Result.Success;
	}

	public override bool IsSaveDataFileSystemCacheEnabled()
	{
		return false;
	}

	public override Result RollbackOnlyModified()
	{
		return ResultFs.UnsupportedRollbackOnlyModifiedForDirectorySaveDataFileSystem.Log();
	}

	public override Result WriteExtraData(in SaveDataExtraData extraData)
	{
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			return WriteExtraDataImpl(ref extraData);
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public override Result CommitExtraData(bool updateTimeStamp)
	{
		Result result = DoCommit(updateTimeStamp);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public override Result ReadExtraData(out SaveDataExtraData extraData)
	{
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			return ReadExtraDataImpl(out extraData);
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public override void RegisterExtraDataAccessorObserver(ISaveDataExtraDataAccessorObserver observer, SaveDataSpaceId spaceId, ulong saveDataId)
	{
		_cacheObserver = observer;
		_spaceId = spaceId;
		_saveDataId = saveDataId;
	}

	private void DecrementWriteOpenFileCount()
	{
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			_openWritableFileCount--;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	/// <summary>
	/// Initializes the save data's extra data files.
	/// </summary>
	/// <returns></returns>
	/// <remarks><para>There's no telling what state users might leave the extra data files in, so we want
	/// to be able to handle or recover from all possible states based on which files exist:</para>
	/// <para>This is the state a properly committed save should be in.<br />
	/// Committed, Modified -&gt; Use committed</para>
	/// <para>This is the state the save will be in after an interrupted commit.<br />
	/// Working, Synchronizing -&gt; Use modified</para>
	/// <para>These states shouldn't normally happen. Use the committed file, ignoring the others.<br />
	/// Committed, Synchronizing -&gt; Use committed<br />
	/// Committed, Modified, Synchronizing -&gt; Use committed</para>
	/// <para>If only one file exists then use that file.<br />
	/// Committed -&gt; Use committed<br />
	/// Modified -&gt; Use modified<br />
	/// Synchronizing -&gt; Use synchronizing</para>
	/// </remarks>
	private Result InitializeExtraData()
	{
		Path path = new Path();
		try
		{
			Result result = PathFunctions.SetUpFixedPath(ref path.Ref(), ModifiedExtraDataName);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			Path path2 = new Path();
			try
			{
				result = PathFunctions.SetUpFixedPath(ref path2.Ref(), CommittedExtraDataName);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				Path path3 = new Path();
				try
				{
					result = PathFunctions.SetUpFixedPath(ref path3.Ref(), SynchronizingExtraDataName);
					if (result.IsFailure())
					{
						return result.Miss();
					}
					result = _baseFs.GetEntryType(out var entryType, ref path);
					if (result.IsFailure())
					{
						if (!ResultFs.PathNotFound.Includes(result))
						{
							return result;
						}
						result = _baseFs.CreateFile(ref path, global::System.Runtime.CompilerServices.Unsafe.SizeOf<SaveDataExtraData>());
						if (result.IsFailure())
						{
							return result.Miss();
						}
						if (_isJournalingSupported)
						{
							result = _baseFs.GetEntryType(out entryType, ref path2);
							if (result.IsFailure())
							{
								if (!ResultFs.PathNotFound.Includes(result))
								{
									return result;
								}
								if (_baseFs.GetEntryType(out entryType, ref path3).IsSuccess())
								{
									result = _baseFs.RenameFile(ref path3, ref path2);
									if (result.IsFailure())
									{
										return result.Miss();
									}
								}
								else
								{
									result = _baseFs.CreateFile(ref path2, global::System.Runtime.CompilerServices.Unsafe.SizeOf<SaveDataExtraData>());
									if (result.IsFailure() && !ResultFs.PathAlreadyExists.Includes(result))
									{
										return result;
									}
								}
							}
						}
					}
					else
					{
						result = EnsureExtraDataSize(ref path);
						if (result.IsFailure())
						{
							return result.Miss();
						}
					}
					if (_isJournalingSupported)
					{
						result = _baseFs.GetEntryType(out entryType, ref path2);
						if (result.IsSuccess())
						{
							result = EnsureExtraDataSize(ref path2);
							if (result.IsFailure())
							{
								return result.Miss();
							}
							if (_isJournalingEnabled)
							{
								result = SynchronizeExtraData(ref path, ref path2);
								if (result.IsFailure())
								{
									return result.Miss();
								}
							}
						}
						else
						{
							if (!ResultFs.PathNotFound.Includes(result))
							{
								return result;
							}
							if (_baseFs.GetEntryType(out entryType, ref path3).IsSuccess())
							{
								result = SynchronizeExtraData(ref path3, ref path);
								if (result.IsFailure())
								{
									return result.Miss();
								}
								result = _baseFs.RenameFile(ref path3, ref path2);
								if (result.IsFailure())
								{
									return result.Miss();
								}
							}
							else
							{
								result = _baseFs.CreateFile(ref path3, global::System.Runtime.CompilerServices.Unsafe.SizeOf<SaveDataExtraData>());
								if (result.IsFailure())
								{
									return result.Miss();
								}
								result = SynchronizeExtraData(ref path3, ref path);
								if (result.IsFailure())
								{
									return result.Miss();
								}
								result = _baseFs.RenameFile(ref path3, ref path2);
								if (result.IsFailure())
								{
									return result.Miss();
								}
							}
						}
					}
					return Result.Success;
				}
				finally
				{
					path3.Dispose();
				}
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

	private Result GetExtraDataPath(ref Path path)
	{
		global::System.ReadOnlySpan<byte> pathBuffer = ((_isJournalingSupported && !_isJournalingEnabled) ? CommittedExtraDataName : ModifiedExtraDataName);
		return PathFunctions.SetUpFixedPath(ref path, pathBuffer);
	}

	private Result EnsureExtraDataSize([In][RequiresLocation] ref Path path)
	{
		using UniqueRef<IFile> uniqueRef = default(UniqueRef<IFile>);
		Result result = _baseFs.OpenFile(ref uniqueRef.Ref, ref path, OpenMode.ReadWrite);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = uniqueRef.Get.GetSize(out var size);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (size == global::System.Runtime.CompilerServices.Unsafe.SizeOf<SaveDataExtraData>())
		{
			return Result.Success;
		}
		return uniqueRef.Get.SetSize(global::System.Runtime.CompilerServices.Unsafe.SizeOf<SaveDataExtraData>());
	}

	private Result SynchronizeExtraData([In][RequiresLocation] ref Path destPath, [In][RequiresLocation] ref Path sourcePath)
	{
		global::System.Span<byte> span = stackalloc byte[global::System.Runtime.CompilerServices.Unsafe.SizeOf<SaveDataExtraData>()];
		using (UniqueRef<IFile> uniqueRef = default(UniqueRef<IFile>))
		{
			Result result = _baseFs.OpenFile(ref uniqueRef.Ref, ref sourcePath, OpenMode.Read);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = uniqueRef.Get.Read(out var _, 0L, span);
			if (result.IsFailure())
			{
				return result.Miss();
			}
		}
		using (UniqueRef<IFile> uniqueRef2 = default(UniqueRef<IFile>))
		{
			Result result2 = _baseFs.OpenFile(ref uniqueRef2.Ref, ref destPath, OpenMode.Write);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			IFile get = uniqueRef2.Get;
			long offset = 0L;
			global::System.ReadOnlySpan<byte> source = global::System.Span<byte>.op_Implicit(span);
			WriteOption option = WriteOption.Flush;
			result2 = get.Write(offset, source, in option);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
		}
		return Result.Success;
	}

	private Result UpdateExtraDataTimeStamp()
	{
		SaveDataExtraData extraData;
		Result result = ReadExtraDataImpl(out extraData);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (_timeStampGetter.Get(out var timeStamp).IsSuccess())
		{
			extraData.TimeStamp = timeStamp;
		}
		long reference = 0L;
		do
		{
			_randomGenerator(SpanHelpers.AsByteSpan<long>(ref reference));
		}
		while (reference == 0L || reference == extraData.CommitId);
		extraData.CommitId = reference;
		return WriteExtraDataImpl(ref extraData);
	}

	private Result WriteExtraDataImpl([In][RequiresLocation] ref SaveDataExtraData extraData)
	{
		Path path = new Path();
		try
		{
			Result extraDataPath = GetExtraDataPath(ref path.Ref());
			if (extraDataPath.IsFailure())
			{
				return extraDataPath.Miss();
			}
			using UniqueRef<IFile> uniqueRef = default(UniqueRef<IFile>);
			extraDataPath = _baseFs.OpenFile(ref uniqueRef.Ref, ref path, OpenMode.Write);
			if (extraDataPath.IsFailure())
			{
				return extraDataPath.Miss();
			}
			IFile get = uniqueRef.Get;
			long offset = 0L;
			global::System.ReadOnlySpan<byte> source = SpanHelpers.AsReadOnlyByteSpan(ref extraData);
			WriteOption option = WriteOption.Flush;
			extraDataPath = get.Write(offset, source, in option);
			if (extraDataPath.IsFailure())
			{
				return extraDataPath.Miss();
			}
			return Result.Success;
		}
		finally
		{
			path.Dispose();
		}
	}

	private Result CommitExtraDataImpl()
	{
		if (!_isJournalingSupported || !_isJournalingEnabled)
		{
			return Result.Success;
		}
		RetryClosure closure = new RetryClosure(this);
		try
		{
			Result result = PathFunctions.SetUpFixedPath(ref closure.ModifiedPath.Ref(), ModifiedExtraDataName);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = PathFunctions.SetUpFixedPath(ref closure.CommittedPath.Ref(), CommittedExtraDataName);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = PathFunctions.SetUpFixedPath(ref closure.SynchronizingPath.Ref(), SynchronizingExtraDataName);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = RetryFinitelyForTargetLocked(in closure, delegate(in RetryClosure c)
			{
				return c.This._baseFs.RenameFile(ref c.CommittedPath, ref c.SynchronizingPath);
			});
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = RetryFinitelyForTargetLocked(in closure, delegate(in RetryClosure c)
			{
				return c.This.SynchronizeExtraData(ref c.SynchronizingPath, ref c.ModifiedPath);
			});
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = RetryFinitelyForTargetLocked(in closure, delegate(in RetryClosure c)
			{
				return c.This._baseFs.RenameFile(ref c.SynchronizingPath, ref c.CommittedPath);
			});
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return Result.Success;
		}
		finally
		{
			closure.Dispose();
		}
	}

	private Result ReadExtraDataImpl(out SaveDataExtraData extraData)
	{
		UnsafeHelpers.SkipParamInit<SaveDataExtraData>(out extraData);
		Path path = new Path();
		try
		{
			Result extraDataPath = GetExtraDataPath(ref path.Ref());
			if (extraDataPath.IsFailure())
			{
				return extraDataPath.Miss();
			}
			using UniqueRef<IFile> uniqueRef = default(UniqueRef<IFile>);
			extraDataPath = _baseFs.OpenFile(ref uniqueRef.Ref, ref path, OpenMode.Read);
			if (extraDataPath.IsFailure())
			{
				return extraDataPath.Miss();
			}
			extraDataPath = uniqueRef.Get.Read(out var _, 0L, SpanHelpers.AsByteSpan(ref extraData));
			if (extraDataPath.IsFailure())
			{
				return extraDataPath.Miss();
			}
			return Result.Success;
		}
		finally
		{
			path.Dispose();
		}
	}

	public SaveDataSpaceId GetSaveDataSpaceId()
	{
		return _spaceId;
	}

	public ulong GetSaveDataId()
	{
		return _saveDataId;
	}
}
