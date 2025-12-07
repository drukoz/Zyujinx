using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs.Impl;

namespace LibHac.Fs.Fsa;

/// <summary>
/// Contains functions for registering and unregistering mounted <see cref="T:LibHac.Fs.Fsa.IFileSystem" />s.
/// </summary>
/// <remarks>Based on nnSdk 13.4.0 (FS 13.1.0)</remarks>
public static class Registrar
{
	private class UnmountHookFileSystem : IFileSystem
	{
		private UniqueRef<IFileSystem> _fileSystem;

		private UniqueRef<IUnmountHookInvoker> _unmountHookInvoker;

		public UnmountHookFileSystem(ref UniqueRef<IFileSystem> fileSystem, ref UniqueRef<IUnmountHookInvoker> unmountHookInvoker)
		{
			_fileSystem = new UniqueRef<IFileSystem>(ref fileSystem);
			_unmountHookInvoker = new UniqueRef<IUnmountHookInvoker>(ref unmountHookInvoker);
		}

		public override void Dispose()
		{
			if (_unmountHookInvoker.HasValue)
			{
				_unmountHookInvoker.Get.Invoke();
			}
			_unmountHookInvoker.Destroy();
			_fileSystem.Destroy();
			base.Dispose();
		}

		protected override Result DoCreateFile([In][RequiresLocation] ref Path path, long size, CreateFileOptions option)
		{
			return _fileSystem.Get.CreateFile(ref path, size, option);
		}

		protected override Result DoDeleteFile([In][RequiresLocation] ref Path path)
		{
			return _fileSystem.Get.DeleteFile(ref path);
		}

		protected override Result DoCreateDirectory([In][RequiresLocation] ref Path path)
		{
			return _fileSystem.Get.CreateDirectory(ref path);
		}

		protected override Result DoDeleteDirectory([In][RequiresLocation] ref Path path)
		{
			return _fileSystem.Get.DeleteDirectory(ref path);
		}

		protected override Result DoDeleteDirectoryRecursively([In][RequiresLocation] ref Path path)
		{
			return _fileSystem.Get.DeleteDirectoryRecursively(ref path);
		}

		protected override Result DoCleanDirectoryRecursively([In][RequiresLocation] ref Path path)
		{
			return _fileSystem.Get.CleanDirectoryRecursively(ref path);
		}

		protected override Result DoRenameFile([In][RequiresLocation] ref Path currentPath, [In][RequiresLocation] ref Path newPath)
		{
			return _fileSystem.Get.RenameFile(ref currentPath, ref newPath);
		}

		protected override Result DoRenameDirectory([In][RequiresLocation] ref Path currentPath, [In][RequiresLocation] ref Path newPath)
		{
			return _fileSystem.Get.RenameDirectory(ref currentPath, ref newPath);
		}

		protected override Result DoGetEntryType(out DirectoryEntryType entryType, [In][RequiresLocation] ref Path path)
		{
			return _fileSystem.Get.GetEntryType(out entryType, ref path);
		}

		protected override Result DoGetFreeSpaceSize(out long freeSpace, [In][RequiresLocation] ref Path path)
		{
			return _fileSystem.Get.GetFreeSpaceSize(out freeSpace, ref path);
		}

		protected override Result DoGetFileSystemAttribute(out FileSystemAttribute outAttribute)
		{
			return _fileSystem.Get.GetFileSystemAttribute(out outAttribute);
		}

		protected override Result DoGetTotalSpaceSize(out long totalSpace, [In][RequiresLocation] ref Path path)
		{
			return _fileSystem.Get.GetTotalSpaceSize(out totalSpace, ref path);
		}

		protected override Result DoOpenFile(ref UniqueRef<IFile> outFile, [In][RequiresLocation] ref Path path, OpenMode mode)
		{
			return _fileSystem.Get.OpenFile(ref outFile, ref path, mode);
		}

		protected override Result DoOpenDirectory(ref UniqueRef<IDirectory> outDirectory, [In][RequiresLocation] ref Path path, OpenDirectoryMode mode)
		{
			return _fileSystem.Get.OpenDirectory(ref outDirectory, ref path, mode);
		}

		protected override Result DoCommit()
		{
			return _fileSystem.Get.Commit();
		}

		protected override Result DoCommitProvisionally(long counter)
		{
			return _fileSystem.Get.CommitProvisionally(counter);
		}

		protected override Result DoRollback()
		{
			return _fileSystem.Get.Rollback();
		}

		protected override Result DoFlush()
		{
			return _fileSystem.Get.Flush();
		}

		protected override Result DoGetFileTimeStampRaw(out FileTimeStampRaw timeStamp, [In][RequiresLocation] ref Path path)
		{
			return _fileSystem.Get.GetFileTimeStampRaw(out timeStamp, ref path);
		}

		protected override Result DoQueryEntry(global::System.Span<byte> outBuffer, global::System.ReadOnlySpan<byte> inBuffer, QueryId queryId, [In][RequiresLocation] ref Path path)
		{
			return _fileSystem.Get.QueryEntry(outBuffer, inBuffer, queryId, ref path);
		}
	}

