using LibHac.Common;
using LibHac.Diag;

namespace LibHac.FsSrv.Impl;

public static class ProgramInfoGlobalMethods
{
	public static bool IsInitialProgram(this FileSystemServer fsSrv, ulong processId)
	{
		ref ProgramInfoGlobals programInfo = ref fsSrv.Globals.ProgramInfo;
		using (InitializationGuard initializationGuard = new InitializationGuard(ref programInfo.InitialProcessIdRangeInitGuard, fsSrv.Globals.InitMutex))
		{
			if (!initializationGuard.IsInitialized)
			{
				programInfo.InitialProcessIdMin = 1uL;
				programInfo.InitialProcessIdMax = 80uL;
				Abort.DoAbortUnless(0 < programInfo.InitialProcessIdMin && programInfo.InitialProcessIdMin <= programInfo.InitialProcessIdMax, "Invalid initial process ID range");
			}
		}
		Abort.DoAbortUnless(programInfo.InitialProcessIdMin != 0);
		if (programInfo.InitialProcessIdMin <= processId)
		{
			return processId <= programInfo.InitialProcessIdMax;
		}
		return false;
	}

	public static bool IsCurrentProcess(this FileSystemServer fsSrv, ulong processId)
	{
		ref ProgramInfoGlobals programInfo = ref fsSrv.Globals.ProgramInfo;
		using (InitializationGuard initializationGuard = new InitializationGuard(ref programInfo.CurrentProcessIdInitGuard, fsSrv.Globals.InitMutex))
		{
			if (!initializationGuard.IsInitialized)
			{
				programInfo.CurrentProcessId = fsSrv.Hos.Os.GetCurrentProcessId().Value;
			}
		}
		return programInfo.CurrentProcessId == processId;
	}
}
