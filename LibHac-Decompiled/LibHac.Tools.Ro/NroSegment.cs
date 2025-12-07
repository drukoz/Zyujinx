using System.IO;
using System.Runtime.CompilerServices;

namespace LibHac.Tools.Ro;

public class NroSegment
{
	[field: CompilerGenerated]
	public NroSegmentType Type
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public uint FileOffset
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public uint Size
	{
		[CompilerGenerated]
		get;
	}

	public NroSegment(BinaryReader reader, NroSegmentType type)
	{
		Type = type;
		FileOffset = reader.ReadUInt32();
		Size = reader.ReadUInt32();
	}
}
