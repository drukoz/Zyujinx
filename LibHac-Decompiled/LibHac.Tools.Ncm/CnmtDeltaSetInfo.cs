using System.IO;
using System.Runtime.CompilerServices;
using LibHac.Tools.FsSystem.NcaUtils;

namespace LibHac.Tools.Ncm;

public class CnmtDeltaSetInfo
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
	public long FragmentSetCount
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public long DeltaContentCount
	{
		[CompilerGenerated]
		get;
	}

	public CnmtDeltaSetInfo(BinaryReader reader)
	{
		TitleIdOld = reader.ReadUInt64();
		TitleIdNew = reader.ReadUInt64();
		VersionOld = new TitleVersion(reader.ReadUInt32());
		VersionNew = new TitleVersion(reader.ReadUInt32());
		FragmentSetCount = reader.ReadInt64();
		DeltaContentCount = reader.ReadInt64();
	}
}
