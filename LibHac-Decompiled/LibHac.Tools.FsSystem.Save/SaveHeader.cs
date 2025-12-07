using System.IO;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Fs;

namespace LibHac.Tools.FsSystem.Save;

public class SaveHeader
{
	[field: CompilerGenerated]
	public string Magic
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public uint Version
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public long BlockCount
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public long BlockSize
	{
		[CompilerGenerated]
		get;
	}

	public SaveHeader(IStorage storage)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Expected O, but got Unknown
		BinaryReader val = new BinaryReader(storage.AsStream());
		Magic = val.ReadAscii(4);
		Version = val.ReadUInt32();
		BlockCount = val.ReadInt64();
		BlockSize = val.ReadInt64();
	}
}
