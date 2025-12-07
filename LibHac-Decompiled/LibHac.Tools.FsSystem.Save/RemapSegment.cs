using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace LibHac.Tools.FsSystem.Save;

public class RemapSegment
{
	[field: CompilerGenerated]
	public List<MapEntry> Entries
	{
		[CompilerGenerated]
		get;
	} = new List<MapEntry>();


	[field: CompilerGenerated]
	public long Offset
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		internal set;
	}

	[field: CompilerGenerated]
	public long Length
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		internal set;
	}
}
