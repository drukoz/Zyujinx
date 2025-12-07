using System;
using System.Runtime.CompilerServices;
using System.Threading;
using LibHac.Common;

namespace LibHac.Os;

[Obsolete("Types with embedded references are not supported in this version of your compiler.", true)]
[CompilerFeatureRequired("RefStructs")]
[NonCopyableDisposable]
public ref struct SharedLockRef<TMutex> where TMutex : struct, ISharedMutex
{
	private Ref<TMutex> _mutex;

	private bool _ownsLock;

	[MethodImpl(256)]
	public SharedLockRef(ref TMutex mutex)
	{
		_mutex = new Ref<TMutex>(ref mutex);
		mutex.LockShared();
		_ownsLock = true;
	}

	[MethodImpl(256)]
	public SharedLockRef(ref TMutex mutex, DeferLock tag)
	{
		_mutex = new Ref<TMutex>(ref mutex);
		_ownsLock = false;
	}

	public SharedLockRef(ref SharedLockRef<TMutex> other)
	{
		_mutex = other._mutex;
		_ownsLock = other._ownsLock;
		other = default(SharedLockRef<TMutex>);
	}

	public void Set(ref SharedLockRef<TMutex> other)
	{
		if (_ownsLock)
		{
			_mutex.Value.UnlockShared();
		}
		_mutex = default(Ref<TMutex>);
		_ownsLock = false;
		_mutex = other._mutex;
		_ownsLock = other._ownsLock;
		other = default(SharedLockRef<TMutex>);
	}

	public void Lock()
	{
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		if (_mutex.IsNull)
		{
			throw new SynchronizationLockException("SharedLock.Lock: References null mutex");
		}
		if (_ownsLock)
		{
			throw new SynchronizationLockException("SharedLock.Lock: Already locked");
		}
		_mutex.Value.LockShared();
		_ownsLock = true;
	}

	public bool TryLock()
	{
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		if (_mutex.IsNull)
		{
			throw new SynchronizationLockException("SharedLock.TryLock: References null mutex");
		}
		if (_ownsLock)
		{
			throw new SynchronizationLockException("SharedLock.TryLock: Already locked");
		}
		_ownsLock = _mutex.Value.TryLockShared();
		return _ownsLock;
	}

	public void Unlock()
	{
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		if (_ownsLock)
		{
			throw new SynchronizationLockException("SharedLock.Unlock: Not locked");
		}
		_mutex.Value.UnlockShared();
		_ownsLock = false;
	}

	[MethodImpl(256)]
	public void Dispose()
	{
		if (_ownsLock)
		{
			_mutex.Value.UnlockShared();
		}
		this = default(SharedLockRef<TMutex>);
	}
}
