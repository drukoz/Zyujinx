using System;

namespace LibHac.Os;

public class TimerEvent : global::System.IDisposable
{
	private TimerEventType _event;

	private readonly OsState _os;

	public TimerEvent(OsState os, EventClearMode clearMode)
	{
		_os = os;
		_os.InitializeTimerEvent(ref _event, clearMode);
	}

	public void Dispose()
	{
		_os.FinalizeTimerEvent(ref _event);
	}

	public void StartOneShot(TimeSpan firstTime)
	{
		_os.StartOneShotTimerEvent(ref _event, firstTime);
	}

	public void StartPeriodic(TimeSpan firstTime, TimeSpan interval)
	{
		_os.StartPeriodicTimerEvent(ref _event, firstTime, interval);
	}

	public void Stop()
	{
		_os.StopTimerEvent(ref _event);
	}

	public void Wait()
	{
		_os.WaitTimerEvent(ref _event);
	}

	public bool TryWait()
	{
		return _os.TryWaitTimerEvent(ref _event);
	}

	public void Signal()
	{
		_os.SignalTimerEvent(ref _event);
	}

	public void Clear()
	{
		_os.ClearTimerEvent(ref _event);
	}

	public ref TimerEventType GetBase()
	{
		return ref _event;
	}
}
