using System;
using System.Runtime.CompilerServices;
using System.Threading;
using LibHac.Common;

namespace LibHac.Os;

public static class SharedLock
{
	[MethodImpl(256)]
	public static SharedLockRef<TMutex> Lock<TMutex>(ref TMutex lockable) where TMutex : struct, ISharedMutex
	{
		return new SharedLockRef<TMutex>(ref lockable);
	}

	[MethodImpl(256)]
	public static SharedLock<TMutex> Lock<TMutex>(TMutex lockable) where TMutex : class, ISharedMutex
	{
		return new SharedLock<TMutex>(lockable);
	}

	public unsafe static ref SharedLockRef<T> Ref<T>([ScopedRef] this in SharedLockRef<T> value) where T : struct, ISharedMutex
	{
		fixed (SharedLockRef<T>* ptr = &value)
		{
			return ref *ptr;
		}
	}

	public static ref SharedLock<T> Ref<T>(this in SharedLock<T> value) where T : class, ISharedMutex
	{
		return ref global::System.Runtime.CompilerServices.Unsafe.AsRef<SharedLock<T>>(ref value);
	}
}
[NonCopyableDisposable]
public struct SharedLock<TMutex> : global::System.IDisposable where TMutex : class, ISharedMutex
{
	private TMutex _mutex;

	private bool _ownsLock;

	[MethodImpl(256)]
	public SharedLock(TMutex mutex)
	{
		_mutex = mutex;
		mutex.LockShared();
		_ownsLock = true;
	}

	[MethodImpl(256)]
	public SharedLock(TMutex mutex, DeferLock tag)
	{
		_mutex = mutex;
		_ownsLock = false;
	}

	public SharedLock(ref SharedLock<TMutex> other)
	{
		_mutex = other._mutex;
		_ownsLock = other._ownsLock;
		other = default(SharedLock<TMutex>);
	}

	public void Set(ref SharedLock<TMutex> other)
	{
		if (_ownsLock)
		{
			_mutex.UnlockShared();
		}
		_mutex = null;
		_ownsLock = false;
		_mutex = other._mutex;
		_ownsLock = other._ownsLock;
		other = default(SharedLock<TMutex>);
	}

	public void Reset(TMutex mutex)
	{
		if (_ownsLock)
		{
			_mutex.UnlockShared();
		}
		_mutex = null;
		_ownsLock = false;
		_mutex = mutex;
		mutex.LockShared();
		_ownsLock = true;
	}

	public void Lock()
	{
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		if (_mutex == null)
		{
			throw new SynchronizationLockException("SharedLock.Lock: References null mutex");
		}
		if (_ownsLock)
		{
			throw new SynchronizationLockException("SharedLock.Lock: Already locked");
		}
		_mutex.LockShared();
		_ownsLock = true;
	}

	public bool TryLock()
	{
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		if (_mutex == null)
		{
			throw new SynchronizationLockException("SharedLock.TryLock: References null mutex");
		}
		if (_ownsLock)
		{
			throw new SynchronizationLockException("SharedLock.TryLock: Already locked");
		}
		_ownsLock = _mutex.TryLockShared();
		return _ownsLock;
	}

	public void Unlock()
	{
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		if (!_ownsLock)
		{
			throw new SynchronizationLockException("SharedLock.Unlock: Not locked");
		}
		_mutex.UnlockShared();
		_ownsLock = false;
	}

	[MethodImpl(256)]
	public void Dispose()
	{
		if (_ownsLock)
		{
			_mutex.UnlockShared();
		}
		this = default(SharedLock<TMutex>);
	}
}
