using System.IO;
using System.Runtime.CompilerServices;
using LibHac.Common;

namespace LibHac.Tools.FsSystem.Save;

public class DuplexHeader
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
	public DuplexInfo[] Layers
	{
		[CompilerGenerated]
		get;
	} = new DuplexInfo[3];


	public DuplexHeader(BinaryReader reader)
	{
		Magic = reader.ReadAscii(4);
		Version = reader.ReadUInt32();
		for (int i = 0; i < Layers.Length; i++)
		{
			Layers[i] = new DuplexInfo(reader);
		}
	}
}
