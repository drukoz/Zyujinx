using System;

namespace LibHac.Os;

public class Event : global::System.IDisposable
{
	private EventType _event;

	private readonly OsState _os;

	public Event(OsState os, EventClearMode clearMode)
	{
		_os = os;
		_os.InitializeEvent(ref _event, signaled: false, clearMode);
	}

	public void Dispose()
	{
		_os.FinalizeEvent(ref _event);
	}

	public void Wait()
	{
		_os.WaitEvent(ref _event);
	}

	public bool TryWait()
	{
		return _os.TryWaitEvent(ref _event);
	}

	public bool TimedWait(TimeSpan timeout)
	{
		return _os.TimedWaitEvent(ref _event, timeout);
	}

	public void Signal()
	{
		_os.SignalEvent(ref _event);
	}

	public void Clear()
	{
		_os.ClearEvent(ref _event);
	}

	public ref EventType GetBase()
	{
		return ref _event;
	}
}
