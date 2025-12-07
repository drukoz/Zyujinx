using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.FsSrv.Storage.Sf;
using LibHac.Os;
using LibHac.Sdmmc;

namespace LibHac.SdmmcSrv;

/// <summary>
/// Provides base functionality for MMC <see cref="T:LibHac.FsSrv.Storage.Sf.IStorageDevice" /> classes. Derived classes will need to provide
/// methods for reading/writing the MMC storage.
/// </summary>
/// <remarks>Based on nnSdk 16.2.0 (FS 16.0.0)</remarks>
internal abstract class MmcPartitionStorageDevice : global::System.IDisposable
{
	private SharedRef<ISdmmcDeviceManager> _manager;

	private readonly uint _handle;

	private readonly LibHac.Sdmmc.MmcPartition _partition;

	protected WeakRef<MmcPartitionStorageDevice> SelfReference;

	protected readonly SdmmcApi Sdmmc;

	protected MmcPartitionStorageDevice(LibHac.Sdmmc.MmcPartition partition, [In][RequiresLocation] ref SharedRef<ISdmmcDeviceManager> manager, uint handle, SdmmcApi sdmmc)
	{
		_partition = partition;
		_manager = SharedRef<ISdmmcDeviceManager>.CreateCopy(ref manager);
		_handle = handle;
		Sdmmc = sdmmc;
	}

	public void Dispose()
	{
		_manager.Destroy();
		SelfReference.Destroy();
	}

	public Result GetHandle(out uint handle)
	{
		handle = _handle;
		return Result.Success;
	}

	public Result IsHandleValid(out bool isValid)
	{
		UniqueLockRef<SdkMutexType> value = default(UniqueLockRef<SdkMutexType>);
		try
		{
			isValid = _manager.Get.Lock(ref UniqueLock.Ref(in value), _handle).IsSuccess();
			return Result.Success;
		}
		finally
		{
			value.Dispose();
		}
	}

	public Result OpenOperator(ref SharedRef<IStorageDeviceOperator> outDeviceOperator)
	{
		SharedRef<MmcPartitionStorageDevice> storageDevice = SharedRef<MmcPartitionStorageDevice>.Create(ref SelfReference);
		try
		{
			using SharedRef<MmcDeviceOperator> sharedRef = new SharedRef<MmcDeviceOperator>(new MmcDeviceOperator(ref storageDevice, Sdmmc));
			if (!sharedRef.HasValue)
			{
				return ResultFs.AllocationMemoryFailedInSdmmcStorageServiceA.Log();
			}
			outDeviceOperator.SetByMove(ref sharedRef.Ref);
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)storageDevice).Dispose();
		}
	}

	public Result Lock(ref UniqueLockRef<SdkMutexType> outLock)
	{
		return _manager.Get.Lock(ref UniqueLock.Ref(in outLock), _handle).Ret();
	}

	public Port GetPort()
	{
		return _manager.Get.GetPort();
	}

	public LibHac.Sdmmc.MmcPartition GetPartition()
	{
		return _partition;
	}
}
