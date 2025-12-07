using System;
using System.Threading;

namespace LibHac.Os.Impl;

internal static class TimeoutHelperImpl
{
	public static void Sleep(OsState os, TimeSpan time)
	{
		if (!(time == new TimeSpan((global::System.IntPtr)0)))
		{
			TickManager tickManager = os.GetTickManager();
			ulong int64Value = (ulong)tickManager.GetTick().GetInt64Value();
			ulong int64Value2 = (ulong)tickManager.ConvertToTick(time).GetInt64Value();
			ulong num = int64Value + int64Value2 + 1;
			Tick tick = new Tick((long)Math.Min(9223372036854775807uL, num));
			Tick tick2 = tickManager.GetTick();
			while (tick2 < tick)
			{
				Tick tick3 = tick - tick2;
				Thread.Sleep((int)ConvertToImplTime(os, tick3).GetMilliSeconds());
				tick2 = tickManager.GetTick();
			}
		}
	}

	public static TimeSpan ConvertToImplTime(OsState os, Tick tick)
	{
		return TimeSpan.FromMilliSeconds(Math.Min(2147483647L, os.GetTickManager().ConvertToTimespan(tick).GetMilliSeconds()));
	}
}
