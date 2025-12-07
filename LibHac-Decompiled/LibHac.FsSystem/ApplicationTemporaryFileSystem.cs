using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.FsSystem.Save;

namespace LibHac.FsSystem;

public class ApplicationTemporaryFileSystem : ISaveDataFileSystem, ISaveDataExtraDataAccessor, global::System.IDisposable
{
	private SharedRef<IStorage> _baseStorage;

	private IntegritySaveDataFileSystemDriver _saveFsDriver;

	private bool _isInitialized;

	private ISaveDataExtraDataAccessorObserver _cacheObserver;

	private ulong _saveDataId;

	private SaveDataSpaceId _spaceId;

	public ApplicationTemporaryFileSystem()
	{
		_baseStorage = default(SharedRef<IStorage>);
		_saveFsDriver = new IntegritySaveDataFileSystemDriver();
		_isInitialized = false;
		_cacheObserver = null;
	}

	public override void Dispose()
	{
		if (_isInitialized)
		{
			_saveFsDriver.Commit().IgnoreResult();
			_saveFsDriver.FinalizeObject();
			_cacheObserver?.Unregister(_spaceId, _saveDataId);
			_isInitialized = false;
		}
		_saveFsDriver.Dispose();
		_baseStorage.Destroy();
		base.Dispose();
	}

	public Result Initialize(IStorage baseStorage, IBufferManager bufferManager, IMacGenerator macGenerator, IHash256GeneratorFactorySelector hashGeneratorFactorySelector)
	{
		Result size2 = baseStorage.GetSize(out var size);
		if (size2.IsFailure())
		{
			return size2.Miss();
		}
		ValueSubStorage saveFileStorage = new ValueSubStorage(baseStorage, 0L, size);
		try
		{
			size2 = _saveFsDriver.Initialize(in saveFileStorage, bufferManager, macGenerator, hashGeneratorFactorySelector);
			if (size2.IsFailure())
			{
				return size2.Miss();
			}
			_isInitialized = true;
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)saveFileStorage).Dispose();
		}
	}

	public Result Initialize([In][RequiresLocation] ref SharedRef<IStorage> baseStorage, IBufferManager bufferManager, IMacGenerator macGenerator, IHash256GeneratorFactorySelector hashGeneratorFactorySelector)
	{
		_baseStorage.SetByCopy(ref baseStorage);
		return Initialize(_baseStorage.Get, bufferManager, macGenerator, hashGeneratorFactorySelector).Ret();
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
		using UniqueRef<_003CApplicationTemporaryFileSystem_003EF906B4A21DC290DE505EB0CD4A8D809557B19361EC4143C72CBC667F19E263914__ApplicationTemporaryFile> uniqueRef2 = new UniqueRef<_003CApplicationTemporaryFileSystem_003EF906B4A21DC290DE505EB0CD4A8D809557B19361EC4143C72CBC667F19E263914__ApplicationTemporaryFile>(new _003CApplicationTemporaryFileSystem_003EF906B4A21DC290DE505EB0CD4A8D809557B19361EC4143C72CBC667F19E263914__ApplicationTemporaryFile(ref uniqueRef.Ref));
		outFile.Set(ref uniqueRef2.Ref);
		return Result.Success;
	}

	protected override Result DoOpenDirectory(ref UniqueRef<IDirectory> outDirectory, [In][RequiresLocation] ref Path path, OpenDirectoryMode mode)
	{
		return _saveFsDriver.OpenDirectory(ref outDirectory, ref path, mode).Ret();
	}

	protected override Result DoCommit()
	{
		return _saveFsDriver.Commit().Ret();
	}

	protected override Result DoCommitProvisionally(long counter)
	{
		return ResultFs.UnsupportedCommitProvisionallyForApplicationTemporaryFileSystem.Log();
	}

	protected override Result DoRollback()
	{
		return Result.Success;
	}

	protected override Result DoGetFreeSpaceSize(out long freeSpace, [In][RequiresLocation] ref Path path)
	{
		return _saveFsDriver.GetFreeSpaceSize(out freeSpace, ref path).Ret();
	}

	protected override Result DoGetTotalSpaceSize(out long totalSpace, [In][RequiresLocation] ref Path path)
	{
		return _saveFsDriver.GetTotalSpaceSize(out totalSpace, ref path).Ret();
	}

	public override bool IsSaveDataFileSystemCacheEnabled()
	{
		return false;
	}

	public override Result RollbackOnlyModified()
	{
		return ResultFs.UnsupportedRollbackOnlyModifiedForApplicationTemporaryFileSystem.Log();
	}

	protected override Result DoGetFileSystemAttribute(out FileSystemAttribute outAttribute)
	{
		return _saveFsDriver.GetFileSystemAttribute(out outAttribute).Ret();
	}

	public override Result WriteExtraData(in SaveDataExtraData extraData)
	{
		return _saveFsDriver.WriteExtraData(in global::System.Runtime.CompilerServices.Unsafe.As<SaveDataExtraData, IntegritySaveDataFileSystem.ExtraData>(ref global::System.Runtime.CompilerServices.Unsafe.AsRef<SaveDataExtraData>(ref extraData))).Ret();
	}

	public override Result CommitExtraData(bool updateTimeStamp)
	{
		return DoCommit().Ret();
	}

	public override Result ReadExtraData(out SaveDataExtraData extraData)
	{
		UnsafeHelpers.SkipParamInit<SaveDataExtraData>(out extraData);
		_saveFsDriver.ReadExtraData(out global::System.Runtime.CompilerServices.Unsafe.As<SaveDataExtraData, IntegritySaveDataFileSystem.ExtraData>(ref extraData));
		return Result.Success;
	}

	public override void RegisterExtraDataAccessorObserver(ISaveDataExtraDataAccessorObserver observer, SaveDataSpaceId spaceId, ulong saveDataId)
	{
		_cacheObserver = observer;
		_spaceId = spaceId;
		_saveDataId = saveDataId;
	}
}
