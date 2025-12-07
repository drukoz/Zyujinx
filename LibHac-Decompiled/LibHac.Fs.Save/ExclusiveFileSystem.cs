using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs.Fsa;
using LibHac.Os;

namespace LibHac.Fs.Save;

public class ExclusiveFileSystem : IFileSystem
{
	private SdkMutex _lockObject;

	private IExclusiveObject _openedObjects;

	private IExclusiveFileSystemBase _baseFileSystem;

	public ExclusiveFileSystem()
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public override void Dispose()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result Initialize(IExclusiveFileSystemBase baseFileSystem)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	protected override Result DoCreateFile([In][RequiresLocation] ref Path path, long size, CreateFileOptions option)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	protected override Result DoCreateDirectory([In][RequiresLocation] ref Path path)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	protected override Result DoOpenFile(ref UniqueRef<IFile> outFile, [In][RequiresLocation] ref Path path, OpenMode mode)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	protected override Result DoOpenDirectory(ref UniqueRef<IDirectory> outDirectory, [In][RequiresLocation] ref Path path, OpenDirectoryMode mode)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	protected override Result DoDeleteFile([In][RequiresLocation] ref Path path)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	protected override Result DoDeleteDirectory([In][RequiresLocation] ref Path path)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	protected override Result DoDeleteDirectoryRecursively([In][RequiresLocation] ref Path path)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	protected override Result DoCleanDirectoryRecursively([In][RequiresLocation] ref Path path)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	protected override Result DoRenameFile([In][RequiresLocation] ref Path currentPath, [In][RequiresLocation] ref Path newPath)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	protected override Result DoRenameDirectory([In][RequiresLocation] ref Path currentPath, [In][RequiresLocation] ref Path newPath)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	protected override Result DoGetEntryType(out DirectoryEntryType entryType, [In][RequiresLocation] ref Path path)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	protected override Result DoCommit()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	protected override Result DoGetFreeSpaceSize(out long freeSpace, [In][RequiresLocation] ref Path path)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	protected override Result DoGetTotalSpaceSize(out long totalSpace, [In][RequiresLocation] ref Path path)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	protected override Result DoGetFileSystemAttribute(out FileSystemAttribute outAttribute)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public bool HasOpenedFiles(int openMode)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public bool HasOpenedEntries(out bool outIsFirstEntryFile)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result CheckAccessPolicy(out long outId, [In][RequiresLocation] ref Path path, int openMode, bool isFile, bool checkSubEntries)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result CheckAccessPolicy(out long outId, out bool outDirectoryOpened, [In][RequiresLocation] ref Path path, int openMode, bool isFile, bool checkSubEntries)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private bool CheckEntryExistence([In][RequiresLocation] ref Path path)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private void LinkObject(IExclusiveObject obj)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private void UnlinkObject(IExclusiveObject obj)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result DeleteDirectoryRecursivelyInternal([In][RequiresLocation] ref Path path, bool deleteRootDir)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
