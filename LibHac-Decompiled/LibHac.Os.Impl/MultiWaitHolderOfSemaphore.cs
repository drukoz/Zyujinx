namespace LibHac.Os.Impl;

public class MultiWaitHolderOfSemaphore : MultiWaitHolderOfUserWaitObject
{
	private Semaphore _semaphore;

	public MultiWaitHolderOfSemaphore(Semaphore semaphore)
	{
		_semaphore = semaphore;
	}

	public override TriBool IsSignaled()
	{
		ScopedLock<InternalCriticalSection> scopedLock = ScopedLock.Lock(ref _semaphore.GetBase().CsSemaphore);
		try
		{
			return IsSignaledUnsafe();
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public override TriBool AddToObjectList()
	{
		ScopedLock<InternalCriticalSection> scopedLock = ScopedLock.Lock(ref _semaphore.GetBase().CsSemaphore);
		try
		{
			_semaphore.GetBase().WaitList.PushBackToList(this);
			return IsSignaledUnsafe();
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public override void RemoveFromObjectList()
	{
		ScopedLock<InternalCriticalSection> scopedLock = ScopedLock.Lock(ref _semaphore.GetBase().CsSemaphore);
		try
		{
			_semaphore.GetBase().WaitList.EraseFromList(this);
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	private TriBool IsSignaledUnsafe()
	{
		if (_semaphore.GetBase().Count <= 0)
		{
			return TriBool.False;
		}
		return TriBool.True;
	}
}
