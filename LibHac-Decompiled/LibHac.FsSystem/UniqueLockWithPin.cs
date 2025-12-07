using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Os;

namespace LibHac.FsSystem;

public class UniqueLockWithPin<T> : IUniqueLock, global::System.IDisposable where T : class, global::System.IDisposable
{
	private UniqueLock<SemaphoreAdapter> _semaphore;

	private SharedRef<T> _pinnedObject;

	public UniqueLockWithPin(ref UniqueLock<SemaphoreAdapter> semaphore, [In][RequiresLocation] ref SharedRef<T> pinnedObject)
	{
		_semaphore = new UniqueLock<SemaphoreAdapter>(ref semaphore);
		_pinnedObject = SharedRef<T>.CreateCopy(ref pinnedObject);
	}

	public void Dispose()
	{
		UniqueLock<SemaphoreAdapter> value = default(UniqueLock<SemaphoreAdapter>);
		try
		{
			_semaphore.Set(ref UniqueLock.Ref(in value));
		}
		finally
		{
			((global::System.IDisposable)value).Dispose();
		}
		_pinnedObject.Destroy();
		_semaphore.Dispose();
	}
}
