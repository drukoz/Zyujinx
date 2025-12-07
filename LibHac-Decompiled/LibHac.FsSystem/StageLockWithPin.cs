using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;

namespace LibHac.FsSystem;

public class StageLockWithPin<T> : IUniqueLock, global::System.IDisposable where T : class, global::System.IDisposable
{
	private UniqueRef<IUniqueLock> _lock;

	private MultilockWithPin<T> _multilock;

	public StageLockWithPin(ref UniqueRef<IUniqueLock> inLock, [In][RequiresLocation] ref SharedRef<T> objectToPin, SemaphoreAdapter semaphore)
	{
		_lock = new UniqueRef<IUniqueLock>(ref inLock);
		_multilock = new MultilockWithPin<T>(ref objectToPin, semaphore);
	}

	public void Dispose()
	{
		_multilock.Dispose();
		_lock.Destroy();
	}

	public Result Lock(int count)
	{
		return _multilock.Lock(count).Ret();
	}
}
