using System;
using System.Runtime.CompilerServices;
using System.Threading;
using LibHac.Common;

namespace LibHac.Os;

[Obsolete("Types with embedded references are not supported in this version of your compiler.", true)]
[CompilerFeatureRequired("RefStructs")]
[NonCopyableDisposable]
public ref struct UniqueLockRef<TMutex> where TMutex : struct, ILockable
{
	private Ref<TMutex> _mutex;

	private bool _ownsLock;

	[MethodImpl(256)]
	public UniqueLockRef(ref TMutex mutex)
	{
		_mutex = new Ref<TMutex>(ref mutex);
		mutex.Lock();
		_ownsLock = true;
	}

	[MethodImpl(256)]
	public UniqueLockRef(ref TMutex mutex, DeferLock tag)
	{
		_mutex = new Ref<TMutex>(ref mutex);
		_ownsLock = false;
	}

	public UniqueLockRef(ref UniqueLockRef<TMutex> other)
	{
		_mutex = other._mutex;
		_ownsLock = other._ownsLock;
		other = default(UniqueLockRef<TMutex>);
	}

	public void Set([ScopedRef] ref UniqueLockRef<TMutex> other)
	{
		if (_ownsLock)
		{
			_mutex.Value.Unlock();
		}
		_mutex = default(Ref<TMutex>);
		_ownsLock = false;
		_mutex = other._mutex;
		_ownsLock = other._ownsLock;
		other = default(UniqueLockRef<TMutex>);
	}

	public void Lock()
	{
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		if (_mutex.IsNull)
		{
			throw new SynchronizationLockException("UniqueLock.Lock: References null mutex");
		}
		if (_ownsLock)
		{
			throw new SynchronizationLockException("UniqueLock.Lock: Already locked");
		}
		_mutex.Value.Lock();
		_ownsLock = true;
	}

	public bool TryLock()
	{
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		if (_mutex.IsNull)
		{
			throw new SynchronizationLockException("UniqueLock.TryLock: References null mutex");
		}
		if (_ownsLock)
		{
			throw new SynchronizationLockException("UniqueLock.TryLock: Already locked");
		}
		_ownsLock = _mutex.Value.TryLock();
		return _ownsLock;
	}

	public void Unlock()
	{
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		if (_ownsLock)
		{
			throw new SynchronizationLockException("UniqueLock.Unlock: Not locked");
		}
		_mutex.Value.Unlock();
		_ownsLock = false;
	}

	[MethodImpl(256)]
	public void Dispose()
	{
		if (_ownsLock)
		{
			_mutex.Value.Unlock();
		}
		this = default(UniqueLockRef<TMutex>);
	}
}
