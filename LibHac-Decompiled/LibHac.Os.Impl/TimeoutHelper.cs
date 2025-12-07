using System;

namespace LibHac.Os.Impl;

internal readonly struct TimeoutHelper
{
	private readonly Tick _endTick;

	private readonly OsState _os;

	public TimeoutHelper(OsState os, TimeSpan timeout)
	{
		_os = os;
		if (timeout == new TimeSpan((global::System.IntPtr)0))
		{
			_endTick = new Tick(0L);
			return;
		}
		TickManager tickManager = os.GetTickManager();
		ulong int64Value = (ulong)tickManager.GetTick().GetInt64Value();
		ulong int64Value2 = (ulong)tickManager.ConvertToTick(timeout).GetInt64Value();
		ulong num = int64Value + int64Value2 + 1;
		_endTick = new Tick((long)Math.Min(9223372036854775807uL, num));
	}

	public bool TimedOut()
	{
		if (_endTick.GetInt64Value() == 0L)
		{
			return true;
		}
		return _os.GetTickManager().GetTick() >= _endTick;
	}

	public TimeSpan GetTimeLeftOnTarget()
	{
		if (_endTick.GetInt64Value() == 0L)
		{
			return new TimeSpan((global::System.IntPtr)0);
		}
		Tick tick = _os.GetTickManager().GetTick();
		if (tick >= _endTick)
		{
			return new TimeSpan((global::System.IntPtr)0);
		}
		return TimeoutHelperImpl.ConvertToImplTime(_os, _endTick - tick);
	}

	public static void Sleep(OsState os, TimeSpan timeout)
	{
		TimeoutHelperImpl.Sleep(os, timeout);
	}
}
