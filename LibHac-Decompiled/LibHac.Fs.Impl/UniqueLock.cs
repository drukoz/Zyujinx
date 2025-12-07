using System;
using System.Threading;

namespace LibHac.Fs.Impl;

/// <summary>
/// A wrapper for handling write access to a reader-writer lock.
/// </summary>
public class UniqueLock : global::System.IDisposable
{
	private ReaderWriterLockSlim _lock;

	private bool _hasLock;

	public UniqueLock(ReaderWriterLockSlim readerWriterLock)
	{
		_lock = readerWriterLock;
		readerWriterLock.EnterWriteLock();
		_hasLock = true;
	}

	public void Dispose()
	{
		if (_hasLock)
		{
			_lock.ExitWriteLock();
		}
	}
}
