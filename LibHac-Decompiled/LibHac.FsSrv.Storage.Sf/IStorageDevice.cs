using System;
using LibHac.Common;
using LibHac.FsSrv.Sf;

namespace LibHac.FsSrv.Storage.Sf;

/// <summary>
/// Allows reading from or writing to a storage device's storage like an <see cref="T:LibHac.FsSrv.Sf.IStorage" />, getting or validating
/// its current handle, and opening an <see cref="T:LibHac.FsSrv.Storage.Sf.IStorageDeviceOperator" /> for the storage device.
/// </summary>
/// <remarks>Based on nnSdk 16.2.0 (FS 16.0.0)</remarks>
public interface IStorageDevice : IStorage, global::System.IDisposable
{
	Result GetHandle(out uint handle);

	Result IsHandleValid(out bool isValid);

	Result OpenOperator(ref SharedRef<IStorageDeviceOperator> outDeviceOperator);
}
