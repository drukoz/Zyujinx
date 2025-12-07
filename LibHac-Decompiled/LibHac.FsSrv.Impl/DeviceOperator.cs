using System;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.FsSrv.Sf;
using LibHac.FsSrv.Storage;
using LibHac.FsSystem;
using LibHac.Gc;
using LibHac.Sdmmc;
using LibHac.SdmmcSrv;
using LibHac.Sf;
using LibHac.Util;

namespace LibHac.FsSrv.Impl;

/// <summary>
/// Verifies permissions for <see cref="T:LibHac.FsSrv.Sf.IDeviceOperator" /> calls and forwards them
/// to the appropriate <see cref="N:LibHac.FsSrv.Storage" /> functions.
/// </summary>
/// <remarks>Based on nnSdk 14.3.0</remarks>
public class DeviceOperator : IDeviceOperator, global::System.IDisposable
{
	private AccessControl _accessControl;

	private ulong _processId;

	private FileSystemServer _fsServer;

	public DeviceOperator(FileSystemServer fsServer, AccessControl accessControl, ulong processId)
	{
		_accessControl = accessControl;
		_processId = processId;
		_fsServer = fsServer;
	}

	public void Dispose()
	{
	}

	private static global::System.Span<byte> GetSpan(OutBuffer buffer, long size)
	{
		return buffer.Buffer.Slice(0, (int)size);
	}

	private static global::System.ReadOnlySpan<byte> GetSpan(InBuffer buffer, long size)
	{
		return buffer.Buffer.Slice(0, (int)size);
	}

	public Result IsSdCardInserted(out bool outIsInserted)
	{
		return _fsServer.Storage.IsSdCardInserted(out outIsInserted).Ret();
	}

	public Result GetSdCardCid(OutBuffer outBuffer, long outBufferSize)
	{
		if (outBuffer.Size < outBufferSize)
		{
			return ResultFs.InvalidSize.Log();
		}
		return _fsServer.Storage.GetSdCardCid(GetSpan(outBuffer, outBufferSize)).Ret();
	}

	public Result GetSdCardSpeedMode(out long outSpeedMode)
	{
		UnsafeHelpers.SkipParamInit<long>(out outSpeedMode);
		SdCardSpeedMode speedMode;
		Result sdCardSpeedMode = _fsServer.Storage.GetSdCardSpeedMode(out speedMode);
		if (sdCardSpeedMode.IsFailure())
		{
			return sdCardSpeedMode.Miss();
		}
		outSpeedMode = (long)speedMode;
		return Result.Success;
	}

	public Result GetSdCardUserAreaSize(out long outSize)
	{
		UnsafeHelpers.SkipParamInit<long>(out outSize);
		long size;
		Result sdCardUserAreaSize = _fsServer.Storage.GetSdCardUserAreaSize(out size);
		if (sdCardUserAreaSize.IsFailure())
		{
			return sdCardUserAreaSize.Miss();
		}
		outSize = size;
		return Result.Success;
	}

	public Result GetSdCardProtectedAreaSize(out long outSize)
	{
		UnsafeHelpers.SkipParamInit<long>(out outSize);
		long size;
		Result sdCardProtectedAreaSize = _fsServer.Storage.GetSdCardProtectedAreaSize(out size);
		if (sdCardProtectedAreaSize.IsFailure())
		{
			return sdCardProtectedAreaSize.Miss();
		}
		outSize = size;
		return Result.Success;
	}

	public Result GetAndClearSdCardErrorInfo(out StorageErrorInfo outStorageErrorInfo, out long outLogSize, OutBuffer logBuffer, long logBufferSize)
	{
		UnsafeHelpers.SkipParamInit<StorageErrorInfo, long>(out outStorageErrorInfo, out outLogSize);
		if (logBuffer.Size < logBufferSize)
		{
			return ResultFs.InvalidSize.Log();
		}
		StorageErrorInfo errorInfo;
		long logSize;
		Result andClearSdCardErrorInfo = _fsServer.Storage.GetAndClearSdCardErrorInfo(out errorInfo, out logSize, GetSpan(logBuffer, logBufferSize));
		if (andClearSdCardErrorInfo.IsFailure())
		{
			return andClearSdCardErrorInfo.Miss();
		}
		outStorageErrorInfo = errorInfo;
		outLogSize = logSize;
		return Result.Success;
	}

