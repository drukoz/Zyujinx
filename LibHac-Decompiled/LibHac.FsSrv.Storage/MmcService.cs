using System;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Impl;
using LibHac.FsSrv.Sf;
using LibHac.FsSrv.Storage.Sf;
using LibHac.Sdmmc;
using LibHac.SdmmcSrv;
using LibHac.Sf;

namespace LibHac.FsSrv.Storage;

/// <summary>
/// Contains functions for interacting with the MMC storage device.
/// </summary>
/// <remarks>Based on nnSdk 16.2.0 (FS 16.0.0)</remarks>
internal static class MmcService
{
	private static int MakeOperationId(MmcManagerOperationIdValue operation)
	{
		return (int)operation;
	}

	private static int MakeOperationId(MmcOperationIdValue operation)
	{
		return (int)operation;
	}

	private static Result GetMmcManager(this StorageService service, ref SharedRef<IStorageDeviceManager> outManager)
	{
		return service.CreateStorageDeviceManager(ref outManager, StorageDevicePortId.Mmc);
	}

	private static Result GetMmcManagerOperator(this StorageService service, ref SharedRef<IStorageDeviceOperator> outDeviceOperator)
	{
		using SharedRef<IStorageDeviceManager> sharedRef = default(SharedRef<IStorageDeviceManager>);
		Result mmcManager = service.GetMmcManager(ref sharedRef.Ref);
		if (mmcManager.IsFailure())
		{
			return mmcManager.Miss();
		}
		return sharedRef.Get.OpenOperator(ref outDeviceOperator);
	}

	private static Result GetAttribute(out ulong attribute, LibHac.Fs.MmcPartition partition)
	{
		UnsafeHelpers.SkipParamInit<ulong>(out attribute);
		switch (partition)
		{
		case LibHac.Fs.MmcPartition.UserData:
			attribute = 0uL;
			return Result.Success;
		case LibHac.Fs.MmcPartition.BootPartition1:
			attribute = 1uL;
			return Result.Success;
		case LibHac.Fs.MmcPartition.BootPartition2:
			attribute = 2uL;
			return Result.Success;
		default:
			return ResultFs.InvalidArgument.Log();
		}
	}

	private static bool IsSpeedEmulationNeeded(LibHac.Fs.MmcPartition partition)
	{
		return partition == LibHac.Fs.MmcPartition.UserData;
	}

	private static Result GetMmcOperator(this StorageService service, ref SharedRef<IStorageDeviceOperator> outMmcOperator, LibHac.Fs.MmcPartition partition)
	{
		using SharedRef<IStorageDeviceManager> sharedRef = default(SharedRef<IStorageDeviceManager>);
		Result mmcManager = service.GetMmcManager(ref sharedRef.Ref);
		if (mmcManager.IsFailure())
		{
			return mmcManager.Miss();
		}
		mmcManager = GetAttribute(out var attribute, partition);
		if (mmcManager.IsFailure())
		{
			return mmcManager.Miss();
		}
		using SharedRef<IStorageDevice> sharedRef2 = default(SharedRef<IStorageDevice>);
		mmcManager = sharedRef.Get.OpenDevice(ref sharedRef2.Ref, attribute);
		if (mmcManager.IsFailure())
		{
			return mmcManager.Miss();
		}
		return sharedRef2.Get.OpenOperator(ref outMmcOperator);
	}

	public static Result OpenMmcStorage(this StorageService service, ref SharedRef<LibHac.Fs.IStorage> outStorage, LibHac.Fs.MmcPartition partition)
	{
		using SharedRef<IStorageDeviceManager> sharedRef = default(SharedRef<IStorageDeviceManager>);
		Result mmcManager = service.GetMmcManager(ref sharedRef.Ref);
		if (mmcManager.IsFailure())
		{
			return mmcManager.Miss();
		}
		mmcManager = GetAttribute(out var attribute, partition);
		if (mmcManager.IsFailure())
		{
			return mmcManager.Miss();
		}
		SharedRef<LibHac.FsSrv.Sf.IStorage> baseStorage = default(SharedRef<LibHac.FsSrv.Sf.IStorage>);
		try
		{
			mmcManager = sharedRef.Get.OpenStorage(ref baseStorage.Ref, attribute);
			if (mmcManager.IsFailure())
			{
				return mmcManager.Miss();
			}
			SharedRef<LibHac.Fs.IStorage> baseStorage2 = new SharedRef<LibHac.Fs.IStorage>(new StorageServiceObjectAdapter(ref baseStorage));
			try
			{
				if (IsSpeedEmulationNeeded(partition))
				{
					using (SharedRef<LibHac.Fs.IStorage> sharedRef2 = new SharedRef<LibHac.Fs.IStorage>(new SpeedEmulationStorage(ref baseStorage2, service.FsSrv)))
					{
						outStorage.SetByMove(ref sharedRef2.Ref);
						return Result.Success;
					}
				}
				outStorage.SetByMove(ref baseStorage2.Ref);
				return Result.Success;
			}
			finally
			{
				((global::System.IDisposable)baseStorage2).Dispose();
			}
		}
		finally
		{
			((global::System.IDisposable)baseStorage).Dispose();
		}
	}

