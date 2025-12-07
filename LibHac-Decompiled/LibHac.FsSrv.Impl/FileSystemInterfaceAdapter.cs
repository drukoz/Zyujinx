using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.FsSrv.Sf;
using LibHac.Sf;

namespace LibHac.FsSrv.Impl;

/// <summary>
/// Wraps an <see cref="T:LibHac.Fs.Fsa.IFileSystem" /> to allow interfacing with it via the <see cref="T:LibHac.FsSrv.Sf.IFileSystem" /> interface over IPC.
/// All incoming paths are normalized before they are passed to the base <see cref="T:LibHac.Fs.Fsa.IFileSystem" />.
/// </summary>
/// <remarks>Based on nnSdk 13.4.0 (FS 13.1.0)</remarks>
public class FileSystemInterfaceAdapter : LibHac.FsSrv.Sf.IFileSystem, global::System.IDisposable
{
	private SharedRef<LibHac.Fs.Fsa.IFileSystem> _baseFileSystem;

	private PathFlags _pathFlags;

	private bool _allowAllOperations;

	private WeakRef<FileSystemInterfaceAdapter> _selfReference;

	private static global::System.ReadOnlySpan<byte> RootDir => (global::System.ReadOnlySpan<byte>)new byte[1] { 47 };

	private FileSystemInterfaceAdapter([In][RequiresLocation] ref SharedRef<LibHac.Fs.Fsa.IFileSystem> fileSystem, bool allowAllOperations)
	{
		_baseFileSystem = SharedRef<LibHac.Fs.Fsa.IFileSystem>.CreateCopy(ref fileSystem);
		_allowAllOperations = allowAllOperations;
	}

	private FileSystemInterfaceAdapter([In][RequiresLocation] ref SharedRef<LibHac.Fs.Fsa.IFileSystem> fileSystem, PathFlags flags, bool allowAllOperations)
	{
		_baseFileSystem = SharedRef<LibHac.Fs.Fsa.IFileSystem>.CreateCopy(ref fileSystem);
		_pathFlags = flags;
		_allowAllOperations = allowAllOperations;
	}

	public static SharedRef<LibHac.FsSrv.Sf.IFileSystem> CreateShared([In][RequiresLocation] ref SharedRef<LibHac.Fs.Fsa.IFileSystem> baseFileSystem, bool allowAllOperations)
	{
		FileSystemInterfaceAdapter fileSystemInterfaceAdapter = new FileSystemInterfaceAdapter(ref baseFileSystem, allowAllOperations);
		SharedRef<FileSystemInterfaceAdapter> other = new SharedRef<FileSystemInterfaceAdapter>(fileSystemInterfaceAdapter);
		try
		{
			fileSystemInterfaceAdapter._selfReference.Set(ref other);
			return SharedRef<LibHac.FsSrv.Sf.IFileSystem>.CreateMove(ref other.Ref);
		}
		finally
		{
			((global::System.IDisposable)other).Dispose();
		}
	}

	public static SharedRef<LibHac.FsSrv.Sf.IFileSystem> CreateShared([In][RequiresLocation] ref SharedRef<LibHac.Fs.Fsa.IFileSystem> baseFileSystem, PathFlags flags, bool allowAllOperations)
	{
		FileSystemInterfaceAdapter fileSystemInterfaceAdapter = new FileSystemInterfaceAdapter(ref baseFileSystem, flags, allowAllOperations);
		SharedRef<FileSystemInterfaceAdapter> other = new SharedRef<FileSystemInterfaceAdapter>(fileSystemInterfaceAdapter);
		try
		{
			fileSystemInterfaceAdapter._selfReference.Set(ref other);
			return SharedRef<LibHac.FsSrv.Sf.IFileSystem>.CreateMove(ref other.Ref);
		}
		finally
		{
			((global::System.IDisposable)other).Dispose();
		}
	}

	public void Dispose()
	{
		_baseFileSystem.Destroy();
		_selfReference.Destroy();
	}

