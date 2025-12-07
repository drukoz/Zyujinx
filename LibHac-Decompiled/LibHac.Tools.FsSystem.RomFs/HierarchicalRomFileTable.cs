using System;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Util;

namespace LibHac.Tools.FsSystem.RomFs;

/// <summary>
/// Represents the file table used by the RomFS format.
/// </summary>
/// <typeparam name="T">The type of the value to be stored for each file entry.</typeparam>
/// <remarks>
/// This file table stores the structure of the file tree in a RomFS.
/// Each file or directory entry is stored in the table using its full path as a key.
/// Once added, a file or directory is assigned an ID that can also be used to retrieve it.
/// Each file entry contains a structure of type <typeparamref name="T" />.
/// In a standard RomFS, this includes the size of the file and its offset in the RomFS.
/// Each directory entry contains the IDs for its first child file and first child directory.
///
/// The table is represented by four byte arrays. Two of the arrays contain the hash buckets and
/// entries for the files, and the other two for the directories.
///
/// Once all files have been added to the table, <see cref="M:LibHac.Tools.FsSystem.RomFs.HierarchicalRomFileTable`1.TrimExcess" /> should be called
/// to optimize the size of the table.
/// </remarks>
public class HierarchicalRomFileTable<T> where T : unmanaged
{
	[StructLayout(0, Pack = 1)]
	private struct DirectoryRomEntry
	{
		public int NextSibling;

		public FindPosition Pos;
	}

	[StructLayout(0, Pack = 1)]
	private struct FileRomEntry
	{
		public int NextSibling;

		public T Info;
	}

	private string _lastFilePath;

	private int _lastDirectoryOffset;

	private int _lastFileOffset;

	private RomFsDictionary<FileRomEntry> FileTable
	{
		[CompilerGenerated]
		get;
	}

	private RomFsDictionary<DirectoryRomEntry> DirectoryTable
	{
		[CompilerGenerated]
		get;
	}

	/// <summary>
	/// Initializes a <see cref="T:LibHac.Tools.FsSystem.RomFs.HierarchicalRomFileTable`1" /> from an existing table.
	/// </summary>
	/// <param name="dirHashTable"></param>
	/// <param name="dirEntryTable"></param>
	/// <param name="fileHashTable"></param>
	/// <param name="fileEntryTable"></param>
	public HierarchicalRomFileTable(IStorage dirHashTable, IStorage dirEntryTable, IStorage fileHashTable, IStorage fileEntryTable)
	{
		FileTable = new RomFsDictionary<FileRomEntry>(fileHashTable, fileEntryTable);
		DirectoryTable = new RomFsDictionary<DirectoryRomEntry>(dirHashTable, dirEntryTable);
	}

	/// <summary>
	/// Initializes a new <see cref="T:LibHac.Tools.FsSystem.RomFs.HierarchicalRomFileTable`1" /> that has the default initial capacity.
	/// </summary>
	public HierarchicalRomFileTable()
		: this(0, 0)
	{
	}

	/// <summary>
	/// Initializes a new <see cref="T:LibHac.Tools.FsSystem.RomFs.HierarchicalRomFileTable`1" /> that has the specified initial capacity.
	/// </summary>
	/// <param name="directoryCapacity">The initial number of directories that the
	/// <see cref="T:LibHac.Tools.FsSystem.RomFs.HierarchicalRomFileTable`1" /> can contain.</param>
	/// <param name="fileCapacity">The initial number of files that the
	/// <see cref="T:LibHac.Tools.FsSystem.RomFs.HierarchicalRomFileTable`1" /> can contain.</param>
	public HierarchicalRomFileTable(int directoryCapacity, int fileCapacity)
	{
		FileTable = new RomFsDictionary<FileRomEntry>(fileCapacity);
		DirectoryTable = new RomFsDictionary<DirectoryRomEntry>(directoryCapacity);
		CreateRootDirectory();
	}

