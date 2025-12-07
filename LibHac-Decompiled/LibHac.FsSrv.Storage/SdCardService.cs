using System;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Impl;
using LibHac.FsSrv.Impl;
using LibHac.FsSrv.Sf;
using LibHac.FsSrv.Storage.Sf;
using LibHac.Sdmmc;
using LibHac.SdmmcSrv;
using LibHac.Sf;

namespace LibHac.FsSrv.Storage;

/// <summary>
/// Contains functions for interacting with the SD card storage device.
/// </summary>
/// <remarks>Based on nnSdk 16.2.0 (FS 16.0.0)</remarks>
internal static class SdCardService
{
	private static int MakeOperationId(SdCardManagerOperationIdValue operation)
	{
		return (int)operation;
	}

	private static int MakeOperationId(SdCardOperationIdValue operation)
	{
		return (int)operation;
	}

	private static Result GetSdCardManager(this StorageService service, ref SharedRef<IStorageDeviceManager> outManager)
	{
		return service.CreateStorageDeviceManager(ref outManager, StorageDevicePortId.SdCard);
	}

	private static Result GetSdCardManagerOperator(this StorageService service, ref SharedRef<IStorageDeviceOperator> outDeviceOperator)
	{
		using SharedRef<IStorageDeviceManager> sharedRef = default(SharedRef<IStorageDeviceManager>);
		Result sdCardManager = service.GetSdCardManager(ref sharedRef.Ref);
		if (sdCardManager.IsFailure())
		{
			return sdCardManager.Miss();
		}
		return sharedRef.Get.OpenOperator(ref outDeviceOperator);
	}

	private static Result GetSdCardOperator(this StorageService service, ref SharedRef<IStorageDeviceOperator> outSdCardOperator)
	{
		using SharedRef<IStorageDeviceManager> sharedRef = default(SharedRef<IStorageDeviceManager>);
		Result sdCardManager = service.GetSdCardManager(ref sharedRef.Ref);
		if (sdCardManager.IsFailure())
		{
			return sdCardManager.Miss();
		}
		using SharedRef<IStorageDevice> sharedRef2 = default(SharedRef<IStorageDevice>);
		sdCardManager = sharedRef.Get.OpenDevice(ref sharedRef2.Ref, 0uL);
		if (sdCardManager.IsFailure())
		{
			return sdCardManager.Miss();
		}
		return sharedRef2.Get.OpenOperator(ref outSdCardOperator);
	}