	public static PathFlags GetDefaultPathFlags()
	{
		return default(PathFlags);
	}

	private Result SetUpPath(ref LibHac.Fs.Path fsPath, [In][RequiresLocation] ref LibHac.FsSrv.Sf.Path sfPath)
	{
		Result result;
		if (_pathFlags.IsWindowsPathAllowed())
		{
			result = fsPath.InitializeWithReplaceUnc(sfPath.Str);
			if (result.IsFailure())
			{
				return result.Miss();
			}
		}
		else
		{
			result = fsPath.Initialize(sfPath.Str);
			if (result.IsFailure())
			{
				return result.Miss();
			}
		}
		result = fsPath.Normalize(_pathFlags);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public Result CreateFile([In][RequiresLocation] ref LibHac.FsSrv.Sf.Path path, long size, int option)
	{
		if (size < 0)
		{
			return ResultFs.InvalidSize.Log();
		}
		LibHac.Fs.Path path2 = new LibHac.Fs.Path();
		try
		{
			Result result = SetUpPath(ref path2.Ref(), ref path);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = _baseFileSystem.Get.CreateFile(ref path2, size, (CreateFileOptions)option);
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

	public Result DeleteFile([In][RequiresLocation] ref LibHac.FsSrv.Sf.Path path)
	{
		LibHac.Fs.Path path2 = new LibHac.Fs.Path();
		try
		{
			Result result = SetUpPath(ref path2.Ref(), ref path);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = _baseFileSystem.Get.DeleteFile(ref path2);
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

	public Result CreateDirectory([In][RequiresLocation] ref LibHac.FsSrv.Sf.Path path)
	{
		LibHac.Fs.Path path2 = new LibHac.Fs.Path();
		try
		{
			Result result = SetUpPath(ref path2.Ref(), ref path);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			if (path2 == RootDir)
			{
				return ResultFs.PathAlreadyExists.Log();
			}
			result = _baseFileSystem.Get.CreateDirectory(ref path2);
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

	public Result DeleteDirectory([In][RequiresLocation] ref LibHac.FsSrv.Sf.Path path)
	{
		LibHac.Fs.Path path2 = new LibHac.Fs.Path();
		try
		{
			Result result = SetUpPath(ref path2.Ref(), ref path);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			if (path2 == RootDir)
			{
				return ResultFs.DirectoryUndeletable.Log();
			}
			result = _baseFileSystem.Get.DeleteDirectory(ref path2);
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

	public Result DeleteDirectoryRecursively([In][RequiresLocation] ref LibHac.FsSrv.Sf.Path path)
	{
		LibHac.Fs.Path path2 = new LibHac.Fs.Path();
		try
		{
			Result result = SetUpPath(ref path2.Ref(), ref path);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			if (path2 == RootDir)
			{
				return ResultFs.DirectoryUndeletable.Log();
			}
			result = _baseFileSystem.Get.DeleteDirectoryRecursively(ref path2);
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

	public Result CleanDirectoryRecursively([In][RequiresLocation] ref LibHac.FsSrv.Sf.Path path)
	{
		LibHac.Fs.Path path2 = new LibHac.Fs.Path();
		try
		{
			Result result = SetUpPath(ref path2.Ref(), ref path);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = _baseFileSystem.Get.CleanDirectoryRecursively(ref path2);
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

	public Result RenameFile([In][RequiresLocation] ref LibHac.FsSrv.Sf.Path currentPath, [In][RequiresLocation] ref LibHac.FsSrv.Sf.Path newPath)
	{
		LibHac.Fs.Path path = new LibHac.Fs.Path();
		try
		{
			Result result = SetUpPath(ref path.Ref(), ref currentPath);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			LibHac.Fs.Path path2 = new LibHac.Fs.Path();
			try
			{
				result = SetUpPath(ref path2.Ref(), ref newPath);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				result = _baseFileSystem.Get.RenameFile(ref path, ref path2);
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

	public Result RenameDirectory([In][RequiresLocation] ref LibHac.FsSrv.Sf.Path currentPath, [In][RequiresLocation] ref LibHac.FsSrv.Sf.Path newPath)
	{
		LibHac.Fs.Path path = new LibHac.Fs.Path();
		try
		{
			Result result = SetUpPath(ref path.Ref(), ref currentPath);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			LibHac.Fs.Path path2 = new LibHac.Fs.Path();
			try
			{
				result = SetUpPath(ref path2.Ref(), ref newPath);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				if (PathUtility.IsSubPath(path.GetString(), path2.GetString()))
				{
					return ResultFs.DirectoryUnrenamable.Log();
				}
				result = _baseFileSystem.Get.RenameDirectory(ref path, ref path2);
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

	public Result GetEntryType(out uint entryType, [In][RequiresLocation] ref LibHac.FsSrv.Sf.Path path)
	{
		UnsafeHelpers.SkipParamInit<uint>(out entryType);
		LibHac.Fs.Path path2 = new LibHac.Fs.Path();
		try
		{
			Result result = SetUpPath(ref path2.Ref(), ref path);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = _baseFileSystem.Get.GetEntryType(out var entryType2, ref path2);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			entryType = (uint)entryType2;
			return Result.Success;
		}
		finally
		{
			path2.Dispose();
		}
	}

	public Result GetFreeSpaceSize(out long freeSpace, [In][RequiresLocation] ref LibHac.FsSrv.Sf.Path path)
	{
		UnsafeHelpers.SkipParamInit<long>(out freeSpace);
		LibHac.Fs.Path path2 = new LibHac.Fs.Path();
		try
		{
			Result result = SetUpPath(ref path2.Ref(), ref path);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = _baseFileSystem.Get.GetFreeSpaceSize(out var freeSpace2, ref path2);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			freeSpace = freeSpace2;
			return Result.Success;
		}
		finally
		{
			path2.Dispose();
		}
	}

	public Result GetTotalSpaceSize(out long totalSpace, [In][RequiresLocation] ref LibHac.FsSrv.Sf.Path path)
	{
		UnsafeHelpers.SkipParamInit<long>(out totalSpace);
		LibHac.Fs.Path path2 = new LibHac.Fs.Path();
		try
		{
			Result result = SetUpPath(ref path2.Ref(), ref path);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = _baseFileSystem.Get.GetTotalSpaceSize(out var totalSpace2, ref path2);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			totalSpace = totalSpace2;
			return Result.Success;
		}
		finally
		{
			path2.Dispose();
		}
	}

	public Result OpenFile(ref SharedRef<LibHac.FsSrv.Sf.IFile> outFile, [In][RequiresLocation] ref LibHac.FsSrv.Sf.Path path, uint mode)
	{
		LibHac.Fs.Path path2 = new LibHac.Fs.Path();
		try
		{
			Result result = SetUpPath(ref path2.Ref(), ref path);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			using UniqueRef<LibHac.Fs.Fsa.IFile> uniqueRef = default(UniqueRef<LibHac.Fs.Fsa.IFile>);
			for (int i = 0; i < 2; i++)
			{
				result = _baseFileSystem.Get.OpenFile(ref uniqueRef.Ref, ref path2, (OpenMode)mode);
				if (!ResultFs.DataCorrupted.Includes(result))
				{
					break;
				}
			}
			if (result.IsFailure())
			{
				return result.Miss();
			}
			SharedRef<FileSystemInterfaceAdapter> parentFileSystem = SharedRef<FileSystemInterfaceAdapter>.Create(ref _selfReference);
			try
			{
				FileInterfaceAdapter value = new FileInterfaceAdapter(ref uniqueRef.Ref, ref parentFileSystem, _allowAllOperations);
				outFile.Reset(value);
				return Result.Success;
			}
			finally
			{
				((global::System.IDisposable)parentFileSystem).Dispose();
			}
		}
		finally
		{
			path2.Dispose();
		}
	}

	public Result OpenDirectory(ref SharedRef<LibHac.FsSrv.Sf.IDirectory> outDirectory, [In][RequiresLocation] ref LibHac.FsSrv.Sf.Path path, uint mode)
	{
		LibHac.Fs.Path path2 = new LibHac.Fs.Path();
		try
		{
			Result result = SetUpPath(ref path2.Ref(), ref path);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			using UniqueRef<LibHac.Fs.Fsa.IDirectory> uniqueRef = default(UniqueRef<LibHac.Fs.Fsa.IDirectory>);
			for (int i = 0; i < 2; i++)
			{
				result = _baseFileSystem.Get.OpenDirectory(ref uniqueRef.Ref, ref path2, (OpenDirectoryMode)mode);
				if (!ResultFs.DataCorrupted.Includes(result))
				{
					break;
				}
			}
			if (result.IsFailure())
			{
				return result.Miss();
			}
			SharedRef<FileSystemInterfaceAdapter> parentFileSystem = SharedRef<FileSystemInterfaceAdapter>.Create(ref _selfReference);
			try
			{
				DirectoryInterfaceAdapter value = new DirectoryInterfaceAdapter(ref uniqueRef.Ref, ref parentFileSystem);
				outDirectory.Reset(value);
				return Result.Success;
			}
			finally
			{
				((global::System.IDisposable)parentFileSystem).Dispose();
			}
		}
		finally
		{
			path2.Dispose();
		}
	}

	public Result Commit()
	{
		return _baseFileSystem.Get.Commit();
	}

	public Result GetFileTimeStampRaw(out FileTimeStampRaw timeStamp, [In][RequiresLocation] ref LibHac.FsSrv.Sf.Path path)
	{
		UnsafeHelpers.SkipParamInit<FileTimeStampRaw>(out timeStamp);
		LibHac.Fs.Path path2 = new LibHac.Fs.Path();
		try
		{
			Result result = SetUpPath(ref path2.Ref(), ref path);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = _baseFileSystem.Get.GetFileTimeStampRaw(out var timeStamp2, ref path2);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			timeStamp = timeStamp2;
			return Result.Success;
		}
		finally
		{
			path2.Dispose();
		}
	}

	public Result QueryEntry(OutBuffer outBuffer, InBuffer inBuffer, int queryId, [In][RequiresLocation] ref LibHac.FsSrv.Sf.Path path)
	{
		Result result = PermissionCheck((QueryId)queryId, this);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		LibHac.Fs.Path path2 = new LibHac.Fs.Path();
		try
		{
			result = SetUpPath(ref path2.Ref(), ref path);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = _baseFileSystem.Get.QueryEntry(outBuffer.Buffer, inBuffer.Buffer, (QueryId)queryId, ref path2);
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
		[CompilerGenerated]
		static Result PermissionCheck(QueryId queryId, FileSystemInterfaceAdapter fsAdapter)
		{
			if (queryId == QueryId.SetConcatenationFileAttribute || queryId == QueryId.IsSignedSystemPartition || queryId == QueryId.QueryUnpreparedFileInformation)
			{
				return Result.Success;
			}
			if (!fsAdapter._allowAllOperations)
			{
				return ResultFs.PermissionDenied.Log();
			}
			return Result.Success;
		}
	}

	public Result GetFileSystemAttribute(out FileSystemAttribute outAttribute)
	{
		UnsafeHelpers.SkipParamInit<FileSystemAttribute>(out outAttribute);
		FileSystemAttribute outAttribute2;
		Result fileSystemAttribute = _baseFileSystem.Get.GetFileSystemAttribute(out outAttribute2);
		if (fileSystemAttribute.IsFailure())
		{
			return fileSystemAttribute.Miss();
		}
		outAttribute = outAttribute2;
		return Result.Success;
	}

	public Result GetImpl(ref SharedRef<LibHac.Fs.Fsa.IFileSystem> outFileSystem)
	{
		outFileSystem.SetByCopy(ref _baseFileSystem);
		return Result.Success;
	}

	Result LibHac.FsSrv.Sf.IFileSystem.CreateFile([In][RequiresLocation] ref LibHac.FsSrv.Sf.Path path, long size, int option)
	{
		return CreateFile(ref path, size, option);
	}

	Result LibHac.FsSrv.Sf.IFileSystem.DeleteFile([In][RequiresLocation] ref LibHac.FsSrv.Sf.Path path)
	{
		return DeleteFile(ref path);
	}

	Result LibHac.FsSrv.Sf.IFileSystem.CreateDirectory([In][RequiresLocation] ref LibHac.FsSrv.Sf.Path path)
	{
		return CreateDirectory(ref path);
	}

	Result LibHac.FsSrv.Sf.IFileSystem.DeleteDirectory([In][RequiresLocation] ref LibHac.FsSrv.Sf.Path path)
	{
		return DeleteDirectory(ref path);
	}

	Result LibHac.FsSrv.Sf.IFileSystem.DeleteDirectoryRecursively([In][RequiresLocation] ref LibHac.FsSrv.Sf.Path path)
	{
		return DeleteDirectoryRecursively(ref path);
	}

	Result LibHac.FsSrv.Sf.IFileSystem.RenameFile([In][RequiresLocation] ref LibHac.FsSrv.Sf.Path currentPath, [In][RequiresLocation] ref LibHac.FsSrv.Sf.Path newPath)
	{
		return RenameFile(ref currentPath, ref newPath);
	}

	Result LibHac.FsSrv.Sf.IFileSystem.RenameDirectory([In][RequiresLocation] ref LibHac.FsSrv.Sf.Path currentPath, [In][RequiresLocation] ref LibHac.FsSrv.Sf.Path newPath)
	{
		return RenameDirectory(ref currentPath, ref newPath);
	}

	Result LibHac.FsSrv.Sf.IFileSystem.GetEntryType(out uint entryType, [In][RequiresLocation] ref LibHac.FsSrv.Sf.Path path)
	{
		return GetEntryType(out entryType, ref path);
	}

	Result LibHac.FsSrv.Sf.IFileSystem.OpenFile(ref SharedRef<LibHac.FsSrv.Sf.IFile> outFile, [In][RequiresLocation] ref LibHac.FsSrv.Sf.Path path, uint mode)
	{
		return OpenFile(ref outFile, ref path, mode);
	}

	Result LibHac.FsSrv.Sf.IFileSystem.OpenDirectory(ref SharedRef<LibHac.FsSrv.Sf.IDirectory> outDirectory, [In][RequiresLocation] ref LibHac.FsSrv.Sf.Path path, uint mode)
	{
		return OpenDirectory(ref outDirectory, ref path, mode);
	}

	Result LibHac.FsSrv.Sf.IFileSystem.GetFreeSpaceSize(out long freeSpace, [In][RequiresLocation] ref LibHac.FsSrv.Sf.Path path)
	{
		return GetFreeSpaceSize(out freeSpace, ref path);
	}

	Result LibHac.FsSrv.Sf.IFileSystem.GetTotalSpaceSize(out long totalSpace, [In][RequiresLocation] ref LibHac.FsSrv.Sf.Path path)
	{
		return GetTotalSpaceSize(out totalSpace, ref path);
	}

	Result LibHac.FsSrv.Sf.IFileSystem.CleanDirectoryRecursively([In][RequiresLocation] ref LibHac.FsSrv.Sf.Path path)
	{
		return CleanDirectoryRecursively(ref path);
	}

	Result LibHac.FsSrv.Sf.IFileSystem.GetFileTimeStampRaw(out FileTimeStampRaw timeStamp, [In][RequiresLocation] ref LibHac.FsSrv.Sf.Path path)
	{
		return GetFileTimeStampRaw(out timeStamp, ref path);
	}

	Result LibHac.FsSrv.Sf.IFileSystem.QueryEntry(OutBuffer outBuffer, InBuffer inBuffer, int queryId, [In][RequiresLocation] ref LibHac.FsSrv.Sf.Path path)
	{
		return QueryEntry(outBuffer, inBuffer, queryId, ref path);
	}
}
