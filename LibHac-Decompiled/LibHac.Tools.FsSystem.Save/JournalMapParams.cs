using System.Runtime.CompilerServices;
using LibHac.Fs;

namespace LibHac.Tools.FsSystem.Save;

public class JournalMapParams
{
	[field: CompilerGenerated]
	public IStorage MapStorage
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public IStorage PhysicalBlockBitmap
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public IStorage VirtualBlockBitmap
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public IStorage FreeBlockBitmap
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}
}
