using System;
using LibHac.Os;

namespace LibHac.FsSrv;

/// <summary>
/// Gives exclusive access to an <see cref="T:LibHac.FsSrv.ISaveDataIndexer" />.
/// Releases the lock to the <see cref="T:LibHac.FsSrv.ISaveDataIndexer" /> upon disposal.
/// </summary>
/// <remarks>Based on nnSdk 13.4.0 (FS 13.1.0)</remarks>
public class SaveDataIndexerAccessor : global::System.IDisposable
{
	private readonly ISaveDataIndexer _indexer;

	private UniqueLock<SdkMutex> _lock;

	public SaveDataIndexerAccessor(ISaveDataIndexer indexer, ref UniqueLock<SdkMutex> indexerLock)
	{
		_indexer = indexer;
		_lock = new UniqueLock<SdkMutex>(ref indexerLock);
	}

	public void Dispose()
	{
		_lock.Dispose();
	}

	public ISaveDataIndexer GetInterface()
	{
		return _indexer;
	}
}
