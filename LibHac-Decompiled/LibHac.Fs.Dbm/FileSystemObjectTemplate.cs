using System;
using LibHac.Common;
using LibHac.Fs.Dbm.Impl;

namespace LibHac.Fs.Dbm;

public class FileSystemObjectTemplate<TDirName, TFileName> where TDirName : unmanaged where TFileName : unmanaged
{
	private HierarchicalFileTableTemplate<TDirName, TFileName, DirectoryInfo, FileInfo> _fileTable;

	private AllocationTable _allocationTable;

	private long _blockSize;

	private uint _blockSizeShift;

	public FileSystemObjectTemplate()
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result Initialize(AllocationTable allocationTable, long blockSize, BufferedAllocationTableStorage directoryEntries, BufferedAllocationTableStorage fileEntries)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void FinalizeObject()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result CreateDirectory(U8Span fullPath)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result OpenDirectory(out uint outIndex, out DirectoryObjectTemplate<TDirName, TFileName> outDirectory, U8Span fullPath)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result OpenDirectory(out DirectoryObjectTemplate<TDirName, TFileName> outDirectory, U8Span fullPath)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result CreateFile(out uint outIndex, U8Span fullPath, in FileOptionalInfo optionalInfo)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result DeleteFile(U8Span fullPath)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result OpenFile(out uint outIndex, ref FileObjectTemplate<TDirName, TFileName> file, U8Span fullPath)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result OpenFile(ref FileObjectTemplate<TDirName, TFileName> file, U8Span fullPath)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result GetEntryType(out DirectoryEntryType outEntryType, U8Span fullPath)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private uint RoundUpBlockSize(long size)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result ResizeFile(ref FileInfo fileInfo, in HierarchicalFileTableTemplate<TDirName, TFileName, DirectoryInfo, FileInfo>.DirectoryKey key, long newSize)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result GetNextAllocationBlock(out uint outNextIndex, out uint outBlockCount, uint index)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
