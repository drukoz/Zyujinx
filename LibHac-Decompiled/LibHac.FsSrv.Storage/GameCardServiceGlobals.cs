using System;
using LibHac.Common;
using LibHac.FsSrv.Storage.Sf;
using LibHac.Os;

namespace LibHac.FsSrv.Storage;

[NonCopyableDisposable]
internal struct GameCardServiceGlobals : global::System.IDisposable
{
	public SdkMutexType StorageDeviceMutex;

	public SharedRef<IStorageDevice> CachedStorageDevice;

	public void Initialize()
	{
		StorageDeviceMutex = new SdkMutexType();
	}

	public void Dispose()
	{
		CachedStorageDevice.Destroy();
	}
}
