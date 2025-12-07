using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs.Fsa;

namespace LibHac.Fs;

/// <summary>
/// Wraps an <see cref="T:LibHac.Fs.Fsa.IFileSystem" /> and only allows read operations on it.
/// </summary>
/// <remarks>Based on nnSdk 13.4.0 (FS 13.1.0)</remarks>
public class ReadOnlyFileSystem : IFileSystem
{
	private SharedRef<IFileSystem> _baseFileSystem;

	public ReadOnlyFileSystem([In][RequiresLocation] ref SharedRef<IFileSystem> baseFileSystem)
	{
		_baseFileSystem = SharedRef<IFileSystem>.CreateCopy(ref baseFileSystem);
	}

	public override void Dispose()
	{
		_baseFileSystem.Destroy();
		base.Dispose();
	}

	protected override Result DoOpenFile(ref UniqueRef<IFile> outFile, [In][RequiresLocation] ref Path path, OpenMode mode)
	{
		if ((mode & OpenMode.All) != OpenMode.Read)
		{
			return ResultFs.InvalidModeForFileOpen.Log();
		}
		using UniqueRef<IFile> uniqueRef = default(UniqueRef<IFile>);
		Result result = _baseFileSystem.Get.OpenFile(ref uniqueRef.Ref, ref path, mode);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		outFile.Reset(new _003CReadOnlyFileSystem_003EF7F3513BD83502ACF4BF5800B7609D7A842376AF3954D1E1E67E64FD03A6E9C6A__ReadOnlyFile(ref uniqueRef.Ref));
		return Result.Success;
	}

	protected override Result DoOpenDirectory(ref UniqueRef<IDirectory> outDirectory, [In][RequiresLocation] ref Path path, OpenDirectoryMode mode)
	{
		return _baseFileSystem.Get.OpenDirectory(ref outDirectory, ref path, mode);
	}

	protected override Result DoGetEntryType(out DirectoryEntryType entryType, [In][RequiresLocation] ref Path path)
	{
		return _baseFileSystem.Get.GetEntryType(out entryType, ref path);
	}

	protected override Result DoCreateFile([In][RequiresLocation] ref Path path, long size, CreateFileOptions option)
	{
		return ResultFs.UnsupportedWriteForReadOnlyFileSystem.Log();
	}

	protected override Result DoDeleteFile([In][RequiresLocation] ref Path path)
	{
		return ResultFs.UnsupportedWriteForReadOnlyFileSystem.Log();
	}

	protected override Result DoCreateDirectory([In][RequiresLocation] ref Path path)
	{
		return ResultFs.UnsupportedWriteForReadOnlyFileSystem.Log();
	}

	protected override Result DoDeleteDirectory([In][RequiresLocation] ref Path path)
	{
		return ResultFs.UnsupportedWriteForReadOnlyFileSystem.Log();
	}

	protected override Result DoDeleteDirectoryRecursively([In][RequiresLocation] ref Path path)
	{
		return ResultFs.UnsupportedWriteForReadOnlyFileSystem.Log();
	}

	protected override Result DoCleanDirectoryRecursively([In][RequiresLocation] ref Path path)
	{
		return ResultFs.UnsupportedWriteForReadOnlyFileSystem.Log();
	}

	protected override Result DoRenameFile([In][RequiresLocation] ref Path currentPath, [In][RequiresLocation] ref Path newPath)
	{
		return ResultFs.UnsupportedWriteForReadOnlyFileSystem.Log();
	}

	protected override Result DoRenameDirectory([In][RequiresLocation] ref Path currentPath, [In][RequiresLocation] ref Path newPath)
	{
		return ResultFs.UnsupportedWriteForReadOnlyFileSystem.Log();
	}

	protected override Result DoCommit()
	{
		return Result.Success;
	}

	protected override Result DoCommitProvisionally(long counter)
	{
		return ResultFs.UnsupportedCommitProvisionallyForReadOnlyFileSystem.Log();
	}

	protected override Result DoGetFreeSpaceSize(out long freeSpace, [In][RequiresLocation] ref Path path)
	{
		return _baseFileSystem.Get.GetFreeSpaceSize(out freeSpace, ref path);
	}

	protected override Result DoGetTotalSpaceSize(out long totalSpace, [In][RequiresLocation] ref Path path)
	{
		global::System.Runtime.CompilerServices.Unsafe.SkipInit<long>(ref totalSpace);
		return ResultFs.UnsupportedGetTotalSpaceSizeForReadOnlyFileSystem.Log();
	}

	protected override Result DoGetFileSystemAttribute(out FileSystemAttribute outAttribute)
	{
		return _baseFileSystem.Get.GetFileSystemAttribute(out outAttribute);
	}
}
