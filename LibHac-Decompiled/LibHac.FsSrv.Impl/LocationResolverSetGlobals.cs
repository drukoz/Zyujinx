using LibHac.Os;

namespace LibHac.FsSrv.Impl;

internal struct LocationResolverSetGlobals
{
	public SdkMutexType Mutex;

	public bool IsLrInitialized;

	public void Initialize()
	{
		Mutex.Initialize();
	}
}
