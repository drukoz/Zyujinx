using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Common.Keys;
using LibHac.Tools.FsSystem;
using LibHac.Tools.FsSystem.NcaUtils;

namespace LibHac.Fs.Fsa;

/// <summary>
/// Provides an interface for accessing a file system. <c>/</c> is used as the path delimiter.
/// </summary>
/// <remarks>Based on nnSdk 13.4.0 (FS 13.1.0)</remarks>
public abstract class IFileSystem : global::System.IDisposable
{
	public virtual void Dispose()
	{
	}

	/// <summary>
	/// Creates or overwrites a file at the specified path.
	/// </summary>
	/// <param name="path">The full path of the file to create.</param>
	/// <param name="size">The initial size of the created file.</param>
	/// <param name="option">Flags to control how the file is created.
	/// Should usually be <see cref="F:LibHac.Fs.Fsa.CreateFileOptions.None" /></param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.PathNotFound" />: The parent directory of the specified path does not exist.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.PathAlreadyExists" />: Specified path already exists as either a file or directory.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.UsableSpaceNotEnough" />: Insufficient free space to create the file.</returns>
	public Result CreateFile([In][RequiresLocation] ref Path path, long size, CreateFileOptions option)
	{
		if (size < 0)
		{
			return ResultFs.OutOfRange.Log();
		}
		return DoCreateFile(ref path, size, option);
	}

	/// <summary>
	/// Creates or overwrites a file at the specified path.
	/// </summary>
	/// <param name="path">The full path of the file to create.</param>
	/// <param name="size">The initial size of the created file.
	/// Should usually be <see cref="F:LibHac.Fs.Fsa.CreateFileOptions.None" /></param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.PathNotFound" />: The parent directory of the specified path does not exist.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.PathAlreadyExists" />: Specified path already exists as either a file or directory.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.UsableSpaceNotEnough" />: Insufficient free space to create the file.</returns>
	public Result CreateFile([In][RequiresLocation] ref Path path, long size)
	{
		return CreateFile(ref path, size, CreateFileOptions.None);
	}

	/// <summary>
	/// Deletes the specified file.
	/// </summary>
	/// <param name="path">The full path of the file to delete.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.PathNotFound" />: The specified path does not exist or is a directory.</returns>
	public Result DeleteFile([In][RequiresLocation] ref Path path)
	{
		return DoDeleteFile(ref path);
	}

	/// <summary>
	/// Creates all directories and subdirectories in the specified path unless they already exist.
	/// </summary>
	/// <param name="path">The full path of the directory to create.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.PathNotFound" />: The parent directory of the specified path does not exist.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.PathAlreadyExists" />: Specified path already exists as either a file or directory.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.UsableSpaceNotEnough" />: Insufficient free space to create the directory.</returns>
	public Result CreateDirectory([In][RequiresLocation] ref Path path)
	{
		return DoCreateDirectory(ref path);
	}

	/// <summary>
	/// Deletes the specified directory.
	/// </summary>
	/// <param name="path">The full path of the directory to delete.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.PathNotFound" />: The specified path does not exist or is a file.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.DirectoryNotEmpty" />: The specified directory is not empty.</returns>
	public Result DeleteDirectory([In][RequiresLocation] ref Path path)
	{
		return DoDeleteDirectory(ref path);
	}

	/// <summary>
	/// Deletes the specified directory and any subdirectories and files in the directory.
	/// </summary>
	/// <param name="path">The full path of the directory to delete.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.PathNotFound" />: The specified path does not exist or is a file.</returns>
	public Result DeleteDirectoryRecursively([In][RequiresLocation] ref Path path)
	{
		return DoDeleteDirectoryRecursively(ref path);
	}

	/// <summary>
	/// Deletes any subdirectories and files in the specified directory.
	/// </summary>
	/// <param name="path">The full path of the directory to clean.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.PathNotFound" />: The specified path does not exist or is a file.</returns>
	public Result CleanDirectoryRecursively([In][RequiresLocation] ref Path path)
	{
		return DoCleanDirectoryRecursively(ref path);
	}

