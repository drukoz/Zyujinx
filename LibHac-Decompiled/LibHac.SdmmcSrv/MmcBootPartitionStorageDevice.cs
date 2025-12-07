using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Diag;
using LibHac.Fs;
using LibHac.Os;
using LibHac.Sdmmc;
using LibHac.Sf;

namespace LibHac.SdmmcSrv;

/// <summary>
/// An <see cref="T:LibHac.FsSrv.Storage.Sf.IStorageDevice" /> that handles interacting with the <see cref="F:LibHac.Sdmmc.MmcPartition.BootPartition1" /> and
/// <see cref="F:LibHac.Sdmmc.MmcPartition.BootPartition2" /> partitions on the internal MMC.
/// </summary>
/// <remarks>Based on nnSdk 16.2.0 (FS 16.0.0)</remarks>
internal class MmcBootPartitionStorageDevice : MmcPartitionStorageDeviceInterfaceAdapter
{
	private MmcBootPartitionStorageDevice(LibHac.Fs.MmcPartition partition, [In][RequiresLocation] ref SharedRef<ISdmmcDeviceManager> manager, uint handle, SdmmcApi sdmmc)
		: base(manager.Get.GetStorage(), GetPartition(partition), ref manager, handle, sdmmc)
	{
	}

	public static SharedRef<MmcBootPartitionStorageDevice> CreateShared(LibHac.Fs.MmcPartition partition, [In][RequiresLocation] ref SharedRef<ISdmmcDeviceManager> manager, uint handle, SdmmcApi sdmmc)
	{
		MmcBootPartitionStorageDevice mmcBootPartitionStorageDevice = new MmcBootPartitionStorageDevice(partition, ref manager, handle, sdmmc);
		SharedRef<MmcBootPartitionStorageDevice> other = new SharedRef<MmcBootPartitionStorageDevice>(mmcBootPartitionStorageDevice);
		try
		{
			mmcBootPartitionStorageDevice.SelfReference.Set(ref other);
			return SharedRef<MmcBootPartitionStorageDevice>.CreateMove(ref other.Ref);
		}
		finally
		{
			((global::System.IDisposable)other).Dispose();
		}
	}

	private static LibHac.Sdmmc.MmcPartition GetPartition(LibHac.Fs.MmcPartition partition)
	{
		switch (partition)
		{
		case LibHac.Fs.MmcPartition.UserData:
			return LibHac.Sdmmc.MmcPartition.UserData;
		case LibHac.Fs.MmcPartition.BootPartition1:
			return LibHac.Sdmmc.MmcPartition.BootPartition1;
		case LibHac.Fs.MmcPartition.BootPartition2:
			return LibHac.Sdmmc.MmcPartition.BootPartition2;
		default:
			Abort.UnexpectedDefault("GetPartition");
			return LibHac.Sdmmc.MmcPartition.UserData;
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
			Abort.DoAbortUnlessSuccess(Sdmmc.SelectMmcPartition(GetPort(), GetPartition()));
			try
			{
				base.Read(offset, destination, size);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				return Result.Success;
			}
			finally
			{
				Abort.DoAbortUnlessSuccess(Sdmmc.SelectMmcPartition(GetPort(), LibHac.Sdmmc.MmcPartition.UserData));
			}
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
			Abort.DoAbortUnlessSuccess(Sdmmc.SelectMmcPartition(GetPort(), GetPartition()));
			try
			{
				base.Write(offset, source, size);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				return Result.Success;
			}
			finally
			{
				Abort.DoAbortUnlessSuccess(Sdmmc.SelectMmcPartition(GetPort(), LibHac.Sdmmc.MmcPartition.UserData));
			}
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
			Port port = GetPort();
			Abort.DoAbortUnlessSuccess(Sdmmc.SelectMmcPartition(port, GetPartition()));
			try
			{
				result = SdmmcResultConverter.GetFsResult(port, Sdmmc.GetMmcBootPartitionCapacity(out var outNumSectors, port));
				if (result.IsFailure())
				{
					return result.Miss();
				}
				size = outNumSectors * 512;
				return Result.Success;
			}
			finally
			{
				Abort.DoAbortUnlessSuccess(Sdmmc.SelectMmcPartition(GetPort(), LibHac.Sdmmc.MmcPartition.UserData));
			}
		}
		finally
		{
			value.Dispose();
		}
	}
}
