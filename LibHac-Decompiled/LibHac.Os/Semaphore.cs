using System;

namespace LibHac.Os;

public class Semaphore : global::System.IDisposable
{
	private SemaphoreType _semaphore;

	public Semaphore(OsState os, int initialCount, int maxCount)
	{
		_semaphore = new SemaphoreType(os, initialCount, maxCount);
	}

	public void Dispose()
	{
		_semaphore.Dispose();
	}

	public void Acquire()
	{
		_semaphore.Acquire();
	}

	public bool TryAcquire()
	{
		return _semaphore.TryAcquire();
	}

	public bool TimedAcquire(TimeSpan timeout)
	{
		return _semaphore.TimedAcquire(timeout);
	}

	public void Release()
	{
		_semaphore.Release();
	}

	public void Release(int count)
	{
		_semaphore.Release(count);
	}

	public int GetCurrentCount()
	{
		return _semaphore.GetCurrentCount();
	}

	public ref SemaphoreType GetBase()
	{
		return ref _semaphore;
	}
}
