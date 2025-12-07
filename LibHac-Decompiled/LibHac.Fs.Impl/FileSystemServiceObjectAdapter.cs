using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs.Fsa;
using LibHac.FsSrv.Sf;
using LibHac.Sf;
using LibHac.Util;

namespace LibHac.Fs.Impl;

/// <summary>
/// An adapter for using an <see cref="T:LibHac.FsSrv.Sf.IFileSystem" /> service object as an <see cref="T:LibHac.Fs.Fsa.IFileSystem" />. Used
/// when receiving a Horizon IPC file system object so it can be used as an <see cref="T:LibHac.Fs.Fsa.IFileSystem" /> locally.
/// </summary>
/// <remarks>Based on nnSdk 14.3.0</remarks>
internal class FileSystemServiceObjectAdapter : LibHac.Fs.Fsa.IFileSystem, IMultiCommitTarget
{
	private SharedRef<LibHac.FsSrv.Sf.IFileSystem> _baseFs;

	private static Result GetPathForServiceObject(out LibHac.FsSrv.Sf.Path sfPath, [In][RequiresLocation] ref Path path)
	{
		UnsafeHelpers.SkipParamInit<LibHac.FsSrv.Sf.Path>(out sfPath);
		if (StringUtils.Copy(SpanHelpers.AsByteSpan(ref sfPath), path.GetString(), 769) > 768)
		{
			return ResultFs.TooLongPath.Log();
		}
		return Result.Success;
	}

	public FileSystemServiceObjectAdapter([In][RequiresLocation] ref SharedRef<LibHac.FsSrv.Sf.IFileSystem> baseFileSystem)
	{
		_baseFs = SharedRef<LibHac.FsSrv.Sf.IFileSystem>.CreateCopy(ref baseFileSystem);
	}

	public override void Dispose()
	{
		_baseFs.Destroy();
		base.Dispose();
	}

	protected override Result DoCreateFile([In][RequiresLocation] ref Path path, long size, CreateFileOptions option)
	{
		LibHac.FsSrv.Sf.Path sfPath;
		Result pathForServiceObject = GetPathForServiceObject(out sfPath, ref path);
		if (pathForServiceObject.IsFailure())
		{
			return pathForServiceObject.Miss();
		}
		return _baseFs.Get.CreateFile(ref sfPath, size, (int)option);
	}

	protected override Result DoDeleteFile([In][RequiresLocation] ref Path path)
	{
		LibHac.FsSrv.Sf.Path sfPath;
		Result pathForServiceObject = GetPathForServiceObject(out sfPath, ref path);
		if (pathForServiceObject.IsFailure())
		{
			return pathForServiceObject.Miss();
		}
		return _baseFs.Get.DeleteFile(ref sfPath);
	}

	protected override Result DoCreateDirectory([In][RequiresLocation] ref Path path)
	{
		LibHac.FsSrv.Sf.Path sfPath;
		Result pathForServiceObject = GetPathForServiceObject(out sfPath, ref path);
		if (pathForServiceObject.IsFailure())
		{
			return pathForServiceObject.Miss();
		}
		return _baseFs.Get.CreateDirectory(ref sfPath);
	}

	protected override Result DoDeleteDirectory([In][RequiresLocation] ref Path path)
	{
		LibHac.FsSrv.Sf.Path sfPath;
		Result pathForServiceObject = GetPathForServiceObject(out sfPath, ref path);
		if (pathForServiceObject.IsFailure())
		{
			return pathForServiceObject.Miss();
		}
		return _baseFs.Get.DeleteDirectory(ref sfPath);
	}

	protected override Result DoDeleteDirectoryRecursively([In][RequiresLocation] ref Path path)
	{
		LibHac.FsSrv.Sf.Path sfPath;
		Result pathForServiceObject = GetPathForServiceObject(out sfPath, ref path);
		if (pathForServiceObject.IsFailure())
		{
			return pathForServiceObject.Miss();
		}
		return _baseFs.Get.DeleteDirectoryRecursively(ref sfPath);
	}

	protected override Result DoCleanDirectoryRecursively([In][RequiresLocation] ref Path path)
	{
		LibHac.FsSrv.Sf.Path sfPath;
		Result pathForServiceObject = GetPathForServiceObject(out sfPath, ref path);
		if (pathForServiceObject.IsFailure())
		{
			return pathForServiceObject.Miss();
		}
		return _baseFs.Get.CleanDirectoryRecursively(ref sfPath);
	}

	protected override Result DoRenameFile([In][RequiresLocation] ref Path currentPath, [In][RequiresLocation] ref Path newPath)
	{
		Result pathForServiceObject = GetPathForServiceObject(out var sfPath, ref currentPath);
		if (pathForServiceObject.IsFailure())
		{
			return pathForServiceObject.Miss();
		}
		pathForServiceObject = GetPathForServiceObject(out var sfPath2, ref newPath);
		if (pathForServiceObject.IsFailure())
		{
			return pathForServiceObject.Miss();
		}
		return _baseFs.Get.RenameFile(ref sfPath, ref sfPath2);
	}

	protected override Result DoRenameDirectory([In][RequiresLocation] ref Path currentPath, [In][RequiresLocation] ref Path newPath)
	{
		Result pathForServiceObject = GetPathForServiceObject(out var sfPath, ref currentPath);
		if (pathForServiceObject.IsFailure())
		{
			return pathForServiceObject.Miss();
		}
		pathForServiceObject = GetPathForServiceObject(out var sfPath2, ref newPath);
		if (pathForServiceObject.IsFailure())
		{
			return pathForServiceObject.Miss();
		}
		return _baseFs.Get.RenameDirectory(ref sfPath, ref sfPath2);
	}