	/// <summary>
	/// Renames or moves a file to a new location.
	/// </summary>
	/// <param name="currentPath">The current full path of the file to rename.</param>
	/// <param name="newPath">The new full path of the file.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.PathNotFound" />: <paramref name="currentPath" /> does not exist or is a directory.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.PathNotFound" />: <paramref name="newPath" />'s parent directory does not exist.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.PathAlreadyExists" />: <paramref name="newPath" /> already exists as either a file or directory.</returns>
	/// <remarks>
	/// If <paramref name="currentPath" /> and <paramref name="newPath" /> are the same, this function does nothing and returns successfully.
	/// </remarks>
	public Result RenameFile([In][RequiresLocation] ref Path currentPath, [In][RequiresLocation] ref Path newPath)
	{
		return DoRenameFile(ref currentPath, ref newPath);
	}

	/// <summary>
	/// Renames or moves a directory to a new location.
	/// </summary>
	/// <param name="currentPath">The full path of the directory to rename.</param>
	/// <param name="newPath">The new full path of the directory.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.PathNotFound" />: <paramref name="currentPath" /> does not exist or is a file.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.PathNotFound" />: <paramref name="newPath" />'s parent directory does not exist.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.PathAlreadyExists" />: <paramref name="newPath" /> already exists as either a file or directory.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.DirectoryUnrenamable" />: Either <paramref name="currentPath" /> or <paramref name="newPath" /> is a subpath of the other.</returns>
	/// <remarks>
	/// If <paramref name="currentPath" /> and <paramref name="newPath" /> are the same, this function does nothing and returns <see cref="P:LibHac.Result.Success" />.
	/// </remarks>
	public Result RenameDirectory([In][RequiresLocation] ref Path currentPath, [In][RequiresLocation] ref Path newPath)
	{
		return DoRenameDirectory(ref currentPath, ref newPath);
	}

	/// <summary>
	/// Determines whether the specified path is a file or directory, or does not exist.
	/// </summary>
	/// <param name="entryType">If the operation returns successfully, contains the <see cref="T:LibHac.Fs.DirectoryEntryType" /> of the file.</param>
	/// <param name="path">The full path to check.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.PathNotFound" />: The specified path does not exist.</returns>
	public Result GetEntryType(out DirectoryEntryType entryType, [In][RequiresLocation] ref Path path)
	{
		return DoGetEntryType(out entryType, ref path);
	}

	/// <summary>
	/// Determines whether the specified path is a file or directory, or does not exist.
	/// </summary>
	/// <param name="entryType">If the operation returns successfully, contains the <see cref="T:LibHac.Fs.DirectoryEntryType" /> of the file.</param>
	/// <param name="path">The full path to check.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.PathNotFound" />: The specified path does not exist.</returns>
	public Result GetEntryType(out DirectoryEntryType entryType, U8Span path)
	{
		UnsafeHelpers.SkipParamInit<DirectoryEntryType>(out entryType);
		if (path.IsNull())
		{
			return ResultFs.NullptrArgument.Log();
		}
		Path path2 = new Path();
		try
		{
			Result result = path2.InitializeWithNormalization(path);
			if (result.IsFailure())
			{
				return result;
			}
			return DoGetEntryType(out entryType, ref path2);
		}
		finally
		{
			path2.Dispose();
		}
	}

	/// <summary>
	/// Opens an <see cref="T:LibHac.Fs.Fsa.IFile" /> instance for the specified path.
	/// </summary>
	/// <param name="file">If the operation returns successfully,
	/// An <see cref="T:LibHac.Fs.Fsa.IFile" /> instance for the specified path.</param>
	/// <param name="path">The full path of the file to open.</param>
	/// <param name="mode">Specifies the access permissions of the created <see cref="T:LibHac.Fs.Fsa.IFile" />.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.PathNotFound" />: The specified path does not exist or is a directory.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.TargetLocked" />: When opening as <see cref="F:LibHac.Fs.OpenMode.Write" />,
	/// the file is already opened as <see cref="F:LibHac.Fs.OpenMode.Write" />.</returns>
	public Result OpenFile(ref UniqueRef<IFile> file, [In][RequiresLocation] ref Path path, OpenMode mode)
	{
		if ((mode & OpenMode.ReadWrite) == 0 || ((uint)mode & 0xFFFFFFF8u) != 0)
		{
			return ResultFs.InvalidModeForFileOpen.Log();
		}
		return DoOpenFile(ref file, ref path, mode);
	}

