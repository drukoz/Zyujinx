using System.IO;
using System.Runtime.CompilerServices;
using LibHac.Ncm;
using LibHac.Tools.FsSystem.NcaUtils;

namespace LibHac.Tools.Ncm;

public class CnmtPrevMetaEntry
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
	public ContentMetaType Type
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public byte[] Hash
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public short ContentCount
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public short CnmtPrevMetaEntryField32
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public int CnmtPrevMetaEntryField34
	{
		[CompilerGenerated]
		get;
	}

	public CnmtPrevMetaEntry(BinaryReader reader)
	{
		TitleId = reader.ReadUInt64();
		Version = new TitleVersion(reader.ReadUInt32());
		Type = (ContentMetaType)reader.ReadByte();
		Stream baseStream = reader.BaseStream;
		baseStream.Position += 3;
		Hash = reader.ReadBytes(32);
		ContentCount = reader.ReadInt16();
		CnmtPrevMetaEntryField32 = reader.ReadInt16();
		CnmtPrevMetaEntryField34 = reader.ReadInt32();
	}
}