	public byte[] GetDirectoryBuckets()
	{
		return MemoryMarshal.Cast<int, byte>(DirectoryTable.GetBucketData()).ToArray();
	}

	public byte[] GetDirectoryEntries()
	{
		return DirectoryTable.GetEntryData().ToArray();
	}

	public byte[] GetFileBuckets()
	{
		return MemoryMarshal.Cast<int, byte>(FileTable.GetBucketData()).ToArray();
	}

	public byte[] GetFileEntries()
	{
		return FileTable.GetEntryData().ToArray();
	}

	public bool TryOpenFile(string path, out T fileInfo)
	{
		FindPathRecursive(StringUtils.StringToUtf8(path), out var key);
		if (FileTable.TryGetValue(ref key, out var value))
		{
			fileInfo = value.Value.Info;
			return true;
		}
		UnsafeHelpers.SkipParamInit<T>(out fileInfo);
		return false;
	}

	public bool TryOpenFile(int fileId, out T fileInfo)
	{
		if (FileTable.TryGetValue(fileId, out var value))
		{
			fileInfo = value.Value.Info;
			return true;
		}
		UnsafeHelpers.SkipParamInit<T>(out fileInfo);
		return false;
	}

	/// <summary>
	/// Opens a directory for enumeration.
	/// </summary>
	/// <param name="path">The full path of the directory to open.</param>
	/// <param name="position">The initial position of the directory enumerator.</param>
	/// <returns><see langword="true" /> if the table contains a directory with the specified path;
	/// otherwise, <see langword="false" />.</returns>
	public bool TryOpenDirectory(string path, out FindPosition position)
	{
		FindPathRecursive(StringUtils.StringToUtf8(path), out var key);
		if (DirectoryTable.TryGetValue(ref key, out var value))
		{
			position = value.Value.Pos;
			return true;
		}
		UnsafeHelpers.SkipParamInit<FindPosition>(out position);
		return false;
	}

	/// <summary>
	/// Opens a directory for enumeration.
	/// </summary>
	/// <param name="directoryId">The ID of the directory to open.</param>
	/// <param name="position">When this method returns, contains the initial position of the directory enumerator.</param>
	/// <returns><see langword="true" /> if the table contains a directory with the specified path;
	/// otherwise, <see langword="false" />.</returns>
	public bool TryOpenDirectory(int directoryId, out FindPosition position)
	{
		if (DirectoryTable.TryGetValue(directoryId, out var value))
		{
			position = value.Value.Pos;
			return true;
		}
		UnsafeHelpers.SkipParamInit<FindPosition>(out position);
		return false;
	}

	/// <summary>
	/// Returns the next file in a directory and updates the enumerator's position.
	/// </summary>
	/// <param name="position">The current position of the directory enumerator.
	/// This position will be updated when the method returns.</param>
	/// <param name="info">When this method returns, contains the file's metadata.</param>
	/// <param name="name">When this method returns, contains the file's name (Not the full path).</param>
	/// <returns><see langword="true" /> if the next file was successfully returned.
	/// <see langword="false" /> if there are no more files to enumerate.</returns>
	public bool FindNextFile(ref FindPosition position, out T info, out string name)
	{
		if (position.NextFile == -1)
		{
			UnsafeHelpers.SkipParamInit<T, string>(out info, out name);
			return false;
		}
		global::System.Span<byte> name2;
		ref FileRomEntry valueReference = ref FileTable.GetValueReference(position.NextFile, out name2);
		position.NextFile = valueReference.NextSibling;
		info = valueReference.Info;
		name = StringUtils.Utf8ToString(global::System.Span<byte>.op_Implicit(name2));
		return true;
	}

