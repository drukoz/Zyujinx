using System;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Util;

namespace LibHac.Tools.FsSystem.Save;

public class HierarchicalSaveFileTable
{
	[StructLayout(0, Pack = 1)]
	private struct TableEntry<T> where T : struct
	{
		public int NextSibling;

		public T Value;
	}

	[field: CompilerGenerated]
	private SaveFsList<TableEntry<SaveFileInfo>> FileTable
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private SaveFsList<TableEntry<SaveFindPosition>> DirectoryTable
	{
		[CompilerGenerated]
		get;
	}

	public HierarchicalSaveFileTable(IStorage dirTable, IStorage fileTable)
	{
		FileTable = new SaveFsList<TableEntry<SaveFileInfo>>(fileTable);
		DirectoryTable = new SaveFsList<TableEntry<SaveFindPosition>>(dirTable);
	}

	public bool TryOpenFile(U8Span path, out SaveFileInfo fileInfo)
	{
		if (!FindPathRecursive(path, out var key))
		{
			UnsafeHelpers.SkipParamInit<SaveFileInfo>(out fileInfo);
			return false;
		}
		if (FileTable.TryGetValue(ref key, out var value))
		{
			fileInfo = value.Value;
			return true;
		}
		fileInfo = default(SaveFileInfo);
		return false;
	}

	public bool FindNextFile(ref SaveFindPosition position, out SaveFileInfo info, out string name)
	{
		if (position.NextFile == 0)
		{
			UnsafeHelpers.SkipParamInit<SaveFileInfo, string>(out info, out name);
			return false;
		}
		global::System.Span<byte> name2 = stackalloc byte[FileTable.MaxNameLength];
		if (!FileTable.TryGetValue(position.NextFile, out var value, ref name2))
		{
			UnsafeHelpers.SkipParamInit<SaveFileInfo, string>(out info, out name);
			return false;
		}
		position.NextFile = value.NextSibling;
		info = value.Value;
		name = StringUtils.NullTerminatedUtf8ToString(global::System.Span<byte>.op_Implicit(name2));
		return true;
	}

	public bool FindNextDirectory(ref SaveFindPosition position, out string name)
	{
		if (position.NextDirectory == 0)
		{
			UnsafeHelpers.SkipParamInit<string>(out name);
			return false;
		}
		global::System.Span<byte> name2 = stackalloc byte[DirectoryTable.MaxNameLength];
		if (!DirectoryTable.TryGetValue(position.NextDirectory, out var value, ref name2))
		{
			UnsafeHelpers.SkipParamInit<string>(out name);
			return false;
		}
		position.NextDirectory = value.NextSibling;
		name = StringUtils.NullTerminatedUtf8ToString(global::System.Span<byte>.op_Implicit(name2));
		return true;
	}

	public void AddFile(U8Span path, ref SaveFileInfo fileInfo)
	{
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		if (path.Length == 1 && path[0] == 47)
		{
			throw new ArgumentException("Path cannot be empty");
		}
		CreateFileRecursive(path, ref fileInfo);
	}

	public void AddDirectory(U8Span path)
	{
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		if (path.Length == 1 && path[0] == 47)
		{
			throw new ArgumentException("Path cannot be empty");
		}
		CreateDirectoryRecursive(path);
	}

	private void CreateFileRecursive(global::System.ReadOnlySpan<byte> path, ref SaveFileInfo fileInfo)
	{
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		PathParser parser = new PathParser(path);
		SaveEntryKey key = new SaveEntryKey(parser.GetCurrent(), 0);
		int parentIndex = CreateParentDirectoryRecursive(ref parser, ref key);
		int item = FileTable.GetIndexFromKey(ref key).Item1;
		TableEntry<SaveFileInfo> value = default(TableEntry<SaveFileInfo>);
		if (item >= 0)
		{
			FileTable.GetValue(item, out value);
			value.Value = fileInfo;
			FileTable.SetValue(item, ref value);
		}
		else
		{
			value.Value = fileInfo;
			item = FileTable.Add(ref key, ref value);
			LinkFileToParent(parentIndex, item);
		}
	}

