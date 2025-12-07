using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.Fs.Shim;
using LibHac.FsSrv.Sf;
using LibHac.Os;
using LibHac.Sf;

namespace LibHac.FsSrv.Impl;

/// <summary>
/// Manages atomically committing a group of file systems.
/// </summary>
/// <remarks>
/// The commit process is as follows:<br />
/// 1. Create a commit context file that tracks the progress of the commit in case it is interrupted.<br />
/// 2. Provisionally commit each file system individually. If any fail, rollback the file systems that were provisionally committed.<br />
/// 3. Update the commit context file to note that the file systems have been provisionally committed.
/// If the multi-commit is interrupted past this point, the file systems will be fully committed during recovery.<br />
/// 4. Fully commit each file system individually.<br />
/// 5. Delete the commit context file.<br />
///             <br />
/// Even though multi-commits are supposed to be atomic, issues can arise from errors during the process of fully committing the save data.
/// Save data image files are designed so that minimal changes are made when fully committing a provisionally committed save.
/// However if any commit fails for any reason, all other saves in the multi-commit will still be committed.
/// This can especially cause issues with directory save data where finishing a commit is much more involved.
/// <para>Based on nnSdk 13.4.0 (FS 13.1.0)</para>
/// </remarks>
internal class MultiCommitManager : IMultiCommitManager, global::System.IDisposable
{
	private struct Context
	{
		public int Version;

		public CommitState State;

		public int FileSystemCount;

		public long Counter;
	}

	private enum CommitState
	{
		None,
		NotCommitted,
		ProvisionallyCommitted
	}

	private struct ContextUpdater : global::System.IDisposable
	{
		private Context _context;

		private LibHac.Fs.Fsa.IFileSystem _fileSystem;

		public ContextUpdater(LibHac.Fs.Fsa.IFileSystem contextFileSystem)
		{
			_context = default(Context);
			_fileSystem = contextFileSystem;
		}

		public void Dispose()
		{
			if (_fileSystem == null)
			{
				return;
			}
			LibHac.Fs.Path path = new LibHac.Fs.Path();
			try
			{
				PathFunctions.SetUpFixedPath(ref path.Ref(), CommitContextFileName).IgnoreResult();
				_fileSystem.DeleteFile(ref path).IgnoreResult();
				_fileSystem.Commit().IgnoreResult();
				_fileSystem = null;
			}
			finally
			{
				path.Dispose();
			}
		}

		/// <summary>
		/// Creates and writes the initial commit context to a file.
		/// </summary>
		/// <param name="counter">The counter.</param>
		/// <param name="fileSystemCount">The number of file systems being committed.</param>
		/// <returns>The <see cref="T:LibHac.Result" /> of the operation.</returns>
		public Result Create(long counter, int fileSystemCount)
		{
			LibHac.Fs.Path path = new LibHac.Fs.Path();
			try
			{
				Result result = PathFunctions.SetUpFixedPath(ref path.Ref(), CommitContextFileName);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				using (UniqueRef<LibHac.Fs.Fsa.IFile> uniqueRef = default(UniqueRef<LibHac.Fs.Fsa.IFile>))
				{
					result = _fileSystem.OpenFile(ref uniqueRef.Ref, ref path, OpenMode.Read);
					if (result.IsFailure())
					{
						if (!ResultFs.PathNotFound.Includes(result))
						{
							return result;
						}
						result = _fileSystem.CreateFile(ref path, 512L);
						if (result.IsFailure())
						{
							return result.Miss();
						}
						result = _fileSystem.OpenFile(ref uniqueRef.Ref, ref path, OpenMode.Read);
						if (result.IsFailure())
						{
							return result.Miss();
						}
					}
				}
				using (UniqueRef<LibHac.Fs.Fsa.IFile> uniqueRef2 = default(UniqueRef<LibHac.Fs.Fsa.IFile>))
				{
					result = _fileSystem.OpenFile(ref uniqueRef2.Ref, ref path, OpenMode.ReadWrite);
					if (result.IsFailure())
					{
						return result.Miss();
					}
					_context.Version = 65536;
					_context.State = CommitState.NotCommitted;
					_context.FileSystemCount = fileSystemCount;
					_context.Counter = counter;
					LibHac.Fs.Fsa.IFile get = uniqueRef2.Get;
					long offset = 0L;
					global::System.ReadOnlySpan<byte> source = global::System.Span<byte>.op_Implicit(SpanHelpers.AsByteSpan(ref _context));
					WriteOption option = WriteOption.None;
					result = get.Write(offset, source, in option);
					if (result.IsFailure())
					{
						return result.Miss();
					}
					result = uniqueRef2.Get.Flush();
					if (result.IsFailure())
					{
						return result.Miss();
					}
				}
				result = _fileSystem.Commit();
				if (result.IsFailure())
				{
					return result.Miss();
				}
				return Result.Success;
			}
			finally
			{
				path.Dispose();
			}
		}

