using System;
using System.Runtime.CompilerServices;
using LibHac.Os.Impl;

namespace LibHac.Os;

public class OsState : global::System.IDisposable
{
	internal const int InitialProcessCountMin = 1;

	internal const int InitialProcessCountMax = 80;

	public OsStateImpl Impl => new OsStateImpl(this);

	[field: CompilerGenerated]
	internal HorizonClient Hos
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	internal OsResourceManager ResourceManager
	{
		[CompilerGenerated]
		get;
	}

	internal OsState(HorizonClient horizonClient, ITickGenerator tickGenerator)
	{
		Hos = horizonClient;
		ResourceManager = new OsResourceManager(tickGenerator);
	}

	public ProcessId GetCurrentProcessId()
	{
		return Hos.ProcessId;
	}

	public void Dispose()
	{
		ResourceManager.Dispose();
	}
}
