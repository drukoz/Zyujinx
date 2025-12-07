using System.IO;
using System.Runtime.CompilerServices;

namespace LibHac.Tools.Ro;

public class NroAssetSection
{
	[field: CompilerGenerated]
	public NroAssetType Type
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

	public NroAssetSection(BinaryReader reader, NroAssetType type)
	{
		Type = type;
		FileOffset = (uint)reader.ReadUInt64();
		Size = (uint)reader.ReadUInt64();
	}
}
