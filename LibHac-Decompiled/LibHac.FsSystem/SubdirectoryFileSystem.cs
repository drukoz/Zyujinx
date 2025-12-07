using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;

namespace LibHac.FsSystem;

/// <summary>
/// An <see cref="T:LibHac.Fs.Fsa.IFileSystem" /> that uses a directory of another <see cref="T:LibHac.Fs.Fsa.IFileSystem" /> as its root directory.
/// </summary>
/// <remarks>Based on nnSdk 13.4.0 (FS 13.1.0)</remarks>
public class SubdirectoryFileSystem : IFileSystem
{
	private IFileSystem _baseFileSystem;

	private SharedRef<IFileSystem> _baseFileSystemShared;

	private Path.Stored _rootPath;

	public SubdirectoryFileSystem(IFileSystem baseFileSystem)
	{
		_baseFileSystem = baseFileSystem;
	}

	public SubdirectoryFileSystem([In][RequiresLocation] ref SharedRef<IFileSystem> baseFileSystem)
	{
		_baseFileSystemShared = SharedRef<IFileSystem>.CreateCopy(ref baseFileSystem);
		_baseFileSystem = _baseFileSystemShared.Get;
	}

	public override void Dispose()
	{
		_baseFileSystemShared.Destroy();
		base.Dispose();
	}

	public Result Initialize([In][RequiresLocation] ref Path rootPath)
	{
		return _rootPath.Initialize(ref rootPath);
	}

