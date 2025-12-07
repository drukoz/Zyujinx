using System.IO;
using System.Runtime.CompilerServices;
using LibHac.Common;

namespace LibHac.Tools.Ro;

public class NroHeader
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
	public uint Size
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public uint BssSize
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public byte[] BuildId
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public NroSegment[] NroSegments
	{
		[CompilerGenerated]
		get;
	} = new NroSegment[3];


	public NroHeader(BinaryReader reader)
	{
		Magic = reader.ReadAscii(4);
		Version = reader.ReadUInt32();
		Size = reader.ReadUInt32();
		Stream baseStream = reader.BaseStream;
		baseStream.Position += 4;
		for (int i = 0; i < 3; i++)
		{
			NroSegments[i] = new NroSegment(reader, (NroSegmentType)i);
		}
		BssSize = reader.ReadUInt32();
		Stream baseStream2 = reader.BaseStream;
		baseStream2.Position += 4;
		BuildId = reader.ReadBytes(32);
		Stream baseStream3 = reader.BaseStream;
		baseStream3.Position += 32;
	}
}
