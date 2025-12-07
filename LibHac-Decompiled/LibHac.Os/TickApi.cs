using LibHac.Os.Impl;

namespace LibHac.Os;

public static class TickApi
{
	public static Tick GetSystemTick(this OsState os)
	{
		return os.GetTickManager().GetTick();
	}

	public static Tick GetSystemTickOrdered(this OsState os)
	{
		return os.GetTickManager().GetSystemTickOrdered();
	}

	public static long GetSystemTickFrequency(this OsState os)
	{
		return os.GetTickManager().GetTickFrequency();
	}

	public static TimeSpan ConvertToTimeSpan(this OsState os, Tick tick)
	{
		return os.GetTickManager().ConvertToTimespan(tick);
	}

	public static Tick ConvertToTick(this OsState os, TimeSpan ts)
	{
		return os.GetTickManager().ConvertToTick(ts);
	}
}