	public static Result OpenSdStorage(this StorageService service, ref SharedRef<LibHac.Fs.IStorage> outStorage)
	{
		using SharedRef<IStorageDeviceManager> sharedRef = default(SharedRef<IStorageDeviceManager>);
		Result sdCardManager = service.GetSdCardManager(ref sharedRef.Ref);
		if (sdCardManager.IsFailure())
		{
			return sdCardManager.Miss();
		}
		SharedRef<LibHac.FsSrv.Sf.IStorage> baseStorage = default(SharedRef<LibHac.FsSrv.Sf.IStorage>);
		try
		{
			sdCardManager = sharedRef.Get.OpenStorage(ref baseStorage.Ref, 0uL);
			if (sdCardManager.IsFailure())
			{
				return sdCardManager.Miss();
			}
			SharedRef<LibHac.Fs.IStorage> baseStorage2 = new SharedRef<LibHac.Fs.IStorage>(new StorageServiceObjectAdapter(ref baseStorage));
			try
			{
				SdCardEventSimulator sdCardEventSimulator = service.FsSrv.Impl.GetSdCardEventSimulator();
				SharedRef<LibHac.Fs.IStorage> baseStorage3 = new SharedRef<LibHac.Fs.IStorage>(new DeviceEventSimulationStorage(ref baseStorage2, sdCardEventSimulator));
				try
				{
					using SharedRef<LibHac.Fs.IStorage> sharedRef2 = new SharedRef<LibHac.Fs.IStorage>(new SpeedEmulationStorage(ref baseStorage3, service.FsSrv));
					outStorage.SetByMove(ref sharedRef2.Ref);
					return Result.Success;
				}
				finally
				{
					((global::System.IDisposable)baseStorage3).Dispose();
				}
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

	public static Result GetCurrentSdCardHandle(this StorageService service, out StorageDeviceHandle handle)
	{
		UnsafeHelpers.SkipParamInit<StorageDeviceHandle>(out handle);
		using SharedRef<IStorageDeviceManager> sharedRef = default(SharedRef<IStorageDeviceManager>);
		Result sdCardManager = service.GetSdCardManager(ref sharedRef.Ref);
		if (sdCardManager.IsFailure())
		{
			return sdCardManager.Miss();
		}
		using SharedRef<IStorageDevice> sharedRef2 = default(SharedRef<IStorageDevice>);
		sdCardManager = sharedRef.Get.OpenDevice(ref sharedRef2.Ref, 0uL);
		if (sdCardManager.IsFailure())
		{
			return sdCardManager.Miss();
		}
		sdCardManager = sharedRef2.Get.GetHandle(out var handle2);
		if (sdCardManager.IsFailure())
		{
			return sdCardManager.Miss();
		}
		handle = new StorageDeviceHandle(handle2, StorageDevicePortId.SdCard);
		return Result.Success;
	}

	public static Result IsSdCardHandleValid(this StorageService service, out bool isValid, in StorageDeviceHandle handle)
	{
		UnsafeHelpers.SkipParamInit<bool>(out isValid);
		using SharedRef<IStorageDeviceManager> sharedRef = default(SharedRef<IStorageDeviceManager>);
		Result sdCardManager = service.GetSdCardManager(ref sharedRef.Ref);
		if (sdCardManager.IsFailure())
		{
			return sdCardManager.Miss();
		}
		return sharedRef.Get.IsHandleValid(out isValid, handle.Value);
	}

	public static Result InvalidateSdCard(this StorageService service)
	{
		using SharedRef<IStorageDeviceManager> sharedRef = default(SharedRef<IStorageDeviceManager>);
		Result sdCardManager = service.GetSdCardManager(ref sharedRef.Ref);
		if (sdCardManager.IsFailure())
		{
			return sdCardManager.Miss();
		}
		return sharedRef.Get.Invalidate();
	}

	public static Result IsSdCardInserted(this StorageService service, out bool isInserted)
	{
		UnsafeHelpers.SkipParamInit<bool>(out isInserted);
		using SharedRef<IStorageDeviceManager> sharedRef = default(SharedRef<IStorageDeviceManager>);
		Result sdCardManager = service.GetSdCardManager(ref sharedRef.Ref);
		if (sdCardManager.IsFailure())
		{
			return sdCardManager.Miss();
		}
		sdCardManager = sharedRef.Get.IsInserted(out var isInserted2);
		if (sdCardManager.IsFailure())
		{
			return sdCardManager.Miss();
		}
		isInserted = service.FsSrv.Impl.GetSdCardEventSimulator().FilterDetectionState(isInserted2);
		return Result.Success;
	}

	public static Result GetSdCardSpeedMode(this StorageService service, out SdCardSpeedMode speedMode)
	{
		UnsafeHelpers.SkipParamInit<SdCardSpeedMode>(out speedMode);
		using SharedRef<IStorageDeviceOperator> sharedRef = default(SharedRef<IStorageDeviceOperator>);
		Result sdCardOperator = service.GetSdCardOperator(ref sharedRef.Ref);
		if (sdCardOperator.IsFailure())
		{
			return sdCardOperator.Miss();
		}
		SpeedMode value = default(SpeedMode);
		global::System.Runtime.CompilerServices.Unsafe.SkipInit<SpeedMode>(ref value);
		OutBuffer buffer = OutBuffer.FromStruct(ref value);
		int operationId = MakeOperationId(SdCardOperationIdValue.GetSpeedMode);
		sdCardOperator = sharedRef.Get.OperateOut(out var _, buffer, operationId);
		if (sdCardOperator.IsFailure())
		{
			return sdCardOperator.Miss();
		}
		speedMode = value switch
		{
			SpeedMode.SdCardIdentification => SdCardSpeedMode.Identification, 
			SpeedMode.SdCardDefaultSpeed => SdCardSpeedMode.DefaultSpeed, 
			SpeedMode.SdCardHighSpeed => SdCardSpeedMode.HighSpeed, 
			SpeedMode.SdCardSdr12 => SdCardSpeedMode.Sdr12, 
			SpeedMode.SdCardSdr25 => SdCardSpeedMode.Sdr25, 
			SpeedMode.SdCardSdr50 => SdCardSpeedMode.Sdr50, 
			SpeedMode.SdCardSdr104 => SdCardSpeedMode.Sdr104, 
			SpeedMode.SdCardDdr50 => SdCardSpeedMode.Ddr50, 
			_ => SdCardSpeedMode.Unknown, 
		};
		return Result.Success;
	}

	public static Result GetSdCardCid(this StorageService service, global::System.Span<byte> cidBuffer)
	{
		using SharedRef<IStorageDeviceOperator> sharedRef = default(SharedRef<IStorageDeviceOperator>);
		Result sdCardOperator = service.GetSdCardOperator(ref sharedRef.Ref);
		if (sdCardOperator.IsFailure())
		{
			return sdCardOperator.Miss();
		}
		int operationId = MakeOperationId(SdCardOperationIdValue.GetCid);
		OutBuffer buffer = new OutBuffer(cidBuffer);
		long bytesWritten;
		return sharedRef.Get.OperateOut(out bytesWritten, buffer, operationId);
	}

	public static Result GetSdCardUserAreaNumSectors(this StorageService service, out uint count)
	{
		UnsafeHelpers.SkipParamInit<uint>(out count);
		using SharedRef<IStorageDeviceOperator> sharedRef = default(SharedRef<IStorageDeviceOperator>);
		Result sdCardOperator = service.GetSdCardOperator(ref sharedRef.Ref);
		if (sdCardOperator.IsFailure())
		{
			return sdCardOperator.Miss();
		}
		int operationId = MakeOperationId(SdCardOperationIdValue.GetUserAreaNumSectors);
		OutBuffer buffer = OutBuffer.FromStruct<uint>(ref count);
		long bytesWritten;
		return sharedRef.Get.OperateOut(out bytesWritten, buffer, operationId);
	}

	public static Result GetSdCardUserAreaSize(this StorageService service, out long size)
	{
		UnsafeHelpers.SkipParamInit<long>(out size);
		using SharedRef<IStorageDeviceOperator> sharedRef = default(SharedRef<IStorageDeviceOperator>);
		Result sdCardOperator = service.GetSdCardOperator(ref sharedRef.Ref);
		if (sdCardOperator.IsFailure())
		{
			return sdCardOperator.Miss();
		}
		int operationId = MakeOperationId(SdCardOperationIdValue.GetUserAreaSize);
		OutBuffer buffer = OutBuffer.FromStruct<long>(ref size);
		long bytesWritten;
		return sharedRef.Get.OperateOut(out bytesWritten, buffer, operationId);
	}

	public static Result GetSdCardProtectedAreaNumSectors(this StorageService service, out uint count)
	{
		UnsafeHelpers.SkipParamInit<uint>(out count);
		using SharedRef<IStorageDeviceOperator> sharedRef = default(SharedRef<IStorageDeviceOperator>);
		Result sdCardOperator = service.GetSdCardOperator(ref sharedRef.Ref);
		if (sdCardOperator.IsFailure())
		{
			return sdCardOperator.Miss();
		}
		int operationId = MakeOperationId(SdCardOperationIdValue.GetProtectedAreaNumSectors);
		OutBuffer buffer = OutBuffer.FromStruct<uint>(ref count);
		long bytesWritten;
		return sharedRef.Get.OperateOut(out bytesWritten, buffer, operationId);
	}

	public static Result GetSdCardProtectedAreaSize(this StorageService service, out long size)
	{
		UnsafeHelpers.SkipParamInit<long>(out size);
		using SharedRef<IStorageDeviceOperator> sharedRef = default(SharedRef<IStorageDeviceOperator>);
		Result sdCardOperator = service.GetSdCardOperator(ref sharedRef.Ref);
		if (sdCardOperator.IsFailure())
		{
			return sdCardOperator.Miss();
		}
		int operationId = MakeOperationId(SdCardOperationIdValue.GetProtectedAreaSize);
		OutBuffer buffer = OutBuffer.FromStruct<long>(ref size);
		long bytesWritten;
		return sharedRef.Get.OperateOut(out bytesWritten, buffer, operationId);
	}

	public static Result GetAndClearSdCardErrorInfo(this StorageService service, out StorageErrorInfo errorInfo, out long logSize, global::System.Span<byte> logBuffer)
	{
		UnsafeHelpers.SkipParamInit<StorageErrorInfo, long>(out errorInfo, out logSize);
		using SharedRef<IStorageDeviceOperator> sharedRef = default(SharedRef<IStorageDeviceOperator>);
		Result sdCardManagerOperator = service.GetSdCardManagerOperator(ref sharedRef.Ref);
		if (sdCardManagerOperator.IsFailure())
		{
			return sdCardManagerOperator.Miss();
		}
		OutBuffer buffer = OutBuffer.FromStruct(ref errorInfo);
		OutBuffer buffer2 = new OutBuffer(logBuffer);
		int operationId = MakeOperationId(SdCardManagerOperationIdValue.GetAndClearErrorInfo);
		long bytesWrittenBuffer;
		return sharedRef.Get.OperateOut2(out bytesWrittenBuffer, buffer, out logSize, buffer2, operationId);
	}

	public static Result OpenSdCardDetectionEvent(this StorageService service, ref SharedRef<IEventNotifier> outEventNotifier)
	{
		using SharedRef<IStorageDeviceManager> sharedRef = default(SharedRef<IStorageDeviceManager>);
		Result sdCardManager = service.GetSdCardManager(ref sharedRef.Ref);
		if (sdCardManager.IsFailure())
		{
			return sdCardManager.Miss();
		}
		return sharedRef.Get.OpenDetectionEvent(ref outEventNotifier);
	}

	public static Result SimulateSdCardDetectionEventSignaled(this StorageService service)
	{
		using SharedRef<IStorageDeviceOperator> sharedRef = default(SharedRef<IStorageDeviceOperator>);
		Result sdCardManagerOperator = service.GetSdCardManagerOperator(ref sharedRef.Ref);
		if (sdCardManagerOperator.IsFailure())
		{
			return sdCardManagerOperator.Miss();
		}
		return sharedRef.Get.Operate(MakeOperationId(SdCardManagerOperationIdValue.SimulateDetectionEventSignaled));
	}

	public static Result SuspendSdCardControl(this StorageService service)
	{
		using SharedRef<IStorageDeviceOperator> sharedRef = default(SharedRef<IStorageDeviceOperator>);
		Result sdCardManagerOperator = service.GetSdCardManagerOperator(ref sharedRef.Ref);
		if (sdCardManagerOperator.IsFailure())
		{
			return sdCardManagerOperator.Miss();
		}
		return sharedRef.Get.Operate(MakeOperationId(SdCardManagerOperationIdValue.SuspendControl));
	}

	public static Result ResumeSdCardControl(this StorageService service)
	{
		using SharedRef<IStorageDeviceOperator> sharedRef = default(SharedRef<IStorageDeviceOperator>);
		Result sdCardManagerOperator = service.GetSdCardManagerOperator(ref sharedRef.Ref);
		if (sdCardManagerOperator.IsFailure())
		{
			return sdCardManagerOperator.Miss();
		}
		return sharedRef.Get.Operate(MakeOperationId(SdCardManagerOperationIdValue.ResumeControl));
	}
}
