using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;

namespace LibHac.FsSystem;

/// <summary>
/// An <see cref="T:LibHac.Fs.Fsa.IFileSystem" /> wrapper that forwards all calls to the base <see cref="T:LibHac.Fs.Fsa.IFileSystem" />.
/// Primarily meant for use as a base class when the derived class only needs to override some of the methods.
/// </summary>
/// <remarks>Based on nnSdk 13.4.0 (FS 13.1.0)</remarks>
public class ForwardingFileSystem : IFileSystem
{
	protected SharedRef<IFileSystem> BaseFileSystem;

	protected ForwardingFileSystem([In][RequiresLocation] ref SharedRef<IFileSystem> baseFileSystem)
	{
		BaseFileSystem = SharedRef<IFileSystem>.CreateCopy(ref baseFileSystem);
	}

	public override void Dispose()
	{
		BaseFileSystem.Destroy();
		base.Dispose();
	}

	protected override Result DoCreateFile([In][RequiresLocation] ref Path path, long size, CreateFileOptions option)
	{
		return BaseFileSystem.Get.CreateFile(ref path, size, option);
	}

	protected override Result DoDeleteFile([In][RequiresLocation] ref Path path)
	{
		return BaseFileSystem.Get.DeleteFile(ref path);
	}

	protected override Result DoCreateDirectory([In][RequiresLocation] ref Path path)
	{
		return BaseFileSystem.Get.CreateDirectory(ref path);
	}

	protected override Result DoDeleteDirectory([In][RequiresLocation] ref Path path)
	{
		return BaseFileSystem.Get.DeleteDirectory(ref path);
	}

	protected override Result DoDeleteDirectoryRecursively([In][RequiresLocation] ref Path path)
	{
		return BaseFileSystem.Get.DeleteDirectoryRecursively(ref path);
	}

	protected override Result DoCleanDirectoryRecursively([In][RequiresLocation] ref Path path)
	{
		return BaseFileSystem.Get.CleanDirectoryRecursively(ref path);
	}

	protected override Result DoRenameFile([In][RequiresLocation] ref Path currentPath, [In][RequiresLocation] ref Path newPath)
	{
		return BaseFileSystem.Get.RenameFile(ref currentPath, ref newPath);
	}

	protected override Result DoRenameDirectory([In][RequiresLocation] ref Path currentPath, [In][RequiresLocation] ref Path newPath)
	{
		return BaseFileSystem.Get.RenameDirectory(ref currentPath, ref newPath);
	}

	protected override Result DoGetEntryType(out DirectoryEntryType entryType, [In][RequiresLocation] ref Path path)
	{
		return BaseFileSystem.Get.GetEntryType(out entryType, ref path);
	}

	protected override Result DoGetFreeSpaceSize(out long freeSpace, [In][RequiresLocation] ref Path path)
	{
		return BaseFileSystem.Get.GetFreeSpaceSize(out freeSpace, ref path);
	}

	protected override Result DoGetTotalSpaceSize(out long totalSpace, [In][RequiresLocation] ref Path path)
	{
		return BaseFileSystem.Get.GetTotalSpaceSize(out totalSpace, ref path);
	}

	protected override Result DoOpenFile(ref UniqueRef<IFile> outFile, [In][RequiresLocation] ref Path path, OpenMode mode)
	{
		return BaseFileSystem.Get.OpenFile(ref outFile, ref path, mode);
	}

	protected override Result DoOpenDirectory(ref UniqueRef<IDirectory> outDirectory, [In][RequiresLocation] ref Path path, OpenDirectoryMode mode)
	{
		return BaseFileSystem.Get.OpenDirectory(ref outDirectory, ref path, mode);
	}

	protected override Result DoCommit()
	{
		return BaseFileSystem.Get.Commit();
	}

	protected override Result DoCommitProvisionally(long counter)
	{
		return BaseFileSystem.Get.CommitProvisionally(counter);
	}

	protected override Result DoRollback()
	{
		return BaseFileSystem.Get.Rollback();
	}

	protected override Result DoFlush()
	{
		return BaseFileSystem.Get.Flush();
	}

	protected override Result DoGetFileTimeStampRaw(out FileTimeStampRaw timeStamp, [In][RequiresLocation] ref Path path)
	{
		return BaseFileSystem.Get.GetFileTimeStampRaw(out timeStamp, ref path);
	}

	protected override Result DoGetFileSystemAttribute(out FileSystemAttribute outAttribute)
	{
		return BaseFileSystem.Get.GetFileSystemAttribute(out outAttribute);
	}

	protected override Result DoQueryEntry(global::System.Span<byte> outBuffer, global::System.ReadOnlySpan<byte> inBuffer, QueryId queryId, [In][RequiresLocation] ref Path path)
	{
		return BaseFileSystem.Get.QueryEntry(outBuffer, inBuffer, queryId, ref path);
	}
}