	public Result GetMmcCid(OutBuffer outBuffer, long outBufferSize)
	{
		if (outBuffer.Size < outBufferSize)
		{
			return ResultFs.InvalidSize.Log();
		}
		return _fsServer.Storage.GetMmcCid(GetSpan(outBuffer, outBufferSize));
	}

	public Result GetMmcSpeedMode(out long outSpeedMode)
	{
		UnsafeHelpers.SkipParamInit<long>(out outSpeedMode);
		MmcSpeedMode speedMode;
		Result mmcSpeedMode = _fsServer.Storage.GetMmcSpeedMode(out speedMode);
		if (mmcSpeedMode.IsFailure())
		{
			return mmcSpeedMode.Miss();
		}
		outSpeedMode = (long)speedMode;
		return Result.Success;
	}

	public Result EraseMmc(uint partitionId)
	{
		if (!_accessControl.CanCall(OperationType.EraseMmc))
		{
			return ResultFs.PermissionDenied.Log();
		}
		return _fsServer.Storage.EraseMmc((LibHac.Fs.MmcPartition)partitionId).Ret();
	}

	public Result GetMmcPartitionSize(out long outSize, uint partitionId)
	{
		UnsafeHelpers.SkipParamInit<long>(out outSize);
		long size;
		Result mmcPartitionSize = _fsServer.Storage.GetMmcPartitionSize(out size, (LibHac.Fs.MmcPartition)partitionId);
		if (mmcPartitionSize.IsFailure())
		{
			return mmcPartitionSize.Miss();
		}
		outSize = size;
		return Result.Success;
	}

	public Result GetMmcPatrolCount(out uint outCount)
	{
		UnsafeHelpers.SkipParamInit<uint>(out outCount);
		uint count;
		Result mmcPatrolCount = _fsServer.Storage.GetMmcPatrolCount(out count);
		if (mmcPatrolCount.IsFailure())
		{
			return mmcPatrolCount.Miss();
		}
		outCount = count;
		return Result.Success;
	}

	public Result GetAndClearMmcErrorInfo(out StorageErrorInfo outStorageErrorInfo, out long outLogSize, OutBuffer logBuffer, long logBufferSize)
	{
		UnsafeHelpers.SkipParamInit<StorageErrorInfo, long>(out outStorageErrorInfo, out outLogSize);
		if (logBuffer.Size < logBufferSize)
		{
			return ResultFs.InvalidSize.Log();
		}
		StorageErrorInfo errorInfo;
		long logSize;
		Result andClearMmcErrorInfo = _fsServer.Storage.GetAndClearMmcErrorInfo(out errorInfo, out logSize, GetSpan(logBuffer, logBufferSize));
		if (andClearMmcErrorInfo.IsFailure())
		{
			return andClearMmcErrorInfo.Miss();
		}
		outStorageErrorInfo = errorInfo;
		outLogSize = logSize;
		return Result.Success;
	}

	public Result GetMmcExtendedCsd(OutBuffer outBuffer, long outBufferSize)
	{
		if (outBuffer.Size < outBufferSize)
		{
			return ResultFs.InvalidSize.Log();
		}
		return _fsServer.Storage.GetMmcExtendedCsd(GetSpan(outBuffer, outBufferSize)).Ret();
	}

	public Result SuspendMmcPatrol()
	{
		if (!_accessControl.CanCall(OperationType.ControlMmcPatrol))
		{
			return ResultFs.PermissionDenied.Log();
		}
		return _fsServer.Storage.SuspendMmcPatrol().Ret();
	}

	public Result ResumeMmcPatrol()
	{
		if (!_accessControl.CanCall(OperationType.ControlMmcPatrol))
		{
			return ResultFs.PermissionDenied.Log();
		}
		return _fsServer.Storage.ResumeMmcPatrol().Ret();
	}

	public Result IsGameCardInserted(out bool outIsInserted)
	{
		UnsafeHelpers.SkipParamInit<bool>(out outIsInserted);
		bool outIsInserted2;
		Result result = _fsServer.Storage.IsGameCardInserted(out outIsInserted2);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		outIsInserted = outIsInserted2;
		return Result.Success;
	}

