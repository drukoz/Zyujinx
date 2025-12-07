using System.IO;
using System.Runtime.CompilerServices;

namespace LibHac.Tools.Ro;

public class NroStart
{
	[field: CompilerGenerated]
	public int Mod0Offset
	{
		[CompilerGenerated]
		get;
	}

	public NroStart(BinaryReader reader)
	{
		Stream baseStream = reader.BaseStream;
		baseStream.Position += 4;
		Mod0Offset = reader.ReadInt32();
		Stream baseStream2 = reader.BaseStream;
		baseStream2.Position += 8;
	}
}
