using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Os;
using LibHac.Sdmmc;
using LibHac.Sf;

namespace LibHac.SdmmcSrv;

/// <summary>
/// An <see cref="T:LibHac.FsSrv.Storage.Sf.IStorageDevice" /> that handles interacting with the <see cref="F:LibHac.Sdmmc.MmcPartition.UserData" /> partition
/// on the internal MMC.
/// </summary>
/// <remarks>Based on nnSdk 16.2.0 (FS 16.0.0)</remarks>
internal class MmcUserDataPartitionStorageDevice : MmcPartitionStorageDeviceInterfaceAdapter
{
	private MmcUserDataPartitionStorageDevice([In][RequiresLocation] ref SharedRef<ISdmmcDeviceManager> manager, uint handle, SdmmcApi sdmmc)
		: base(manager.Get.GetStorage(), MmcPartition.UserData, ref manager, handle, sdmmc)
	{
	}

	public static SharedRef<MmcUserDataPartitionStorageDevice> CreateShared([In][RequiresLocation] ref SharedRef<ISdmmcDeviceManager> manager, uint handle, SdmmcApi sdmmc)
	{
		MmcUserDataPartitionStorageDevice mmcUserDataPartitionStorageDevice = new MmcUserDataPartitionStorageDevice(ref manager, handle, sdmmc);
		SharedRef<MmcUserDataPartitionStorageDevice> other = new SharedRef<MmcUserDataPartitionStorageDevice>(mmcUserDataPartitionStorageDevice);
		try
		{
			mmcUserDataPartitionStorageDevice.SelfReference.Set(ref other);
			return SharedRef<MmcUserDataPartitionStorageDevice>.CreateMove(ref other.Ref);
		}
		finally
		{
			((global::System.IDisposable)other).Dispose();
		}
	}

	public override Result Read(long offset, OutBuffer destination, long size)
	{
		UniqueLockRef<SdkMutexType> value = default(UniqueLockRef<SdkMutexType>);
		try
		{
			Result result = Lock(ref UniqueLock.Ref(in value));
			if (result.IsFailure())
			{
				return result.Miss();
			}
			base.Read(offset, destination, size);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return Result.Success;
		}
		finally
		{
			value.Dispose();
		}
	}

	public override Result Write(long offset, InBuffer source, long size)
	{
		UniqueLockRef<SdkMutexType> value = default(UniqueLockRef<SdkMutexType>);
		try
		{
			Result result = Lock(ref UniqueLock.Ref(in value));
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = base.Write(offset, source, size);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return Result.Success;
		}
		finally
		{
			value.Dispose();
		}
	}

	public override Result GetSize(out long size)
	{
		UnsafeHelpers.SkipParamInit<long>(out size);
		UniqueLockRef<SdkMutexType> value = default(UniqueLockRef<SdkMutexType>);
		try
		{
			Result result = Lock(ref UniqueLock.Ref(in value));
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = base.GetSize(out size);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return Result.Success;
		}
		finally
		{
			value.Dispose();
		}
	}
}
