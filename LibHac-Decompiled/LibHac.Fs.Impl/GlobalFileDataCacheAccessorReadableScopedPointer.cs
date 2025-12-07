using System;
using LibHac.Os;

namespace LibHac.Fs.Impl;

/// <summary>
/// Handles getting scoped read access to the global file data cache.
/// </summary>
/// <remarks>Based on nnSdk 14.3.0</remarks>
internal struct GlobalFileDataCacheAccessorReadableScopedPointer : global::System.IDisposable
{
	private FileDataCacheAccessor _accessor;

	private ReaderWriterLock _lock;

	public GlobalFileDataCacheAccessorReadableScopedPointer()
	{
		_accessor = null;
		_lock = null;
	}

	public void Dispose()
	{
		_lock?.ReleaseReadLock();
	}

	public readonly FileDataCacheAccessor Get()
	{
		return _accessor;
	}

	public void Set(FileDataCacheAccessor accessor, ReaderWriterLock rwLock)
	{
		if (_lock != null && _lock != rwLock)
		{
			_lock.ReleaseReadLock();
		}
		_accessor = accessor;
		_lock = rwLock;
	}
}