	public static Result GetMmcSpeedMode(this StorageService service, out MmcSpeedMode speedMode)
	{
		UnsafeHelpers.SkipParamInit<MmcSpeedMode>(out speedMode);
		using SharedRef<IStorageDeviceOperator> sharedRef = default(SharedRef<IStorageDeviceOperator>);
		Result mmcOperator = service.GetMmcOperator(ref sharedRef.Ref, LibHac.Fs.MmcPartition.UserData);
		if (mmcOperator.IsFailure())
		{
			return mmcOperator.Miss();
		}
		SpeedMode value = default(SpeedMode);
		global::System.Runtime.CompilerServices.Unsafe.SkipInit<SpeedMode>(ref value);
		OutBuffer buffer = OutBuffer.FromStruct(ref value);
		int operationId = MakeOperationId(MmcOperationIdValue.GetSpeedMode);
		mmcOperator = sharedRef.Get.OperateOut(out var _, buffer, operationId);
		if (mmcOperator.IsFailure())
		{
			return mmcOperator.Miss();
		}
		speedMode = value switch
		{
			SpeedMode.MmcIdentification => MmcSpeedMode.Identification, 
			SpeedMode.MmcLegacySpeed => MmcSpeedMode.LegacySpeed, 
			SpeedMode.MmcHighSpeed => MmcSpeedMode.HighSpeed, 
			SpeedMode.MmcHs200 => MmcSpeedMode.Hs200, 
			SpeedMode.MmcHs400 => MmcSpeedMode.Hs400, 
			_ => MmcSpeedMode.Unknown, 
		};
		return Result.Success;
	}

	public static Result GetMmcCid(this StorageService service, global::System.Span<byte> cidBuffer)
	{
		using SharedRef<IStorageDeviceOperator> sharedRef = default(SharedRef<IStorageDeviceOperator>);
		Result mmcOperator = service.GetMmcOperator(ref sharedRef.Ref, LibHac.Fs.MmcPartition.UserData);
		if (mmcOperator.IsFailure())
		{
			return mmcOperator.Miss();
		}
		int operationId = MakeOperationId(MmcOperationIdValue.GetCid);
		OutBuffer buffer = new OutBuffer(cidBuffer);
		long bytesWritten;
		return sharedRef.Get.OperateOut(out bytesWritten, buffer, operationId);
	}

	public static Result EraseMmc(this StorageService service, LibHac.Fs.MmcPartition partition)
	{
		using SharedRef<IStorageDeviceOperator> sharedRef = default(SharedRef<IStorageDeviceOperator>);
		Result mmcOperator = service.GetMmcOperator(ref sharedRef.Ref, partition);
		if (mmcOperator.IsFailure())
		{
			return mmcOperator.Miss();
		}
		return sharedRef.Get.Operate(MakeOperationId(MmcOperationIdValue.Erase));
	}

	public static Result GetMmcPartitionSize(this StorageService service, out long size, LibHac.Fs.MmcPartition partition)
	{
		UnsafeHelpers.SkipParamInit<long>(out size);
		using SharedRef<IStorageDeviceOperator> sharedRef = default(SharedRef<IStorageDeviceOperator>);
		Result mmcOperator = service.GetMmcOperator(ref sharedRef.Ref, partition);
		if (mmcOperator.IsFailure())
		{
			return mmcOperator.Miss();
		}
		int operationId = MakeOperationId(MmcOperationIdValue.GetPartitionSize);
		OutBuffer buffer = OutBuffer.FromStruct<long>(ref size);
		long bytesWritten;
		return sharedRef.Get.OperateOut(out bytesWritten, buffer, operationId);
	}

	public static Result GetMmcPatrolCount(this StorageService service, out uint count)
	{
		UnsafeHelpers.SkipParamInit<uint>(out count);
		using SharedRef<IStorageDeviceOperator> sharedRef = default(SharedRef<IStorageDeviceOperator>);
		Result mmcManagerOperator = service.GetMmcManagerOperator(ref sharedRef.Ref);
		if (mmcManagerOperator.IsFailure())
		{
			return mmcManagerOperator.Miss();
		}
		int operationId = MakeOperationId(MmcManagerOperationIdValue.GetPatrolCount);
		OutBuffer buffer = OutBuffer.FromStruct<uint>(ref count);
		long bytesWritten;
		return sharedRef.Get.OperateOut(out bytesWritten, buffer, operationId);
	}

