using System.Runtime.CompilerServices;

namespace LibHac.Tools.FsSystem;

internal class DeltaSegment
{
	[field: CompilerGenerated]
	public long SourceOffset
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public int Size
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public bool IsInOriginal
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}
}
