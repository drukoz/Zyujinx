using System.Runtime.CompilerServices;

namespace LibHac.Tools.FsSystem.NcaUtils;

public class TitleVersion
{
	[field: CompilerGenerated]
	public uint Version
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public int Major
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public int Minor
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public int Patch
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public int Revision
	{
		[CompilerGenerated]
		get;
	}

	public TitleVersion(uint version, bool isSystemTitle = false)
	{
		Version = version;
		if (isSystemTitle)
		{
			Revision = (int)(version & 0xFFFF);
			Patch = (int)((version >> 16) & 0xF);
			Minor = (int)((version >> 20) & 0x3F);
			Major = (int)((version >> 26) & 0x3F);
		}
		else
		{
			Revision = (byte)version;
			Patch = (byte)(version >> 8);
			Minor = (byte)(version >> 16);
			Major = (byte)(version >> 24);
		}
	}

	public virtual string ToString()
	{
		return $"{Major}.{Minor}.{Patch}.{Revision}";
	}
}
