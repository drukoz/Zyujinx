using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using LibHac.Common;
using LibHac.Crypto;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.FsSystem.Impl;
using LibHac.Tools.Fs;
using LibHac.Util;

namespace LibHac.Tools.FsSystem;

public class PartitionFileSystemBuilder
{
	private class Entry
	{
		public string Name;

		public IFile File;

		public long Length;

		public long Offset;

		public int NameLength;

		public int HashLength;

		public long HashOffset;

		public byte[] Hash;
	}

	private const int HeaderSize = 16;

	private const int DefaultHashTargetSize = 512;

	[field: CompilerGenerated]
	private List<Entry> Entries
	{
		[CompilerGenerated]
		get;
	} = new List<Entry>();


	[field: CompilerGenerated]
	private long CurrentOffset
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	public PartitionFileSystemBuilder()
	{
	}

	/// <summary>
	/// Creates a new <see cref="T:LibHac.Tools.FsSystem.PartitionFileSystemBuilder" /> and populates it with all
	/// the files in the root directory.
	/// </summary>
	public PartitionFileSystemBuilder(IFileSystem input)
	{
		using UniqueRef<IFile> uniqueRef = default(UniqueRef<IFile>);
		global::System.Collections.Generic.IEnumerator<DirectoryEntryEx> enumerator = ((global::System.Collections.Generic.IEnumerable<DirectoryEntryEx>)Enumerable.OrderBy<DirectoryEntryEx, string>(Enumerable.Where<DirectoryEntryEx>(input.EnumerateEntries(), (Func<DirectoryEntryEx, bool>)((DirectoryEntryEx x) => x.Type == DirectoryEntryType.File)), (Func<DirectoryEntryEx, string>)((DirectoryEntryEx x) => x.FullPath), (IComparer<string>)(object)StringComparer.Ordinal)).GetEnumerator();
		try
		{
			while (((global::System.Collections.IEnumerator)enumerator).MoveNext())
			{
				DirectoryEntryEx current = enumerator.Current;
				input.OpenFile(ref uniqueRef.Ref, current.FullPath.ToU8Span(), OpenMode.Read).ThrowIfFailure();
				AddFile(current.FullPath.TrimStart('/'), uniqueRef.Release());
			}
		}
		finally
		{
			((global::System.IDisposable)enumerator)?.Dispose();
		}
	}

	public void AddFile(string filename, IFile file)
	{
		file.GetSize(out var size).ThrowIfFailure();
		Entry entry = new Entry
		{
			Name = filename,
			File = file,
			Length = size,
			Offset = CurrentOffset,
			NameLength = Encoding.UTF8.GetByteCount(filename),
			HashOffset = 0L,
			HashLength = (int)Math.Min(512L, size)
		};
		CurrentOffset += entry.Length;
		Entries.Add(entry);
	}

	public IStorage Build(PartitionFileSystemType type)
	{
		byte[] buffer = BuildMetaData(type);
		List<IStorage> obj = new List<IStorage>();
		obj.Add((IStorage)new MemoryStorage(buffer));
		obj.AddRange((global::System.Collections.Generic.IEnumerable<IStorage>)Enumerable.Select<Entry, FileStorage>((global::System.Collections.Generic.IEnumerable<Entry>)Entries, (Func<Entry, FileStorage>)((Entry x) => new FileStorage(x.File))));
		return new ConcatenationStorage((global::System.Collections.Generic.IList<IStorage>)obj, leaveOpen: true);
	}

