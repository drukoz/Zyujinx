using System;
using LibHac.Common;
using LibHac.Fs;
using LibHac.FsSrv.Storage.Sf;
using LibHac.Gc;
using LibHac.GcSrv;
using LibHac.Os;
using LibHac.Sdmmc;
using LibHac.SdmmcSrv;
using LibHac.Sf;

namespace LibHac.FsSrv.Storage;

public class EmulatedStorageDeviceManagerFactory : IStorageDeviceManagerFactory, global::System.IDisposable
{
	private SdkMutexType _gameCardDeviceMutex;

	private SdkMutexType _sdCardDeviceMutex;

	private SdkMutexType _mmcDeviceMutex;

	private SharedRef<SdCardManager> _sdCardDeviceManager;

	private SharedRef<DummyGameCardManager> _dummyGameCardDeviceManager;

	private SharedRef<GameCardManager> _gameCardDeviceManager;

	private SharedRef<MmcManager> _mmcDeviceManager;

	private readonly bool _hasGameCard;

	private readonly FileSystemServer _fsServer;

	private readonly SdmmcApi _sdmmc;

	private readonly IGcApi _gc;

	public EmulatedStorageDeviceManagerFactory(FileSystemServer fsServer, SdmmcApi sdmmc, IGcApi gc, bool hasGameCard)
	{
		_fsServer = fsServer;
		_sdmmc = sdmmc;
		_gc = gc;
		_hasGameCard = hasGameCard;
		_gameCardDeviceMutex = new SdkMutexType();
		_sdCardDeviceMutex = new SdkMutexType();
	}

	public void Dispose()
	{
		_sdCardDeviceManager.Destroy();
		_dummyGameCardDeviceManager.Destroy();
		_gameCardDeviceManager.Destroy();
		_mmcDeviceManager.Destroy();
	}

	public Result Create(ref SharedRef<IStorageDeviceManager> outDeviceManager, StorageDevicePortId portId)
	{
		switch (portId)
		{
		case StorageDevicePortId.Mmc:
			EnsureMmcReady();
			outDeviceManager.SetByCopy(ref _mmcDeviceManager);
			break;
		case StorageDevicePortId.SdCard:
		{
			ScopedLock<SdkMutexType> scopedLock2 = ScopedLock.Lock(ref _sdCardDeviceMutex);
			try
			{
				if (!_sdCardDeviceManager.HasValue)
				{
					return ResultFs.StorageDeviceNotReady.Log();
				}
				outDeviceManager.SetByCopy(ref _sdCardDeviceManager);
			}
			finally
			{
				scopedLock2.Dispose();
			}
			break;
		}
		case StorageDevicePortId.GameCard:
		{
			ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _gameCardDeviceMutex);
			try
			{
				if (!_dummyGameCardDeviceManager.HasValue && !_gameCardDeviceManager.HasValue)
				{
					return ResultFs.StorageDeviceNotReady.Log();
				}
				if (_hasGameCard)
				{
					outDeviceManager.SetByCopy(ref _gameCardDeviceManager);
				}
				else
				{
					outDeviceManager.SetByCopy(ref _dummyGameCardDeviceManager);
				}
			}
			finally
			{
				scopedLock.Dispose();
			}
			break;
		}
		default:
			return ResultFs.StorageDeviceInvalidOperation.Log();
		}
		return Result.Success;
	}

	public Result SetReady(StorageDevicePortId portId, NativeHandle handle)
	{
		switch (portId)
		{
		case StorageDevicePortId.Mmc:
			EnsureMmcReady();
			break;
		case StorageDevicePortId.SdCard:
			EnsureSdCardReady();
			break;
		case StorageDevicePortId.GameCard:
			EnsureGameCardReady();
			break;
		default:
			return ResultFs.StorageDeviceInvalidOperation.Log();
		}
		return Result.Success;
	}

	public Result UnsetReady(StorageDevicePortId portId)
	{
		return ResultFs.StorageDeviceInvalidOperation.Log();
	}

	public void AwakenAll()
	{
		EnsureMmcReady();
		_mmcDeviceManager.Get.Awaken().IgnoreResult();
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _sdCardDeviceMutex);
		try
		{
			if (_sdCardDeviceManager.HasValue)
			{
				_sdCardDeviceManager.Get.Awaken().IgnoreResult();
			}
		}
		finally
		{
			scopedLock.Dispose();
		}
		scopedLock = ScopedLock.Lock(ref _gameCardDeviceMutex);
		try
		{
			if (_gameCardDeviceManager.HasValue)
			{
				_gameCardDeviceManager.Get.Awaken().IgnoreResult();
			}
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public void PutAllToSleep()
	{
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _gameCardDeviceMutex);
		try
		{
			if (_gameCardDeviceManager.HasValue)
			{
				_gameCardDeviceManager.Get.PutToSleep().IgnoreResult();
			}
		}
		finally
		{
			scopedLock.Dispose();
		}
		scopedLock = ScopedLock.Lock(ref _sdCardDeviceMutex);
		try
		{
			if (_sdCardDeviceManager.HasValue)
			{
				_sdCardDeviceManager.Get.PutToSleep().IgnoreResult();
			}
		}
		finally
		{
			scopedLock.Dispose();
		}
		EnsureMmcReady();
		_mmcDeviceManager.Get.PutToSleep().IgnoreResult();
	}

	public void ShutdownAll()
	{
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _gameCardDeviceMutex);
		try
		{
			if (_gameCardDeviceManager.HasValue)
			{
				_gameCardDeviceManager.Get.Shutdown().IgnoreResult();
			}
		}
		finally
		{
			scopedLock.Dispose();
		}
		scopedLock = ScopedLock.Lock(ref _sdCardDeviceMutex);
		try
		{
			if (_sdCardDeviceManager.HasValue)
			{
				_sdCardDeviceManager.Get.Shutdown().IgnoreResult();
			}
		}
		finally
		{
			scopedLock.Dispose();
		}
		EnsureMmcReady();
		_mmcDeviceManager.Get.Shutdown().IgnoreResult();
	}

	private void EnsureMmcReady()
	{
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mmcDeviceMutex);
		try
		{
			if (!_mmcDeviceManager.HasValue)
			{
				using (SharedRef<MmcManager> sharedRef = MmcManager.CreateShared(_sdmmc))
				{
					_mmcDeviceManager.SetByMove(ref sharedRef.Ref);
					return;
				}
			}
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	private void EnsureSdCardReady()
	{
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _sdCardDeviceMutex);
		try
		{
			if (!_sdCardDeviceManager.HasValue)
			{
				using (SharedRef<SdCardManager> sharedRef = SdCardManager.CreateShared(_sdmmc))
				{
					_sdCardDeviceManager.SetByMove(ref sharedRef.Ref);
					return;
				}
			}
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	private void EnsureGameCardReady()
	{
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _gameCardDeviceMutex);
		try
		{
			if (_dummyGameCardDeviceManager.HasValue || _gameCardDeviceManager.HasValue)
			{
				return;
			}
			if (_hasGameCard)
			{
				using (SharedRef<GameCardManager> sharedRef = GameCardManager.CreateShared(_gc, _fsServer))
				{
					_gameCardDeviceManager.SetByMove(ref sharedRef.Ref);
					return;
				}
			}
			using SharedRef<DummyGameCardManager> sharedRef2 = DummyGameCardManager.CreateShared();
			_dummyGameCardDeviceManager.SetByMove(ref sharedRef2.Ref);
		}
		finally
		{
			scopedLock.Dispose();
		}
	}
}
