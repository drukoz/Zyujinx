using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;

namespace LibHac.FsSystem;

/// <summary>
/// Wraps an <see cref="T:LibHac.Fs.Fsa.IFileSystem" />, converting its returned <see cref="T:LibHac.Result" />s to different
/// <see cref="T:LibHac.Result" />s based on the <see cref="M:LibHac.FsSystem.IResultConvertFileSystem`1.ConvertResult(LibHac.Result)" /> function.
/// </summary>
/// <remarks>Based on nnSdk 17.5.0 (FS 17.0.0)</remarks>
public abstract class IResultConvertFileSystem<T> : ISaveDataFileSystem where T : IFileSystem
{
	private SharedRef<T> _baseFileSystem;

	protected IResultConvertFileSystem([In][RequiresLocation] ref SharedRef<T> baseFileSystem)
	{
		_baseFileSystem = SharedRef<T>.CreateCopy(ref baseFileSystem);
	}

	public override void Dispose()
	{
		_baseFileSystem.Destroy();
		base.Dispose();
	}

	protected T GetFileSystem()
	{
		return _baseFileSystem.Get;
	}

	protected abstract Result ConvertResult(Result result);

	protected override Result DoCreateFile([In][RequiresLocation] ref Path path, long size, CreateFileOptions option)
	{
		return ConvertResult(_baseFileSystem.Get.CreateFile(ref path, size)).Ret();
	}

	protected override Result DoDeleteFile([In][RequiresLocation] ref Path path)
	{
		return ConvertResult(_baseFileSystem.Get.DeleteFile(ref path)).Ret();
	}

	protected override Result DoCreateDirectory([In][RequiresLocation] ref Path path)
	{
		return ConvertResult(_baseFileSystem.Get.CreateDirectory(ref path)).Ret();
	}

	protected override Result DoDeleteDirectory([In][RequiresLocation] ref Path path)
	{
		return ConvertResult(_baseFileSystem.Get.DeleteDirectory(ref path)).Ret();
	}

	protected override Result DoDeleteDirectoryRecursively([In][RequiresLocation] ref Path path)
	{
		return ConvertResult(_baseFileSystem.Get.DeleteDirectoryRecursively(ref path)).Ret();
	}

	protected override Result DoCleanDirectoryRecursively([In][RequiresLocation] ref Path path)
	{
		return ConvertResult(_baseFileSystem.Get.CleanDirectoryRecursively(ref path)).Ret();
	}

	protected override Result DoRenameFile([In][RequiresLocation] ref Path currentPath, [In][RequiresLocation] ref Path newPath)
	{
		return ConvertResult(_baseFileSystem.Get.RenameFile(ref currentPath, ref newPath)).Ret();
	}

	protected override Result DoRenameDirectory([In][RequiresLocation] ref Path currentPath, [In][RequiresLocation] ref Path newPath)
	{
		return ConvertResult(_baseFileSystem.Get.RenameDirectory(ref currentPath, ref newPath)).Ret();
	}

	protected override Result DoGetEntryType(out DirectoryEntryType entryType, [In][RequiresLocation] ref Path path)
	{
		return ConvertResult(_baseFileSystem.Get.GetEntryType(out entryType, ref path)).Ret();
	}

	protected override Result DoCommit()
	{
		return ConvertResult(_baseFileSystem.Get.Commit()).Ret();
	}

	protected override Result DoCommitProvisionally(long counter)
	{
		return ConvertResult(_baseFileSystem.Get.CommitProvisionally(counter)).Ret();
	}

	protected override Result DoRollback()
	{
		return ConvertResult(_baseFileSystem.Get.Rollback()).Ret();
	}

	protected override Result DoFlush()
	{
		return ConvertResult(_baseFileSystem.Get.Flush()).Ret();
	}

	protected override Result DoGetFileTimeStampRaw(out FileTimeStampRaw timeStamp, [In][RequiresLocation] ref Path path)
	{
		return ConvertResult(_baseFileSystem.Get.GetFileTimeStampRaw(out timeStamp, ref path)).Ret();
	}

	protected override Result DoQueryEntry(global::System.Span<byte> outBuffer, global::System.ReadOnlySpan<byte> inBuffer, QueryId queryId, [In][RequiresLocation] ref Path path)
	{
		return ConvertResult(_baseFileSystem.Get.QueryEntry(outBuffer, inBuffer, queryId, ref path)).Ret();
	}

	protected override Result DoGetFreeSpaceSize(out long freeSpace, [In][RequiresLocation] ref Path path)
	{
		return ConvertResult(_baseFileSystem.Get.GetFreeSpaceSize(out freeSpace, ref path)).Ret();
	}

	protected override Result DoGetTotalSpaceSize(out long totalSpace, [In][RequiresLocation] ref Path path)
	{
		return ConvertResult(_baseFileSystem.Get.GetTotalSpaceSize(out totalSpace, ref path)).Ret();
	}

	protected override Result DoGetFileSystemAttribute(out FileSystemAttribute outAttribute)
	{
		return ConvertResult(_baseFileSystem.Get.GetFileSystemAttribute(out outAttribute)).Ret();
	}
}
