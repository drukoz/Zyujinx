using LibHac.Lr;
using LibHac.Os;

namespace LibHac.FsSrv.Impl;

public static class LocationResolverSetGlobalMethods
{
	public static void InitializeLocationResolverSet(this FileSystemServer fsServer)
	{
		ref LocationResolverSetGlobals locationResolverSet = ref fsServer.Globals.LocationResolverSet;
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref locationResolverSet.Mutex);
		try
		{
			if (!locationResolverSet.IsLrInitialized)
			{
				fsServer.Hos.Lr.Initialize();
				locationResolverSet.IsLrInitialized = true;
			}
		}
		finally
		{
			scopedLock.Dispose();
		}
	}
}
