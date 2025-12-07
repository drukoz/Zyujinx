using System;
using LibHac.Common;
using LibHac.Diag;
using LibHac.Fs;
using LibHac.FsSrv.Storage;
using LibHac.Os;
using LibHac.Util;

namespace LibHac.FsSrv;

/// <summary>
/// Initializes and holds <see cref="T:LibHac.FsSrv.ISaveDataIndexer" />s for each save data space.
/// Creates accessors for individual SaveDataIndexers.
/// </summary>
/// <remarks>Based on nnSdk 13.4.0 (FS 13.1.0)</remarks>
internal class SaveDataIndexerManager : ISaveDataIndexerManager, global::System.IDisposable
{
	private MemoryResource _memoryResource;

	private readonly ulong _indexerSaveDataId;

	private SdkMutex _bisIndexerMutex;

	private Optional<SaveDataIndexer> _bisIndexer;

	private SdkMutex _tempIndexerMutex;

	private SaveDataIndexerLite _tempIndexer;

	private SdkMutex _sdIndexerMutex;

	private Optional<SaveDataIndexer> _sdIndexer;

	private StorageDeviceHandle _sdCardHandle;

	private IDeviceHandleManager _sdHandleManager;

	private SdkMutex _properBisIndexerMutex;

	private Optional<SaveDataIndexer> _properBisIndexer;

	private SdkMutex _safeIndexerMutex;

	private Optional<SaveDataIndexer> _safeIndexer;

	private readonly bool _isBisUserRedirectionEnabled;

	private FileSystemClient _fsClient;

	/// <summary>"<c>saveDataIxrDb</c>"</summary>
	private static global::System.ReadOnlySpan<byte> BisIndexerMountName => (global::System.ReadOnlySpan<byte>)new byte[13]
	{
		115, 97, 118, 101, 68, 97, 116, 97, 73, 120,
		114, 68, 98
	};

	/// <summary>"<c>saveDataIxrDbSd</c>"</summary>
	private static global::System.ReadOnlySpan<byte> SdCardIndexerMountName => (global::System.ReadOnlySpan<byte>)new byte[15]
	{
		115, 97, 118, 101, 68, 97, 116, 97, 73, 120,
		114, 68, 98, 83, 100
	};

	/// <summary>"<c>saveDataIxrDbPr</c>"</summary>
	private static global::System.ReadOnlySpan<byte> ProperBisIndexerMountName => (global::System.ReadOnlySpan<byte>)new byte[15]
	{
		115, 97, 118, 101, 68, 97, 116, 97, 73, 120,
		114, 68, 98, 80, 114
	};

	/// <summary>"<c>saveDataIxrDbSf</c>"</summary>
	private static global::System.ReadOnlySpan<byte> SafeModeIndexerMountName => (global::System.ReadOnlySpan<byte>)new byte[15]
	{
		115, 97, 118, 101, 68, 97, 116, 97, 73, 120,
		114, 68, 98, 83, 102
	};

	public SaveDataIndexerManager(FileSystemClient fsClient, ulong saveDataId, MemoryResource memoryResource, IDeviceHandleManager sdCardHandleManager, bool isBisUserRedirectionEnabled)
	{
		_memoryResource = memoryResource;
		_indexerSaveDataId = saveDataId;
		_bisIndexerMutex = new SdkMutex();
		_tempIndexerMutex = new SdkMutex();
		_tempIndexer = new SaveDataIndexerLite();
		_sdIndexerMutex = new SdkMutex();
		_sdHandleManager = sdCardHandleManager;
		_properBisIndexerMutex = new SdkMutex();
		_safeIndexerMutex = new SdkMutex();
		_isBisUserRedirectionEnabled = isBisUserRedirectionEnabled;
		_fsClient = fsClient;
	}

	public void Dispose()
	{
		InvalidateIndexerImpl(ref _bisIndexer);
		_tempIndexer.Dispose();
		InvalidateIndexerImpl(ref _sdIndexer);
		InvalidateIndexerImpl(ref _properBisIndexer);
		InvalidateIndexerImpl(ref _safeIndexer);
	}

	public void InvalidateAllIndexers()
	{
		InvalidateIndexerImpl(ref _bisIndexer);
		InvalidateIndexerImpl(ref _sdIndexer);
		InvalidateIndexerImpl(ref _properBisIndexer);
		InvalidateIndexerImpl(ref _safeIndexer);
	}

	public void InvalidateIndexer(SaveDataSpaceId spaceId)
	{
		if (spaceId == SaveDataSpaceId.SdSystem || spaceId == SaveDataSpaceId.SdUser)
		{
			ScopedLock<SdkMutex> scopedLock = ScopedLock.Lock(ref _sdIndexerMutex);
			try
			{
				InvalidateIndexerImpl(ref _sdIndexer);
				return;
			}
			finally
			{
				scopedLock.Dispose();
			}
		}
		Abort.UnexpectedDefault("InvalidateIndexer");
	}