	/// <summary>
	/// Opens an <see cref="T:LibHac.Fs.Fsa.IFile" /> instance for the specified path.
	/// </summary>
	/// <param name="file">If the operation returns successfully,
	/// An <see cref="T:LibHac.Fs.Fsa.IFile" /> instance for the specified path.</param>
	/// <param name="path">The full path of the file to open.</param>
	/// <param name="mode">Specifies the access permissions of the created <see cref="T:LibHac.Fs.Fsa.IFile" />.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.PathNotFound" />: The specified path does not exist or is a directory.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.TargetLocked" />: When opening as <see cref="F:LibHac.Fs.OpenMode.Write" />,
	/// the file is already opened as <see cref="F:LibHac.Fs.OpenMode.Write" />.</returns>
	public Result OpenFile(ref UniqueRef<IFile> file, U8Span path, OpenMode mode)
	{
		if (path.IsNull())
		{
			return ResultFs.NullptrArgument.Log();
		}
		Path path2 = new Path();
		try
		{
			Result result = path2.InitializeWithNormalization(path);
			if (result.IsFailure())
			{
				return result;
			}
			return DoOpenFile(ref file, ref path2, mode);
		}
		finally
		{
			path2.Dispose();
		}
	}

	/// <summary>
	/// Creates an <see cref="T:LibHac.Fs.Fsa.IDirectory" /> instance for enumerating the specified directory.
	/// </summary>
	/// <param name="outDirectory"></param>
	/// <param name="path">The directory's full path.</param>
	/// <param name="mode">Specifies which sub-entries should be enumerated.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.PathNotFound" />: The specified path does not exist or is a file.</returns>
	public Result OpenDirectory(ref UniqueRef<IDirectory> outDirectory, [In][RequiresLocation] ref Path path, OpenDirectoryMode mode)
	{
		if ((mode & OpenDirectoryMode.All) == 0 || (mode & (OpenDirectoryMode)2147483644) != 0)
		{
			return ResultFs.InvalidModeForFileOpen.Log();
		}
		return DoOpenDirectory(ref outDirectory, ref path, mode);
	}

	/// <summary>
	/// Commits any changes to a transactional file system.
	/// Does nothing if called on a non-transactional file system.
	/// </summary>
	/// <returns>The <see cref="T:LibHac.Result" /> of the requested operation.</returns>
	public Result Commit()
	{
		return DoCommit();
	}

	public Result CommitProvisionally(long counter)
	{
		return DoCommitProvisionally(counter);
	}

	public Result Rollback()
	{
		return DoRollback();
	}

	public Result Flush()
	{
		return DoFlush();
	}

	/// <summary>
	/// Gets the amount of available free space on a drive, in bytes.
	/// </summary>
	/// <param name="freeSpace">If the operation returns successfully, the amount of free space available on the drive, in bytes.</param>
	/// <param name="path">The path of the drive to query. Unused in almost all cases.</param>
	/// <returns>The <see cref="T:LibHac.Result" /> of the requested operation.</returns>
	public Result GetFreeSpaceSize(out long freeSpace, [In][RequiresLocation] ref Path path)
	{
		return DoGetFreeSpaceSize(out freeSpace, ref path);
	}

	/// <summary>
	/// Gets the total size of storage space on a drive, in bytes.
	/// </summary>
	/// <param name="totalSpace">If the operation returns successfully, the total size of the drive, in bytes.</param>
	/// <param name="path">The path of the drive to query. Unused in almost all cases.</param>
	/// <returns>The <see cref="T:LibHac.Result" /> of the requested operation.</returns>
	public Result GetTotalSpaceSize(out long totalSpace, [In][RequiresLocation] ref Path path)
	{
		return DoGetTotalSpaceSize(out totalSpace, ref path);
	}

	/// <summary>
	/// Gets the creation, last accessed, and last modified timestamps of a file or directory.
	/// </summary>
	/// <param name="timeStamp">If the operation returns successfully, the timestamps for the specified file or directory.
	/// These value are expressed as Unix timestamps.</param>
	/// <param name="path">The path of the file or directory.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.PathNotFound" />: The specified path does not exist.</returns>
	public Result GetFileTimeStampRaw(out FileTimeStampRaw timeStamp, [In][RequiresLocation] ref Path path)
	{
		return DoGetFileTimeStampRaw(out timeStamp, ref path);
	}

