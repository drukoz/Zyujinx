using System;
using System.Runtime.CompilerServices;
using System.Text;
using LibHac.Common.FixedArrays;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.Util;

namespace LibHac.Tools.FsSystem.Save;

public class SaveDataDirectory : IDirectory
{
	private SaveFindPosition _currentPosition;

	[field: CompilerGenerated]
	private SaveDataFileSystemCore ParentFileSystem
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private OpenDirectoryMode Mode
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private SaveFindPosition InitialPosition
	{
		[CompilerGenerated]
		get;
	}

	public SaveDataDirectory(SaveDataFileSystemCore fs, SaveFindPosition position, OpenDirectoryMode mode)
	{
		ParentFileSystem = fs;
		InitialPosition = position;
		_currentPosition = position;
		Mode = mode;
	}

	protected override Result DoRead(out long entriesRead, global::System.Span<DirectoryEntry> entryBuffer)
	{
		return ReadImpl(out entriesRead, ref _currentPosition, entryBuffer);
	}

	protected override Result DoGetEntryCount(out long entryCount)
	{
		SaveFindPosition position = InitialPosition;
		return ReadImpl(out entryCount, ref position, global::System.Span<DirectoryEntry>.Empty);
	}

	private Result ReadImpl(out long entriesRead, ref SaveFindPosition position, global::System.Span<DirectoryEntry> entryBuffer)
	{
		HierarchicalSaveFileTable fileTable = ParentFileSystem.FileTable;
		int i = 0;
		if (((global::System.Enum)Mode).HasFlag((global::System.Enum)OpenDirectoryMode.Directory))
		{
			for (; entryBuffer.IsEmpty || i < entryBuffer.Length; i++)
			{
				if (!fileTable.FindNextDirectory(ref position, out var name))
				{
					break;
				}
				if (!entryBuffer.IsEmpty)
				{
					ref DirectoryEntry reference = ref entryBuffer[i];
					StringUtils.Copy(source: global::System.Span<byte>.op_Implicit(global::System.Span<byte>.op_Implicit(Encoding.UTF8.GetBytes(name))), dest: _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array769<byte>, byte>(ref reference.Name, 769));
					_003CPrivateImplementationDetails_003E.InlineArrayElementRef<Array769<byte>, byte>(ref reference.Name, 64) = 0;
					reference.Type = DirectoryEntryType.Directory;
					reference.Size = 0L;
				}
			}
		}
		if (((global::System.Enum)Mode).HasFlag((global::System.Enum)OpenDirectoryMode.File))
		{
			for (; entryBuffer.IsEmpty || i < entryBuffer.Length; i++)
			{
				if (!fileTable.FindNextFile(ref position, out var info, out var name2))
				{
					break;
				}
				if (!entryBuffer.IsEmpty)
				{
					ref DirectoryEntry reference2 = ref entryBuffer[i];
					StringUtils.Copy(source: global::System.Span<byte>.op_Implicit(global::System.Span<byte>.op_Implicit(Encoding.UTF8.GetBytes(name2))), dest: _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array769<byte>, byte>(ref reference2.Name, 769));
					_003CPrivateImplementationDetails_003E.InlineArrayElementRef<Array769<byte>, byte>(ref reference2.Name, 64) = 0;
					reference2.Type = DirectoryEntryType.File;
					reference2.Size = info.Length;
				}
			}
		}
		entriesRead = i;
		return Result.Success;
	}
}
