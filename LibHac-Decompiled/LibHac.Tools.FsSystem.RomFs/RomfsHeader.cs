using System;
using System.Runtime.CompilerServices;
using LibHac.Fs.Fsa;

namespace LibHac.Tools.FsSystem.RomFs;

public class RomfsHeader
{
	[field: CompilerGenerated]
	public long HeaderSize
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public long DirHashTableOffset
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public long DirHashTableSize
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public long DirMetaTableOffset
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public long DirMetaTableSize
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public long FileHashTableOffset
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public long FileHashTableSize
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public long FileMetaTableOffset
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public long FileMetaTableSize
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public long DataOffset
	{
		[CompilerGenerated]
		get;
	}

	public RomfsHeader(IFile file)
	{
		FileReader reader = new FileReader(file);
		HeaderSize = reader.ReadInt32();
		Func<long> val;
		if (HeaderSize == 40)
		{
			val = () => reader.ReadInt32();
		}
		else
		{
			val = reader.ReadInt64;
			reader.Position += 4L;
		}
		DirHashTableOffset = val.Invoke();
		DirHashTableSize = val.Invoke();
		DirMetaTableOffset = val.Invoke();
		DirMetaTableSize = val.Invoke();
		FileHashTableOffset = val.Invoke();
		FileHashTableSize = val.Invoke();
		FileMetaTableOffset = val.Invoke();
		FileMetaTableSize = val.Invoke();
		DataOffset = val.Invoke();
	}
}
