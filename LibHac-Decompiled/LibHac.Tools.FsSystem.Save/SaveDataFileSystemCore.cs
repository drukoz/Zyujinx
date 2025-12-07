using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.Tools.Fs;
using LibHac.Util;

namespace LibHac.Tools.FsSystem.Save;

public class SaveDataFileSystemCore : IFileSystem
{
	[field: CompilerGenerated]
	private IStorage BaseStorage
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private IStorage HeaderStorage
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public AllocationTable AllocationTable
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private SaveHeader Header
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public HierarchicalSaveFileTable FileTable
	{
		[CompilerGenerated]
		get;
	}

	public SaveDataFileSystemCore(IStorage storage, IStorage allocationTable, IStorage header)
	{
		HeaderStorage = header;
		BaseStorage = storage;
		AllocationTable = new AllocationTable(allocationTable, header.Slice(24L, 48L));
		Header = new SaveHeader(HeaderStorage);
		AllocationTableStorage dirTable = OpenFatStorage(AllocationTable.Header.DirectoryTableBlock);
		AllocationTableStorage fileTable = OpenFatStorage(AllocationTable.Header.FileTableBlock);
		FileTable = new HierarchicalSaveFileTable(dirTable, fileTable);
	}

	private Result CheckIfNormalized([In][RequiresLocation] ref Path path)
	{
		bool isNormalized;
		int outNormalizedLength;
		Result result = PathNormalizer.IsNormalized(out isNormalized, out outNormalizedLength, path.GetString());
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (!isNormalized)
		{
			return ResultFs.NotNormalized.Log();
		}
		return Result.Success;
	}

	protected override Result DoCreateDirectory([In][RequiresLocation] ref Path path)
	{
		Result result = CheckIfNormalized(ref path);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		FileTable.AddDirectory(new U8Span(path.GetString()));
		return Result.Success;
	}

	protected override Result DoCreateFile([In][RequiresLocation] ref Path path, long size, CreateFileOptions option)
	{
		Result result = CheckIfNormalized(ref path);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		SaveFileInfo saveFileInfo;
		if (size == 0L)
		{
			saveFileInfo = default(SaveFileInfo);
			saveFileInfo.StartBlock = -2147483648;
			saveFileInfo.Length = size;
			SaveFileInfo fileInfo = saveFileInfo;
			FileTable.AddFile(new U8Span(path.GetString()), ref fileInfo);
			return Result.Success;
		}
		int blockCount = (int)BitUtil.DivideUp<long>(size, AllocationTable.Header.BlockSize);
		int num = AllocationTable.Allocate(blockCount);
		if (num == -1)
		{
			return ResultFs.AllocationTableFull.Log();
		}
		saveFileInfo = default(SaveFileInfo);
		saveFileInfo.StartBlock = num;
		saveFileInfo.Length = size;
		SaveFileInfo fileInfo2 = saveFileInfo;
		FileTable.AddFile(new U8Span(path.GetString()), ref fileInfo2);
		return Result.Success;
	}

	protected override Result DoDeleteDirectory([In][RequiresLocation] ref Path path)
	{
		Result result = CheckIfNormalized(ref path);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		FileTable.DeleteDirectory(new U8Span(path.GetString()));
		return Result.Success;
	}

