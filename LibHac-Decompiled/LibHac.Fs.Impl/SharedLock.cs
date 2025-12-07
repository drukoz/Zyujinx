using System;
using System.Threading;

namespace LibHac.Fs.Impl;

/// <summary>
/// A wrapper for handling read access to a reader-writer lock.
/// </summary>
public class SharedLock : global::System.IDisposable
{
	private ReaderWriterLockSlim _lock;

	private bool _hasLock;

	public SharedLock(ReaderWriterLockSlim readerWriterLock)
	{
		_lock = readerWriterLock;
		readerWriterLock.EnterReadLock();
		_hasLock = true;
	}

	public void Dispose()
	{
		if (_hasLock)
		{
			_lock.EnterReadLock();
		}
	}
}
