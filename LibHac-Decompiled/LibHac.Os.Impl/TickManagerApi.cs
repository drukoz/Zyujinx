namespace LibHac.Os.Impl;

internal static class TickManagerApi
{
	public static TickManager GetTickManager(this OsState os)
	{
		return os.GetOsResourceManager().TickManager;
	}

	public static Tick GetCurrentTick(this OsState os)
	{
		return os.GetTickManager().GetTick();
	}

	public static Tick GetCurrentTickOrdered(this OsState os)
	{
		return os.GetTickManager().GetSystemTickOrdered();
	}
}
