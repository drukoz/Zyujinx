using System.IO;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Fs;

namespace LibHac.Tools.FsSystem.Save;

public class RemapHeader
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
	public int MapEntryCount
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public int MapSegmentCount
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public int SegmentBits
	{
		[CompilerGenerated]
		get;
	}

	public RemapHeader(IStorage storage)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Expected O, but got Unknown
		BinaryReader val = new BinaryReader(storage.AsStream());
		Magic = val.ReadAscii(4);
		Version = val.ReadUInt32();
		MapEntryCount = val.ReadInt32();
		MapSegmentCount = val.ReadInt32();
		SegmentBits = val.ReadInt32();
	}
}
