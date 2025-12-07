using LibHac.Fs;
using LibHac.FsSrv.Impl;

namespace LibHac.FsSrv;

/// <summary>
/// Handles debug configuration calls for <see cref="T:LibHac.FsSrv.FileSystemProxyImpl" />.
/// </summary>
/// <remarks>Based on nnSdk 14.3.0 (FS 14.1.0)</remarks>
public struct DebugConfigurationService
{
	private DebugConfigurationServiceImpl _serviceImpl;

	private ulong _processId;

	private readonly FileSystemServer _fsServer;

	public DebugConfigurationService(FileSystemServer fsServer, DebugConfigurationServiceImpl serviceImpl, ulong processId)
	{
		_serviceImpl = serviceImpl;
		_processId = processId;
		_fsServer = fsServer;
	}

	private Result GetProgramInfo(out ProgramInfo programInfo, ulong processId)
	{
		using ProgramRegistryImpl programRegistryImpl = new ProgramRegistryImpl(_fsServer);
		return programRegistryImpl.GetProgramInfo(out programInfo, processId);
	}

	public Result Register(uint key, long value)
	{
		ProgramInfo programInfo;
		Result programInfo2 = GetProgramInfo(out programInfo, _processId);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		if (!programInfo.AccessControl.CanCall(OperationType.SetDebugConfiguration))
		{
			return ResultFs.PermissionDenied.Log();
		}
		_serviceImpl.Register(key, value);
		return Result.Success;
	}

	public Result Unregister(uint key)
	{
		ProgramInfo programInfo;
		Result programInfo2 = GetProgramInfo(out programInfo, _processId);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		if (!programInfo.AccessControl.CanCall(OperationType.SetDebugConfiguration))
		{
			return ResultFs.PermissionDenied.Log();
		}
		_serviceImpl.Unregister(key);
		return Result.Success;
	}
}