	protected override Result DoDeleteDirectoryRecursively([In][RequiresLocation] ref Path path)
	{
		Result result = CheckIfNormalized(ref path);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = CleanDirectoryRecursively(ref path);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = DeleteDirectory(ref path);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	protected override Result DoCleanDirectoryRecursively([In][RequiresLocation] ref Path path)
	{
		Result result = CheckIfNormalized(ref path);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		FileSystemExtensions.CleanDirectoryRecursivelyGeneric(this, ((object)new U8Span(path.GetString())).ToString());
		return Result.Success;
	}

	protected override Result DoDeleteFile([In][RequiresLocation] ref Path path)
	{
		Result result = CheckIfNormalized(ref path);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (!FileTable.TryOpenFile(new U8Span(path.GetString()), out var fileInfo))
		{
			return ResultFs.PathNotFound.Log();
		}
		if (fileInfo.StartBlock != -2147483648)
		{
			AllocationTable.Free(fileInfo.StartBlock);
		}
		FileTable.DeleteFile(new U8Span(path.GetString()));
		return Result.Success;
	}

	protected override Result DoOpenDirectory(ref UniqueRef<IDirectory> outDirectory, [In][RequiresLocation] ref Path path, OpenDirectoryMode mode)
	{
		Result result = CheckIfNormalized(ref path);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (!FileTable.TryOpenDirectory(new U8Span(path.GetString()), out var position))
		{
			return ResultFs.PathNotFound.Log();
		}
		outDirectory.Reset(new SaveDataDirectory(this, position, mode));
		return Result.Success;
	}

	protected override Result DoOpenFile(ref UniqueRef<IFile> outFile, [In][RequiresLocation] ref Path path, OpenMode mode)
	{
		Result result = CheckIfNormalized(ref path);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (!FileTable.TryOpenFile(new U8Span(path.GetString()), out var fileInfo))
		{
			return ResultFs.PathNotFound.Log();
		}
		AllocationTableStorage baseStorage = OpenFatStorage(fileInfo.StartBlock);
		outFile.Reset(new SaveDataFile(baseStorage, new U8Span(path.GetString()), FileTable, fileInfo.Length, mode));
		return Result.Success;
	}

	protected override Result DoRenameDirectory([In][RequiresLocation] ref Path currentPath, [In][RequiresLocation] ref Path newPath)
	{
		Result result = CheckIfNormalized(ref currentPath);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = CheckIfNormalized(ref newPath);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return FileTable.RenameDirectory(new U8Span(currentPath.GetString()), new U8Span(newPath.GetString()));
	}

	protected override Result DoRenameFile([In][RequiresLocation] ref Path currentPath, [In][RequiresLocation] ref Path newPath)
	{
		Result result = CheckIfNormalized(ref currentPath);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = CheckIfNormalized(ref newPath);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		FileTable.RenameFile(new U8Span(currentPath.GetString()), new U8Span(newPath.GetString()));
		return Result.Success;
	}

	protected override Result DoGetEntryType(out DirectoryEntryType entryType, [In][RequiresLocation] ref Path path)
	{
		UnsafeHelpers.SkipParamInit<DirectoryEntryType>(out entryType);
		Result result = CheckIfNormalized(ref path);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (FileTable.TryOpenFile(new U8Span(path.GetString()), out var _))
		{
			entryType = DirectoryEntryType.File;
			return Result.Success;
		}
		if (FileTable.TryOpenDirectory(new U8Span(path.GetString()), out var _))
		{
			entryType = DirectoryEntryType.Directory;
			return Result.Success;
		}
		return ResultFs.PathNotFound.Log();
	}

	protected override Result DoGetFreeSpaceSize(out long freeSpace, [In][RequiresLocation] ref Path path)
	{
		int freeListLength = AllocationTable.GetFreeListLength();
		freeSpace = Header.BlockSize * freeListLength;
		return Result.Success;
	}

	protected override Result DoGetTotalSpaceSize(out long totalSpace, [In][RequiresLocation] ref Path path)
	{
		totalSpace = Header.BlockSize * Header.BlockCount;
		return Result.Success;
	}

	protected override Result DoGetFileSystemAttribute(out FileSystemAttribute outAttribute)
	{
		outAttribute = default(FileSystemAttribute);
		outAttribute.DirectoryNameLengthMax = 64;
		outAttribute.DirectoryNameLengthMaxHasValue = true;
		outAttribute.FileNameLengthMax = 64;
		outAttribute.FileNameLengthMaxHasValue = true;
		return Result.Success;
	}

	protected override Result DoCommit()
	{
		return Result.Success;
	}

	public IStorage GetBaseStorage()
	{
		return BaseStorage;
	}

	public IStorage GetHeaderStorage()
	{
		return HeaderStorage;
	}

	public void FsTrim()
	{
		AllocationTable.FsTrim();
		global::System.Collections.Generic.IEnumerator<DirectoryEntryEx> enumerator = this.EnumerateEntries("*", SearchOptions.RecurseSubdirectories).GetEnumerator();
		try
		{
			while (((global::System.Collections.IEnumerator)enumerator).MoveNext())
			{
				DirectoryEntryEx current = enumerator.Current;
				if (FileTable.TryOpenFile(current.FullPath.ToU8Span(), out var fileInfo) && fileInfo.StartBlock >= 0)
				{
					AllocationTable.FsTrimList(fileInfo.StartBlock);
					OpenFatStorage(fileInfo.StartBlock).Slice(fileInfo.Length).Fill(0);
				}
			}
		}
		finally
		{
			((global::System.IDisposable)enumerator)?.Dispose();
		}
		int freeListBlockIndex = AllocationTable.GetFreeListBlockIndex();
		if (freeListBlockIndex != 0)
		{
			AllocationTable.FsTrimList(freeListBlockIndex);
			OpenFatStorage(freeListBlockIndex).Fill(0);
			FileTable.TrimFreeEntries();
		}
	}

	private AllocationTableStorage OpenFatStorage(int blockIndex)
	{
		return new AllocationTableStorage(BaseStorage, AllocationTable, (int)Header.BlockSize, blockIndex);
	}
}