	private static void InvalidateIndexerImpl(ref Optional<SaveDataIndexer> indexer)
	{
		if (indexer.HasValue)
		{
			indexer.Value.Dispose();
		}
		indexer.Clear();
	}

	public void ResetIndexer(SaveDataSpaceId spaceId)
	{
		if (spaceId == SaveDataSpaceId.Temporary)
		{
			_tempIndexer.Reset();
		}
		else
		{
			Abort.UnexpectedDefault("ResetIndexer");
		}
	}

	/// <summary>
	/// Opens a <see cref="T:LibHac.FsSrv.SaveDataIndexerAccessor" /> for the specified save data space.
	/// </summary>
	/// <remarks>
	/// The returned <see cref="T:LibHac.FsSrv.SaveDataIndexerAccessor" /> will have exclusive access to the requested indexer.
	/// The accessor must be disposed after use.
	/// </remarks>
	/// <param name="outAccessor">If the method returns successfully, contains the created accessor.</param>
	/// <param name="isInitialOpen">If the method returns successfully, contains <see langword="true" />
	/// if the indexer needed to be initialized because this was the first time it was opened.</param>
	/// <param name="spaceId">The <see cref="T:LibHac.Fs.SaveDataSpaceId" /> of the indexer to open.</param>
	/// <returns>The <see cref="T:LibHac.Result" /> of the operation.</returns>
	public Result OpenSaveDataIndexerAccessor(ref UniqueRef<SaveDataIndexerAccessor> outAccessor, out bool isInitialOpen, SaveDataSpaceId spaceId)
	{
		UnsafeHelpers.SkipParamInit<bool>(out isInitialOpen);
		if (_isBisUserRedirectionEnabled && spaceId == SaveDataSpaceId.User)
		{
			spaceId = SaveDataSpaceId.ProperSystem;
		}
		UniqueLock<SdkMutex> value = default(UniqueLock<SdkMutex>);
		try
		{
			bool flag = false;
			ISaveDataIndexer indexer;
			switch (spaceId)
			{
			case SaveDataSpaceId.System:
			case SaveDataSpaceId.User:
				value.Reset(_bisIndexerMutex);
				if (!_bisIndexer.HasValue)
				{
					_bisIndexer.Set(new SaveDataIndexer(_fsClient, new U8Span(BisIndexerMountName), SaveDataSpaceId.System, _indexerSaveDataId, _memoryResource));
					flag = true;
				}
				indexer = _bisIndexer.Value;
				break;
			case SaveDataSpaceId.Temporary:
				value.Reset(_tempIndexerMutex);
				indexer = _tempIndexer;
				break;
			case SaveDataSpaceId.SdSystem:
			case SaveDataSpaceId.SdUser:
				if (_sdHandleManager == null)
				{
					return ResultFs.InvalidArgument.Log();
				}
				value.Reset(_sdIndexerMutex);
				if (!_sdHandleManager.IsValid(in _sdCardHandle) && _sdIndexer.HasValue)
				{
					_sdIndexer.Value.Dispose();
					_sdIndexer.Clear();
				}
				if (!_sdIndexer.HasValue)
				{
					_sdIndexer.Set(new SaveDataIndexer(_fsClient, new U8Span(SdCardIndexerMountName), SaveDataSpaceId.SdSystem, _indexerSaveDataId, _memoryResource));
					_sdHandleManager.GetHandle(out _sdCardHandle).IgnoreResult();
					flag = true;
				}
				indexer = _sdIndexer.Value;
				break;
			case SaveDataSpaceId.ProperSystem:
				value.Reset(_properBisIndexerMutex);
				if (!_properBisIndexer.HasValue)
				{
					_properBisIndexer.Set(new SaveDataIndexer(_fsClient, new U8Span(ProperBisIndexerMountName), SaveDataSpaceId.ProperSystem, _indexerSaveDataId, _memoryResource));
					flag = true;
				}
				indexer = _properBisIndexer.Value;
				break;
			case SaveDataSpaceId.SafeMode:
				value.Reset(_safeIndexerMutex);
				if (!_safeIndexer.HasValue)
				{
					_safeIndexer.Set(new SaveDataIndexer(_fsClient, new U8Span(SafeModeIndexerMountName), SaveDataSpaceId.SafeMode, _indexerSaveDataId, _memoryResource));
					flag = true;
				}
				indexer = _safeIndexer.Value;
				break;
			default:
				return ResultFs.InvalidArgument.Log();
			}
			outAccessor.Reset(new SaveDataIndexerAccessor(indexer, ref LibHac.Os.UniqueLock.Ref(in value)));
			isInitialOpen = flag;
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)value).Dispose();
		}
	}
}