	public Result EraseGameCard(uint gameCardSize, ulong romAreaStartPageAddress)
	{
		if (!_accessControl.GetAccessibilityFor(AccessibilityType.OpenGameCardStorage).CanWrite)
		{
			return ResultFs.PermissionDenied.Log();
		}
		return _fsServer.Storage.EraseGameCard(gameCardSize, romAreaStartPageAddress).Ret();
	}

	public Result GetGameCardHandle(out uint outHandle)
	{
		UnsafeHelpers.SkipParamInit<uint>(out outHandle);
		Result initializationResult = _fsServer.Storage.GetInitializationResult();
		if (initializationResult.IsFailure())
		{
			return initializationResult.Miss();
		}
		_fsServer.Storage.IsGameCardInserted(out var outIsInserted).IgnoreResult();
		if (!outIsInserted)
		{
			return ResultFs.GameCardFsGetHandleFailure.Log();
		}
		initializationResult = _fsServer.Storage.GetGameCardHandle(out var outHandle2);
		if (initializationResult.IsFailure())
		{
			return initializationResult.Miss();
		}
		outHandle = outHandle2;
		return Result.Success;
	}

	public Result GetGameCardUpdatePartitionInfo(out uint outCupVersion, out ulong outCupId, uint handle)
	{
		UnsafeHelpers.SkipParamInit<uint, ulong>(out outCupVersion, out outCupId);
		GameCardStatus outGameCardStatus;
		Result gameCardStatus = _fsServer.Storage.GetGameCardStatus(out outGameCardStatus, handle);
		if (gameCardStatus.IsFailure())
		{
			return gameCardStatus.Miss();
		}
		outCupVersion = outGameCardStatus.CupVersion;
		outCupId = outGameCardStatus.CupId;
		return Result.Success;
	}

	public Result FinalizeGameCardDriver()
	{
		if (!_accessControl.CanCall(OperationType.FinalizeGameCardDriver))
		{
			return ResultFs.PermissionDenied.Log();
		}
		_fsServer.Storage.FinalizeGameCardLibrary().IgnoreResult();
		return Result.Success;
	}

	public Result GetGameCardAttribute(out byte outAttribute, uint handle)
	{
		UnsafeHelpers.SkipParamInit<byte>(out outAttribute);
		GameCardStatus outGameCardStatus;
		Result gameCardStatus = _fsServer.Storage.GetGameCardStatus(out outGameCardStatus, handle);
		if (gameCardStatus.IsFailure())
		{
			return gameCardStatus.Miss();
		}
		outAttribute = outGameCardStatus.Flags;
		return Result.Success;
	}

	public Result GetGameCardCompatibilityType(out byte outCompatibilityType, uint handle)
	{
		UnsafeHelpers.SkipParamInit<byte>(out outCompatibilityType);
		GameCardStatus outGameCardStatus;
		Result gameCardStatus = _fsServer.Storage.GetGameCardStatus(out outGameCardStatus, handle);
		if (gameCardStatus.IsFailure())
		{
			return gameCardStatus.Miss();
		}
		outCompatibilityType = outGameCardStatus.CompatibilityType;
		return Result.Success;
	}

	public Result GetGameCardDeviceCertificate(OutBuffer outBuffer, long outBufferSize, uint handle)
	{
		if (!_accessControl.CanCall(OperationType.GetGameCardDeviceCertificate))
		{
			return ResultFs.PermissionDenied.Log();
		}
		if (outBuffer.Size < outBufferSize)
		{
			return ResultFs.InvalidSize.Log();
		}
		return _fsServer.Storage.GetGameCardDeviceCertificate(GetSpan(outBuffer, outBufferSize), handle).Ret();
	}

	public Result ChallengeCardExistence(OutBuffer outResponseBuffer, InBuffer challengeSeedBuffer, InBuffer challengeValueBuffer, uint handle)
	{
		if (!_accessControl.CanCall(OperationType.ChallengeCardExistence))
		{
			return ResultFs.PermissionDenied.Log();
		}
		return _fsServer.Storage.ChallengeCardExistence(outResponseBuffer.Buffer, challengeSeedBuffer.Buffer, challengeValueBuffer.Buffer, handle).Ret();
	}