	/// <summary>
	/// Performs a query on the specified file.
	/// </summary>
	/// <remarks>This method allows implementers of <see cref="T:LibHac.Fs.Fsa.IFileSystem" /> to accept queries and operations
	/// not included in the IFileSystem interface itself.</remarks>
	/// <param name="outBuffer">The buffer for receiving data from the query operation.
	/// May be unused depending on the query type.</param>
	/// <param name="inBuffer">The buffer for sending data to the query operation.
	/// May be unused depending on the query type.</param>
	/// <param name="queryId">The type of query to perform.</param>
	/// <param name="path">The full path of the file to query.</param>
	/// <returns>The <see cref="T:LibHac.Result" /> of the requested operation.</returns>
	public Result QueryEntry(global::System.Span<byte> outBuffer, global::System.ReadOnlySpan<byte> inBuffer, QueryId queryId, [In][RequiresLocation] ref Path path)
	{
		return DoQueryEntry(outBuffer, inBuffer, queryId, ref path);
	}

	/// <summary>
	/// Gets attributes of the <see cref="T:LibHac.Fs.Fsa.IFileSystem" /> including info about the maximum path length sizes it supports.
	/// </summary>
	/// <param name="outAttribute">If the operation returns successfully, the file system attributes.</param>
	/// <returns>The <see cref="T:LibHac.Result" /> of the requested operation.</returns>
	public Result GetFileSystemAttribute(out FileSystemAttribute outAttribute)
	{
		return DoGetFileSystemAttribute(out outAttribute);
	}

	public Nca GetNca(KeySet keySet, string path)
	{
		using UniqueRef<IFile> uniqueRef = default(UniqueRef<IFile>);
		OpenFile(ref uniqueRef.Ref, path.ToU8Span(), OpenMode.Read).ThrowIfFailure();
		return new Nca(keySet, uniqueRef.Release().AsStorage());
	}

	protected abstract Result DoCreateFile([In][RequiresLocation] ref Path path, long size, CreateFileOptions option);

	protected abstract Result DoDeleteFile([In][RequiresLocation] ref Path path);

	protected abstract Result DoCreateDirectory([In][RequiresLocation] ref Path path);

	protected abstract Result DoDeleteDirectory([In][RequiresLocation] ref Path path);

	protected abstract Result DoDeleteDirectoryRecursively([In][RequiresLocation] ref Path path);

	protected abstract Result DoCleanDirectoryRecursively([In][RequiresLocation] ref Path path);

	protected abstract Result DoRenameFile([In][RequiresLocation] ref Path currentPath, [In][RequiresLocation] ref Path newPath);

	protected abstract Result DoRenameDirectory([In][RequiresLocation] ref Path currentPath, [In][RequiresLocation] ref Path newPath);

	protected abstract Result DoGetEntryType(out DirectoryEntryType entryType, [In][RequiresLocation] ref Path path);

	protected virtual Result DoGetFreeSpaceSize(out long freeSpace, [In][RequiresLocation] ref Path path)
	{
		UnsafeHelpers.SkipParamInit<long>(out freeSpace);
		return ResultFs.NotImplemented.Log();
	}

	protected virtual Result DoGetTotalSpaceSize(out long totalSpace, [In][RequiresLocation] ref Path path)
	{
		UnsafeHelpers.SkipParamInit<long>(out totalSpace);
		return ResultFs.NotImplemented.Log();
	}

	protected abstract Result DoOpenFile(ref UniqueRef<IFile> outFile, [In][RequiresLocation] ref Path path, OpenMode mode);

	protected abstract Result DoOpenDirectory(ref UniqueRef<IDirectory> outDirectory, [In][RequiresLocation] ref Path path, OpenDirectoryMode mode);

	protected abstract Result DoCommit();

	protected virtual Result DoCommitProvisionally(long counter)
	{
		return ResultFs.NotImplemented.Log();
	}

	protected virtual Result DoRollback()
	{
		return ResultFs.NotImplemented.Log();
	}

	protected virtual Result DoFlush()
	{
		return ResultFs.NotImplemented.Log();
	}

	protected virtual Result DoGetFileTimeStampRaw(out FileTimeStampRaw timeStamp, [In][RequiresLocation] ref Path path)
	{
		UnsafeHelpers.SkipParamInit<FileTimeStampRaw>(out timeStamp);
		return ResultFs.NotImplemented.Log();
	}

	protected virtual Result DoQueryEntry(global::System.Span<byte> outBuffer, global::System.ReadOnlySpan<byte> inBuffer, QueryId queryId, [In][RequiresLocation] ref Path path)
	{
		return ResultFs.NotImplemented.Log();
	}

	protected virtual Result DoGetFileSystemAttribute(out FileSystemAttribute outAttribute)
	{
		UnsafeHelpers.SkipParamInit<FileSystemAttribute>(out outAttribute);
		return ResultFs.NotImplemented.Log();
	}
}
