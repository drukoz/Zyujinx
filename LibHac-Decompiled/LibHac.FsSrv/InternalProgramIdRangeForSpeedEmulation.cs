namespace LibHac.FsSrv;

public readonly struct InternalProgramIdRangeForSpeedEmulation
{
	public readonly ulong ProgramIdWithoutPlatformIdMin;

	public readonly ulong ProgramIdWithoutPlatformIdMax;

	public InternalProgramIdRangeForSpeedEmulation(ulong min, ulong max)
	{
		ProgramIdWithoutPlatformIdMin = min;
		ProgramIdWithoutPlatformIdMax = max;
	}
}
