using System.IO;
using System.Runtime.CompilerServices;
using LibHac.Ncm;

namespace LibHac.Tools.Ncm;

public class CnmtContentEntry
{
	[field: CompilerGenerated]
	public byte[] Hash
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public byte[] NcaId
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public long Size
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public ContentType Type
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	public CnmtContentEntry()
	{
	}

	public CnmtContentEntry(BinaryReader reader)
	{
		Hash = reader.ReadBytes(32);
		NcaId = reader.ReadBytes(16);
		Size = reader.ReadUInt32();
		Size |= (long)((ulong)reader.ReadUInt16() << 32);
		Type = (ContentType)reader.ReadByte();
		Stream baseStream = reader.BaseStream;
		baseStream.Position += 1;
	}
}
