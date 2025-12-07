using System;
using LibHac.Fs;
using LibHac.FsSrv.Impl;
using LibHac.Sf;

namespace LibHac.FsSrv;

internal readonly struct AccessLogService
{
	private readonly AccessLogServiceImpl _serviceImpl;

	private readonly ulong _processId;

	/// <summary>"<c>FS_ACCESS: { multi_program_tag: true }\n</c>"</summary>
	private static global::System.ReadOnlySpan<byte> MultiProgramTag => (global::System.ReadOnlySpan<byte>)new byte[39]
	{
		70, 83, 95, 65, 67, 67, 69, 83, 83, 58,
		32, 123, 32, 109, 117, 108, 116, 105, 95, 112,
		114, 111, 103, 114, 97, 109, 95, 116, 97, 103,
		58, 32, 116, 114, 117, 101, 32, 125, 10
	};

	public AccessLogService(AccessLogServiceImpl serviceImpl, ulong processId)
	{
		_serviceImpl = serviceImpl;
		_processId = processId;
	}

	public Result SetAccessLogMode(GlobalAccessLogMode mode)
	{
		ProgramInfo programInfo;
		Result programInfo2 = GetProgramInfo(out programInfo);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		if (!programInfo.AccessControl.CanCall(OperationType.SetGlobalAccessLogMode))
		{
			return ResultFs.PermissionDenied.Log();
		}
		_serviceImpl.SetAccessLogMode(mode);
		return Result.Success;
	}

	public Result GetAccessLogMode(out GlobalAccessLogMode mode)
	{
		mode = _serviceImpl.GetAccessLogMode();
		return Result.Success;
	}

	public Result OutputAccessLogToSdCard(InBuffer textBuffer)
	{
		ProgramInfo programInfo;
		Result programInfo2 = GetProgramInfo(out programInfo);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		return _serviceImpl.OutputAccessLogToSdCard(textBuffer.Buffer, programInfo.ProgramIdValue, _processId);
	}

	public Result OutputApplicationInfoAccessLog(in ApplicationInfo applicationInfo)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result OutputMultiProgramTagAccessLog()
	{
		_serviceImpl.OutputAccessLogToSdCard(MultiProgramTag, _processId).IgnoreResult();
		return Result.Success;
	}

	public Result FlushAccessLogOnSdCard()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result GetProgramInfo(out ProgramInfo programInfo)
	{
		return _serviceImpl.GetProgramInfo(out programInfo, _processId);
	}
}