	private void CreateDirectoryRecursive(global::System.ReadOnlySpan<byte> path)
	{
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		PathParser parser = new PathParser(path);
		SaveEntryKey key = new SaveEntryKey(parser.GetCurrent(), 0);
		int parentIndex = CreateParentDirectoryRecursive(ref parser, ref key);
		int item = DirectoryTable.GetIndexFromKey(ref key).Item1;
		TableEntry<SaveFindPosition> value = default(TableEntry<SaveFindPosition>);
		if (item < 0)
		{
			item = DirectoryTable.Add(ref key, ref value);
			LinkDirectoryToParent(parentIndex, item);
		}
	}

	private int CreateParentDirectoryRecursive(ref PathParser parser, ref SaveEntryKey key)
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		int num = 0;
		while (!parser.IsFinished())
		{
			int num2 = DirectoryTable.GetIndexFromKey(ref key).Item1;
			if (num2 < 0)
			{
				TableEntry<SaveFindPosition> value = default(TableEntry<SaveFindPosition>);
				num2 = DirectoryTable.Add(ref key, ref value);
				if (num > 0)
				{
					LinkDirectoryToParent(num, num2);
				}
			}
			num = num2;
			key.Parent = num2;
			parser.TryGetNext(out key.Name);
		}
		return num;
	}

	private void LinkFileToParent(int parentIndex, int fileIndex)
	{
		DirectoryTable.GetValue(parentIndex, out var value);
		FileTable.GetValue(fileIndex, out var value2);
		value2.NextSibling = value.Value.NextFile;
		value.Value.NextFile = fileIndex;
		DirectoryTable.SetValue(parentIndex, ref value);
		FileTable.SetValue(fileIndex, ref value2);
	}

	private void LinkDirectoryToParent(int parentIndex, int dirIndex)
	{
		DirectoryTable.GetValue(parentIndex, out var value);
		DirectoryTable.GetValue(dirIndex, out var value2);
		value2.NextSibling = value.Value.NextDirectory;
		value.Value.NextDirectory = dirIndex;
		DirectoryTable.SetValue(parentIndex, ref value);
		DirectoryTable.SetValue(dirIndex, ref value2);
	}

	private void UnlinkFileFromParent(int parentIndex, int fileIndex)
	{
		DirectoryTable.GetValue(parentIndex, out var value);
		FileTable.GetValue(fileIndex, out var value2);
		if (value.Value.NextFile == fileIndex)
		{
			value.Value.NextFile = value2.NextSibling;
			DirectoryTable.SetValue(parentIndex, ref value);
			return;
		}
		int index = value.Value.NextFile;
		FileTable.GetValue(index, out var value3);
		for (int nextSibling = value3.NextSibling; nextSibling != 0; nextSibling = value3.NextSibling)
		{
			FileTable.GetValue(nextSibling, out var value4);
			if (nextSibling == fileIndex)
			{
				value3.NextSibling = value4.NextSibling;
				FileTable.SetValue(index, ref value3);
				break;
			}
			index = nextSibling;
			value3 = value4;
		}
	}

	private void UnlinkDirectoryFromParent(int parentIndex, int dirIndex)
	{
		DirectoryTable.GetValue(parentIndex, out var value);
		DirectoryTable.GetValue(dirIndex, out var value2);
		if (value.Value.NextDirectory == dirIndex)
		{
			value.Value.NextDirectory = value2.NextSibling;
			DirectoryTable.SetValue(parentIndex, ref value);
			return;
		}
		int index = value.Value.NextDirectory;
		DirectoryTable.GetValue(index, out var value3);
		for (int nextSibling = value3.NextSibling; nextSibling != 0; nextSibling = value3.NextSibling)
		{
			DirectoryTable.GetValue(nextSibling, out var value4);
			if (nextSibling == dirIndex)
			{
				value3.NextSibling = value4.NextSibling;
				DirectoryTable.SetValue(index, ref value3);
				break;
			}
			index = nextSibling;
			value3 = value4;
		}
	}

	public void DeleteFile(U8Span path)
	{
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		FindPathRecursive(path, out var key);
		int parent = key.Parent;
		int item = FileTable.GetIndexFromKey(ref key).Item1;
		if (item < 0)
		{
			throw new FileNotFoundException();
		}
		UnlinkFileFromParent(parent, item);
		FileTable.Remove(ref key);
	}

	public void DeleteDirectory(U8Span path)
	{
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		FindPathRecursive(path, out var key);
		int parent = key.Parent;
		int item = DirectoryTable.GetIndexFromKey(ref key).Item1;
		if (item < 0)
		{
			throw new DirectoryNotFoundException();
		}
		DirectoryTable.GetValue(item, out var value);
		if (value.Value.NextDirectory != 0 || value.Value.NextFile != 0)
		{
			throw new IOException("Directory is not empty.");
		}
		UnlinkDirectoryFromParent(parent, item);
		DirectoryTable.Remove(ref key);
	}

	public void RenameFile(U8Span srcPath, U8Span dstPath)
	{
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		if (srcPath.Value == dstPath.Value || TryOpenFile(dstPath, out var _) || TryOpenDirectory(dstPath, out var _))
		{
			throw new IOException("Destination path already exists.");
		}
		if (!FindPathRecursive(srcPath, out var key))
		{
			throw new FileNotFoundException();
		}
		int item = FileTable.GetIndexFromKey(ref key).Item1;
		if (!FindPathRecursive(dstPath, out var key2))
		{
			throw new FileNotFoundException();
		}
		if (key.Parent != key2.Parent)
		{
			UnlinkFileFromParent(key.Parent, item);
			LinkFileToParent(key2.Parent, item);
		}
		FileTable.ChangeKey(ref key, ref key2);
	}

	public Result RenameDirectory(U8Span srcPath, U8Span dstPath)
	{
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		if (srcPath.Value == dstPath.Value || TryOpenFile(dstPath, out var _) || TryOpenDirectory(dstPath, out var _))
		{
			return ResultFs.PathAlreadyExists.Log();
		}
		if (!FindPathRecursive(srcPath, out var key))
		{
			return ResultFs.PathNotFound.Log();
		}
		int item = DirectoryTable.GetIndexFromKey(ref key).Item1;
		if (!FindPathRecursive(dstPath, out var key2))
		{
			return ResultFs.PathNotFound.Log();
		}
		if (PathTools.IsSubPath(srcPath, dstPath))
		{
			return ResultFs.DirectoryUnrenamable.Log();
		}
		if (key.Parent != key2.Parent)
		{
			UnlinkDirectoryFromParent(key.Parent, item);
			LinkDirectoryToParent(key2.Parent, item);
		}
		DirectoryTable.ChangeKey(ref key, ref key2);
		return Result.Success;
	}

	public bool TryOpenDirectory(U8Span path, out SaveFindPosition position)
	{
		UnsafeHelpers.SkipParamInit<SaveFindPosition>(out position);
		if (!FindPathRecursive(path, out var key))
		{
			return false;
		}
		if (DirectoryTable.TryGetValue(ref key, out var value))
		{
			position = value.Value;
			return true;
		}
		return false;
	}

	private bool FindPathRecursive(global::System.ReadOnlySpan<byte> path, out SaveEntryKey key)
	{
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		PathParser pathParser = new PathParser(path);
		key = new SaveEntryKey(pathParser.GetCurrent(), 0);
		while (!pathParser.IsFinished())
		{
			key.Parent = DirectoryTable.GetIndexFromKey(ref key).Item1;
			if (key.Parent < 0)
			{
				return false;
			}
			pathParser.TryGetNext(out key.Name);
		}
		return true;
	}

	public void TrimFreeEntries()
	{
		DirectoryTable.TrimFreeEntries();
		FileTable.TrimFreeEntries();
	}
}
