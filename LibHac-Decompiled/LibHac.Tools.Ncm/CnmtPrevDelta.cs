using System.IO;
using System.Runtime.CompilerServices;
using LibHac.Tools.FsSystem.NcaUtils;

namespace LibHac.Tools.Ncm;

public class CnmtPrevDelta
{
	[field: CompilerGenerated]
	public ulong TitleIdOld
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public ulong TitleIdNew
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public TitleVersion VersionOld
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public TitleVersion VersionNew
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
	public long CnmtPrevDeltaField20
	{
		[CompilerGenerated]
		get;
	}

	public CnmtPrevDelta(BinaryReader reader)
	{
		TitleIdOld = reader.ReadUInt64();
		TitleIdNew = reader.ReadUInt64();
		VersionOld = new TitleVersion(reader.ReadUInt32());
		VersionNew = new TitleVersion(reader.ReadUInt32());
		Size = reader.ReadInt64();
		CnmtPrevDeltaField20 = reader.ReadInt64();
	}
}
