using System;
using LibHac.Common;
using LibHac.FsSrv.Sf;

namespace LibHac.FsSrv.Storage.Sf;

/// <summary>
/// Allows getting the current state of a storage device and opening various interfaces to operate on it.
/// </summary>
/// <remarks>Based on nnSdk 16.2.0 (FS 16.0.0)</remarks>
public interface IStorageDeviceManager : global::System.IDisposable
{
	Result IsInserted(out bool isInserted);

	Result IsHandleValid(out bool isValid, uint handle);

	Result OpenDetectionEvent(ref SharedRef<IEventNotifier> outDetectionEvent);

	Result OpenOperator(ref SharedRef<IStorageDeviceOperator> outDeviceOperator);

	Result OpenDevice(ref SharedRef<IStorageDevice> outStorageDevice, ulong attribute);

	Result OpenStorage(ref SharedRef<IStorage> outStorage, ulong attribute);

	Result Invalidate();
}