	private byte[] BuildMetaData(PartitionFileSystemType type)
	{
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Expected O, but got Unknown
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Expected O, but got Unknown
		//IL_0076: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		//IL_010a: Unknown result type (might be due to invalid IL or missing references)
		//IL_010f: Unknown result type (might be due to invalid IL or missing references)
		if (type == PartitionFileSystemType.Hashed)
		{
			CalculateHashes();
		}
		int num = Entries.Count * GetEntrySize(type);
		int num2 = CalcStringTableSize(16 + num, type);
		byte[] array = new byte[16 + num + num2];
		BinaryWriter val = new BinaryWriter((Stream)new MemoryStream(array));
		val.WriteUtf8(GetMagicValue(type));
		val.Write(Entries.Count);
		val.Write(num2);
		val.Write(0);
		int num3 = 0;
		Enumerator<Entry> enumerator = Entries.GetEnumerator();
		try
		{
			while (enumerator.MoveNext())
			{
				Entry current = enumerator.Current;
				val.Write(current.Offset);
				val.Write(current.Length);
				val.Write(num3);
				if (type == PartitionFileSystemType.Standard)
				{
					val.Write(0);
				}
				else
				{
					val.Write(current.HashLength);
					val.Write(current.HashOffset);
					val.Write(current.Hash);
				}
				num3 += current.NameLength + 1;
			}
		}
		finally
		{
			((global::System.IDisposable)enumerator).Dispose();
		}
		enumerator = Entries.GetEnumerator();
		try
		{
			while (enumerator.MoveNext())
			{
				Entry current2 = enumerator.Current;
				val.WriteUtf8Z(current2.Name);
			}
			return array;
		}
		finally
		{
			((global::System.IDisposable)enumerator).Dispose();
		}
	}

	private int CalcStringTableSize(int startOffset, PartitionFileSystemType type)
	{
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		int num = 0;
		Enumerator<Entry> enumerator = Entries.GetEnumerator();
		try
		{
			while (enumerator.MoveNext())
			{
				Entry current = enumerator.Current;
				num += current.NameLength + 1;
			}
		}
		finally
		{
			((global::System.IDisposable)enumerator).Dispose();
		}
		return Alignment.AlignUp<int>(startOffset + num, (ulong)GetMetaDataAlignment(type)) - startOffset;
	}

	private string GetMagicValue(PartitionFileSystemType type)
	{
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		return type switch
		{
			PartitionFileSystemType.Standard => "PFS0", 
			PartitionFileSystemType.Hashed => "HFS0", 
			_ => throw new ArgumentOutOfRangeException("type", (object)type, (string)null), 
		};
	}

	private uint GetMetaDataAlignment(PartitionFileSystemType type)
	{
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		return type switch
		{
			PartitionFileSystemType.Standard => 32u, 
			PartitionFileSystemType.Hashed => 512u, 
			_ => throw new ArgumentOutOfRangeException("type", (object)type, (string)null), 
		};
	}

	private void CalculateHashes()
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0070: Unknown result type (might be due to invalid IL or missing references)
		IHash hash = Sha256.CreateSha256Generator();
		Enumerator<Entry> enumerator = Entries.GetEnumerator();
		try
		{
			while (enumerator.MoveNext())
			{
				Entry current = enumerator.Current;
				if (current.HashLength == 0)
				{
					current.HashLength = (int)Math.Min(512L, current.Length);
				}
				byte[] array = new byte[current.HashLength];
				current.File.Read(out var bytesRead, current.HashOffset, global::System.Span<byte>.op_Implicit(array));
				if (bytesRead != current.HashLength)
				{
					throw new ArgumentOutOfRangeException();
				}
				current.Hash = new byte[32];
				hash.Initialize();
				hash.Update(global::System.ReadOnlySpan<byte>.op_Implicit(array));
				hash.GetHash(global::System.Span<byte>.op_Implicit(current.Hash));
			}
		}
		finally
		{
			((global::System.IDisposable)enumerator).Dispose();
		}
	}

	public static int GetEntrySize(PartitionFileSystemType type)
	{
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		return type switch
		{
			PartitionFileSystemType.Standard => global::System.Runtime.CompilerServices.Unsafe.SizeOf<PartitionFileSystemFormat.PartitionEntry>(), 
			PartitionFileSystemType.Hashed => global::System.Runtime.CompilerServices.Unsafe.SizeOf<Sha256PartitionFileSystemFormat.PartitionEntry>(), 
			_ => throw new ArgumentOutOfRangeException("type", (object)type, (string)null), 
		};
	}
}
