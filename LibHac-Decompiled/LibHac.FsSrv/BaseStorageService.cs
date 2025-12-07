using System;
using LibHac.Common;
using LibHac.Fs;
using LibHac.FsSrv.Impl;
using LibHac.FsSrv.Sf;
using LibHac.FsSystem;

namespace LibHac.FsSrv;

public readonly struct BaseStorageService
{
	private readonly BaseStorageServiceImpl _serviceImpl;

	private readonly ulong _processId;

	public BaseStorageService(BaseStorageServiceImpl serviceImpl, ulong processId)
	{
		_serviceImpl = serviceImpl;
		_processId = processId;
	}

	private Result GetProgramInfo(out ProgramInfo programInfo)
	{
		return _serviceImpl.GetProgramInfo(out programInfo, _processId);
	}

	private static Result GetAccessibilityForOpenBisPartition(out Accessibility accessibility, ProgramInfo programInfo, BisPartitionId partitionId)
	{
		UnsafeHelpers.SkipParamInit<Accessibility>(out accessibility);
		AccessibilityType accessibilityType = partitionId switch
		{
			BisPartitionId.BootPartition1Root => AccessibilityType.OpenBisPartitionBootPartition1Root, 
			BisPartitionId.BootPartition2Root => AccessibilityType.OpenBisPartitionBootPartition2Root, 
			BisPartitionId.UserDataRoot => AccessibilityType.OpenBisPartitionUserDataRoot, 
			BisPartitionId.BootConfigAndPackage2Part1 => AccessibilityType.OpenBisPartitionBootConfigAndPackage2Part1, 
			BisPartitionId.BootConfigAndPackage2Part2 => AccessibilityType.OpenBisPartitionBootConfigAndPackage2Part2, 
			BisPartitionId.BootConfigAndPackage2Part3 => AccessibilityType.OpenBisPartitionBootConfigAndPackage2Part3, 
			BisPartitionId.BootConfigAndPackage2Part4 => AccessibilityType.OpenBisPartitionBootConfigAndPackage2Part4, 
			BisPartitionId.BootConfigAndPackage2Part5 => AccessibilityType.OpenBisPartitionBootConfigAndPackage2Part5, 
			BisPartitionId.BootConfigAndPackage2Part6 => AccessibilityType.OpenBisPartitionBootConfigAndPackage2Part6, 
			BisPartitionId.CalibrationBinary => AccessibilityType.OpenBisPartitionCalibrationBinary, 
			BisPartitionId.CalibrationFile => AccessibilityType.OpenBisPartitionCalibrationFile, 
			BisPartitionId.SafeMode => AccessibilityType.OpenBisPartitionSafeMode, 
			BisPartitionId.User => AccessibilityType.OpenBisPartitionUser, 
			BisPartitionId.System => AccessibilityType.OpenBisPartitionSystem, 
			BisPartitionId.SystemProperEncryption => AccessibilityType.OpenBisPartitionSystemProperEncryption, 
			BisPartitionId.SystemProperPartition => AccessibilityType.OpenBisPartitionSystemProperPartition, 
			_ => (AccessibilityType)(-1), 
		};
		if (accessibilityType == (AccessibilityType)(-1))
		{
			return ResultFs.InvalidArgument.Log();
		}
		accessibility = programInfo.AccessControl.GetAccessibilityFor(accessibilityType);
		return Result.Success;
	}

	public Result OpenBisStorage(ref SharedRef<LibHac.FsSrv.Sf.IStorage> outStorage, BisPartitionId id)
	{
		StorageLayoutType storageFlag = StorageLayoutType.Bis;
		using (new ScopedStorageLayoutTypeSetter(storageFlag))
		{
			Result programInfo2 = GetProgramInfo(out var programInfo);
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
			programInfo2 = GetAccessibilityForOpenBisPartition(out var accessibility, programInfo, id);
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
			if (!accessibility.CanRead || !accessibility.CanWrite)
			{
				return ResultFs.PermissionDenied.Log();
			}
			SharedRef<LibHac.Fs.IStorage> baseStorage = default(SharedRef<LibHac.Fs.IStorage>);
			try
			{
				programInfo2 = _serviceImpl.OpenBisStorage(ref baseStorage.Ref, id);
				if (programInfo2.IsFailure())
				{
					return programInfo2.Miss();
				}
				SharedRef<LibHac.Fs.IStorage> baseStorage2 = new SharedRef<LibHac.Fs.IStorage>(new StorageLayoutTypeSetStorage(ref baseStorage, storageFlag));
				try
				{
					using SharedRef<LibHac.FsSrv.Sf.IStorage> sharedRef = new SharedRef<LibHac.FsSrv.Sf.IStorage>(new StorageInterfaceAdapter(ref baseStorage2));
					outStorage.SetByMove(ref sharedRef.Ref);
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
	}

	public Result InvalidateBisCache()
	{
		ProgramInfo programInfo;
		Result programInfo2 = GetProgramInfo(out programInfo);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		if (!programInfo.AccessControl.CanCall(OperationType.InvalidateBisCache))
		{
			return ResultFs.PermissionDenied.Log();
		}
		return _serviceImpl.InvalidateBisCache();
	}

	public Result OpenGameCardStorage(ref SharedRef<LibHac.FsSrv.Sf.IStorage> outStorage, uint handle, GameCardPartitionRaw partitionId)
	{
		Result programInfo2 = GetProgramInfo(out var programInfo);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		Accessibility accessibilityFor = programInfo.AccessControl.GetAccessibilityFor(AccessibilityType.OpenGameCardStorage);
		if (!accessibilityFor.CanRead || !accessibilityFor.CanWrite)
		{
			return ResultFs.PermissionDenied.Log();
		}
		SharedRef<LibHac.Fs.IStorage> baseStorage = default(SharedRef<LibHac.Fs.IStorage>);
		try
		{
			programInfo2 = _serviceImpl.OpenGameCardPartition(ref baseStorage.Ref, handle, partitionId);
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
			using SharedRef<LibHac.FsSrv.Sf.IStorage> sharedRef = new SharedRef<LibHac.FsSrv.Sf.IStorage>(new StorageInterfaceAdapter(ref baseStorage));
			outStorage.SetByMove(ref sharedRef.Ref);
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)baseStorage).Dispose();
		}
	}

	public Result OpenDeviceOperator(ref SharedRef<IDeviceOperator> outDeviceOperator)
	{
		ProgramInfo programInfo;
		Result programInfo2 = GetProgramInfo(out programInfo);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		using SharedRef<IDeviceOperator> sharedRef = new SharedRef<IDeviceOperator>(new DeviceOperator(_serviceImpl.FsServer, programInfo.AccessControl, _processId));
		outDeviceOperator.SetByMove(ref sharedRef.Ref);
		return Result.Success;
	}

	public Result OpenSdCardDetectionEventNotifier(ref SharedRef<IEventNotifier> outEventNotifier)
	{
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		ProgramInfo programInfo;
		Result programInfo2 = GetProgramInfo(out programInfo);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		if (!programInfo.AccessControl.CanCall(OperationType.OpenSdCardDetectionEventNotifier))
		{
			return ResultFs.PermissionDenied.Log();
		}
		throw new NotImplementedException();
	}

	public Result OpenGameCardDetectionEventNotifier(ref SharedRef<IEventNotifier> outEventNotifier)
	{
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		ProgramInfo programInfo;
		Result programInfo2 = GetProgramInfo(out programInfo);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		if (!programInfo.AccessControl.CanCall(OperationType.OpenGameCardDetectionEventNotifier))
		{
			return ResultFs.PermissionDenied.Log();
		}
		throw new NotImplementedException();
	}

	public Result SimulateDeviceDetectionEvent(SdmmcPort port, SimulatingDeviceDetectionMode mode, bool signalEvent)
	{
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		ProgramInfo programInfo;
		Result programInfo2 = GetProgramInfo(out programInfo);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		if (!programInfo.AccessControl.CanCall(OperationType.SimulateDevice))
		{
			return ResultFs.PermissionDenied.Log();
		}
		throw new NotImplementedException();
	}
}
