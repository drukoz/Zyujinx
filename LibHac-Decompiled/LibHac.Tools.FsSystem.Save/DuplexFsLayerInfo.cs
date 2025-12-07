using System.Runtime.CompilerServices;
using LibHac.Fs;

namespace LibHac.Tools.FsSystem.Save;

public class DuplexFsLayerInfo
{
	[field: CompilerGenerated]
	public IStorage DataA
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public IStorage DataB
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public DuplexInfo Info
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}
}
