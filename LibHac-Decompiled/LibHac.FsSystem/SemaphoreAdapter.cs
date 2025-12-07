using System;
using System.Threading;
using LibHac.Os;

namespace LibHac.FsSystem;

public class SemaphoreAdapter : global::System.IDisposable, ILockable, IBasicLockable
{
	private SemaphoreSlim _semaphore;

	public SemaphoreAdapter(int initialCount, int maxCount)
	{
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Expected O, but got Unknown
		_semaphore = new SemaphoreSlim(initialCount, maxCount);
	}

	public bool TryLock()
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		return _semaphore.Wait(TimeSpan.Zero);
	}

	public bool TryLock(out int outAcquiredCount, int count)
	{
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		for (int i = 0; i < count; i++)
		{
			if (!_semaphore.Wait(TimeSpan.Zero))
			{
				outAcquiredCount = i;
				return false;
			}
		}
		outAcquiredCount = count;
		return true;
	}

	public void Lock()
	{
		_semaphore.Wait();
	}

	public void Unlock()
	{
		_semaphore.Release();
	}

	public void Unlock(int count)
	{
		if (count > 0)
		{
			_semaphore.Release(count);
		}
	}

	public void Dispose()
	{
		SemaphoreSlim semaphore = _semaphore;
		if (semaphore != null)
		{
			semaphore.Dispose();
		}
	}
}
