namespace LibHac.Fs;

public readonly struct CacheStorageListHandle
{
	internal readonly object Cache;

	internal CacheStorageListHandle(object cache)
	{
		Cache = cache;
	}
}
