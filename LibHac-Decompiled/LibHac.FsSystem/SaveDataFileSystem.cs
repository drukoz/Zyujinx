using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.FsSystem.Save;
using LibHac.Os;

namespace LibHac.FsSystem;

/// <summary>
/// Reads and writes to the file system inside a journal integrity save data image file.
/// </summary>
/// <remarks>Based on nnSdk 17.5.0 (FS 17.0.0)</remarks>
public class SaveDataFileSystem : ISaveDataFileSystem, InternalStorageFileSystemHolder
{
	private SharedRef<IStorage> _baseStorage;

	private JournalIntegritySaveDataFileSystemDriver _saveFsDriver;

	private ISaveDataExtraDataAccessorObserver _cacheObserver;

	private ulong _saveDataId;

	private SaveDataSpaceId _spaceId;

	private ISaveDataCommitTimeStampGetter _commitTimeStampGetter;

	private RandomDataGenerator _randomGeneratorForCommit;

	private SdkMutex _mutex;

	private bool _canCommitProvisionally;

	public SaveDataFileSystem()
	{
		_baseStorage = default(SharedRef<IStorage>);
		_saveFsDriver = new JournalIntegritySaveDataFileSystemDriver();
		_cacheObserver = null;
		_mutex = new SdkMutex();
		_canCommitProvisionally = false;
	}

	public override void Dispose()
	{
		_saveFsDriver.FinalizeObject();
		_cacheObserver?.Unregister(_spaceId, _saveDataId);
		_saveFsDriver.Dispose();
		_baseStorage.Destroy();
		base.Dispose();
	}

