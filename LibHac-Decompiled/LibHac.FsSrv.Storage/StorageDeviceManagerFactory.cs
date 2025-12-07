using LibHac.Common;
using LibHac.FsSrv.Storage.Sf;

namespace LibHac.FsSrv.Storage;

internal static class StorageDeviceManagerFactory
{
	public static Result CreateStorageDeviceManager(this StorageService storage, ref SharedRef<IStorageDeviceManager> outDeviceManager, StorageDevicePortId portId)
	{
		return storage.GetStorageDeviceManagerFactory(null).Create(ref outDeviceManager, portId).Ret();
	}

	public static IStorageDeviceManagerFactory GetStorageDeviceManagerFactory(this StorageService storage, IStorageDeviceManagerFactory factory)
	{
		ref StorageDeviceManagerFactoryGlobals storageDeviceManagerFactory = ref storage.Globals.StorageDeviceManagerFactory;
		using InitializationGuard initializationGuard = new InitializationGuard(ref storageDeviceManagerFactory.FactoryGuard, storage.Globals.InitMutex);
		if (initializationGuard.IsInitialized)
		{
			return storageDeviceManagerFactory.Factory;
		}
		storageDeviceManagerFactory.Factory = factory;
		return storageDeviceManagerFactory.Factory;
	}
}
