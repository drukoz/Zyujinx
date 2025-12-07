using LibHac.Fs;
using LibHac.FsSrv.Impl;

namespace LibHac.FsSrv;

/// <summary>
/// Handles time-related calls for <see cref="T:LibHac.FsSrv.FileSystemProxyImpl" />.
/// </summary>
/// <remarks><para>This struct handles checking a process' permissions before forwarding
/// a request to the <see cref="T:LibHac.FsSrv.TimeServiceImpl" /> object.</para>
/// <para>Based on nnSdk 13.4.0 (FS 13.1.0)</para></remarks>
public readonly struct TimeService
{
	private readonly TimeServiceImpl _serviceImpl;

	private readonly ulong _processId;

	public TimeService(TimeServiceImpl serviceImpl, ulong processId)
	{
		_serviceImpl = serviceImpl;
		_processId = processId;
	}

	public Result SetCurrentPosixTimeWithTimeDifference(long currentTime, int timeDifference)
	{
		using ProgramRegistryImpl programRegistryImpl = new ProgramRegistryImpl(_serviceImpl.FsServer);
		ProgramInfo programInfo;
		Result programInfo2 = programRegistryImpl.GetProgramInfo(out programInfo, _processId);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		if (!programInfo.AccessControl.CanCall(OperationType.SetCurrentPosixTime))
		{
			return ResultFs.PermissionDenied.Log();
		}
		_serviceImpl.SetCurrentPosixTimeWithTimeDifference(currentTime, timeDifference);
		return Result.Success;
	}
}
