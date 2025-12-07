using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Os.Impl;

namespace LibHac.Os;

public static class ReaderWriterLockApi
{
	public static void InitializeReaderWriterLock(this OsState os, ref ReaderWriterLockType rwLock)
	{
		ReaderWriterLockImpl.GetLockCount(ref rwLock).Cs = new InternalCriticalSection();
		rwLock.CvReadLockWaiter = new InternalConditionVariable();
		rwLock.CvWriteLockWaiter = new InternalConditionVariable();
		ReaderWriterLockImpl.ClearReadLockCount(ref ReaderWriterLockImpl.GetLockCount(ref rwLock));
		ReaderWriterLockImpl.ClearWriteLocked(ref ReaderWriterLockImpl.GetLockCount(ref rwLock));
		ReaderWriterLockImpl.ClearReadLockWaiterCount(ref ReaderWriterLockImpl.GetLockCount(ref rwLock));
		ReaderWriterLockImpl.ClearWriteLockWaiterCount(ref ReaderWriterLockImpl.GetLockCount(ref rwLock));
		ReaderWriterLockImpl.ClearWriteLockCount(ref rwLock);
		rwLock.OwnerThread = 0;
		rwLock.LockState = ReaderWriterLockType.State.Initialized;
	}

	public static void FinalizeReaderWriterLock(this OsState os, ref ReaderWriterLockType rwLock)
	{
		rwLock.LockState = ReaderWriterLockType.State.NotInitialized;
		ReaderWriterLockImpl.GetLockCount(ref rwLock).Cs.FinalizeObject();
	}

	public static void AcquireReadLock(this OsState os, ref ReaderWriterLockType rwLock)
	{
		os.Impl.AcquireReadLockImpl(ref rwLock);
	}

	public static bool TryAcquireReadLock(this OsState os, ref ReaderWriterLockType rwLock)
	{
		return os.Impl.TryAcquireReadLockImpl(ref rwLock);
	}

	public static void ReleaseReadLock(this OsState os, ref ReaderWriterLockType rwLock)
	{
		os.Impl.ReleaseReadLockImpl(ref rwLock);
	}

	public static void AcquireWriteLock(this OsState os, ref ReaderWriterLockType rwLock)
	{
		os.Impl.AcquireWriteLockImpl(ref rwLock);
	}

	public static bool TryAcquireWriteLock(this OsState os, ref ReaderWriterLockType rwLock)
	{
		return os.Impl.TryAcquireWriteLockImpl(ref rwLock);
	}

	public static void ReleaseWriteLock(this OsState os, ref ReaderWriterLockType rwLock)
	{
		os.Impl.ReleaseWriteLockImpl(ref rwLock);
	}

	public static bool IsReadLockHeld(this OsState os, [In][RequiresLocation] ref ReaderWriterLockType rwLock)
	{
		return ReaderWriterLockImpl.GetReadLockCount(in ReaderWriterLockImpl.GetLockCountRo(in rwLock)) != 0;
	}

	public static bool IsWriteLockHeldByCurrentThread(this OsState os, [In][RequiresLocation] ref ReaderWriterLockType rwLock)
	{
		if (rwLock.OwnerThread == Environment.CurrentManagedThreadId)
		{
			return ReaderWriterLockImpl.GetWriteLockCount(in rwLock) != 0;
		}
		return false;
	}

	public static bool IsReaderWriterLockOwnerThread(this OsState os, [In][RequiresLocation] ref ReaderWriterLockType rwLock)
	{
		return rwLock.OwnerThread == Environment.CurrentManagedThreadId;
	}
}
