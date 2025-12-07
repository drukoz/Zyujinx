using System;
using LibHac.Common;
using LibHac.Os;

namespace LibHac.Lr;

[NonCopyable]
internal struct LrServiceGlobals : global::System.IDisposable
{
	public SharedRef<ILocationResolverManager> LocationResolver;

	public SdkMutexType InitializationMutex;

	public void Initialize()
	{
		InitializationMutex.Initialize();
	}

	public void Dispose()
	{
		LocationResolver.Destroy();
	}
}
