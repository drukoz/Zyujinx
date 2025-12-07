using System;

namespace LibHac.Os;

public class ReaderWriterLock : ISharedMutex, ILockable, IBasicLockable, global::System.IDisposable
{
	public const int ReaderWriterLockCountMax = 32767;

	public const int ReadWriteLockWaiterCountMax = 255;

	private readonly OsState _os;

	private ReaderWriterLockType _rwLock;

	public ReaderWriterLock(OsState os)
	{
		_os = os;
		_os.InitializeReaderWriterLock(ref _rwLock);
	}

	public void Dispose()
	{
		_os.FinalizeReaderWriterLock(ref _rwLock);
	}

	public void AcquireReadLock()
	{
		_os.AcquireReadLock(ref _rwLock);
	}

	public bool TryAcquireReadLock()
	{
		return _os.TryAcquireReadLock(ref _rwLock);
	}

	public void ReleaseReadLock()
	{
		_os.ReleaseReadLock(ref _rwLock);
	}

	public void AcquireWriteLock()
	{
		_os.AcquireWriteLock(ref _rwLock);
	}

	public bool TryAcquireWriteLock()
	{
		return _os.TryAcquireWriteLock(ref _rwLock);
	}

	public void ReleaseWriteLock()
	{
		_os.ReleaseWriteLock(ref _rwLock);
	}

	public bool IsReadLockHeld()
	{
		return _os.IsReadLockHeld(ref _rwLock);
	}

	public bool IsWriteLockHeldByCurrentThread()
	{
		return _os.IsWriteLockHeldByCurrentThread(ref _rwLock);
	}

	public bool IsLockOwner()
	{
		return _os.IsReaderWriterLockOwnerThread(ref _rwLock);
	}

	public void LockShared()
	{
		AcquireReadLock();
	}

	public bool TryLockShared()
	{
		return TryAcquireReadLock();
	}

	public void UnlockShared()
	{
		ReleaseReadLock();
	}

	public void Lock()
	{
		AcquireWriteLock();
	}

	public bool TryLock()
	{
		return TryAcquireWriteLock();
	}

	public void Unlock()
	{
		ReleaseWriteLock();
	}

	public ref ReaderWriterLockType GetBase()
	{
		return ref _rwLock;
	}
}
