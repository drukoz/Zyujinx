using System;

namespace LibHac.FsSrv.Impl;

internal struct ProgramInfoGlobals
{
	public global::System.IntPtr CurrentProcessIdInitGuard;

	public ulong CurrentProcessId;

	public global::System.IntPtr InitialProcessIdRangeInitGuard;

	public ulong InitialProcessIdMin;

	public ulong InitialProcessIdMax;

	public global::System.IntPtr ProgramInfoForInitialProcessInitGuard;

	public ProgramInfo ProgramInfoForInitialProcess;
}