	public static Result ExtractParameters(out JournalIntegritySaveDataParameters outParam, IStorage saveStorage, IBufferManager bufferManager, IMacGenerator macGenerator, IHash256GeneratorFactorySelector hashGeneratorFactorySelector, uint minimumVersion)
	{
		UnsafeHelpers.SkipParamInit<JournalIntegritySaveDataParameters>(out outParam);
		using JournalIntegritySaveDataFileSystemDriver journalIntegritySaveDataFileSystemDriver = new JournalIntegritySaveDataFileSystemDriver();
		Result size2 = saveStorage.GetSize(out var size);
		if (size2.IsFailure())
		{
			return size2.Miss();
		}
		ValueSubStorage baseStorage = new ValueSubStorage(saveStorage, 0L, size);
		try
		{
			size2 = journalIntegritySaveDataFileSystemDriver.Initialize(in baseStorage, bufferManager, macGenerator, hashGeneratorFactorySelector, minimumVersion);
			if (size2.IsFailure())
			{
				return size2.Miss();
			}
			journalIntegritySaveDataFileSystemDriver.ExtractParameters(out outParam);
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)baseStorage).Dispose();
		}
	}

	public Result Initialize(IStorage baseStorage, IBufferManager bufferManager, IMacGenerator macGenerator, IHash256GeneratorFactorySelector hashGeneratorFactorySelector, uint minimumVersion, bool canCommitProvisionally)
	{
		return Initialize(baseStorage, bufferManager, macGenerator, hashGeneratorFactorySelector, null, null, minimumVersion, canCommitProvisionally).Ret();
	}

	public Result Initialize(IStorage baseStorage, IBufferManager bufferManager, IMacGenerator macGenerator, IHash256GeneratorFactorySelector hashGeneratorFactorySelector, ISaveDataCommitTimeStampGetter timeStampGetter, RandomDataGenerator randomGenerator, uint minimumVersion, bool canCommitProvisionally)
	{
		Result size2 = baseStorage.GetSize(out var size);
		if (size2.IsFailure())
		{
			return size2.Miss();
		}
		ValueSubStorage baseStorage2 = new ValueSubStorage(baseStorage, 0L, size);
		try
		{
			size2 = _saveFsDriver.Initialize(in baseStorage2, bufferManager, macGenerator, hashGeneratorFactorySelector, minimumVersion);
			if (size2.IsFailure())
			{
				return size2.Miss();
			}
			_commitTimeStampGetter = timeStampGetter;
			_randomGeneratorForCommit = randomGenerator;
			_canCommitProvisionally = canCommitProvisionally;
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)baseStorage2).Dispose();
		}
	}

	public Result Initialize([In][RequiresLocation] ref SharedRef<IStorage> baseStorage, IBufferManager bufferManager, IMacGenerator macGenerator, IHash256GeneratorFactorySelector hashGeneratorFactorySelector, uint minimumVersion, bool canCommitProvisionally)
	{
		_baseStorage.SetByCopy(ref baseStorage);
		return Initialize(_baseStorage.Get, bufferManager, macGenerator, hashGeneratorFactorySelector, minimumVersion, canCommitProvisionally).Ret();
	}

	public Result Initialize([In][RequiresLocation] ref SharedRef<IStorage> baseStorage, IBufferManager bufferManager, IMacGenerator macGenerator, IHash256GeneratorFactorySelector hashGeneratorFactorySelector, ISaveDataCommitTimeStampGetter timeStampGetter, RandomDataGenerator randomGenerator, uint minimumVersion, bool canCommitProvisionally)
	{
		_baseStorage.SetByCopy(ref baseStorage);
		return Initialize(_baseStorage.Get, bufferManager, macGenerator, hashGeneratorFactorySelector, timeStampGetter, randomGenerator, minimumVersion, canCommitProvisionally).Ret();
	}

	protected override Result DoCreateFile([In][RequiresLocation] ref Path path, long size, CreateFileOptions option)
	{
		return _saveFsDriver.CreateFile(ref path, size, option).Ret();
	}

	protected override Result DoDeleteFile([In][RequiresLocation] ref Path path)
	{
		return _saveFsDriver.DeleteFile(ref path).Ret();
	}

	protected override Result DoCreateDirectory([In][RequiresLocation] ref Path path)
	{
		return _saveFsDriver.CreateDirectory(ref path).Ret();
	}

	protected override Result DoDeleteDirectory([In][RequiresLocation] ref Path path)
	{
		return _saveFsDriver.DeleteDirectory(ref path).Ret();
	}

	protected override Result DoDeleteDirectoryRecursively([In][RequiresLocation] ref Path path)
	{
		return _saveFsDriver.DeleteDirectoryRecursively(ref path).Ret();
	}

	protected override Result DoCleanDirectoryRecursively([In][RequiresLocation] ref Path path)
	{
		return _saveFsDriver.CleanDirectoryRecursively(ref path).Ret();
	}

	protected override Result DoRenameFile([In][RequiresLocation] ref Path currentPath, [In][RequiresLocation] ref Path newPath)
	{
		return _saveFsDriver.RenameFile(ref currentPath, ref newPath).Ret();
	}

	protected override Result DoRenameDirectory([In][RequiresLocation] ref Path currentPath, [In][RequiresLocation] ref Path newPath)
	{
		return _saveFsDriver.RenameDirectory(ref currentPath, ref newPath).Ret();
	}

	protected override Result DoGetEntryType(out DirectoryEntryType entryType, [In][RequiresLocation] ref Path path)
	{
		return _saveFsDriver.GetEntryType(out entryType, ref path).Ret();
	}

	protected override Result DoOpenFile(ref UniqueRef<IFile> outFile, [In][RequiresLocation] ref Path path, OpenMode mode)
	{
		using UniqueRef<IFile> uniqueRef = default(UniqueRef<IFile>);
		Result result = _saveFsDriver.OpenFile(ref uniqueRef.Ref, ref path, mode);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		using UniqueRef<_003CSaveDataFileSystem_003EFE419B0D3B028EE31388FD56A91E1BBA202FB77F205E8CDFA76941BA9848BAE20__SaveDataFile> uniqueRef2 = new UniqueRef<_003CSaveDataFileSystem_003EFE419B0D3B028EE31388FD56A91E1BBA202FB77F205E8CDFA76941BA9848BAE20__SaveDataFile>(new _003CSaveDataFileSystem_003EFE419B0D3B028EE31388FD56A91E1BBA202FB77F205E8CDFA76941BA9848BAE20__SaveDataFile(ref uniqueRef.Ref));
		outFile.Set(ref uniqueRef2.Ref);
		return Result.Success;
	}

	protected override Result DoOpenDirectory(ref UniqueRef<IDirectory> outDirectory, [In][RequiresLocation] ref Path path, OpenDirectoryMode mode)
	{
		return _saveFsDriver.OpenDirectory(ref outDirectory, ref path, mode).Ret();
	}

	private Result DoCommit(bool updateTimeStamp)
	{
		if (updateTimeStamp && _commitTimeStampGetter != null)
		{
			Result result = ReadExtraData(out var extraData);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			if (_commitTimeStampGetter.Get(out var timeStamp).IsSuccess())
			{
				extraData.TimeStamp = timeStamp;
			}
			long reference = 0L;
			do
			{
				_randomGeneratorForCommit(SpanHelpers.AsByteSpan<long>(ref reference));
			}
			while (reference == 0L || reference == extraData.CommitId);
			extraData.CommitId = reference;
			result = WriteExtraData(in extraData);
			if (result.IsFailure())
			{
				return result.Miss();
			}
		}
		return _saveFsDriver.Commit().Ret();
	}

	protected override Result DoCommit()
	{
		return DoCommit(updateTimeStamp: true).Ret();
	}

	public long GetCounterForBundledCommit()
	{
		return _saveFsDriver.GetCounterForBundledCommit();
	}

	protected override Result DoCommitProvisionally(long counter)
	{
		ScopedLock<SdkMutex> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			if (!_canCommitProvisionally)
			{
				return ResultFs.UnsupportedCommitProvisionallyForSaveDataFileSystem.Log();
			}
			return _saveFsDriver.CommitProvisionally(counter).Ret();
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	protected override Result DoRollback()
	{
		ScopedLock<SdkMutex> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			return _saveFsDriver.Rollback().Ret();
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	protected override Result DoGetFreeSpaceSize(out long freeSpace, [In][RequiresLocation] ref Path path)
	{
		return _saveFsDriver.GetFreeSpaceSize(out freeSpace, ref path).Ret();
	}

	protected override Result DoGetTotalSpaceSize(out long totalSpace, [In][RequiresLocation] ref Path path)
	{
		return _saveFsDriver.GetTotalSpaceSize(out totalSpace, ref path).Ret();
	}

	protected override Result DoGetFileSystemAttribute(out FileSystemAttribute outAttribute)
	{
		return _saveFsDriver.GetFileSystemAttribute(out outAttribute).Ret();
	}

	public override Result WriteExtraData(in SaveDataExtraData extraData)
	{
		return _saveFsDriver.WriteExtraData(in global::System.Runtime.CompilerServices.Unsafe.As<SaveDataExtraData, JournalIntegritySaveDataFileSystem.ExtraData>(ref global::System.Runtime.CompilerServices.Unsafe.AsRef<SaveDataExtraData>(ref extraData))).Ret();
	}

	public override Result CommitExtraData(bool updateTimeStamp)
	{
		return DoCommit(updateTimeStamp).Ret();
	}

	public override Result ReadExtraData(out SaveDataExtraData extraData)
	{
		UnsafeHelpers.SkipParamInit<SaveDataExtraData>(out extraData);
		_saveFsDriver.ReadExtraData(out global::System.Runtime.CompilerServices.Unsafe.As<SaveDataExtraData, JournalIntegritySaveDataFileSystem.ExtraData>(ref extraData));
		return Result.Success;
	}

	public override void RegisterExtraDataAccessorObserver(ISaveDataExtraDataAccessorObserver observer, SaveDataSpaceId spaceId, ulong saveDataId)
	{
		_cacheObserver = observer;
		_spaceId = spaceId;
		_saveDataId = saveDataId;
	}

	public override bool IsSaveDataFileSystemCacheEnabled()
	{
		return true;
	}

	public override Result RollbackOnlyModified()
	{
		ScopedLock<SdkMutex> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			return _saveFsDriver.RollbackOnlyModified().Ret();
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public IInternalStorageFileSystem GetInternalStorageFileSystem()
	{
		return _saveFsDriver;
	}
}
