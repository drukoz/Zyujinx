namespace LibHac.Ncm;

public readonly struct DeltaId
{
	public readonly ulong Value;

	public DeltaId(ulong value)
	{
		Value = value;
	}

	public static implicit operator ProgramId(DeltaId id)
	{
		return new ProgramId(id.Value);
	}
}
