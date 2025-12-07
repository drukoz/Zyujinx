using System.IO;
using System.Runtime.CompilerServices;
using LibHac.Ncm;
using LibHac.Tools.FsSystem.NcaUtils;

namespace LibHac.Tools.Ncm;

public class CnmtContentMetaEntry
{
	[field: CompilerGenerated]
	public ulong TitleId
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public TitleVersion Version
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

	public CnmtContentMetaEntry()
	{
	}

	public CnmtContentMetaEntry(BinaryReader reader)
	{
		TitleId = reader.ReadUInt64();
		Version = new TitleVersion(reader.ReadUInt32(), isSystemTitle: true);
		Type = (ContentType)reader.ReadByte();
		Stream baseStream = reader.BaseStream;
		baseStream.Position += 3;
	}
}
