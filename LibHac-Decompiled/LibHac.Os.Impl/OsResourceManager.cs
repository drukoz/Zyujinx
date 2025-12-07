using System;
using System.Runtime.CompilerServices;

namespace LibHac.Os.Impl;

internal class OsResourceManager : global::System.IDisposable
{
	[field: CompilerGenerated]
	public TickManager TickManager
	{
		[CompilerGenerated]
		get;
	}

	public OsResourceManager(ITickGenerator tickGenerator)
	{
		TickManager = new TickManager(tickGenerator);
	}

	public void Dispose()
	{
		TickManager.Dispose();
	}
}