		/// <summary>
		/// Updates the commit context and writes it to a file, signifying that all
		/// the file systems have been provisionally committed.
		/// </summary>
		/// <returns>The <see cref="T:LibHac.Result" /> of the operation.</returns>
		public Result CommitProvisionallyDone()
		{
			LibHac.Fs.Path path = new LibHac.Fs.Path();
			try
			{
				Result result = PathFunctions.SetUpFixedPath(ref path.Ref(), CommitContextFileName);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				using UniqueRef<LibHac.Fs.Fsa.IFile> uniqueRef = default(UniqueRef<LibHac.Fs.Fsa.IFile>);
				result = _fileSystem.OpenFile(ref uniqueRef.Ref, ref path, OpenMode.ReadWrite);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				_context.State = CommitState.ProvisionallyCommitted;
				LibHac.Fs.Fsa.IFile get = uniqueRef.Get;
				long offset = 0L;
				global::System.ReadOnlySpan<byte> source = global::System.Span<byte>.op_Implicit(SpanHelpers.AsByteSpan(ref _context));
				WriteOption option = WriteOption.None;
				result = get.Write(offset, source, in option);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				result = uniqueRef.Get.Flush();
				if (result.IsFailure())
				{
					return result.Miss();
				}
			}
			finally
			{
				path.Dispose();
			}
			return _fileSystem.Commit();
		}

		/// <summary>
		/// To be called once the multi-commit has been successfully completed. Deletes the commit context file.
		/// </summary>
		/// <returns>The <see cref="T:LibHac.Result" /> of the operation.</returns>
		public Result CommitDone()
		{
			LibHac.Fs.Path path = new LibHac.Fs.Path();
			try
			{
				Result result = PathFunctions.SetUpFixedPath(ref path.Ref(), CommitContextFileName);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				result = _fileSystem.DeleteFile(ref path);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				result = _fileSystem.Commit();
				if (result.IsFailure())
				{
					return result.Miss();
				}
				_fileSystem = null;
				return Result.Success;
			}
			finally
			{
				path.Dispose();
			}
		}
	}

	private const int MaxFileSystemCount = 10;

	public const ulong ProgramId = 0uL;

	public const ulong SaveDataId = 9223372036854775809uL;

	private const long SaveDataSize = 49152L;

	private const long SaveJournalSize = 49152L;

	private const int CurrentCommitContextVersion = 65536;

	private const long CommitContextFileSize = 512L;

	private SharedRef<ISaveDataMultiCommitCoreInterface> _multiCommitInterface;

	private readonly SharedRef<LibHac.Fs.Fsa.IFileSystem>[] _fileSystems;

	private int _fileSystemCount;

	private long _counter;

	private readonly FileSystemServer _fsServer;

