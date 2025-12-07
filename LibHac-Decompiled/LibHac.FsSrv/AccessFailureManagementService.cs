using LibHac.Common;
using LibHac.Fs;
using LibHac.FsSrv.Impl;
using LibHac.FsSrv.Sf;
using LibHac.Sf;
using LibHac.Svc;

namespace LibHac.FsSrv;

public readonly struct AccessFailureManagementService
{
	private readonly AccessFailureManagementServiceImpl _serviceImpl;

	private readonly ulong _processId;

	public AccessFailureManagementService(AccessFailureManagementServiceImpl serviceImpl, ulong processId)
	{
		_serviceImpl = serviceImpl;
		_processId = processId;
	}

	internal Result GetProgramInfo(out ProgramInfo programInfo)
	{
		return _serviceImpl.GetProgramInfo(out programInfo, _processId);
	}

	public Result OpenAccessFailureDetectionEventNotifier(ref SharedRef<IEventNotifier> outNotifier, ulong processId, bool notifyOnDeepRetry)
	{
		Result programInfo2 = GetProgramInfo(out var programInfo);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		if (!programInfo.AccessControl.CanCall(OperationType.OpenAccessFailureDetectionEventNotifier))
		{
			return ResultFs.PermissionDenied.Log();
		}
		using UniqueRef<IEventNotifier> uniqueRef = default(UniqueRef<IEventNotifier>);
		programInfo2 = _serviceImpl.CreateNotifier(ref uniqueRef.Ref, processId, notifyOnDeepRetry);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		outNotifier.Set(ref uniqueRef.Ref);
		return Result.Success;
	}

	public Result GetAccessFailureDetectionEvent(out NativeHandle eventHandle)
	{
		UnsafeHelpers.SkipParamInit<NativeHandle>(out eventHandle);
		ProgramInfo programInfo;
		Result programInfo2 = GetProgramInfo(out programInfo);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		if (!programInfo.AccessControl.CanCall(OperationType.GetAccessFailureDetectionEvent))
		{
			return ResultFs.PermissionDenied.Log();
		}
		Handle @event = _serviceImpl.GetEvent();
		eventHandle = new NativeHandle(_serviceImpl.HorizonClient.Os, @event, isManaged: false);
		return Result.Success;
	}

	public Result IsAccessFailureDetected(out bool isDetected, ulong processId)
	{
		UnsafeHelpers.SkipParamInit<bool>(out isDetected);
		ProgramInfo programInfo;
		Result programInfo2 = GetProgramInfo(out programInfo);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		if (!programInfo.AccessControl.CanCall(OperationType.IsAccessFailureDetected))
		{
			return ResultFs.PermissionDenied.Log();
		}
		isDetected = _serviceImpl.IsAccessFailureDetectionNotified(processId);
		return Result.Success;
	}

	public Result ResolveAccessFailure(ulong processId)
	{
		ProgramInfo programInfo;
		Result programInfo2 = GetProgramInfo(out programInfo);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		if (!programInfo.AccessControl.CanCall(OperationType.ResolveAccessFailure))
		{
			return ResultFs.PermissionDenied.Log();
		}
		_serviceImpl.ResetAccessFailureDetection(processId);
		return Result.Success;
	}

	public Result AbandonAccessFailure(ulong processId)
	{
		ProgramInfo programInfo;
		Result programInfo2 = GetProgramInfo(out programInfo);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		if (!programInfo.AccessControl.CanCall(OperationType.AbandonAccessFailure))
		{
			return ResultFs.PermissionDenied.Log();
		}
		_serviceImpl.DisableAccessFailureDetection(processId);
		return Result.Success;
	}
}
