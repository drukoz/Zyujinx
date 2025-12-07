namespace LibHac.Ncm;

public readonly struct SystemDebugAppletId
{
	public readonly ulong Value;

	public static SystemDebugAppletId Start => new SystemDebugAppletId(72057594037936128uL);

	public static SystemDebugAppletId SnapShotDumper => new SystemDebugAppletId(72057594037936241uL);

	public static SystemDebugAppletId End => new SystemDebugAppletId(72057594037940223uL);

	public SystemDebugAppletId(ulong value)
	{
		Value = value;
	}

	public static implicit operator ProgramId(SystemDebugAppletId id)
	{
		return new ProgramId(id.Value);
	}

	public static bool IsSystemDebugAppletId(ProgramId programId)
	{
		if (Start <= programId)
		{
			return programId <= End;
		}
		return false;
	}

	public static bool IsSystemDebugAppletId(SystemDebugAppletId id)
	{
		return true;
	}
}
