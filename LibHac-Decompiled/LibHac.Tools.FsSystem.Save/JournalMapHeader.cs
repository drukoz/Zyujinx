using System.IO;
using System.Runtime.CompilerServices;
using LibHac.Fs;

namespace LibHac.Tools.FsSystem.Save;

public class JournalMapHeader
{
	[field: CompilerGenerated]
	public int Version
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public int MainDataBlockCount
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public int JournalBlockCount
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public int FieldC
	{
		[CompilerGenerated]
		get;
	}

	public JournalMapHeader(IStorage storage)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Expected O, but got Unknown
		BinaryReader val = new BinaryReader(storage.AsStream());
		Version = val.ReadInt32();
		MainDataBlockCount = val.ReadInt32();
		JournalBlockCount = val.ReadInt32();
		FieldC = val.ReadInt32();
	}
}
