using System;
using LibHac.Fs.Dbm.Impl;

namespace LibHac.Fs.Dbm;

public class FileObjectTemplate<TDirName, TFileName> where TDirName : unmanaged where TFileName : unmanaged
{
	private FileSystemObjectTemplate<TDirName, TFileName> _fileSystem;

	private uint _blockCount;

	private FileInfo _fileInfo;

	private HierarchicalFileTableTemplate<TDirName, TFileName, DirectoryInfo, FileInfo>.FileKey _fileKey;

	private uint _previousIndex;

	private uint _currentIndex;

	public FileObjectTemplate()
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	internal ref FileInfo GetFileInfo()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public long GetSize()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result Resize(long newSize)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result IterateBegin(out uint outIndex, out bool outFinished, uint startIndex)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	internal void Initialize(FileSystemObjectTemplate<TDirName, TFileName> fileSystem, in HierarchicalFileTableTemplate<TDirName, TFileName, DirectoryInfo, FileInfo>.FileKey key)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
