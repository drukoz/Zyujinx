using System.Runtime.CompilerServices;

namespace LibHac.Tools.FsSystem.Save;

public class JournalMapEntry
{
	[field: CompilerGenerated]
	public int PhysicalIndex
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public int VirtualIndex
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}
}