	protected override Result DoGetEntryType(out DirectoryEntryType entryType, [In][RequiresLocation] ref Path path)
	{
		UnsafeHelpers.SkipParamInit<DirectoryEntryType>(out entryType);
		LibHac.FsSrv.Sf.Path sfPath;
		Result pathForServiceObject = GetPathForServiceObject(out sfPath, ref path);
		if (pathForServiceObject.IsFailure())
		{
			return pathForServiceObject.Miss();
		}
		ref uint entryType2 = ref global::System.Runtime.CompilerServices.Unsafe.As<DirectoryEntryType, uint>(ref entryType);
		return _baseFs.Get.GetEntryType(out entryType2, ref sfPath);
	}

	protected override Result DoGetFreeSpaceSize(out long freeSpace, [In][RequiresLocation] ref Path path)
	{
		UnsafeHelpers.SkipParamInit<long>(out freeSpace);
		LibHac.FsSrv.Sf.Path sfPath;
		Result pathForServiceObject = GetPathForServiceObject(out sfPath, ref path);
		if (pathForServiceObject.IsFailure())
		{
			return pathForServiceObject.Miss();
		}
		return _baseFs.Get.GetFreeSpaceSize(out freeSpace, ref sfPath);
	}

	protected override Result DoGetTotalSpaceSize(out long totalSpace, [In][RequiresLocation] ref Path path)
	{
		UnsafeHelpers.SkipParamInit<long>(out totalSpace);
		LibHac.FsSrv.Sf.Path sfPath;
		Result pathForServiceObject = GetPathForServiceObject(out sfPath, ref path);
		if (pathForServiceObject.IsFailure())
		{
			return pathForServiceObject.Miss();
		}
		return _baseFs.Get.GetTotalSpaceSize(out totalSpace, ref sfPath);
	}

	protected override Result DoOpenFile(ref UniqueRef<LibHac.Fs.Fsa.IFile> outFile, [In][RequiresLocation] ref Path path, OpenMode mode)
	{
		Result pathForServiceObject = GetPathForServiceObject(out var sfPath, ref path);
		if (pathForServiceObject.IsFailure())
		{
			return pathForServiceObject.Miss();
		}
		using SharedRef<LibHac.FsSrv.Sf.IFile> sharedRef = default(SharedRef<LibHac.FsSrv.Sf.IFile>);
		pathForServiceObject = _baseFs.Get.OpenFile(ref sharedRef.Ref, ref sfPath, (uint)mode);
		if (pathForServiceObject.IsFailure())
		{
			return pathForServiceObject.Miss();
		}
		outFile.Reset(new FileServiceObjectAdapter(ref sharedRef.Ref));
		return Result.Success;
	}

	protected override Result DoOpenDirectory(ref UniqueRef<LibHac.Fs.Fsa.IDirectory> outDirectory, [In][RequiresLocation] ref Path path, OpenDirectoryMode mode)
	{
		Result pathForServiceObject = GetPathForServiceObject(out var sfPath, ref path);
		if (pathForServiceObject.IsFailure())
		{
			return pathForServiceObject.Miss();
		}
		SharedRef<LibHac.FsSrv.Sf.IDirectory> baseDirectory = default(SharedRef<LibHac.FsSrv.Sf.IDirectory>);
		try
		{
			pathForServiceObject = _baseFs.Get.OpenDirectory(ref baseDirectory.Ref, ref sfPath, (uint)mode);
			if (pathForServiceObject.IsFailure())
			{
				return pathForServiceObject.Miss();
			}
			outDirectory.Reset(new DirectoryServiceObjectAdapter(ref baseDirectory));
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)baseDirectory).Dispose();
		}
	}

	protected override Result DoCommit()
	{
		return _baseFs.Get.Commit();
	}

	protected override Result DoGetFileTimeStampRaw(out FileTimeStampRaw timeStamp, [In][RequiresLocation] ref Path path)
	{
		UnsafeHelpers.SkipParamInit<FileTimeStampRaw>(out timeStamp);
		LibHac.FsSrv.Sf.Path sfPath;
		Result pathForServiceObject = GetPathForServiceObject(out sfPath, ref path);
		if (pathForServiceObject.IsFailure())
		{
			return pathForServiceObject.Miss();
		}
		return _baseFs.Get.GetFileTimeStampRaw(out timeStamp, ref sfPath);
	}

	protected override Result DoGetFileSystemAttribute(out FileSystemAttribute outAttribute)
	{
		return _baseFs.Get.GetFileSystemAttribute(out outAttribute);
	}

	protected override Result DoQueryEntry(global::System.Span<byte> outBuffer, global::System.ReadOnlySpan<byte> inBuffer, QueryId queryId, [In][RequiresLocation] ref Path path)
	{
		LibHac.FsSrv.Sf.Path sfPath;
		Result pathForServiceObject = GetPathForServiceObject(out sfPath, ref path);
		if (pathForServiceObject.IsFailure())
		{
			return pathForServiceObject.Miss();
		}
		return _baseFs.Get.QueryEntry(new OutBuffer(outBuffer), new InBuffer(inBuffer), (int)queryId, ref sfPath);
	}

	public SharedRef<LibHac.FsSrv.Sf.IFileSystem> GetFileSystem()
	{
		return SharedRef<LibHac.FsSrv.Sf.IFileSystem>.CreateCopy(ref _baseFs);
	}

	public SharedRef<LibHac.FsSrv.Sf.IFileSystem> GetMultiCommitTarget()
	{
		return GetFileSystem();
	}
}
