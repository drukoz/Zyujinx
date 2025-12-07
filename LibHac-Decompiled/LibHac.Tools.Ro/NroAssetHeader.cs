using System.IO;
using System.Runtime.CompilerServices;
using LibHac.Common;

namespace LibHac.Tools.Ro;

public class NroAssetHeader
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
	public NroAssetSection[] NroAssetSections
	{
		[CompilerGenerated]
		get;
	} = new NroAssetSection[3];


	public NroAssetHeader(BinaryReader reader)
	{
		Magic = reader.ReadAscii(4);
		Version = reader.ReadUInt32();
		for (int i = 0; i < 3; i++)
		{
			NroAssetSections[i] = new NroAssetSection(reader, (NroAssetType)i);
		}
	}
}
