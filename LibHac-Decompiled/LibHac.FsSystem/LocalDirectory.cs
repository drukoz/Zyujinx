using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using LibHac.Common.FixedArrays;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.Tools.FsSystem;
using LibHac.Util;

namespace LibHac.FsSystem;

public class LocalDirectory : IDirectory
{
	[field: CompilerGenerated]
	private OpenDirectoryMode Mode
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private DirectoryInfo DirInfo
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private global::System.Collections.Generic.IEnumerator<FileSystemInfo> EntryEnumerator
	{
		[CompilerGenerated]
		get;
	}

	public LocalDirectory(global::System.Collections.Generic.IEnumerator<FileSystemInfo> entryEnumerator, DirectoryInfo dirInfo, OpenDirectoryMode mode)
	{
		EntryEnumerator = entryEnumerator;
		DirInfo = dirInfo;
		Mode = mode;
	}

	protected override Result DoRead(out long entriesRead, global::System.Span<DirectoryEntry> entryBuffer)
	{
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ab: Unknown result type (might be due to invalid IL or missing references)
		int num = 0;
		while (num < entryBuffer.Length && ((global::System.Collections.IEnumerator)EntryEnumerator).MoveNext())
		{
			FileSystemInfo current = EntryEnumerator.Current;
			if (current == null)
			{
				break;
			}
			bool flag = ((global::System.Enum)current.Attributes).HasFlag((global::System.Enum)(object)(FileAttributes)16);
			if (CanReturnEntry(flag, Mode))
			{
				global::System.ReadOnlySpan<byte> source = StringUtils.StringToUtf8(current.Name);
				DirectoryEntryType type = ((!flag) ? DirectoryEntryType.File : DirectoryEntryType.Directory);
				long size = (flag ? 0 : ((FileInfo)current).Length);
				StringUtils.Copy(_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array769<byte>, byte>(ref entryBuffer[num].Name, 769), source);
				_003CPrivateImplementationDetails_003E.InlineArrayElementRef<Array769<byte>, byte>(ref entryBuffer[num].Name, 768) = 0;
				entryBuffer[num].Attributes = current.Attributes.ToNxAttributes();
				entryBuffer[num].Type = type;
				entryBuffer[num].Size = size;
				num++;
			}
		}
		entriesRead = num;
		return Result.Success;
	}

	protected override Result DoGetEntryCount(out long entryCount)
	{
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Invalid comparison between Unknown and I4
		int num = 0;
		global::System.Collections.Generic.IEnumerator<FileSystemInfo> enumerator = DirInfo.EnumerateFileSystemInfos().GetEnumerator();
		try
		{
			while (((global::System.Collections.IEnumerator)enumerator).MoveNext())
			{
				if (CanReturnEntry((enumerator.Current.Attributes & 0x10) > 0, Mode))
				{
					num++;
				}
			}
		}
		finally
		{
			((global::System.IDisposable)enumerator)?.Dispose();
		}
		entryCount = num;
		return Result.Success;
	}

	[MethodImpl(256)]
	private static bool CanReturnEntry(bool isDir, OpenDirectoryMode mode)
	{
		if (!isDir || (mode & OpenDirectoryMode.Directory) == 0)
		{
			if (!isDir)
			{
				return (mode & OpenDirectoryMode.File) != 0;
			}
			return false;
		}
		return true;
	}
}