	public static Result GetAndClearMmcErrorInfo(this StorageService service, out StorageErrorInfo errorInfo, out long logSize, global::System.Span<byte> logBuffer)
	{
		UnsafeHelpers.SkipParamInit<StorageErrorInfo, long>(out errorInfo, out logSize);
		using SharedRef<IStorageDeviceOperator> sharedRef = default(SharedRef<IStorageDeviceOperator>);
		Result mmcManagerOperator = service.GetMmcManagerOperator(ref sharedRef.Ref);
		if (mmcManagerOperator.IsFailure())
		{
			return mmcManagerOperator.Miss();
		}
		OutBuffer buffer = OutBuffer.FromStruct(ref errorInfo);
		OutBuffer buffer2 = new OutBuffer(logBuffer);
		int operationId = MakeOperationId(MmcManagerOperationIdValue.GetAndClearErrorInfo);
		long bytesWrittenBuffer;
		return sharedRef.Get.OperateOut2(out bytesWrittenBuffer, buffer, out logSize, buffer2, operationId);
	}

	public static Result GetMmcExtendedCsd(this StorageService service, global::System.Span<byte> buffer)
	{
		using SharedRef<IStorageDeviceOperator> sharedRef = default(SharedRef<IStorageDeviceOperator>);
		Result mmcOperator = service.GetMmcOperator(ref sharedRef.Ref, LibHac.Fs.MmcPartition.UserData);
		if (mmcOperator.IsFailure())
		{
			return mmcOperator.Miss();
		}
		int operationId = MakeOperationId(MmcOperationIdValue.GetExtendedCsd);
		OutBuffer buffer2 = new OutBuffer(buffer);
		long bytesWritten;
		return sharedRef.Get.OperateOut(out bytesWritten, buffer2, operationId);
	}

	public static Result SuspendMmcPatrol(this StorageService service)
	{
		using SharedRef<IStorageDeviceOperator> sharedRef = default(SharedRef<IStorageDeviceOperator>);
		Result mmcManagerOperator = service.GetMmcManagerOperator(ref sharedRef.Ref);
		if (mmcManagerOperator.IsFailure())
		{
			return mmcManagerOperator.Miss();
		}
		return sharedRef.Get.Operate(MakeOperationId(MmcManagerOperationIdValue.SuspendPatrol));
	}

	public static Result ResumeMmcPatrol(this StorageService service)
	{
		using SharedRef<IStorageDeviceOperator> sharedRef = default(SharedRef<IStorageDeviceOperator>);
		Result mmcManagerOperator = service.GetMmcManagerOperator(ref sharedRef.Ref);
		if (mmcManagerOperator.IsFailure())
		{
			return mmcManagerOperator.Miss();
		}
		return sharedRef.Get.Operate(MakeOperationId(MmcManagerOperationIdValue.ResumePatrol));
	}

	public static Result GetAndClearPatrolReadAllocateBufferCount(this StorageService service, out long successCount, out long failureCount)
	{
		UnsafeHelpers.SkipParamInit<long, long>(out successCount, out failureCount);
		using SharedRef<IStorageDeviceOperator> sharedRef = default(SharedRef<IStorageDeviceOperator>);
		Result mmcManagerOperator = service.GetMmcManagerOperator(ref sharedRef.Ref);
		if (mmcManagerOperator.IsFailure())
		{
			return mmcManagerOperator.Miss();
		}
		int operationId = MakeOperationId(MmcManagerOperationIdValue.GetAndClearPatrolReadAllocateBufferCount);
		OutBuffer buffer = OutBuffer.FromStruct<long>(ref successCount);
		OutBuffer buffer2 = OutBuffer.FromStruct<long>(ref failureCount);
		long bytesWrittenBuffer;
		long bytesWrittenBuffer2;
		return sharedRef.Get.OperateOut2(out bytesWrittenBuffer, buffer, out bytesWrittenBuffer2, buffer2, operationId);
	}

	public static Result SuspendMmcControl(this StorageService service)
	{
		using SharedRef<IStorageDeviceOperator> sharedRef = default(SharedRef<IStorageDeviceOperator>);
		Result mmcManagerOperator = service.GetMmcManagerOperator(ref sharedRef.Ref);
		if (mmcManagerOperator.IsFailure())
		{
			return mmcManagerOperator.Miss();
		}
		return sharedRef.Get.Operate(MakeOperationId(MmcManagerOperationIdValue.SuspendControl));
	}

	public static Result ResumeMmcControl(this StorageService service)
	{
		using SharedRef<IStorageDeviceOperator> sharedRef = default(SharedRef<IStorageDeviceOperator>);
		Result mmcManagerOperator = service.GetMmcManagerOperator(ref sharedRef.Ref);
		if (mmcManagerOperator.IsFailure())
		{
			return mmcManagerOperator.Miss();
		}
		return sharedRef.Get.Operate(MakeOperationId(MmcManagerOperationIdValue.ResumeControl));
	}
}
