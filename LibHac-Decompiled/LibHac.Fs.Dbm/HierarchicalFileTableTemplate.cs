using System;
using LibHac.Common;

namespace LibHac.Fs.Dbm;

public class HierarchicalFileTableTemplate<TDirName, TFileName, TDirInfo, TFileInfo> where TDirName : unmanaged where TFileName : unmanaged where TDirInfo : unmanaged where TFileInfo : unmanaged
{
	public struct ScopedHoldingCacheSection : global::System.IDisposable
	{
		private HierarchicalFileTableTemplate<TDirName, TFileName, TDirInfo, TFileInfo> _fileTable;

		public ScopedHoldingCacheSection(HierarchicalFileTableTemplate<TDirName, TFileName, TDirInfo, TFileInfo> fileTable)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public void Dispose()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}
	}

	public struct FindIndex
	{
		public uint NextDirectory;

		public uint NextFile;
	}

	public struct DirectoryKey
	{
		public uint ParentIndex;

		public TDirName Name;

		public bool Equals(object obj)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public int GetHashCode()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public static bool operator ==(in DirectoryKey left, in DirectoryKey right)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public static bool operator !=(in DirectoryKey left, in DirectoryKey right)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}
	}

	public struct FileKey
	{
		public uint ParentIndex;

		public TFileName Name;

		public bool Equals(object obj)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public int GetHashCode()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public static bool operator ==(in FileKey left, in FileKey right)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public static bool operator !=(in FileKey left, in FileKey right)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}
	}

	public struct DirectoryEntry
	{
		public uint IndexNextSibling;

		public uint IndexDirectory;

		public uint IndexFile;

		public TDirInfo Info;
	}

	public struct FileEntry
	{
		public uint IndexNextSibling;

		public TFileInfo Info;
	}

	public class EntryList<TKey, TEntry> : KeyValueListTemplate<TKey, TEntry> where TKey : unmanaged where TEntry : unmanaged
	{
		public EntryList()
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public Result Add(out uint outIndex, in TKey key, in TEntry entry)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public Result Get(out uint outIndex, out TEntry outEntry, in TKey key)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public new Result GetByIndex(out TKey outKey, out TEntry outEntry, uint index)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public new Result Remove(in TKey key)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public Result Rename(in TKey newKey, in TKey oldKey)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		protected new Result SetByIndex(uint index, in TEntry entry)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}
	}

	protected const uint IndexNone = 0u;

	private const int AllocationTableStorageReservedCount = 2;

	private EntryList<DirectoryKey, DirectoryEntry> _directoryList;

	private EntryList<FileKey, FileEntry> _fileList;

	public HierarchicalFileTableTemplate()
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static uint QueryDirectoryEntryStorageSize(uint entryCount)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static uint QueryFileEntryStorageSize(uint entryCount)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result Format(BufferedAllocationTableStorage directoryEntries, BufferedAllocationTableStorage fileEntries)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result Initialize(BufferedAllocationTableStorage directoryEntries, BufferedAllocationTableStorage fileEntries)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result CreateDirectory(U8Span fullPath, in TDirInfo directoryInfo)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result CreateFile(U8Span fullPath, in TDirInfo directoryInfo)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result DeleteDirectory(U8Span fullPath)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result DeleteFile(U8Span fullPath)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result RenameDirectory(out bool outIsFile, out bool outIsSameEntry, out bool outIsParentEntry, U8Span newFullPath, U8Span oldFullPath)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result RenameFile(out bool outIsFile, out bool outIsSameEntry, U8Span newFullPath, U8Span oldFullPath)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result OpenFile(out uint outIndex, out TFileInfo outFileInfo, U8Span fullPath)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result OpenFile(out TFileInfo outFileInfo, U8Span fullPath)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result FindNextDirectory(out TDirName outDirectoryName, out bool outIsFinished, ref FindIndex iterator)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result FindNextFile(out long outFileSize, out TFileName outFileName, out bool outIsFinished, ref FindIndex iterator)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	protected Result FindDirectoryRecursive(out DirectoryKey outParentDirectoryKey, out DirectoryEntry outParentDirectoryEntry, out DirectoryKey outDirectoryKey, U8Span fullPath)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	protected Result FindFileRecursive(out DirectoryKey outParentDirectoryKey, out DirectoryEntry outParentDirectoryEntry, out FileKey outFileKey, U8Span fullPath)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	protected Result GetDirectoryInformationFromKey(out uint outIndex, out TDirInfo outDirectoryInfo, in DirectoryKey key)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	protected Result OpenFileFromKey(out uint outIndex, out TFileInfo outFileInfo, in FileKey key)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	protected Result UpdateFileInformationFromKey(in FileKey key, in TFileInfo fileInfo)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	protected Result FindOpenWithKey(ref FindIndex iterator, in DirectoryKey key)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result CheckSubEntry(out bool isSubEntry, uint baseEntryIndex, uint entryIndexToCheck, bool isFile)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	protected Result Notify(out bool outIsFinished, ref FindIndex iterator, long id, bool isFile)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result FindParentDirectoryRecursive(out FindIndex outParentIndex, out DirectoryKey outParentDirectoryKey, out DirectoryEntry outParentDirectoryEntry, ref PathTool.PathParser pathParser)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result CheckSameEntryExists(out bool outIsFile, uint parentIndex, U8Span name, Result resultIfExists)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result GetDirectoryEntry(out uint outIndex, out DirectoryEntry outEntry, in DirectoryKey key)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result GetFileEntry(out uint outIndex, out FileEntry outEntry, in FileKey key)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result RemoveDirectoryLink(ref DirectoryEntry parentEntry, uint parentIndex, ref DirectoryEntry deleteEntry, uint deleteIndex)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result RemoveFileLink(ref DirectoryEntry parentEntry, uint parentIndex, ref FileEntry deleteEntry, uint deleteIndex)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result CheckSubDirectory(in DirectoryKey baseDirectoryKey, in DirectoryKey directoryKeyToCheck, Result resultIfSubDirectory)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
