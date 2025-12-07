using System;
using System.Runtime.CompilerServices;
using System.Threading;
using LibHac.Common;

namespace LibHac.Os;

public static class UniqueLock
{
	[MethodImpl(256)]
	public static UniqueLockRef<TMutex> Lock<TMutex>(ref TMutex lockable) where TMutex : struct, ILockable
	{
		return new UniqueLockRef<TMutex>(ref lockable);
	}

	[MethodImpl(256)]
	public static UniqueLock<TMutex> Lock<TMutex>(TMutex lockable) where TMutex : class, ILockable
	{
		return new UniqueLock<TMutex>(lockable);
	}

	public unsafe static ref UniqueLockRef<T> Ref<T>(this in UniqueLockRef<T> value) where T : struct, ILockable
	{
		fixed (UniqueLockRef<T>* ptr = &value)
		{
			return ref *ptr;
		}
	}

	public static ref UniqueLock<T> Ref<T>(this in UniqueLock<T> value) where T : class, ILockable
	{
		return ref global::System.Runtime.CompilerServices.Unsafe.AsRef<UniqueLock<T>>(ref value);
	}
}
[NonCopyableDisposable]
public struct UniqueLock<TMutex> : global::System.IDisposable where TMutex : class, ILockable
{
	private TMutex _mutex;

	private bool _ownsLock;

	[MethodImpl(256)]
	public UniqueLock(TMutex mutex)
	{
		_mutex = mutex;
		mutex.Lock();
		_ownsLock = true;
	}

	[MethodImpl(256)]
	public UniqueLock(TMutex mutex, DeferLock tag)
	{
		_mutex = mutex;
		_ownsLock = false;
	}

	public UniqueLock(ref UniqueLock<TMutex> other)
	{
		_mutex = other._mutex;
		_ownsLock = other._ownsLock;
		other = default(UniqueLock<TMutex>);
	}

	public void Set(ref UniqueLock<TMutex> other)
	{
		if (_ownsLock)
		{
			_mutex.Unlock();
		}
		_mutex = null;
		_ownsLock = false;
		_mutex = other._mutex;
		_ownsLock = other._ownsLock;
		other = default(UniqueLock<TMutex>);
	}

	public void Reset(TMutex mutex)
	{
		if (_ownsLock)
		{
			_mutex.Unlock();
		}
		_mutex = null;
		_ownsLock = false;
		_mutex = mutex;
		mutex.Lock();
		_ownsLock = true;
	}

	public void Lock()
	{
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		if (_mutex == null)
		{
			throw new SynchronizationLockException("UniqueLock.Lock: References null mutex");
		}
		if (_ownsLock)
		{
			throw new SynchronizationLockException("UniqueLock.Lock: Already locked");
		}
		_mutex.Lock();
		_ownsLock = true;
	}

	public bool TryLock()
	{
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		if (_mutex == null)
		{
			throw new SynchronizationLockException("UniqueLock.TryLock: References null mutex");
		}
		if (_ownsLock)
		{
			throw new SynchronizationLockException("UniqueLock.TryLock: Already locked");
		}
		_ownsLock = _mutex.TryLock();
		return _ownsLock;
	}

	public void Unlock()
	{
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		if (_ownsLock)
		{
			throw new SynchronizationLockException("UniqueLock.Unlock: Not locked");
		}
		_mutex.Unlock();
		_ownsLock = false;
	}

	[MethodImpl(256)]
	public void Dispose()
	{
		if (_ownsLock)
		{
			_mutex.Unlock();
		}
		this = default(UniqueLock<TMutex>);
	}
}
