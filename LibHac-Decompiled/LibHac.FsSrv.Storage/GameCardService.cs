using System;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Impl;
using LibHac.FsSrv.Impl;
using LibHac.FsSrv.Sf;
using LibHac.FsSrv.Storage.Sf;
using LibHac.Gc;
using LibHac.GcSrv;
using LibHac.Os;
using LibHac.Sf;

namespace LibHac.FsSrv.Storage;

/// <summary>
/// Contains functions for interacting with the game card storage device.
/// </summary>
/// <remarks>Based on nnSdk 16.2.0 (FS 16.0.0)</remarks>
internal static class GameCardService
{
	private static ulong MakeAttributeId(OpenGameCardAttribute attribute)
	{
		return (ulong)attribute;
	}

	private static int MakeOperationId(GameCardManagerOperationIdValue operation)
	{
		return (int)operation;
	}

	private static int MakeOperationId(GameCardOperationIdValue operation)
	{
		return (int)operation;
	}

	private static Result GetGameCardManager(this StorageService service, ref SharedRef<IStorageDeviceManager> outManager)
	{
		return service.CreateStorageDeviceManager(ref outManager, StorageDevicePortId.GameCard);
	}

	private static Result OpenAndCacheGameCardDevice(this StorageService service, ref SharedRef<IStorageDevice> outStorageDevice, OpenGameCardAttribute attribute)
	{
		using SharedRef<IStorageDeviceManager> sharedRef = default(SharedRef<IStorageDeviceManager>);
		Result gameCardManager = service.GetGameCardManager(ref sharedRef.Ref);
		if (gameCardManager.IsFailure())
		{
			return gameCardManager.Miss();
		}
		ref GameCardServiceGlobals gameCardService = ref service.Globals.GameCardService;
		SharedRef<IStorageDevice> other = default(SharedRef<IStorageDevice>);
		try
		{
			ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref gameCardService.StorageDeviceMutex);
			try
			{
				gameCardManager = sharedRef.Get.OpenDevice(ref other.Ref, MakeAttributeId(attribute));
				if (gameCardManager.IsFailure())
				{
					return gameCardManager.Miss();
				}
				gameCardService.CachedStorageDevice.SetByCopy(ref other);
				outStorageDevice.SetByCopy(ref other);
				return Result.Success;
			}
			finally
			{
				scopedLock.Dispose();
			}
		}
		finally
		{
			((global::System.IDisposable)other).Dispose();
		}
	}

	private static Result GetGameCardManagerOperator(this StorageService service, ref SharedRef<IStorageDeviceOperator> outDeviceOperator)
	{
		using SharedRef<IStorageDeviceManager> sharedRef = default(SharedRef<IStorageDeviceManager>);
		Result gameCardManager = service.GetGameCardManager(ref sharedRef.Ref);
		if (gameCardManager.IsFailure())
		{
			return gameCardManager.Miss();
		}
		return sharedRef.Get.OpenOperator(ref outDeviceOperator);
	}

	private static Result GetGameCardOperator(this StorageService service, ref SharedRef<IStorageDeviceOperator> outDeviceOperator, OpenGameCardAttribute attribute)
	{
		using SharedRef<IStorageDevice> sharedRef = default(SharedRef<IStorageDevice>);
		Result result = service.OpenAndCacheGameCardDevice(ref sharedRef.Ref, attribute);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return sharedRef.Get.OpenOperator(ref outDeviceOperator.Ref);
	}

	private static Result GetGameCardOperator(this StorageService service, ref SharedRef<IStorageDeviceOperator> outDeviceOperator)
	{
		ref GameCardServiceGlobals gameCardService = ref service.Globals.GameCardService;
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref gameCardService.StorageDeviceMutex);
		try
		{
			if (gameCardService.CachedStorageDevice.HasValue)
			{
				return gameCardService.CachedStorageDevice.Get.OpenOperator(ref outDeviceOperator);
			}
		}
		finally
		{
			scopedLock.Dispose();
		}
		return service.GetGameCardOperator(ref outDeviceOperator, OpenGameCardAttribute.ReadOnly);
	}

	public static Result OpenGameCardStorage(this StorageService service, ref SharedRef<LibHac.Fs.IStorage> outStorage, OpenGameCardAttribute attribute, uint handle)
	{
		using SharedRef<IStorageDevice> sharedRef = default(SharedRef<IStorageDevice>);
		Result result = service.OpenAndCacheGameCardDevice(ref sharedRef.Ref, attribute);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = service.GetCurrentGameCardHandle(out var outHandle);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (outHandle.Value != handle)
		{
			if ((ulong)attribute <= 2uL)
			{
				switch (attribute)
				{
				case OpenGameCardAttribute.ReadOnly:
					return ResultFs.GameCardFsCheckHandleInCreateReadOnlyFailure.Log();
				case OpenGameCardAttribute.SecureReadOnly:
					return ResultFs.GameCardFsCheckHandleInCreateSecureReadOnlyFailure.Log();
				case OpenGameCardAttribute.WriteOnly:
					goto IL_00b0;
				}
			}
			return ResultFs.GameCardFsFailure.Log();
		}
		goto IL_00b0;
		IL_00b0:
		SharedRef<LibHac.Fs.IStorage> baseStorage = new SharedRef<LibHac.Fs.IStorage>(new StorageServiceObjectAdapter(ref sharedRef.Ref));
		try
		{
			using SharedRef<DeviceEventSimulationStorage> sharedRef2 = new SharedRef<DeviceEventSimulationStorage>(new DeviceEventSimulationStorage(ref baseStorage, service.FsSrv.Impl.GetGameCardEventSimulator()));
			outStorage.SetByMove(ref sharedRef2.Ref);
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)baseStorage).Dispose();
		}
	}

	public static Result GetCurrentGameCardHandle(this StorageService service, out StorageDeviceHandle outHandle)
	{
		UnsafeHelpers.SkipParamInit<StorageDeviceHandle>(out outHandle);
		ref GameCardServiceGlobals gameCardService = ref service.Globals.GameCardService;
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref gameCardService.StorageDeviceMutex);
		try
		{
			if (gameCardService.CachedStorageDevice.HasValue)
			{
				uint handle;
				Result handle2 = gameCardService.CachedStorageDevice.Get.GetHandle(out handle);
				if (handle2.IsFailure())
				{
					return handle2.Miss();
				}
				outHandle = new StorageDeviceHandle(handle, StorageDevicePortId.GameCard);
				return Result.Success;
			}
		}
		finally
		{
			scopedLock.Dispose();
		}
		using SharedRef<IStorageDevice> sharedRef = default(SharedRef<IStorageDevice>);
		Result result = service.OpenAndCacheGameCardDevice(ref sharedRef.Ref, OpenGameCardAttribute.ReadOnly);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = sharedRef.Get.GetHandle(out var handle3);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		outHandle = new StorageDeviceHandle(handle3, StorageDevicePortId.GameCard);
		return Result.Success;
	}

	public static Result IsGameCardHandleValid(this StorageService service, out bool isValid, in StorageDeviceHandle handle)
	{
		UnsafeHelpers.SkipParamInit<bool>(out isValid);
		using SharedRef<IStorageDeviceManager> sharedRef = default(SharedRef<IStorageDeviceManager>);
		Result gameCardManager = service.GetGameCardManager(ref sharedRef.Ref);
		if (gameCardManager.IsFailure())
		{
			return gameCardManager.Miss();
		}
		return sharedRef.Get.IsHandleValid(out isValid, handle.Value);
	}

	public static Result IsGameCardInserted(this StorageService service, out bool outIsInserted)
	{
		UnsafeHelpers.SkipParamInit<bool>(out outIsInserted);
		using SharedRef<IStorageDeviceManager> sharedRef = default(SharedRef<IStorageDeviceManager>);
		Result gameCardManager = service.GetGameCardManager(ref sharedRef.Ref);
		if (gameCardManager.IsFailure())
		{
			return gameCardManager.Miss();
		}
		gameCardManager = sharedRef.Get.IsInserted(out var isInserted);
		if (gameCardManager.IsFailure())
		{
			return gameCardManager.Miss();
		}
		outIsInserted = service.FsSrv.Impl.GetGameCardEventSimulator().FilterDetectionState(isInserted);
		return Result.Success;
	}

	public static Result EraseGameCard(this StorageService service, uint gameCardSize, ulong romAreaStartPageAddress)
	{
		using SharedRef<IStorageDeviceOperator> sharedRef = default(SharedRef<IStorageDeviceOperator>);
		Result gameCardOperator = service.GetGameCardOperator(ref sharedRef.Ref);
		if (gameCardOperator.IsFailure())
		{
			return gameCardOperator.Miss();
		}
		InBuffer buffer = InBuffer.FromStruct<ulong>(ref romAreaStartPageAddress);
		int operationId = MakeOperationId(GameCardOperationIdValue.EraseGameCard);
		return sharedRef.Get.OperateIn(buffer, 0L, gameCardSize, operationId);
	}

	public static Result GetInitializationResult(this StorageService service)
	{
		using SharedRef<IStorageDeviceOperator> sharedRef = default(SharedRef<IStorageDeviceOperator>);
		Result gameCardManagerOperator = service.GetGameCardManagerOperator(ref sharedRef.Ref);
		if (gameCardManagerOperator.IsFailure())
		{
			return gameCardManagerOperator.Miss();
		}
		int operationId = MakeOperationId(GameCardManagerOperationIdValue.GetInitializationResult);
		return sharedRef.Get.Operate(operationId);
	}

	public static Result GetGameCardStatus(this StorageService service, out GameCardStatus outGameCardStatus, uint handle)
	{
		UnsafeHelpers.SkipParamInit<GameCardStatus>(out outGameCardStatus);
		using SharedRef<IStorageDeviceOperator> sharedRef = default(SharedRef<IStorageDeviceOperator>);
		Result gameCardOperator = service.GetGameCardOperator(ref sharedRef.Ref);
		if (gameCardOperator.IsFailure())
		{
			return gameCardOperator.Miss();
		}
		StorageDeviceHandle handle2 = new StorageDeviceHandle(handle, StorageDevicePortId.GameCard);
		gameCardOperator = service.IsGameCardHandleValid(out var isValid, in handle2);
		if (gameCardOperator.IsFailure())
		{
			return gameCardOperator.Miss();
		}
		if (!isValid)
		{
			return ResultFs.GameCardFsCheckHandleInGetStatusFailure.Log();
		}
		OutBuffer buffer = OutBuffer.FromStruct(ref outGameCardStatus);
		int operationId = MakeOperationId(GameCardOperationIdValue.GetGameCardStatus);
		gameCardOperator = sharedRef.Get.OperateOut(out var _, buffer, operationId);
		if (gameCardOperator.IsFailure())
		{
			return gameCardOperator.Miss();
		}
		return Result.Success;
	}

	public static Result FinalizeGameCardLibrary(this StorageService service)
	{
		using SharedRef<IStorageDeviceOperator> sharedRef = default(SharedRef<IStorageDeviceOperator>);
		Result gameCardManagerOperator = service.GetGameCardManagerOperator(ref sharedRef.Ref);
		if (gameCardManagerOperator.IsFailure())
		{
			return gameCardManagerOperator.Miss();
		}
		int operationId = MakeOperationId(GameCardManagerOperationIdValue.Finalize);
		return sharedRef.Get.Operate(operationId);
	}

	public static Result GetGameCardDeviceCertificate(this StorageService service, global::System.Span<byte> outBuffer, uint handle)
	{
		using SharedRef<IStorageDeviceOperator> sharedRef = default(SharedRef<IStorageDeviceOperator>);
		Result gameCardOperator = service.GetGameCardOperator(ref sharedRef.Ref);
		if (gameCardOperator.IsFailure())
		{
			return gameCardOperator.Miss();
		}
		StorageDeviceHandle handle2 = new StorageDeviceHandle(handle, StorageDevicePortId.GameCard);
		gameCardOperator = service.IsGameCardHandleValid(out var isValid, in handle2);
		if (gameCardOperator.IsFailure())
		{
			return gameCardOperator.Miss();
		}
		if (!isValid)
		{
			return ResultFs.GameCardFsCheckHandleInGetDeviceCertFailure.Log();
		}
		OutBuffer buffer = new OutBuffer(outBuffer);
		int operationId = MakeOperationId(GameCardOperationIdValue.GetGameCardDeviceCertificate);
		gameCardOperator = sharedRef.Get.OperateOut(out var _, buffer, operationId);
		if (gameCardOperator.IsFailure())
		{
			return gameCardOperator.Miss();
		}
		return Result.Success;
	}

	public static Result ChallengeCardExistence(this StorageService service, global::System.Span<byte> outResponseBuffer, global::System.ReadOnlySpan<byte> challengeSeed, global::System.ReadOnlySpan<byte> challengeValue, uint handle)
	{
		using SharedRef<IStorageDeviceOperator> sharedRef = default(SharedRef<IStorageDeviceOperator>);
		Result gameCardOperator = service.GetGameCardOperator(ref sharedRef.Ref);
		if (gameCardOperator.IsFailure())
		{
			return gameCardOperator.Miss();
		}
		StorageDeviceHandle handle2 = new StorageDeviceHandle(handle, StorageDevicePortId.GameCard);
		gameCardOperator = service.IsGameCardHandleValid(out var isValid, in handle2);
		if (gameCardOperator.IsFailure())
		{
			return gameCardOperator.Miss();
		}
		if (!isValid)
		{
			return ResultFs.GameCardFsCheckHandleInChallengeCardExistence.Log();
		}
		InBuffer inBuffer = new InBuffer(challengeValue);
		InBuffer inBuffer2 = new InBuffer(challengeSeed);
		OutBuffer outBuffer = new OutBuffer(outResponseBuffer);
		int operationId = MakeOperationId(GameCardOperationIdValue.ChallengeCardExistence);
		gameCardOperator = sharedRef.Get.OperateIn2Out(out var _, outBuffer, inBuffer, inBuffer2, 0L, 0L, operationId);
		if (gameCardOperator.IsFailure())
		{
			return gameCardOperator.Miss();
		}
		return Result.Success;
	}

	public static Result GetGameCardHandle(this StorageService service, out uint outHandle)
	{
		UnsafeHelpers.SkipParamInit<uint>(out outHandle);
		using SharedRef<IStorageDeviceOperator> sharedRef = default(SharedRef<IStorageDeviceOperator>);
		Result gameCardManagerOperator = service.GetGameCardManagerOperator(ref sharedRef.Ref);
		if (gameCardManagerOperator.IsFailure())
		{
			return gameCardManagerOperator.Miss();
		}
		OutBuffer buffer = OutBuffer.FromStruct<uint>(ref outHandle);
		int operationId = MakeOperationId(GameCardManagerOperationIdValue.GetHandle);
		gameCardManagerOperator = sharedRef.Get.OperateOut(out var _, buffer, operationId);
		if (gameCardManagerOperator.IsFailure())
		{
			return gameCardManagerOperator.Miss();
		}
		ref GameCardServiceGlobals gameCardService = ref service.Globals.GameCardService;
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref gameCardService.StorageDeviceMutex);
		try
		{
			if (gameCardService.CachedStorageDevice.HasValue)
			{
				gameCardService.CachedStorageDevice.Get.GetHandle(out var handle);
				if (gameCardManagerOperator.IsFailure())
				{
					return gameCardManagerOperator.Miss();
				}
				StorageDeviceHandle handle2 = new StorageDeviceHandle(handle, StorageDevicePortId.GameCard);
				gameCardManagerOperator = service.IsGameCardHandleValid(out var isValid, in handle2);
				if (gameCardManagerOperator.IsFailure())
				{
					return gameCardManagerOperator.Miss();
				}
				if (!isValid)
				{
					gameCardService.CachedStorageDevice.Reset();
				}
			}
			return Result.Success;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public static Result GetGameCardAsicInfo(this StorageService service, out RmaInformation rmaInfo, global::System.ReadOnlySpan<byte> firmwareBuffer)
	{
		UnsafeHelpers.SkipParamInit<RmaInformation>(out rmaInfo);
		using SharedRef<IStorageDeviceOperator> sharedRef = default(SharedRef<IStorageDeviceOperator>);
		Result gameCardManagerOperator = service.GetGameCardManagerOperator(ref sharedRef.Ref);
		if (gameCardManagerOperator.IsFailure())
		{
			return gameCardManagerOperator.Miss();
		}
		InBuffer inBuffer = new InBuffer(firmwareBuffer);
		OutBuffer outBuffer = OutBuffer.FromStruct(ref rmaInfo);
		int operationId = MakeOperationId(GameCardManagerOperationIdValue.GetGameCardAsicInfo);
		gameCardManagerOperator = sharedRef.Get.OperateInOut(out var _, outBuffer, inBuffer, 0L, firmwareBuffer.Length, operationId);
		if (gameCardManagerOperator.IsFailure())
		{
			return gameCardManagerOperator.Miss();
		}
		return Result.Success;
	}

	public static Result GetGameCardIdSet(this StorageService service, out GameCardIdSet outIdSet)
	{
		UnsafeHelpers.SkipParamInit<GameCardIdSet>(out outIdSet);
		using SharedRef<IStorageDeviceOperator> sharedRef = default(SharedRef<IStorageDeviceOperator>);
		Result gameCardOperator = service.GetGameCardOperator(ref sharedRef.Ref);
		if (gameCardOperator.IsFailure())
		{
			return gameCardOperator.Miss();
		}
		OutBuffer buffer = OutBuffer.FromStruct(ref outIdSet);
		int operationId = MakeOperationId(GameCardOperationIdValue.GetGameCardIdSet);
		gameCardOperator = sharedRef.Get.OperateOut(out var _, buffer, operationId);
		if (gameCardOperator.IsFailure())
		{
			return gameCardOperator.Miss();
		}
		return Result.Success;
	}

	public static Result WriteToGameCardDirectly(this StorageService service, long offset, global::System.Span<byte> buffer)
	{
		using SharedRef<IStorageDeviceOperator> sharedRef = default(SharedRef<IStorageDeviceOperator>);
		Result gameCardManagerOperator = service.GetGameCardManagerOperator(ref sharedRef.Ref);
		if (gameCardManagerOperator.IsFailure())
		{
			return gameCardManagerOperator.Miss();
		}
		OutBuffer outBuffer = new OutBuffer(buffer);
		InBuffer inBuffer = default(InBuffer);
		int operationId = MakeOperationId(GameCardManagerOperationIdValue.WriteToGameCardDirectly);
		long bytesWritten;
		return sharedRef.Get.OperateInOut(out bytesWritten, outBuffer, inBuffer, offset, buffer.Length, operationId);
	}

	public static Result SetVerifyWriteEnableFlag(this StorageService service, bool isEnabled)
	{
		using SharedRef<IStorageDeviceOperator> sharedRef = default(SharedRef<IStorageDeviceOperator>);
		Result gameCardManagerOperator = service.GetGameCardManagerOperator(ref sharedRef.Ref);
		if (gameCardManagerOperator.IsFailure())
		{
			return gameCardManagerOperator.Miss();
		}
		InBuffer buffer = InBuffer.FromStruct<bool>(ref isEnabled);
		int operationId = MakeOperationId(GameCardManagerOperationIdValue.SetVerifyEnableFlag);
		return sharedRef.Get.OperateIn(buffer, 0L, 0L, operationId);
	}

	public static Result GetGameCardImageHash(this StorageService service, global::System.Span<byte> outBuffer, uint handle)
	{
		using SharedRef<IStorageDeviceOperator> sharedRef = default(SharedRef<IStorageDeviceOperator>);
		Result gameCardOperator = service.GetGameCardOperator(ref sharedRef.Ref);
		if (gameCardOperator.IsFailure())
		{
			return gameCardOperator.Miss();
		}
		StorageDeviceHandle handle2 = new StorageDeviceHandle(handle, StorageDevicePortId.GameCard);
		gameCardOperator = service.IsGameCardHandleValid(out var isValid, in handle2);
		if (gameCardOperator.IsFailure())
		{
			return gameCardOperator.Miss();
		}
		if (!isValid)
		{
			return ResultFs.GameCardFsCheckHandleInGetCardImageHashFailure.Log();
		}
		OutBuffer buffer = new OutBuffer(outBuffer);
		int operationId = MakeOperationId(GameCardOperationIdValue.GetGameCardImageHash);
		gameCardOperator = sharedRef.Get.OperateOut(out var _, buffer, operationId);
		if (gameCardOperator.IsFailure())
		{
			return gameCardOperator.Miss();
		}
		return Result.Success;
	}

	public static Result GetGameCardDeviceIdForProdCard(this StorageService service, global::System.Span<byte> outBuffer, global::System.ReadOnlySpan<byte> devHeaderBuffer)
	{
		using SharedRef<IStorageDeviceOperator> sharedRef = default(SharedRef<IStorageDeviceOperator>);
		Result gameCardManagerOperator = service.GetGameCardManagerOperator(ref sharedRef.Ref);
		if (gameCardManagerOperator.IsFailure())
		{
			return gameCardManagerOperator.Miss();
		}
		InBuffer inBuffer = new InBuffer(devHeaderBuffer);
		OutBuffer outBuffer2 = new OutBuffer(outBuffer);
		int operationId = MakeOperationId(GameCardManagerOperationIdValue.GetGameCardDeviceIdForProdCard);
		gameCardManagerOperator = sharedRef.Get.OperateInOut(out var _, outBuffer2, inBuffer, 0L, 0L, operationId);
		if (gameCardManagerOperator.IsFailure())
		{
			return gameCardManagerOperator.Miss();
		}
		return Result.Success;
	}

	public static Result EraseAndWriteParamDirectly(this StorageService service, global::System.ReadOnlySpan<byte> devParamBuffer)
	{
		using SharedRef<IStorageDeviceOperator> sharedRef = default(SharedRef<IStorageDeviceOperator>);
		Result gameCardManagerOperator = service.GetGameCardManagerOperator(ref sharedRef.Ref);
		if (gameCardManagerOperator.IsFailure())
		{
			return gameCardManagerOperator.Miss();
		}
		InBuffer buffer = new InBuffer(devParamBuffer);
		int operationId = MakeOperationId(GameCardManagerOperationIdValue.EraseAndWriteParamDirectly);
		return sharedRef.Get.OperateIn(buffer, 0L, devParamBuffer.Length, operationId);
	}

	public static Result ReadParamDirectly(this StorageService service, global::System.Span<byte> outDevParamBuffer)
	{
		using SharedRef<IStorageDeviceOperator> sharedRef = default(SharedRef<IStorageDeviceOperator>);
		Result gameCardManagerOperator = service.GetGameCardManagerOperator(ref sharedRef.Ref);
		if (gameCardManagerOperator.IsFailure())
		{
			return gameCardManagerOperator.Miss();
		}
		int operationId = MakeOperationId(GameCardManagerOperationIdValue.ReadParamDirectly);
		gameCardManagerOperator = sharedRef.Get.OperateOut(out var _, new OutBuffer(outDevParamBuffer), operationId);
		if (gameCardManagerOperator.IsFailure())
		{
			return gameCardManagerOperator.Miss();
		}
		return Result.Success;
	}

	public static Result ForceEraseGameCard(this StorageService service)
	{
		using SharedRef<IStorageDeviceOperator> sharedRef = default(SharedRef<IStorageDeviceOperator>);
		Result gameCardManagerOperator = service.GetGameCardManagerOperator(ref sharedRef.Ref);
		if (gameCardManagerOperator.IsFailure())
		{
			return gameCardManagerOperator.Miss();
		}
		int operationId = MakeOperationId(GameCardManagerOperationIdValue.ForceErase);
		return sharedRef.Get.Operate(operationId);
	}

	public static Result GetGameCardErrorInfo(this StorageService service, out GameCardErrorInfo errorInfo)
	{
		UnsafeHelpers.SkipParamInit<GameCardErrorInfo>(out errorInfo);
		using SharedRef<IStorageDeviceOperator> sharedRef = default(SharedRef<IStorageDeviceOperator>);
		Result gameCardManagerOperator = service.GetGameCardManagerOperator(ref sharedRef.Ref);
		if (gameCardManagerOperator.IsFailure())
		{
			return gameCardManagerOperator.Miss();
		}
		OutBuffer buffer = OutBuffer.FromStruct(ref errorInfo);
		int operationId = MakeOperationId(GameCardManagerOperationIdValue.GetGameCardErrorInfo);
		gameCardManagerOperator = sharedRef.Get.OperateOut(out var _, buffer, operationId);
		if (gameCardManagerOperator.IsFailure())
		{
			return gameCardManagerOperator.Miss();
		}
		return Result.Success;
	}

	public static Result GetGameCardErrorReportInfo(this StorageService service, out GameCardErrorReportInfo errorReportInfo)
	{
		UnsafeHelpers.SkipParamInit<GameCardErrorReportInfo>(out errorReportInfo);
		using SharedRef<IStorageDeviceOperator> sharedRef = default(SharedRef<IStorageDeviceOperator>);
		Result gameCardManagerOperator = service.GetGameCardManagerOperator(ref sharedRef.Ref);
		if (gameCardManagerOperator.IsFailure())
		{
			return gameCardManagerOperator.Miss();
		}
		OutBuffer buffer = OutBuffer.FromStruct(ref errorReportInfo);
		int operationId = MakeOperationId(GameCardManagerOperationIdValue.GetGameCardErrorReportInfo);
		gameCardManagerOperator = sharedRef.Get.OperateOut(out var _, buffer, operationId);
		if (gameCardManagerOperator.IsFailure())
		{
			return gameCardManagerOperator.Miss();
		}
		return Result.Success;
	}

	public static Result GetGameCardDeviceId(this StorageService service, global::System.Span<byte> outBuffer)
	{
		using SharedRef<IStorageDeviceOperator> sharedRef = default(SharedRef<IStorageDeviceOperator>);
		Result gameCardOperator = service.GetGameCardOperator(ref sharedRef.Ref);
		if (gameCardOperator.IsFailure())
		{
			return gameCardOperator.Miss();
		}
		OutBuffer buffer = new OutBuffer(outBuffer);
		int operationId = MakeOperationId(GameCardOperationIdValue.GetGameCardDeviceId);
		gameCardOperator = sharedRef.Get.OperateOut(out var _, buffer, operationId);
		if (gameCardOperator.IsFailure())
		{
			return gameCardOperator.Miss();
		}
		return Result.Success;
	}

	public static bool IsGameCardActivationValid(this StorageService service, uint handle)
	{
		using SharedRef<IStorageDeviceOperator> sharedRef = default(SharedRef<IStorageDeviceOperator>);
		Result gameCardManagerOperator = service.GetGameCardManagerOperator(ref sharedRef.Ref);
		if (gameCardManagerOperator.IsFailure())
		{
			return Result.ConvertResultToReturnType<bool>(gameCardManagerOperator);
		}
		bool value = false;
		InBuffer inBuffer = InBuffer.FromStruct<uint>(ref handle);
		OutBuffer outBuffer = OutBuffer.FromStruct<bool>(ref value);
		int operationId = MakeOperationId(GameCardManagerOperationIdValue.IsGameCardActivationValid);
		gameCardManagerOperator = sharedRef.Get.OperateInOut(out var _, outBuffer, inBuffer, 0L, 0L, operationId);
		if (gameCardManagerOperator.IsFailure())
		{
			return Result.ConvertResultToReturnType<bool>(gameCardManagerOperator);
		}
		return value;
	}

	public static Result OpenGameCardDetectionEvent(this StorageService service, ref SharedRef<IEventNotifier> outEventNotifier)
	{
		using SharedRef<IStorageDeviceManager> sharedRef = default(SharedRef<IStorageDeviceManager>);
		Result gameCardManager = service.GetGameCardManager(ref sharedRef.Ref);
		if (gameCardManager.IsFailure())
		{
			return gameCardManager.Miss();
		}
		return sharedRef.Get.OpenDetectionEvent(ref outEventNotifier);
	}

	public static Result SimulateGameCardDetectionEventSignaled(this StorageService service)
	{
		using SharedRef<IStorageDeviceOperator> sharedRef = default(SharedRef<IStorageDeviceOperator>);
		Result gameCardManagerOperator = service.GetGameCardManagerOperator(ref sharedRef.Ref);
		if (gameCardManagerOperator.IsFailure())
		{
			return gameCardManagerOperator.Miss();
		}
		int operationId = MakeOperationId(GameCardManagerOperationIdValue.SimulateDetectionEventSignaled);
		return sharedRef.Get.Operate(operationId);
	}
}