	/// <summary>
	/// Returns the next child directory in a directory and updates the enumerator's position.
	/// </summary>
	/// <param name="position">The current position of the directory enumerator.
	/// This position will be updated when the method returns.</param>
	/// <param name="name">When this method returns, contains the directory's name (Not the full path).</param>
	/// <returns><see langword="true" /> if the next directory was successfully returned.
	/// <see langword="false" /> if there are no more directories to enumerate.</returns>
	public bool FindNextDirectory(ref FindPosition position, out string name)
	{
		if (position.NextDirectory == -1)
		{
			UnsafeHelpers.SkipParamInit<string>(out name);
			return false;
		}
		position.NextDirectory = DirectoryTable.GetValueReference(position.NextDirectory, out var name2).NextSibling;
		name = StringUtils.Utf8ToString(global::System.Span<byte>.op_Implicit(name2));
		return true;
	}

	/// <summary>
	/// Adds a file to the file table. If the file already exists
	/// its <see cref="T:LibHac.Tools.FsSystem.RomFs.RomFileInfo" /> will be updated.
	/// </summary>
	/// <param name="path">The full path of the file to be added.</param>
	/// <param name="fileInfo">The file information to be stored.</param>
	public void AddFile(string path, ref T fileInfo)
	{
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		path = PathTools.Normalize(path);
		if (path == "/")
		{
			throw new ArgumentException("Path cannot be empty");
		}
		bool reUseDirectory = Path.GetDirectoryName(path).Equals(Path.GetDirectoryName(_lastFilePath));
		global::System.ReadOnlySpan<byte> path2 = StringUtils.StringToUtf8(path);
		CreateFileRecursiveInternal(path2, ref fileInfo, reUseDirectory);
		_lastFilePath = path;
	}

	/// <summary>
	/// Adds a directory to the file table. If the directory already exists,
	/// no action is performed.
	/// </summary>
	/// <param name="path">The full path of the directory to be added.</param>
	public void AddDirectory(string path)
	{
		path = PathTools.Normalize(path);
		CreateDirectoryRecursive(StringUtils.StringToUtf8(path));
	}

	/// <summary>
	/// Sets the capacity of this dictionary to what it would be if
	/// it had been originally initialized with all its entries.
	///
	/// This method can be used to minimize the memory overhead 
	/// once it is known that no new elements will be added.
	/// </summary>
	public void TrimExcess()
	{
		DirectoryTable.TrimExcess();
		FileTable.TrimExcess();
	}

	private void CreateRootDirectory()
	{
		RomEntryKey key = new RomEntryKey(global::System.ReadOnlySpan<byte>.Empty, 0);
		DirectoryRomEntry value = default(DirectoryRomEntry);
		value.NextSibling = -1;
		value.Pos.NextDirectory = -1;
		value.Pos.NextFile = -1;
		DirectoryTable.Add(ref key, ref value);
	}

	private void CreateDirectoryRecursive(global::System.ReadOnlySpan<byte> path)
	{
		PathParser pathParser = new PathParser(path);
		RomEntryKey key = default(RomEntryKey);
		int offset = 0;
		while (pathParser.TryGetNext(out key.Name))
		{
			int offset2 = DirectoryTable.GetOffsetFromKey(ref key);
			if (offset2 < 0)
			{
				bool alreadyExists;
				global::System.Span<byte> name;
				ref DirectoryRomEntry reference = ref DirectoryTable.AddOrGet(ref key, out offset2, out alreadyExists, out name);
				reference.NextSibling = -1;
				reference.Pos.NextDirectory = -1;
				reference.Pos.NextFile = -1;
				ref DirectoryRomEntry valueReference = ref DirectoryTable.GetValueReference(offset);
				if (valueReference.Pos.NextDirectory == -1)
				{
					valueReference.Pos.NextDirectory = offset2;
				}
				else
				{
					ref DirectoryRomEntry valueReference2 = ref DirectoryTable.GetValueReference(valueReference.Pos.NextDirectory);
					while (valueReference2.NextSibling != -1)
					{
						valueReference2 = ref DirectoryTable.GetValueReference(valueReference2.NextSibling);
					}
					valueReference2.NextSibling = offset2;
				}
			}
			offset = offset2;
			key.Parent = offset2;
		}
	}

