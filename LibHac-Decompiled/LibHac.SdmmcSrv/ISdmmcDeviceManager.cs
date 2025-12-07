using System;
using LibHac.Fs;
using LibHac.Os;
using LibHac.Sdmmc;

namespace LibHac.SdmmcSrv;

/// <summary>
/// Manages locking and getting the storage from sdmmc devices.
/// </summary>
/// <remarks>Based on nnSdk 16.2.0 (FS 16.0.0)</remarks>
internal interface ISdmmcDeviceManager : global::System.IDisposable
{
	Result Lock(ref UniqueLockRef<SdkMutexType> outLock, uint handle);

	IStorage GetStorage();

	Port GetPort();

	void NotifyCloseStorageDevice(uint handle);
}
