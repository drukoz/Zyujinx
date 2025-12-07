namespace LibHac.Os.Impl;

internal static class OsResourceManagerApi
{
	public static OsResourceManager GetOsResourceManager(this OsState os)
	{
		return os.ResourceManager;
	}
}