	public Result GetGameCardAsicInfo(OutBuffer outRmaInfoBuffer, long rmaInfoBufferSize, InBuffer asicFirmwareBuffer, long asicFirmwareBufferSize)
	{
		if (!_accessControl.CanCall(OperationType.GetGameCardAsicInfo))
		{
			return ResultFs.PermissionDenied.Log();
		}
		if (outRmaInfoBuffer.Size < rmaInfoBufferSize)
		{
			return ResultFs.InvalidSize.Log();
		}
		if (asicFirmwareBuffer.Size < asicFirmwareBufferSize)
		{
			return ResultFs.InvalidSize.Log();
		}
		if (rmaInfoBufferSize != global::System.Runtime.CompilerServices.Unsafe.SizeOf<RmaInformation>())
		{
			return ResultFs.InvalidArgument.Log();
		}
		RmaInformation rmaInfo;
		Result gameCardAsicInfo = _fsServer.Storage.GetGameCardAsicInfo(out rmaInfo, GetSpan(asicFirmwareBuffer, asicFirmwareBufferSize));
		if (gameCardAsicInfo.IsFailure())
		{
			return gameCardAsicInfo.Miss();
		}
		SpanHelpers.AsReadOnlyByteSpan(ref rmaInfo).CopyTo(outRmaInfoBuffer.Buffer);
		return Result.Success;
	}

	public Result GetGameCardIdSet(OutBuffer outBuffer, long outBufferSize)
	{
		if (outBuffer.Size < outBufferSize)
		{
			return ResultFs.InvalidSize.Log();
		}
		if (outBufferSize != global::System.Runtime.CompilerServices.Unsafe.SizeOf<GameCardIdSet>())
		{
			return ResultFs.InvalidArgument.Log();
		}
		GameCardIdSet outIdSet;
		Result gameCardIdSet = _fsServer.Storage.GetGameCardIdSet(out outIdSet);
		if (gameCardIdSet.IsFailure())
		{
			return gameCardIdSet.Miss();
		}
		SpanHelpers.AsReadOnlyByteSpan(ref outIdSet).CopyTo(outBuffer.Buffer);
		return Result.Success;
	}

	public Result WriteToGameCardDirectly(long offset, OutBuffer buffer, long bufferSize)
	{
		if (!_accessControl.GetAccessibilityFor(AccessibilityType.OpenGameCardStorage).CanWrite)
		{
			return ResultFs.PermissionDenied.Log();
		}
		if (buffer.Size < bufferSize)
		{
			return ResultFs.InvalidSize.Log();
		}
		if (!Alignment.IsAligned<long>(bufferSize, 4096uL))
		{
			return ResultFs.InvalidAlignment.Log();
		}
		return _fsServer.Storage.WriteToGameCardDirectly(offset, GetSpan(buffer, bufferSize)).Ret();
	}

	public Result SetVerifyWriteEnableFlag(bool isEnabled)
	{
		_fsServer.Storage.SetVerifyWriteEnableFlag(isEnabled);
		return Result.Success;
	}

	public Result GetGameCardImageHash(OutBuffer outBuffer, long outBufferSize, uint handle)
	{
		if (outBuffer.Size < outBufferSize)
		{
			return ResultFs.InvalidSize.Log();
		}
		return _fsServer.Storage.GetGameCardImageHash(GetSpan(outBuffer, outBufferSize), handle).Ret();
	}

	public Result GetGameCardDeviceIdForProdCard(OutBuffer outBuffer, long outBufferSize, InBuffer devHeaderBuffer, long devHeaderBufferSize)
	{
		if (!_accessControl.GetAccessibilityFor(AccessibilityType.OpenGameCardStorage).CanWrite)
		{
			return ResultFs.PermissionDenied.Log();
		}
		if (outBuffer.Size < outBufferSize)
		{
			return ResultFs.InvalidSize.Log();
		}
		if (devHeaderBuffer.Size < devHeaderBufferSize)
		{
			return ResultFs.InvalidSize.Log();
		}
		return _fsServer.Storage.GetGameCardDeviceIdForProdCard(GetSpan(outBuffer, outBufferSize), GetSpan(devHeaderBuffer, devHeaderBufferSize)).Ret();
	}