	/// <summary>"<c>/commitinfo</c>"</summary>
	private static global::System.ReadOnlySpan<byte> CommitContextFileName => (global::System.ReadOnlySpan<byte>)new byte[11]
	{
		47, 99, 111, 109, 109, 105, 116, 105, 110, 102,
		111
	};

	private ref MultiCommitManagerGlobals Globals => ref _fsServer.Globals.MultiCommitManager;

	public MultiCommitManager(FileSystemServer fsServer, [In][RequiresLocation] ref SharedRef<ISaveDataMultiCommitCoreInterface> multiCommitInterface)
	{
		_fsServer = fsServer;
		_multiCommitInterface = SharedRef<ISaveDataMultiCommitCoreInterface>.CreateCopy(ref multiCommitInterface);
		_fileSystems = new SharedRef<LibHac.Fs.Fsa.IFileSystem>[10];
		_fileSystemCount = 0;
		_counter = 0L;
	}

	public static SharedRef<IMultiCommitManager> CreateShared(FileSystemServer fsServer, [In][RequiresLocation] ref SharedRef<ISaveDataMultiCommitCoreInterface> multiCommitInterface)
	{
		return new SharedRef<IMultiCommitManager>(new MultiCommitManager(fsServer, ref multiCommitInterface));
	}

	public void Dispose()
	{
		for (int i = 0; i < _fileSystems.Length; i++)
		{
			_fileSystems[i].Destroy();
		}
		_multiCommitInterface.Destroy();
	}

	/// <summary>
	/// Ensures the save data used to store the commit context exists.
	/// </summary>
	/// <returns>The <see cref="T:LibHac.Result" /> of the operation.</returns>
	private Result EnsureSaveDataForContext()
	{
		using SharedRef<LibHac.Fs.Fsa.IFileSystem> sharedRef = default(SharedRef<LibHac.Fs.Fsa.IFileSystem>);
		Result result = _multiCommitInterface.Get.OpenMultiCommitContext(ref sharedRef.Ref);
		if (result.IsFailure())
		{
			if (!ResultFs.TargetNotFound.Includes(result))
			{
				return result;
			}
			result = _fsServer.Hos.Fs.CreateSystemSaveData(9223372036854775809uL, 49152L, 49152L, SaveDataFlags.None);
			if (result.IsFailure())
			{
				return result.Miss();
			}
		}
		return Result.Success;
	}

	/// <summary>
	/// Adds a file system to the list of file systems to be committed.
	/// </summary>
	/// <param name="fileSystem">The file system to be committed.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.MultiCommitFileSystemLimit" />: The maximum number of file systems have been added.
	/// <see cref="F:LibHac.FsSrv.Impl.MultiCommitManager.MaxFileSystemCount" /> file systems may be added to a single multi-commit.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.MultiCommitFileSystemDuplicated" />: The provided file system has already been added.</returns>
	public Result Add([In][RequiresLocation] ref SharedRef<LibHac.FsSrv.Sf.IFileSystem> fileSystem)
	{
		if (_fileSystemCount >= 10)
		{
			return ResultFs.MultiCommitFileSystemLimit.Log();
		}
		using SharedRef<LibHac.Fs.Fsa.IFileSystem> sharedRef = default(SharedRef<LibHac.Fs.Fsa.IFileSystem>);
		Result impl = fileSystem.Get.GetImpl(ref sharedRef.Ref);
		if (impl.IsFailure())
		{
			return impl.Miss();
		}
		for (int i = 0; i < _fileSystemCount; i++)
		{
			if (sharedRef.Get == _fileSystems[i].Get)
			{
				return ResultFs.MultiCommitFileSystemDuplicated.Log();
			}
		}
		_fileSystems[_fileSystemCount].SetByMove(ref sharedRef.Ref);
		_fileSystemCount++;
		return Result.Success;
	}

