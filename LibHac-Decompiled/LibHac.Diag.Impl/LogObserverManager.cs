using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Os;

namespace LibHac.Diag.Impl;

internal class LogObserverManager
{
	public delegate void Function(ref LogObserverHolder observer, [In][RequiresLocation] ref LogObserverContext item);

	private readonly LinkedList<LogObserverHolder> _observers;

	private ReaderWriterLock _rwLock;

	public LogObserverManager(HorizonClient hos)
	{
		_observers = new LinkedList<LogObserverHolder>();
		_rwLock = new ReaderWriterLock(hos.Os);
	}

	public void RegisterObserver(LogObserverHolder observerHolder)
	{
		ScopedLock<ReaderWriterLock> scopedLock = ScopedLock.Lock(ref _rwLock);
		try
		{
			_observers.AddFirst(observerHolder);
			observerHolder.IsRegistered = true;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public void UnregisterObserver(LogObserverHolder observerHolder)
	{
		ScopedLock<ReaderWriterLock> scopedLock = ScopedLock.Lock(ref _rwLock);
		try
		{
			LinkedListNode<LogObserverHolder> val = _observers.Find(observerHolder);
			if (val != null)
			{
				_observers.Remove(val);
			}
			observerHolder.IsRegistered = false;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public void UnregisterAllObservers()
	{
		ScopedLock<ReaderWriterLock> scopedLock = ScopedLock.Lock(ref _rwLock);
		try
		{
			for (LinkedListNode<LogObserverHolder> val = _observers.First; val != null; val = val.Next)
			{
				val.ValueRef.IsRegistered = false;
			}
			_observers.Clear();
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public void InvokeAllObserver([In][RequiresLocation] ref LogObserverContext item, Function function)
	{
		ScopedLock<ReaderWriterLock> scopedLock = ScopedLock.Lock(ref _rwLock);
		try
		{
			for (LinkedListNode<LogObserverHolder> val = _observers.First; val != null; val = val.Next)
			{
				function(ref val.ValueRef, ref item);
			}
		}
		finally
		{
			scopedLock.Dispose();
		}
	}
}
