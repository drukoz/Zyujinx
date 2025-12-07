using System.IO;
using System.Runtime.CompilerServices;

namespace LibHac.Tools.FsSystem.Save;

public class MapEntry
{
	[field: CompilerGenerated]
	public long VirtualOffset
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public long PhysicalOffset
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public long Size
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public int Alignment
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public int Field1C
	{
		[CompilerGenerated]
		get;
	}

	public long VirtualOffsetEnd => VirtualOffset + Size;

	public long PhysicalOffsetEnd => PhysicalOffset + Size;

	[field: CompilerGenerated]
	internal RemapSegment Segment
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	internal MapEntry Next
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	public MapEntry(BinaryReader reader)
	{
		VirtualOffset = reader.ReadInt64();
		PhysicalOffset = reader.ReadInt64();
		Size = reader.ReadInt64();
		Alignment = reader.ReadInt32();
		Field1C = reader.ReadInt32();
	}
}