	private Result ResolveFullPath(ref Path outPath, [In][RequiresLocation] ref Path relativePath)
	{
		Path path = _rootPath.DangerousGetPath();
		try
		{
			return outPath.Combine(ref path, ref relativePath);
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
			Result result = ResolveFullPath(ref path2.Ref(), ref path);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = _baseFileSystem.GetEntryType(out entryType, ref path2);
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

	protected override Result DoGetFreeSpaceSize(out long freeSpace, [In][RequiresLocation] ref Path path)
	{
		UnsafeHelpers.SkipParamInit<long>(out freeSpace);
		Path path2 = new Path();
		try
		{
			Result result = ResolveFullPath(ref path2.Ref(), ref path);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = _baseFileSystem.GetFreeSpaceSize(out freeSpace, ref path2);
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

	protected override Result DoGetTotalSpaceSize(out long totalSpace, [In][RequiresLocation] ref Path path)
	{
		UnsafeHelpers.SkipParamInit<long>(out totalSpace);
		Path path2 = new Path();
		try
		{
			Result result = ResolveFullPath(ref path2.Ref(), ref path);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = _baseFileSystem.GetTotalSpaceSize(out totalSpace, ref path2);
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

	protected override Result DoGetFileTimeStampRaw(out FileTimeStampRaw timeStamp, [In][RequiresLocation] ref Path path)
	{
		UnsafeHelpers.SkipParamInit<FileTimeStampRaw>(out timeStamp);
		Path path2 = new Path();
		try
		{
			Result result = ResolveFullPath(ref path2.Ref(), ref path);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = _baseFileSystem.GetFileTimeStampRaw(out timeStamp, ref path2);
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

	protected override Result DoOpenFile(ref UniqueRef<IFile> outFile, [In][RequiresLocation] ref Path path, OpenMode mode)
	{
		Path path2 = new Path();
		try
		{
			Result result = ResolveFullPath(ref path2.Ref(), ref path);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = _baseFileSystem.OpenFile(ref outFile, ref path2, mode);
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

	protected override Result DoOpenDirectory(ref UniqueRef<IDirectory> outDirectory, [In][RequiresLocation] ref Path path, OpenDirectoryMode mode)
	{
		Path path2 = new Path();
		try
		{
			Result result = ResolveFullPath(ref path2.Ref(), ref path);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = _baseFileSystem.OpenDirectory(ref outDirectory, ref path2, mode);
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
			Result result = ResolveFullPath(ref path2.Ref(), ref path);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = _baseFileSystem.CreateFile(ref path2, size, option);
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

	protected override Result DoDeleteFile([In][RequiresLocation] ref Path path)
	{
		Path path2 = new Path();
		try
		{
			Result result = ResolveFullPath(ref path2.Ref(), ref path);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = _baseFileSystem.DeleteFile(ref path2);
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

	protected override Result DoCreateDirectory([In][RequiresLocation] ref Path path)
	{
		Path path2 = new Path();
		try
		{
			Result result = ResolveFullPath(ref path2.Ref(), ref path);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = _baseFileSystem.CreateDirectory(ref path2);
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

	protected override Result DoDeleteDirectory([In][RequiresLocation] ref Path path)
	{
		Path path2 = new Path();
		try
		{
			Result result = ResolveFullPath(ref path2.Ref(), ref path);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = _baseFileSystem.DeleteDirectory(ref path2);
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

	protected override Result DoDeleteDirectoryRecursively([In][RequiresLocation] ref Path path)
	{
		Path path2 = new Path();
		try
		{
			Result result = ResolveFullPath(ref path2.Ref(), ref path);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = _baseFileSystem.DeleteDirectoryRecursively(ref path2);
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

	protected override Result DoCleanDirectoryRecursively([In][RequiresLocation] ref Path path)
	{
		Path path2 = new Path();
		try
		{
			Result result = ResolveFullPath(ref path2.Ref(), ref path);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = _baseFileSystem.CleanDirectoryRecursively(ref path2);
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

	protected override Result DoRenameFile([In][RequiresLocation] ref Path currentPath, [In][RequiresLocation] ref Path newPath)
	{
		Path path = new Path();
		try
		{
			Result result = ResolveFullPath(ref path.Ref(), ref currentPath);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			Path path2 = new Path();
			try
			{
				result = ResolveFullPath(ref path2.Ref(), ref newPath);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				result = _baseFileSystem.RenameFile(ref path, ref path2);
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
			path.Dispose();
		}
	}

	protected override Result DoRenameDirectory([In][RequiresLocation] ref Path currentPath, [In][RequiresLocation] ref Path newPath)
	{
		Path path = new Path();
		try
		{
			Result result = ResolveFullPath(ref path.Ref(), ref currentPath);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			Path path2 = new Path();
			try
			{
				result = ResolveFullPath(ref path2.Ref(), ref newPath);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				result = _baseFileSystem.RenameDirectory(ref path, ref path2);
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
			path.Dispose();
		}
	}

	protected override Result DoQueryEntry(global::System.Span<byte> outBuffer, global::System.ReadOnlySpan<byte> inBuffer, QueryId queryId, [In][RequiresLocation] ref Path path)
	{
		Path path2 = new Path();
		try
		{
			Result result = ResolveFullPath(ref path2.Ref(), ref path);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = _baseFileSystem.QueryEntry(outBuffer, inBuffer, queryId, ref path2);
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

	protected override Result DoCommit()
	{
		return _baseFileSystem.Commit();
	}

	protected override Result DoCommitProvisionally(long counter)
	{
		return _baseFileSystem.CommitProvisionally(counter);
	}

	protected override Result DoRollback()
	{
		return _baseFileSystem.Rollback();
	}

	protected override Result DoGetFileSystemAttribute(out FileSystemAttribute outAttribute)
	{
		int length = _rootPath.GetLength();
		Result fileSystemAttribute = _baseFileSystem.GetFileSystemAttribute(out outAttribute);
		if (fileSystemAttribute.IsFailure())
		{
			return fileSystemAttribute.Miss();
		}
		fileSystemAttribute = Utility.CountUtf16CharacterForUtf8String(out var outCount, _rootPath.GetString());
		if (fileSystemAttribute.IsFailure())
		{
			return fileSystemAttribute.Miss();
		}
		Utility.SubtractAllPathLengthMax(ref outAttribute, length);
		Utility.SubtractAllUtf16CountMax(ref outAttribute, (int)outCount);
		return Result.Success;
	}
}
