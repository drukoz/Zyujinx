using System;
using LibHac.Os.Impl;

namespace LibHac.Os;

public struct SemaphoreType : global::System.IDisposable
{
	public enum State : byte
	{
		NotInitialized,
		Initialized
	}

	internal MultiWaitObjectList WaitList;

	internal State CurrentState;

	internal int Count;

	internal int MaxCount;

	internal InternalCriticalSection CsSemaphore;

	internal InternalConditionVariable CvNotZero;

	private readonly OsState _os;

	public SemaphoreType(OsState os, int initialCount, int maxCount)
	{
		CsSemaphore = new InternalCriticalSection();
		CvNotZero = new InternalConditionVariable();
		WaitList = new MultiWaitObjectList();
		Count = initialCount;
		MaxCount = maxCount;
		CurrentState = State.Initialized;
		_os = os;
	}

	public void Dispose()
	{
		CurrentState = State.NotInitialized;
		CsSemaphore.Dispose();
		CvNotZero.Dispose();
	}

	public void Acquire()
	{
		ScopedLock<InternalCriticalSection> scopedLock = ScopedLock.Lock(ref CsSemaphore);
		try
		{
			while (Count == 0)
			{
				CvNotZero.Wait(ref CsSemaphore);
			}
			Count--;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public bool TryAcquire()
	{
		ScopedLock<InternalCriticalSection> scopedLock = ScopedLock.Lock(ref CsSemaphore);
		try
		{
			if (Count == 0)
			{
				return false;
			}
			Count--;
			return true;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public bool TimedAcquire(TimeSpan timeout)
	{
		TimeoutHelper timeoutHelper = new TimeoutHelper(_os, timeout);
		ScopedLock<InternalCriticalSection> scopedLock = ScopedLock.Lock(ref CsSemaphore);
		try
		{
			while (Count == 0)
			{
				if (timeoutHelper.TimedOut())
				{
					return false;
				}
				CvNotZero.TimedWait(ref CsSemaphore, in timeoutHelper);
			}
			Count--;
			return true;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public void Release()
	{
		ScopedLock<InternalCriticalSection> scopedLock = ScopedLock.Lock(ref CsSemaphore);
		try
		{
			Count++;
			CvNotZero.Signal();
			WaitList.WakeupAllMultiWaitThreadsUnsafe();
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public void Release(int count)
	{
		ScopedLock<InternalCriticalSection> scopedLock = ScopedLock.Lock(ref CsSemaphore);
		try
		{
			Count += count;
			CvNotZero.Broadcast();
			WaitList.WakeupAllMultiWaitThreadsUnsafe();
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public readonly int GetCurrentCount()
	{
		return Count;
	}
}
