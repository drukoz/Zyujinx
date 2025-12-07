using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.FsSystem;

namespace LibHac.FsSrv.Impl;

/// <summary>
/// Wraps an <see cref="T:LibHac.FsSystem.ISaveDataFileSystem" />.
/// Upon disposal the base file system is returned to the provided <see cref="T:LibHac.FsSrv.Impl.SaveDataFileSystemCacheManager" />.
/// </summary>
/// <remarks>Based on nnSdk 17.5.0 (FS 17.0.0)</remarks>
public class SaveDataFileSystemCacheRegister : IFileSystem
{
	private SharedRef<ISaveDataFileSystem> _baseFileSystem;

	private SaveDataFileSystemCacheManager _cacheManager;

	private SaveDataSpaceId _spaceId;

	private ulong _saveDataId;

	public SaveDataFileSystemCacheRegister([In][RequiresLocation] ref SharedRef<ISaveDataFileSystem> baseFileSystem, SaveDataFileSystemCacheManager cacheManager, SaveDataSpaceId spaceId, ulong saveDataId)
	{
		_baseFileSystem = SharedRef<ISaveDataFileSystem>.CreateCopy(ref baseFileSystem);
		_cacheManager = cacheManager;
		_spaceId = spaceId;
		_saveDataId = saveDataId;
	}

	public override void Dispose()
	{
		_cacheManager.Register(ref _baseFileSystem, _spaceId, _saveDataId);
		_baseFileSystem.Destroy();
		base.Dispose();
	}

	protected override Result DoOpenFile(ref UniqueRef<IFile> outFile, [In][RequiresLocation] ref Path path, OpenMode mode)
	{
		return _baseFileSystem.Get.OpenFile(ref outFile, ref path, mode).Ret();
	}

	protected override Result DoOpenDirectory(ref UniqueRef<IDirectory> outDirectory, [In][RequiresLocation] ref Path path, OpenDirectoryMode mode)
	{
		return _baseFileSystem.Get.OpenDirectory(ref outDirectory, ref path, mode).Ret();
	}

	protected override Result DoGetEntryType(out DirectoryEntryType entryType, [In][RequiresLocation] ref Path path)
	{
		return _baseFileSystem.Get.GetEntryType(out entryType, ref path).Ret();
	}

	protected override Result DoCreateFile([In][RequiresLocation] ref Path path, long size, CreateFileOptions option)
	{
		return _baseFileSystem.Get.CreateFile(ref path, size, option).Ret();
	}

	protected override Result DoDeleteFile([In][RequiresLocation] ref Path path)
	{
		return _baseFileSystem.Get.DeleteFile(ref path).Ret();
	}

	protected override Result DoCreateDirectory([In][RequiresLocation] ref Path path)
	{
		return _baseFileSystem.Get.CreateDirectory(ref path).Ret();
	}

	protected override Result DoDeleteDirectory([In][RequiresLocation] ref Path path)
	{
		return _baseFileSystem.Get.DeleteDirectory(ref path).Ret();
	}

	protected override Result DoDeleteDirectoryRecursively([In][RequiresLocation] ref Path path)
	{
		return _baseFileSystem.Get.DeleteDirectoryRecursively(ref path).Ret();
	}

	protected override Result DoCleanDirectoryRecursively([In][RequiresLocation] ref Path path)
	{
		return _baseFileSystem.Get.CleanDirectoryRecursively(ref path).Ret();
	}

	protected override Result DoRenameFile([In][RequiresLocation] ref Path currentPath, [In][RequiresLocation] ref Path newPath)
	{
		return _baseFileSystem.Get.RenameFile(ref currentPath, ref newPath).Ret();
	}

	protected override Result DoRenameDirectory([In][RequiresLocation] ref Path currentPath, [In][RequiresLocation] ref Path newPath)
	{
		return _baseFileSystem.Get.RenameDirectory(ref currentPath, ref newPath).Ret();
	}

	protected override Result DoCommit()
	{
		return _baseFileSystem.Get.Commit().Ret();
	}

	protected override Result DoCommitProvisionally(long counter)
	{
		return _baseFileSystem.Get.CommitProvisionally(counter).Ret();
	}

	protected override Result DoRollback()
	{
		return _baseFileSystem.Get.Rollback().Ret();
	}

	protected override Result DoGetFreeSpaceSize(out long freeSpace, [In][RequiresLocation] ref Path path)
	{
		return _baseFileSystem.Get.GetFreeSpaceSize(out freeSpace, ref path).Ret();
	}

	protected override Result DoGetTotalSpaceSize(out long totalSpace, [In][RequiresLocation] ref Path path)
	{
		return _baseFileSystem.Get.GetTotalSpaceSize(out totalSpace, ref path).Ret();
	}

	protected override Result DoGetFileSystemAttribute(out FileSystemAttribute outAttribute)
	{
		return _baseFileSystem.Get.GetFileSystemAttribute(out outAttribute).Ret();
	}
}
