namespace LibHac.FsSrv.Storage;

public static class StorageDeviceManagerFactoryApi
{
	/// <summary>
	/// Sets the <see cref="T:LibHac.FsSrv.Storage.IStorageDeviceManagerFactory" /> to be used by the <see cref="T:LibHac.FsSrv.FileSystemServer" />.
	/// Calling this method more than once will do nothing.
	/// </summary>
	/// <param name="storage">The Storage instance to use.</param>
	/// <param name="factory">The <see cref="T:LibHac.FsSrv.Storage.IStorageDeviceManagerFactory" /> to be used by this Storage instance.</param>
	public static void InitializeStorageDeviceManagerFactory(this StorageService storage, IStorageDeviceManagerFactory factory)
	{
		storage.GetStorageDeviceManagerFactory(factory);
	}
}
