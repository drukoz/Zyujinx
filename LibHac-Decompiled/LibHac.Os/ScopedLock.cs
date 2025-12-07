using System;
using System.Runtime.CompilerServices;
using LibHac.Common;

namespace LibHac.Os;

public static class ScopedLock
{
	[MethodImpl(256)]
	public static ScopedLock<TMutex> Lock<TMutex>(ref TMutex lockable) where TMutex : IBasicLockable
	{
		return new ScopedLock<TMutex>(ref lockable);
	}
}
[Obsolete("Types with embedded references are not supported in this version of your compiler.", true)]
[CompilerFeatureRequired("RefStructs")]
[NonCopyableDisposable]
public ref struct ScopedLock<TMutex> where TMutex : IBasicLockable
{
	private Ref<TMutex> _mutex;

	[MethodImpl(256)]
	public ScopedLock(ref TMutex mutex)
	{
		_mutex = new Ref<TMutex>(ref mutex);
		mutex.Lock();
	}

	[MethodImpl(256)]
	public void Dispose()
	{
		_mutex.Value.Unlock();
	}
}
