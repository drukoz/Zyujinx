using System;

namespace LibHac.Os.Impl;

public class TickManager : global::System.IDisposable
{
	private static readonly long MaxTickFrequency = 9223372036854775807L / TimeSpan.FromSeconds(1L).GetNanoSeconds() - 1;

	private TickManagerImpl _impl;

	public TickManager(ITickGenerator tickGenerator)
	{
		_impl = new TickManagerImpl(tickGenerator);
	}

	virtual ~TickManager()
	{
		Dispose();
	}

	public void Dispose()
	{
		_impl.Dispose();
		GC.SuppressFinalize((object)this);
	}

	public Tick GetTick()
	{
		return _impl.GetTick();
	}

	public Tick GetSystemTickOrdered()
	{
		return _impl.GetSystemTickOrdered();
	}

	public long GetTickFrequency()
	{
		return _impl.GetTickFrequency();
	}

	public long GetMaxTick()
	{
		return _impl.GetMaxTick();
	}

	public long GetMaxTimeSpanNs()
	{
		return _impl.GetMaxTimeSpanNs();
	}

	public TimeSpan ConvertToTimespan(Tick tick)
	{
		long int64Value = tick.GetInt64Value();
		long tickFrequency = GetTickFrequency();
		if (int64Value > GetMaxTick())
		{
			return TimeSpan.FromNanoSeconds(9223372036854775807L);
		}
		if (int64Value < -GetMaxTick())
		{
			return TimeSpan.FromNanoSeconds(-9223372036854775808L);
		}
		long nanoSeconds = TimeSpan.FromSeconds(1L).GetNanoSeconds();
		long seconds = int64Value / tickFrequency;
		long num = int64Value % tickFrequency;
		return TimeSpan.FromSeconds(seconds) + TimeSpan.FromNanoSeconds(num * nanoSeconds / tickFrequency);
	}

	public Tick ConvertToTick(TimeSpan ts)
	{
		long nanoSeconds = ts.GetNanoSeconds();
		if (nanoSeconds > GetMaxTimeSpanNs())
		{
			return new Tick(9223372036854775807L);
		}
		if (nanoSeconds < -GetMaxTimeSpanNs())
		{
			return new Tick(-9223372036854775808L);
		}
		long tickFrequency = GetTickFrequency();
		long nanoSeconds2 = TimeSpan.FromSeconds(1L).GetNanoSeconds();
		bool flag = nanoSeconds < 0;
		long num = nanoSeconds / nanoSeconds2;
		long num2 = nanoSeconds % nanoSeconds2;
		if (flag)
		{
			num = -num;
			num2 = -num2;
		}
		long num3 = num * tickFrequency + (num2 * tickFrequency + nanoSeconds2 - 1) / nanoSeconds2;
		if (flag)
		{
			num3 = -num3;
		}
		return new Tick(num3);
	}
}
