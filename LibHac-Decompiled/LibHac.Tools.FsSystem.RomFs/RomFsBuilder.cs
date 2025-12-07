using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.Tools.Fs;
using LibHac.Util;

namespace LibHac.Tools.FsSystem.RomFs;

/// <summary>
/// Builds a RomFS from a collection of files.
/// </summary>
/// <remarks>A <see cref="T:LibHac.Tools.FsSystem.RomFs.RomFsBuilder" /> produces a view of a RomFS archive.
/// When doing so, it will create an <see cref="T:LibHac.Fs.IStorage" /> instance that will
/// provide the RomFS data when read. Random seek is supported.</remarks>
public class RomFsBuilder
{
	private const int FileAlignment = 16;

	private const int HeaderSize = 80;

	private const int HeaderWithPaddingSize = 512;

	[field: CompilerGenerated]
	private List<IStorage> Sources
	{
		[CompilerGenerated]
		get;
	} = new List<IStorage>();


	[field: CompilerGenerated]
	private HierarchicalRomFileTable<RomFileInfo> FileTable
	{
		[CompilerGenerated]
		get;
	} = new HierarchicalRomFileTable<RomFileInfo>();


	[field: CompilerGenerated]
	private long CurrentOffset
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	/// <summary>
	/// Creates a new, empty <see cref="T:LibHac.Tools.FsSystem.RomFs.RomFsBuilder" />
	/// </summary>
	public RomFsBuilder()
	{
	}

	/// <summary>
	/// Creates a new <see cref="T:LibHac.Tools.FsSystem.RomFs.RomFsBuilder" /> and populates it with all
	/// the files in the specified <see cref="T:LibHac.Fs.Fsa.IFileSystem" />.
	/// </summary>
	public RomFsBuilder(IFileSystem input)
	{
		global::System.Collections.Generic.IEnumerator<DirectoryEntryEx> enumerator = ((global::System.Collections.Generic.IEnumerable<DirectoryEntryEx>)Enumerable.OrderBy<DirectoryEntryEx, string>(Enumerable.Where<DirectoryEntryEx>(input.EnumerateEntries(), (Func<DirectoryEntryEx, bool>)((DirectoryEntryEx x) => x.Type == DirectoryEntryType.File)), (Func<DirectoryEntryEx, string>)((DirectoryEntryEx x) => x.FullPath), (IComparer<string>)(object)StringComparer.Ordinal)).GetEnumerator();
		try
		{
			while (((global::System.Collections.IEnumerator)enumerator).MoveNext())
			{
				DirectoryEntryEx current = enumerator.Current;
				using UniqueRef<IFile> uniqueRef = default(UniqueRef<IFile>);
				input.OpenFile(ref uniqueRef.Ref, current.FullPath.ToU8Span(), OpenMode.Read).ThrowIfFailure();
				AddFile(current.FullPath, uniqueRef.Release());
			}
		}
		finally
		{
			((global::System.IDisposable)enumerator)?.Dispose();
		}
	}

	/// <summary>
	/// Adds a file to the RomFS.
	/// </summary>
	/// <param name="path">The full path in the RomFS</param>
	/// <param name="file">An <see cref="T:LibHac.Fs.Fsa.IFile" /> of the file data to add.</param>
	public void AddFile(string path, IFile file)
	{
		RomFileInfo fileInfo = default(RomFileInfo);
		file.GetSize(out var size).ThrowIfFailure();
		fileInfo.Offset = CurrentOffset;
		fileInfo.Length = size;
		IStorage storage = file.AsStorage();
		Sources.Add(storage);
		long num = CurrentOffset + size;
		CurrentOffset = Alignment.AlignUp<long>(num, 16uL);
		NullStorage nullStorage = new NullStorage(CurrentOffset - num);
		Sources.Add((IStorage)nullStorage);
		FileTable.AddFile(path, ref fileInfo);
	}

	/// <summary>
	/// Returns a view of a RomFS containing all the currently added files.
	/// Additional files may be added and a new view produced without
	/// invalidating previously built RomFS views.
	/// </summary>
	/// <returns></returns>
	public IStorage Build()
	{
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Expected O, but got Unknown
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Expected O, but got Unknown
		FileTable.TrimExcess();
		byte[] array = new byte[512];
		BinaryWriter headerWriter = new BinaryWriter((Stream)new MemoryStream(array));
		List<IStorage> sources = new List<IStorage>();
		sources.Add((IStorage)new MemoryStorage(array));
		sources.AddRange((global::System.Collections.Generic.IEnumerable<IStorage>)Sources);
		long fileLength = Enumerable.Sum<IStorage>((global::System.Collections.Generic.IEnumerable<IStorage>)sources, (Func<IStorage, long>)delegate(IStorage x)
		{
			x.GetSize(out var size).ThrowIfFailure();
			return size;
		});
		headerWriter.Write(80L);
		AddTable(FileTable.GetDirectoryBuckets());
		AddTable(FileTable.GetDirectoryEntries());
		AddTable(FileTable.GetFileBuckets());
		AddTable(FileTable.GetFileEntries());
		headerWriter.Write(512L);
		return new ConcatenationStorage((global::System.Collections.Generic.IList<IStorage>)sources, leaveOpen: true);
		[CompilerGenerated]
		void AddTable(byte[] table)
		{
			sources.Add((IStorage)new MemoryStorage(table));
			headerWriter.Write(fileLength);
			headerWriter.Write((long)table.Length);
			fileLength += table.Length;
		}
	}
}