	public Result EraseAndWriteParamDirectly(InBuffer inBuffer, long inBufferSize)
	{
		if (!_accessControl.GetAccessibilityFor(AccessibilityType.OpenGameCardStorage).CanWrite)
		{
			return ResultFs.PermissionDenied.Log();
		}
		if (inBuffer.Size < inBufferSize)
		{
			return ResultFs.InvalidSize.Log();
		}
		return _fsServer.Storage.EraseAndWriteParamDirectly(GetSpan(inBuffer, inBufferSize)).Ret();
	}

	public Result ReadParamDirectly(OutBuffer outBuffer, long outBufferSize)
	{
		if (!_accessControl.GetAccessibilityFor(AccessibilityType.OpenGameCardStorage).CanWrite)
		{
			return ResultFs.PermissionDenied.Log();
		}
		if (outBuffer.Size < outBufferSize)
		{
			return ResultFs.InvalidSize.Log();
		}
		return _fsServer.Storage.ReadParamDirectly(GetSpan(outBuffer, outBufferSize)).Ret();
	}

	public Result ForceEraseGameCard()
	{
		if (!_accessControl.GetAccessibilityFor(AccessibilityType.OpenGameCardStorage).CanWrite)
		{
			return ResultFs.PermissionDenied.Log();
		}
		return _fsServer.Storage.ForceEraseGameCard().Ret();
	}

	public Result GetGameCardErrorInfo(out GameCardErrorInfo outErrorInfo)
	{
		UnsafeHelpers.SkipParamInit<GameCardErrorInfo>(out outErrorInfo);
		GameCardErrorInfo errorInfo;
		Result gameCardErrorInfo = _fsServer.Storage.GetGameCardErrorInfo(out errorInfo);
		if (gameCardErrorInfo.IsFailure())
		{
			return gameCardErrorInfo.Miss();
		}
		outErrorInfo = errorInfo;
		return Result.Success;
	}

	public Result GetGameCardErrorReportInfo(out GameCardErrorReportInfo outErrorInfo)
	{
		UnsafeHelpers.SkipParamInit<GameCardErrorReportInfo>(out outErrorInfo);
		GameCardErrorReportInfo errorReportInfo;
		Result gameCardErrorReportInfo = _fsServer.Storage.GetGameCardErrorReportInfo(out errorReportInfo);
		if (gameCardErrorReportInfo.IsFailure())
		{
			return gameCardErrorReportInfo.Miss();
		}
		outErrorInfo = errorReportInfo;
		return Result.Success;
	}

	public Result GetGameCardDeviceId(OutBuffer outBuffer, long outBufferSize)
	{
		if (outBuffer.Size < outBufferSize)
		{
			return ResultFs.InvalidSize.Log();
		}
		return _fsServer.Storage.GetGameCardDeviceId(GetSpan(outBuffer, outBufferSize)).Ret();
	}

	public Result SetSpeedEmulationMode(int mode)
	{
		if (!_accessControl.CanCall(OperationType.SetSpeedEmulationMode))
		{
			return ResultFs.PermissionDenied.Log();
		}
		_fsServer.SetSpeedEmulationMode((SpeedEmulationMode)mode);
		return Result.Success;
	}

	public Result GetSpeedEmulationMode(out int outMode)
	{
		outMode = (int)_fsServer.GetSpeedEmulationMode();
		return Result.Success;
	}

