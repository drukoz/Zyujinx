using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace LibHac.Os.Impl;

internal struct TickManagerImpl : global::System.IDisposable
{
	private long _tickFrequency;

	private ITickGenerator _tickGenerator;

	private TimeSpan _maxTimeSpan;

	private long _maxTick;

	public TickManagerImpl(ITickGenerator tickGenerator)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
		{
			TimeBeginPeriod(1u);
		}
		_tickFrequency = Stopwatch.Frequency;
		_tickGenerator = tickGenerator;
		long nanoSeconds = TimeSpan.FromSeconds(1L).GetNanoSeconds();
		if (_tickFrequency <= nanoSeconds)
		{
			_maxTick = _tickFrequency * (9223372036854775807L / nanoSeconds);
			_maxTimeSpan = TimeSpan.FromNanoSeconds(9223372036854775807L);
		}
		else
		{
			_maxTick = 9223372036854775807L;
			_maxTimeSpan = TimeSpan.FromSeconds(9223372036854775807L / _tickFrequency);
		}
	}

	public void Dispose()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
		{
			TimeEndPeriod(1u);
		}
	}

	public Tick GetTick()
	{
		return _tickGenerator.GetCurrentTick();
	}

	public Tick GetSystemTickOrdered()
	{
		return _tickGenerator.GetCurrentTick();
	}

	public long GetTickFrequency()
	{
		return _tickFrequency;
	}

	public long GetMaxTick()
	{
		return _maxTick;
	}

	public long GetMaxTimeSpanNs()
	{
		return _maxTimeSpan.GetNanoSeconds();
	}

	[DllImport("winmm.dll", EntryPoint = "timeBeginPeriod")]
	private static extern uint TimeBeginPeriod(uint milliseconds);

	[DllImport("winmm.dll", EntryPoint = "timeEndPeriod")]
	private static extern uint TimeEndPeriod(uint milliseconds);
}