	public static Result Register(this FileSystemClient fs, U8Span name, ref UniqueRef<IFileSystem> fileSystem)
	{
		using UniqueRef<ISaveDataAttributeGetter> uniqueRef2 = default(UniqueRef<ISaveDataAttributeGetter>);
		using UniqueRef<ICommonMountNameGenerator> uniqueRef = default(UniqueRef<ICommonMountNameGenerator>);
		using UniqueRef<FileSystemAccessor> uniqueRef3 = new UniqueRef<FileSystemAccessor>(new FileSystemAccessor(fs.Hos, name, null, ref fileSystem, ref uniqueRef.Ref, ref uniqueRef2.Ref));
		Result result = fs.Impl.Register(ref uniqueRef3.Ref);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result Register(this FileSystemClient fs, U8Span name, ref UniqueRef<IFileSystem> fileSystem, ref UniqueRef<ICommonMountNameGenerator> mountNameGenerator)
	{
		using UniqueRef<ISaveDataAttributeGetter> uniqueRef = default(UniqueRef<ISaveDataAttributeGetter>);
		using UniqueRef<FileSystemAccessor> uniqueRef2 = new UniqueRef<FileSystemAccessor>(new FileSystemAccessor(fs.Hos, name, null, ref fileSystem, ref mountNameGenerator, ref uniqueRef.Ref));
		Result result = fs.Impl.Register(ref uniqueRef2.Ref);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result Register(this FileSystemClient fs, U8Span name, IMultiCommitTarget multiCommitTarget, ref UniqueRef<IFileSystem> fileSystem, ref UniqueRef<ICommonMountNameGenerator> mountNameGenerator, bool useDataCache, IStorage storageForPurgeFileDataCache, bool usePathCache)
	{
		using UniqueRef<IUnmountHookInvoker> uniqueRef2 = default(UniqueRef<IUnmountHookInvoker>);
		using UniqueRef<ISaveDataAttributeGetter> uniqueRef = default(UniqueRef<ISaveDataAttributeGetter>);
		Result result = fs.Register(name, multiCommitTarget, ref fileSystem, ref mountNameGenerator, ref uniqueRef.Ref, useDataCache, storageForPurgeFileDataCache, usePathCache, ref uniqueRef2.Ref);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result Register(this FileSystemClient fs, U8Span name, IMultiCommitTarget multiCommitTarget, ref UniqueRef<IFileSystem> fileSystem, ref UniqueRef<ICommonMountNameGenerator> mountNameGenerator, bool useDataCache, IStorage storageForPurgeFileDataCache, bool usePathCache, ref UniqueRef<IUnmountHookInvoker> unmountHook)
	{
		using UniqueRef<ISaveDataAttributeGetter> uniqueRef = default(UniqueRef<ISaveDataAttributeGetter>);
		Result result = fs.Register(name, multiCommitTarget, ref fileSystem, ref mountNameGenerator, ref uniqueRef.Ref, useDataCache, storageForPurgeFileDataCache, usePathCache, ref unmountHook);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result Register(this FileSystemClient fs, U8Span name, IMultiCommitTarget multiCommitTarget, ref UniqueRef<IFileSystem> fileSystem, ref UniqueRef<ICommonMountNameGenerator> mountNameGenerator, ref UniqueRef<ISaveDataAttributeGetter> saveAttributeGetter, bool useDataCache, IStorage storageForPurgeFileDataCache, bool usePathCache)
	{
		using UniqueRef<IUnmountHookInvoker> uniqueRef = default(UniqueRef<IUnmountHookInvoker>);
		Result result = fs.Register(name, multiCommitTarget, ref fileSystem, ref mountNameGenerator, ref saveAttributeGetter, useDataCache, storageForPurgeFileDataCache, usePathCache, ref uniqueRef.Ref);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result Register(this FileSystemClient fs, U8Span name, IMultiCommitTarget multiCommitTarget, ref UniqueRef<IFileSystem> fileSystem, ref UniqueRef<ICommonMountNameGenerator> mountNameGenerator, ref UniqueRef<ISaveDataAttributeGetter> saveAttributeGetter, bool useDataCache, IStorage storageForPurgeFileDataCache, bool usePathCache, ref UniqueRef<IUnmountHookInvoker> unmountHook)
	{
		using (UniqueRef<UnmountHookFileSystem> uniqueRef = new UniqueRef<UnmountHookFileSystem>(new UnmountHookFileSystem(ref fileSystem, ref unmountHook)))
		{
			fileSystem.Set(ref uniqueRef.Ref);
		}
		if (!fileSystem.HasValue)
		{
			return ResultFs.AllocationMemoryFailedInRegisterB.Log();
		}
		using UniqueRef<FileSystemAccessor> uniqueRef2 = new UniqueRef<FileSystemAccessor>(new FileSystemAccessor(fs.Hos, name, multiCommitTarget, ref fileSystem, ref mountNameGenerator, ref saveAttributeGetter));
		if (!uniqueRef2.HasValue)
		{
			return ResultFs.AllocationMemoryFailedInRegisterB.Log();
		}
		uniqueRef2.Get.SetFileDataCacheAttachable(useDataCache, storageForPurgeFileDataCache);
		uniqueRef2.Get.SetPathBasedFileDataCacheAttachable(usePathCache);
		Result result = fs.Impl.Register(ref uniqueRef2.Ref);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static void Unregister(this FileSystemClient fs, U8Span name)
	{
		fs.Impl.Unregister(name);
	}
}
