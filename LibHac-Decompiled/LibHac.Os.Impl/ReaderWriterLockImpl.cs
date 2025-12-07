using System;

namespace LibHac.Os.Impl;

internal static class ReaderWriterLockImpl
{
	public static void AcquireReadLockImpl(this OsStateImpl os, ref ReaderWriterLockType rwLock)
	{
		ref InternalCriticalSection cs = ref GetLockCount(ref rwLock).Cs;
		ScopedLock<InternalCriticalSection> scopedLock = ScopedLock.Lock(ref cs);
		try
		{
			if (rwLock.OwnerThread != Environment.CurrentManagedThreadId)
			{
				while (GetWriteLocked(in GetLockCount(ref rwLock)) == 1 || GetWriteLockWaiterCount(in GetLockCount(ref rwLock)) != 0)
				{
					IncReadLockWaiterCount(ref GetLockCount(ref rwLock));
					rwLock.CvReadLockWaiter.Wait(ref cs);
					DecReadLockWaiterCount(ref GetLockCount(ref rwLock));
				}
			}
			IncReadLockCount(ref GetLockCount(ref rwLock));
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public static bool TryAcquireReadLockImpl(this OsStateImpl os, ref ReaderWriterLockType rwLock)
	{
		ScopedLock<InternalCriticalSection> scopedLock = ScopedLock.Lock(ref GetLockCount(ref rwLock).Cs);
		try
		{
			if (rwLock.OwnerThread == Environment.CurrentManagedThreadId)
			{
				IncReadLockCount(ref GetLockCount(ref rwLock));
				return true;
			}
			if (GetWriteLocked(in GetLockCount(ref rwLock)) == 1 || GetWriteLockWaiterCount(in GetLockCount(ref rwLock)) != 0)
			{
				return false;
			}
			IncReadLockCount(ref GetLockCount(ref rwLock));
			return true;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public static void ReleaseReadLockImpl(this OsStateImpl os, ref ReaderWriterLockType rwLock)
	{
		ScopedLock<InternalCriticalSection> scopedLock = ScopedLock.Lock(ref GetLockCount(ref rwLock).Cs);
		try
		{
			DecReadLockCount(ref GetLockCount(ref rwLock));
			if (rwLock.OwnerThread == Environment.CurrentManagedThreadId)
			{
				if (GetWriteLockCount(in rwLock) == 0 && GetReadLockCount(in GetLockCount(ref rwLock)) == 0)
				{
					rwLock.OwnerThread = 0;
					ClearWriteLocked(ref GetLockCount(ref rwLock));
					if (GetWriteLockWaiterCount(in GetLockCount(ref rwLock)) != 0)
					{
						rwLock.CvWriteLockWaiter.Signal();
					}
					else if (GetReadLockWaiterCount(in GetLockCount(ref rwLock)) != 0)
					{
						rwLock.CvReadLockWaiter.Broadcast();
					}
				}
			}
			else if (GetReadLockCount(in GetLockCount(ref rwLock)) == 0 && GetWriteLockWaiterCount(in GetLockCount(ref rwLock)) != 0)
			{
				rwLock.CvWriteLockWaiter.Signal();
			}
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public static void AcquireWriteLockImpl(this OsStateImpl os, ref ReaderWriterLockType rwLock)
	{
		ref InternalCriticalSection cs = ref GetLockCount(ref rwLock).Cs;
		ScopedLock<InternalCriticalSection> scopedLock = ScopedLock.Lock(ref cs);
		try
		{
			int currentManagedThreadId = Environment.CurrentManagedThreadId;
			if (rwLock.OwnerThread == currentManagedThreadId)
			{
				IncWriteLockCount(ref rwLock);
				return;
			}
			while (GetReadLockCount(in GetLockCount(ref rwLock)) != 0 || GetWriteLocked(in GetLockCount(ref rwLock)) == 1)
			{
				IncWriteLockWaiterCount(ref GetLockCount(ref rwLock));
				rwLock.CvWriteLockWaiter.Wait(ref cs);
				DecWriteLockWaiterCount(ref GetLockCount(ref rwLock));
			}
			IncWriteLockCount(ref rwLock);
			SetWriteLocked(ref GetLockCount(ref rwLock));
			rwLock.OwnerThread = currentManagedThreadId;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public static bool TryAcquireWriteLockImpl(this OsStateImpl os, ref ReaderWriterLockType rwLock)
	{
		ScopedLock<InternalCriticalSection> scopedLock = ScopedLock.Lock(ref GetLockCount(ref rwLock).Cs);
		try
		{
			int currentManagedThreadId = Environment.CurrentManagedThreadId;
			if (rwLock.OwnerThread == currentManagedThreadId)
			{
				IncWriteLockCount(ref rwLock);
				return true;
			}
			if (GetReadLockCount(in GetLockCount(ref rwLock)) != 0 || GetWriteLocked(in GetLockCount(ref rwLock)) == 1)
			{
				return false;
			}
			IncWriteLockCount(ref rwLock);
			SetWriteLocked(ref GetLockCount(ref rwLock));
			rwLock.OwnerThread = currentManagedThreadId;
			return true;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public static void ReleaseWriteLockImpl(this OsStateImpl os, ref ReaderWriterLockType rwLock)
	{
		ScopedLock<InternalCriticalSection> scopedLock = ScopedLock.Lock(ref GetLockCount(ref rwLock).Cs);
		try
		{
			DecWriteLockCount(ref rwLock);
			if (GetWriteLockCount(in rwLock) == 0 && GetReadLockCount(in GetLockCountRo(in rwLock)) == 0)
			{
				rwLock.OwnerThread = 0;
				ClearWriteLocked(ref GetLockCount(ref rwLock));
				if (GetWriteLockWaiterCount(in GetLockCount(ref rwLock)) != 0)
				{
					rwLock.CvWriteLockWaiter.Signal();
				}
				else if (GetReadLockWaiterCount(in GetLockCount(ref rwLock)) != 0)
				{
					rwLock.CvReadLockWaiter.Broadcast();
				}
			}
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public static void ClearReadLockCount(ref ReaderWriterLockType.LockCountType lc)
	{
		lc.Counter.ReadLockCount = 0u;
	}

	public static void ClearWriteLocked(ref ReaderWriterLockType.LockCountType lc)
	{
		lc.Counter.WriteLocked = 0u;
	}

	public static void ClearReadLockWaiterCount(ref ReaderWriterLockType.LockCountType lc)
	{
		lc.Counter.ReadLockWaiterCount = 0u;
	}

	public static void ClearWriteLockWaiterCount(ref ReaderWriterLockType.LockCountType lc)
	{
		lc.Counter.WriteLockWaiterCount = 0u;
	}

	public static void ClearWriteLockCount(ref ReaderWriterLockType rwLock)
	{
		rwLock.LockCount.WriteLockCount = 0u;
	}

	public static ref ReaderWriterLockType.LockCountType GetLockCount(ref ReaderWriterLockType rwLock)
	{
		return ref rwLock.LockCount;
	}

	public static ref readonly ReaderWriterLockType.LockCountType GetLockCountRo(in ReaderWriterLockType rwLock)
	{
		return ref rwLock.LockCount;
	}

	public static uint GetReadLockCount(in ReaderWriterLockType.LockCountType lc)
	{
		return lc.Counter.ReadLockCount;
	}

	public static uint GetWriteLocked(in ReaderWriterLockType.LockCountType lc)
	{
		return lc.Counter.WriteLocked;
	}

	public static uint GetReadLockWaiterCount(in ReaderWriterLockType.LockCountType lc)
	{
		return lc.Counter.ReadLockWaiterCount;
	}

	public static uint GetWriteLockWaiterCount(in ReaderWriterLockType.LockCountType lc)
	{
		return lc.Counter.WriteLockWaiterCount;
	}

	public static uint GetWriteLockCount(in ReaderWriterLockType rwLock)
	{
		return rwLock.LockCount.WriteLockCount;
	}

	public static void IncReadLockCount(ref ReaderWriterLockType.LockCountType lc)
	{
		uint readLockCount = lc.Counter.ReadLockCount;
		lc.Counter.ReadLockCount = readLockCount + 1;
	}

	public static void DecReadLockCount(ref ReaderWriterLockType.LockCountType lc)
	{
		uint readLockCount = lc.Counter.ReadLockCount;
		lc.Counter.ReadLockCount = readLockCount - 1;
	}

	public static void IncReadLockWaiterCount(ref ReaderWriterLockType.LockCountType lc)
	{
		uint readLockWaiterCount = lc.Counter.ReadLockWaiterCount;
		lc.Counter.ReadLockWaiterCount = readLockWaiterCount + 1;
	}

	public static void DecReadLockWaiterCount(ref ReaderWriterLockType.LockCountType lc)
	{
		uint readLockWaiterCount = lc.Counter.ReadLockWaiterCount;
		lc.Counter.ReadLockWaiterCount = readLockWaiterCount - 1;
	}

	public static void IncWriteLockWaiterCount(ref ReaderWriterLockType.LockCountType lc)
	{
		uint writeLockWaiterCount = lc.Counter.WriteLockWaiterCount;
		lc.Counter.WriteLockWaiterCount = writeLockWaiterCount + 1;
	}

	public static void DecWriteLockWaiterCount(ref ReaderWriterLockType.LockCountType lc)
	{
		uint writeLockWaiterCount = lc.Counter.WriteLockWaiterCount;
		lc.Counter.WriteLockWaiterCount = writeLockWaiterCount - 1;
	}

	public static void IncWriteLockCount(ref ReaderWriterLockType rwLock)
	{
		uint writeLockCount = rwLock.LockCount.WriteLockCount;
		rwLock.LockCount.WriteLockCount = writeLockCount + 1;
	}

	public static void DecWriteLockCount(ref ReaderWriterLockType rwLock)
	{
		uint writeLockCount = rwLock.LockCount.WriteLockCount;
		rwLock.LockCount.WriteLockCount = writeLockCount - 1;
	}

	public static void SetWriteLocked(ref ReaderWriterLockType.LockCountType lc)
	{
		lc.Counter.WriteLocked = 1u;
	}
}
