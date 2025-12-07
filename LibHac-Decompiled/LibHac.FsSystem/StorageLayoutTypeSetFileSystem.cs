using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;

namespace LibHac.FsSystem;

/// <summary>
/// Wraps an <see cref="T:LibHac.Fs.Fsa.IFileSystem" />, automatically setting the thread's storage type when accessing the file system.
/// This is used to determine which storage speed emulation parameters to use for the current thread.
/// </summary>
internal class StorageLayoutTypeSetFileSystem : IFileSystem
{
	private SharedRef<IFileSystem> _baseFileSystem;

	private StorageLayoutType _storageFlag;

	public StorageLayoutTypeSetFileSystem([In][RequiresLocation] ref SharedRef<IFileSystem> baseFileSystem, StorageLayoutType storageFlag)
	{
		_baseFileSystem = SharedRef<IFileSystem>.CreateCopy(ref baseFileSystem);
		_storageFlag = storageFlag;
	}

	public override void Dispose()
	{
		using (new ScopedStorageLayoutTypeSetter(_storageFlag))
		{
			_baseFileSystem.Destroy();
		}
		base.Dispose();
	}

	protected override Result DoCreateFile([In][RequiresLocation] ref Path path, long size, CreateFileOptions option)
	{
		using (new ScopedStorageLayoutTypeSetter(_storageFlag))
		{
			return _baseFileSystem.Get.CreateFile(ref path, size, option);
		}
	}

	protected override Result DoDeleteFile([In][RequiresLocation] ref Path path)
	{
		using (new ScopedStorageLayoutTypeSetter(_storageFlag))
		{
			return _baseFileSystem.Get.DeleteFile(ref path);
		}
	}

	protected override Result DoCreateDirectory([In][RequiresLocation] ref Path path)
	{
		using (new ScopedStorageLayoutTypeSetter(_storageFlag))
		{
			return _baseFileSystem.Get.CreateDirectory(ref path);
		}
	}

	protected override Result DoDeleteDirectory([In][RequiresLocation] ref Path path)
	{
		using (new ScopedStorageLayoutTypeSetter(_storageFlag))
		{
			return _baseFileSystem.Get.DeleteDirectory(ref path);
		}
	}

	protected override Result DoDeleteDirectoryRecursively([In][RequiresLocation] ref Path path)
	{
		using (new ScopedStorageLayoutTypeSetter(_storageFlag))
		{
			return _baseFileSystem.Get.DeleteDirectoryRecursively(ref path);
		}
	}

	protected override Result DoCleanDirectoryRecursively([In][RequiresLocation] ref Path path)
	{
		using (new ScopedStorageLayoutTypeSetter(_storageFlag))
		{
			return _baseFileSystem.Get.CleanDirectoryRecursively(ref path);
		}
	}

	protected override Result DoRenameFile([In][RequiresLocation] ref Path currentPath, [In][RequiresLocation] ref Path newPath)
	{
		using (new ScopedStorageLayoutTypeSetter(_storageFlag))
		{
			return _baseFileSystem.Get.RenameFile(ref currentPath, ref newPath);
		}
	}

	protected override Result DoRenameDirectory([In][RequiresLocation] ref Path currentPath, [In][RequiresLocation] ref Path newPath)
	{
		using (new ScopedStorageLayoutTypeSetter(_storageFlag))
		{
			return _baseFileSystem.Get.RenameDirectory(ref currentPath, ref newPath);
		}
	}

	protected override Result DoGetEntryType(out DirectoryEntryType entryType, [In][RequiresLocation] ref Path path)
	{
		using (new ScopedStorageLayoutTypeSetter(_storageFlag))
		{
			return _baseFileSystem.Get.GetEntryType(out entryType, ref path);
		}
	}

	protected override Result DoGetFreeSpaceSize(out long freeSpace, [In][RequiresLocation] ref Path path)
	{
		using (new ScopedStorageLayoutTypeSetter(_storageFlag))
		{
			return _baseFileSystem.Get.GetFreeSpaceSize(out freeSpace, ref path);
		}
	}

	protected override Result DoGetTotalSpaceSize(out long totalSpace, [In][RequiresLocation] ref Path path)
	{
		using (new ScopedStorageLayoutTypeSetter(_storageFlag))
		{
			return _baseFileSystem.Get.GetTotalSpaceSize(out totalSpace, ref path);
		}
	}

	protected override Result DoOpenFile(ref UniqueRef<IFile> outFile, [In][RequiresLocation] ref Path path, OpenMode mode)
	{
		using (new ScopedStorageLayoutTypeSetter(_storageFlag))
		{
			using UniqueRef<IFile> uniqueRef = default(UniqueRef<IFile>);
			Result result = _baseFileSystem.Get.OpenFile(ref uniqueRef.Ref, ref path, mode);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			outFile.Reset(new StorageLayoutTypeSetFile(ref uniqueRef.Ref, _storageFlag));
			return Result.Success;
		}
	}

	protected override Result DoOpenDirectory(ref UniqueRef<IDirectory> outDirectory, [In][RequiresLocation] ref Path path, OpenDirectoryMode mode)
	{
		using (new ScopedStorageLayoutTypeSetter(_storageFlag))
		{
			using UniqueRef<IDirectory> uniqueRef = default(UniqueRef<IDirectory>);
			Result result = _baseFileSystem.Get.OpenDirectory(ref uniqueRef.Ref, ref path, mode);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			outDirectory.Reset(new StorageLayoutTypeSetDirectory(ref uniqueRef.Ref, _storageFlag));
			return Result.Success;
		}
	}

	protected override Result DoCommit()
	{
		using (new ScopedStorageLayoutTypeSetter(_storageFlag))
		{
			return _baseFileSystem.Get.Commit();
		}
	}

	protected override Result DoCommitProvisionally(long counter)
	{
		using (new ScopedStorageLayoutTypeSetter(_storageFlag))
		{
			return _baseFileSystem.Get.CommitProvisionally(counter);
		}
	}

	protected override Result DoRollback()
	{
		using (new ScopedStorageLayoutTypeSetter(_storageFlag))
		{
			return _baseFileSystem.Get.Rollback();
		}
	}

	protected override Result DoFlush()
	{
		using (new ScopedStorageLayoutTypeSetter(_storageFlag))
		{
			return _baseFileSystem.Get.Flush();
		}
	}

	protected override Result DoGetFileTimeStampRaw(out FileTimeStampRaw timeStamp, [In][RequiresLocation] ref Path path)
	{
		using (new ScopedStorageLayoutTypeSetter(_storageFlag))
		{
			return _baseFileSystem.Get.GetFileTimeStampRaw(out timeStamp, ref path);
		}
	}

	protected override Result DoGetFileSystemAttribute(out FileSystemAttribute outAttribute)
	{
		using (new ScopedStorageLayoutTypeSetter(_storageFlag))
		{
			return _baseFileSystem.Get.GetFileSystemAttribute(out outAttribute);
		}
	}

	protected override Result DoQueryEntry(global::System.Span<byte> outBuffer, global::System.ReadOnlySpan<byte> inBuffer, QueryId queryId, [In][RequiresLocation] ref Path path)
	{
		using (new ScopedStorageLayoutTypeSetter(_storageFlag))
		{
			return _baseFileSystem.Get.QueryEntry(outBuffer, inBuffer, queryId, ref path);
		}
	}
}
