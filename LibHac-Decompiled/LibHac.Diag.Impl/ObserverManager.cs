using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Os;

namespace LibHac.Diag.Impl;

internal class ObserverManager<TObserver, TItem> where TObserver : IObserverHolder
{
	public delegate void Function(ref TObserver observer, [In][RequiresLocation] ref TItem item);

	private LinkedList<TObserver> _observers;

	private ReaderWriterLock _rwLock;

	public ObserverManager(HorizonClient hos)
	{
		_observers = new LinkedList<TObserver>();
		_rwLock = new ReaderWriterLock(hos.Os);
	}

	public void RegisterObserver(TObserver observerHolder)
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

	public void UnregisterObserver(TObserver observerHolder)
	{
		ScopedLock<ReaderWriterLock> scopedLock = ScopedLock.Lock(ref _rwLock);
		try
		{
			LinkedListNode<TObserver> val = _observers.Find(observerHolder);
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
			for (LinkedListNode<TObserver> val = _observers.First; val != null; val = val.Next)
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

	public void InvokeAllObserver([In][RequiresLocation] ref TItem item, Function function)
	{
		ScopedLock<ReaderWriterLock> scopedLock = ScopedLock.Lock(ref _rwLock);
		try
		{
			for (LinkedListNode<TObserver> val = _observers.First; val != null; val = val.Next)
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
