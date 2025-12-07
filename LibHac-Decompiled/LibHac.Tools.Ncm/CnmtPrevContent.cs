using System.IO;
using System.Runtime.CompilerServices;
using LibHac.Ncm;

namespace LibHac.Tools.Ncm;

public class CnmtPrevContent
{
	[field: CompilerGenerated]
	public byte[] NcaId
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
	public ContentType Type
	{
		[CompilerGenerated]
		get;
	}

	public CnmtPrevContent(BinaryReader reader)
	{
		NcaId = reader.ReadBytes(16);
		Size = reader.ReadUInt32();
		Size |= (long)((ulong)reader.ReadUInt16() << 32);
		Type = (ContentType)reader.ReadByte();
		Stream baseStream = reader.BaseStream;
		baseStream.Position += 1;
	}
}