	private void CreateFileRecursiveInternal(global::System.ReadOnlySpan<byte> path, ref T fileInfo, bool reUseDirectory)
	{
		int num = 0;
		PathParser pathParser = new PathParser(path);
		RomEntryKey key = default(RomEntryKey);
		pathParser.TryGetNext(out key.Name);
		if (reUseDirectory)
		{
			num = _lastDirectoryOffset;
			key.Parent = _lastDirectoryOffset;
			while (!pathParser.IsFinished())
			{
				pathParser.TryGetNext(out key.Name);
			}
		}
		else
		{
			_lastDirectoryOffset = 0;
			while (!pathParser.IsFinished())
			{
				int offset = DirectoryTable.GetOffsetFromKey(ref key);
				if (offset < 0)
				{
					bool alreadyExists;
					global::System.Span<byte> name;
					ref DirectoryRomEntry reference = ref DirectoryTable.AddOrGet(ref key, out offset, out alreadyExists, out name);
					reference.NextSibling = -1;
					reference.Pos.NextDirectory = -1;
					reference.Pos.NextFile = -1;
					ref DirectoryRomEntry valueReference = ref DirectoryTable.GetValueReference(num);
					if (valueReference.Pos.NextDirectory == -1)
					{
						valueReference.Pos.NextDirectory = offset;
					}
					else
					{
						ref DirectoryRomEntry valueReference2 = ref DirectoryTable.GetValueReference(valueReference.Pos.NextDirectory);
						while (valueReference2.NextSibling != -1)
						{
							valueReference2 = ref DirectoryTable.GetValueReference(valueReference2.NextSibling);
						}
						valueReference2.NextSibling = offset;
					}
				}
				num = offset;
				key.Parent = offset;
				_lastDirectoryOffset = num;
				pathParser.TryGetNext(out key.Name);
			}
		}
		int offset2;
		bool alreadyExists2;
		global::System.Span<byte> name2;
		ref FileRomEntry reference2 = ref FileTable.AddOrGet(ref key, out offset2, out alreadyExists2, out name2);
		reference2.Info = fileInfo;
		if (!alreadyExists2)
		{
			reference2.NextSibling = -1;
		}
		if (reUseDirectory)
		{
			ref FileRomEntry valueReference3 = ref FileTable.GetValueReference(_lastFileOffset);
			int num2 = offset2;
			while (reference2.NextSibling != -1)
			{
				num2 = reference2.NextSibling;
				reference2 = ref FileTable.GetValueReference(reference2.NextSibling);
			}
			valueReference3.NextSibling = offset2;
			offset2 = num2;
		}
		else
		{
			ref DirectoryRomEntry valueReference4 = ref DirectoryTable.GetValueReference(num);
			if (valueReference4.Pos.NextFile == -1)
			{
				valueReference4.Pos.NextFile = offset2;
			}
			else
			{
				ref FileRomEntry valueReference5 = ref FileTable.GetValueReference(valueReference4.Pos.NextFile);
				while (valueReference5.NextSibling != -1)
				{
					valueReference5 = ref FileTable.GetValueReference(valueReference5.NextSibling);
				}
				valueReference5.NextSibling = offset2;
			}
		}
		_lastFileOffset = offset2;
	}

	private void FindPathRecursive(global::System.ReadOnlySpan<byte> path, out RomEntryKey key)
	{
		PathParser pathParser = new PathParser(path);
		key = new RomEntryKey(pathParser.GetCurrent(), 0);
		while (!pathParser.IsFinished())
		{
			key.Parent = DirectoryTable.GetOffsetFromKey(ref key);
			pathParser.TryGetNext(out key.Name);
		}
	}
}
