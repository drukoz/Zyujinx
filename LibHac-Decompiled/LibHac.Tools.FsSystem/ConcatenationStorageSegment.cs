using System.Runtime.CompilerServices;
using LibHac.Fs;

namespace LibHac.Tools.FsSystem;

public class ConcatenationStorageSegment
{
	[field: CompilerGenerated]
	public IStorage Storage
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public long Offset
	{
		[CompilerGenerated]
		get;
	}

	public ConcatenationStorageSegment(IStorage storage, long offset)
	{
		Storage = storage;
		Offset = offset;
	}
}