	public Result SuspendSdmmcControl()
	{
		Result result = _fsServer.Storage.SuspendSdCardControl();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = _fsServer.Storage.SuspendMmcControl();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public Result ResumeSdmmcControl()
	{
		Result result = _fsServer.Storage.ResumeMmcControl();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = _fsServer.Storage.ResumeSdCardControl();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public Result GetSdmmcConnectionStatus(out int outSpeedMode, out int outBusWidth, int port)
	{
		UnsafeHelpers.SkipParamInit<int, int>(out outSpeedMode, out outBusWidth);
		if ((uint)port > 2u)
		{
			return ResultFs.InvalidArgument.Log();
		}
		SpeedMode outSpeedMode2;
		BusWidth outBusWidth2;
		Result result = LibHac.SdmmcSrv.Common.CheckConnection(out outSpeedMode2, out outBusWidth2, (Port)port);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		SdmmcSpeedMode sdmmcSpeedMode = outSpeedMode2 switch
		{
			SpeedMode.MmcIdentification => SdmmcSpeedMode.MmcIdentification, 
			SpeedMode.MmcLegacySpeed => SdmmcSpeedMode.MmcLegacySpeed, 
			SpeedMode.MmcHighSpeed => SdmmcSpeedMode.MmcHighSpeed, 
			SpeedMode.MmcHs200 => SdmmcSpeedMode.MmcHs200, 
			SpeedMode.MmcHs400 => SdmmcSpeedMode.MmcHs400, 
			SpeedMode.SdCardIdentification => SdmmcSpeedMode.SdCardIdentification, 
			SpeedMode.SdCardDefaultSpeed => SdmmcSpeedMode.SdCardDefaultSpeed, 
			SpeedMode.SdCardHighSpeed => SdmmcSpeedMode.SdCardHighSpeed, 
			SpeedMode.SdCardSdr12 => SdmmcSpeedMode.SdCardSdr12, 
			SpeedMode.SdCardSdr25 => SdmmcSpeedMode.SdCardSdr25, 
			SpeedMode.SdCardSdr50 => SdmmcSpeedMode.SdCardSdr50, 
			SpeedMode.SdCardSdr104 => SdmmcSpeedMode.SdCardSdr104, 
			SpeedMode.SdCardDdr50 => SdmmcSpeedMode.SdCardDdr50, 
			SpeedMode.GcAsicFpgaSpeed => SdmmcSpeedMode.GcAsicFpgaSpeed, 
			SpeedMode.GcAsicSpeed => SdmmcSpeedMode.GcAsicSpeed, 
			_ => SdmmcSpeedMode.Unknown, 
		};
		SdmmcBusWidth sdmmcBusWidth = outBusWidth2 switch
		{
			BusWidth.Width1Bit => SdmmcBusWidth.Width1Bit, 
			BusWidth.Width4Bit => SdmmcBusWidth.Width4Bit, 
			BusWidth.Width8Bit => SdmmcBusWidth.Width8Bit, 
			_ => SdmmcBusWidth.Unknown, 
		};
		outSpeedMode = (int)sdmmcSpeedMode;
		outBusWidth = (int)sdmmcBusWidth;
		return Result.Success;
	}

	public Result SetDeviceSimulationEvent(uint port, uint simulatedOperationType, uint simulatedFailureType, uint failureResult, bool autoClearEvent)
	{
		if (!_accessControl.CanCall(OperationType.SimulateDevice))
		{
			return ResultFs.PermissionDenied.Log();
		}
		Result failureResult2 = new Result(failureResult);
		switch ((Port)port)
		{
		case Port.GcAsic0:
			_fsServer.Impl.GetGameCardEventSimulator().SetDeviceEvent((SimulatingDeviceTargetOperation)simulatedOperationType, (SimulatingDeviceAccessFailureEventType)simulatedFailureType, failureResult2, autoClearEvent);
			break;
		case Port.SdCard0:
			_fsServer.Impl.GetSdCardEventSimulator().SetDeviceEvent((SimulatingDeviceTargetOperation)simulatedOperationType, (SimulatingDeviceAccessFailureEventType)simulatedFailureType, failureResult2, autoClearEvent);
			break;
		case Port.Mmc0:
			return ResultFs.NotImplemented.Log();
		default:
			return ResultFs.StorageDeviceInvalidOperation.Log();
		}
		return Result.Success;
	}

	public Result ClearDeviceSimulationEvent(uint port)
	{
		if (!_accessControl.CanCall(OperationType.SimulateDevice))
		{
			return ResultFs.PermissionDenied.Log();
		}
		switch ((Port)port)
		{
		case Port.GcAsic0:
			_fsServer.Impl.GetGameCardEventSimulator().ClearDeviceEvent();
			break;
		case Port.SdCard0:
			_fsServer.Impl.GetSdCardEventSimulator().ClearDeviceEvent();
			break;
		case Port.Mmc0:
			return ResultFs.NotImplemented.Log();
		default:
			return ResultFs.StorageDeviceInvalidOperation.Log();
		}
		return Result.Success;
	}
}