	/// <summary>
	/// Commits all added file systems using <paramref name="contextFileSystem" /> to
	/// store the <see cref="T:LibHac.FsSrv.Impl.MultiCommitManager.Context" />.
	/// </summary>
	/// <param name="contextFileSystem">The file system where the commit context will be stored.</param>
	/// <returns>The <see cref="T:LibHac.Result" /> of the operation.</returns>
	private Result Commit(LibHac.Fs.Fsa.IFileSystem contextFileSystem)
	{
		_counter = 1L;
		using ContextUpdater contextUpdater = new ContextUpdater(contextFileSystem);
		Result result = contextUpdater.Create(_counter, _fileSystemCount);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = CommitProvisionallyFileSystem(_counter);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = contextUpdater.CommitProvisionallyDone();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = CommitFileSystem();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = contextUpdater.CommitDone();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	/// <summary>
	/// Commits all added file systems.
	/// </summary>
	/// <returns>The <see cref="T:LibHac.Result" /> of the operation.</returns>
	public Result Commit()
	{
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref Globals.MultiCommitMutex);
		try
		{
			using SharedRef<LibHac.Fs.Fsa.IFileSystem> sharedRef = default(SharedRef<LibHac.Fs.Fsa.IFileSystem>);
			Result result = EnsureSaveDataForContext();
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = _multiCommitInterface.Get.OpenMultiCommitContext(ref sharedRef.Ref);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return Commit(sharedRef.Get);
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	/// <summary>
	/// Tries to provisionally commit all the added file systems.
	/// </summary>
	/// <param name="counter">The provisional commit counter.</param>
	/// <returns>The <see cref="T:LibHac.Result" /> of the operation.</returns>
	private Result CommitProvisionallyFileSystem(long counter)
	{
		Result result = Result.Success;
		int i;
		for (i = 0; i < _fileSystemCount; i++)
		{
			result = _fileSystems[i].Get.CommitProvisionally(counter);
			if (result.IsFailure())
			{
				break;
			}
		}
		if (result.IsFailure())
		{
			for (int j = 0; j <= i; j++)
			{
				_fileSystems[j].Get.Rollback().IgnoreResult();
			}
		}
		return result;
	}

	/// <summary>
	/// Tries to fully commit all the added file systems.
	/// </summary>
	/// <returns>The <see cref="T:LibHac.Result" /> of the operation.</returns>
	private Result CommitFileSystem()
	{
		Result result = Result.Success;
		for (int i = 0; i < _fileSystemCount; i++)
		{
			Result result2 = _fileSystems[i].Get.Commit();
			if (result.IsSuccess() && result2.IsFailure())
			{
				result = result2;
			}
		}
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	/// <summary>
	/// Recovers a multi-commit that was interrupted after all file systems had been provisionally committed.
	/// The recovery will finish committing any file systems that are still provisionally committed.
	/// </summary>
	/// <param name="multiCommitInterface">The core interface used for multi-commits.</param>
	/// <param name="contextFs">The file system containing the multi-commit context file.</param>
	/// <param name="saveService">The save data service.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.InvalidMultiCommitContextVersion" />: The version of the commit context
	/// file isn't supported.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.InvalidMultiCommitContextState" />: The multi-commit hadn't finished
	/// provisionally committing all the file systems.</returns>
	private static Result RecoverCommit(ISaveDataMultiCommitCoreInterface multiCommitInterface, LibHac.Fs.Fsa.IFileSystem contextFs, SaveDataFileSystemServiceImpl saveService)
	{
		LibHac.Fs.Path path = new LibHac.Fs.Path();
		try
		{
			Result result = PathFunctions.SetUpFixedPath(ref path.Ref(), CommitContextFileName);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			using UniqueRef<LibHac.Fs.Fsa.IFile> uniqueRef = default(UniqueRef<LibHac.Fs.Fsa.IFile>);
			result = contextFs.OpenFile(ref uniqueRef.Ref, ref path, OpenMode.ReadWrite);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			Context reference = default(Context);
			global::System.Runtime.CompilerServices.Unsafe.SkipInit<Context>(ref reference);
			LibHac.Fs.Fsa.IFile get = uniqueRef.Get;
			long offset = 0L;
			global::System.Span<byte> destination = SpanHelpers.AsByteSpan(ref reference);
			ReadOption option = ReadOption.None;
			result = get.Read(out var _, offset, destination, in option);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			if (reference.Version > 65536)
			{
				return ResultFs.InvalidMultiCommitContextVersion.Log();
			}
			if (reference.State != CommitState.ProvisionallyCommitted)
			{
				return ResultFs.InvalidMultiCommitContextState.Log();
			}
			Result result2 = Result.Success;
			int num = 0;
			global::System.Span<SaveDataInfo> span = stackalloc SaveDataInfo[10];
			using (SharedRef<SaveDataInfoReaderImpl> sharedRef = default(SharedRef<SaveDataInfoReaderImpl>))
			{
				using UniqueRef<SaveDataIndexerAccessor> uniqueRef2 = default(UniqueRef<SaveDataIndexerAccessor>);
				result = saveService.OpenSaveDataIndexerAccessor(ref uniqueRef2.Ref, out var _, SaveDataSpaceId.User);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				result = uniqueRef2.Get.GetInterface().OpenSaveDataInfoReader(ref sharedRef.Ref);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				SaveDataInfo value = default(SaveDataInfo);
				while (true)
				{
					global::System.Runtime.CompilerServices.Unsafe.SkipInit<SaveDataInfo>(ref value);
					result = sharedRef.Get.Read(out var readCount, OutBuffer.FromStruct(ref value));
					if (result.IsFailure())
					{
						return result.Miss();
					}
					if (readCount == 0L)
					{
						break;
					}
					if (multiCommitInterface.IsProvisionallyCommittedSaveData(out var isProvisionallyCommitted, in value).IsSuccess() && isProvisionallyCommitted && num < 10)
					{
						span[num] = value;
						num++;
					}
				}
			}
			for (int i = 0; i < num; i++)
			{
				result = multiCommitInterface.RecoverProvisionallyCommittedSaveData(in span[i], doRollback: false);
				if (result.IsFailure() && !result2.IsFailure())
				{
					result2 = result;
				}
			}
			return result2;
		}
		finally
		{
			path.Dispose();
		}
	}

	/// <summary>
	/// Tries to recover a multi-commit using the context in the provided file system.
	/// </summary>
	/// <param name="multiCommitInterface">The core interface used for multi-commits.</param>
	/// <param name="contextFs">The file system containing the multi-commit context file.</param>
	/// <param name="saveService">The save data service.</param>
	/// <returns></returns>
	private static Result Recover(ISaveDataMultiCommitCoreInterface multiCommitInterface, LibHac.Fs.Fsa.IFileSystem contextFs, SaveDataFileSystemServiceImpl saveService)
	{
		if (multiCommitInterface == null)
		{
			return ResultFs.InvalidArgument.Log();
		}
		if (contextFs == null)
		{
			return ResultFs.InvalidArgument.Log();
		}
		Result result = Result.Success;
		if (RecoverCommit(multiCommitInterface, contextFs, saveService).IsFailure())
		{
			int num = 0;
			global::System.Span<SaveDataInfo> span = stackalloc SaveDataInfo[10];
			using (SharedRef<SaveDataInfoReaderImpl> sharedRef = default(SharedRef<SaveDataInfoReaderImpl>))
			{
				using UniqueRef<SaveDataIndexerAccessor> uniqueRef = default(UniqueRef<SaveDataIndexerAccessor>);
				Result result2 = saveService.OpenSaveDataIndexerAccessor(ref uniqueRef.Ref, out var _, SaveDataSpaceId.User);
				if (result2.IsFailure())
				{
					return result2.Miss();
				}
				result2 = uniqueRef.Get.GetInterface().OpenSaveDataInfoReader(ref sharedRef.Ref);
				if (result2.IsFailure())
				{
					return result2.Miss();
				}
				SaveDataInfo value = default(SaveDataInfo);
				while (true)
				{
					global::System.Runtime.CompilerServices.Unsafe.SkipInit<SaveDataInfo>(ref value);
					result2 = sharedRef.Get.Read(out var readCount, OutBuffer.FromStruct(ref value));
					if (result2.IsFailure())
					{
						return result2.Miss();
					}
					if (readCount == 0L)
					{
						break;
					}
					if (multiCommitInterface.IsProvisionallyCommittedSaveData(out var isProvisionallyCommitted, in value).IsSuccess() && isProvisionallyCommitted && num < 10)
					{
						span[num] = value;
						num++;
					}
				}
			}
			for (int i = 0; i < num; i++)
			{
				Result result2 = multiCommitInterface.RecoverProvisionallyCommittedSaveData(in span[i], doRollback: true);
				if (result2.IsFailure() && !result.IsFailure())
				{
					result = result2;
				}
			}
		}
		LibHac.Fs.Path path = new LibHac.Fs.Path();
		try
		{
			Result result2 = PathFunctions.SetUpFixedPath(ref path.Ref(), CommitContextFileName);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			result2 = contextFs.DeleteFile(ref path);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			result2 = contextFs.Commit();
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			return result;
		}
		finally
		{
			path.Dispose();
		}
	}

	/// <summary>
	/// Recovers an interrupted multi-commit. The commit will either be completed or rolled back depending on
	/// where in the commit process it was interrupted. Does nothing if there is no commit to recover.
	/// </summary>
	/// <param name="fsServer">The <see cref="T:LibHac.FsSrv.FileSystemServer" /> that contains the save data to recover.</param>
	/// <param name="multiCommitInterface">The core interface used for multi-commits.</param>
	/// <param name="saveService">The save data service.</param>
	/// <returns>The <see cref="T:LibHac.Result" /> of the operation.<br />
	/// <see cref="P:LibHac.Result.Success" />: The recovery was successful or there was no multi-commit to recover.</returns>
	public static Result Recover(FileSystemServer fsServer, ISaveDataMultiCommitCoreInterface multiCommitInterface, SaveDataFileSystemServiceImpl saveService)
	{
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref fsServer.Globals.MultiCommitManager.MultiCommitMutex);
		try
		{
			bool flag = true;
			using SharedRef<LibHac.Fs.Fsa.IFileSystem> sharedRef = default(SharedRef<LibHac.Fs.Fsa.IFileSystem>);
			Result result = multiCommitInterface.OpenMultiCommitContext(ref sharedRef.Ref);
			if (result.IsFailure())
			{
				if (!ResultFs.PathNotFound.Includes(result) && !ResultFs.TargetNotFound.Includes(result))
				{
					return result;
				}
				flag = false;
			}
			if (flag)
			{
				LibHac.Fs.Path path = new LibHac.Fs.Path();
				try
				{
					result = PathFunctions.SetUpFixedPath(ref path.Ref(), CommitContextFileName);
					if (result.IsFailure())
					{
						return result.Miss();
					}
					using UniqueRef<LibHac.Fs.Fsa.IFile> uniqueRef = default(UniqueRef<LibHac.Fs.Fsa.IFile>);
					result = sharedRef.Get.OpenFile(ref uniqueRef.Ref, ref path, OpenMode.Read);
					if (result.IsFailure() && ResultFs.PathNotFound.Includes(result))
					{
						flag = false;
					}
				}
				finally
				{
					path.Dispose();
				}
			}
			if (!flag)
			{
				return Result.Success;
			}
			return Recover(multiCommitInterface, sharedRef.Get, saveService);
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	Result IMultiCommitManager.Add([In][RequiresLocation] ref SharedRef<LibHac.FsSrv.Sf.IFileSystem> fileSystem)
	{
		return Add(ref fileSystem);
	}
}
