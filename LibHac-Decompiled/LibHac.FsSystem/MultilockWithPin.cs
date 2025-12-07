using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;

namespace LibHac.FsSystem;

public class MultilockWithPin<T> : IUniqueLock, global::System.IDisposable where T : class, global::System.IDisposable
{
	private SharedRef<T> _pinnedObject;

	private SemaphoreAdapter _semaphore;

	private int _lockCount;

	public MultilockWithPin([In][RequiresLocation] ref SharedRef<T> objectToPin, SemaphoreAdapter semaphore)
	{
		_pinnedObject = SharedRef<T>.CreateCopy(ref objectToPin);
		_semaphore = semaphore;
		_lockCount = 0;
	}

	public void Dispose()
	{
		if (_lockCount > 0)
		{
			_semaphore.Unlock(_lockCount);
		}
		_pinnedObject.Destroy();
	}

	public Result Lock(int count)
	{
		if (!_semaphore.TryLock(out _lockCount, count))
		{
			return ResultFs.OpenCountLimit.Log();
		}
		return Result.Success;
	}
}
