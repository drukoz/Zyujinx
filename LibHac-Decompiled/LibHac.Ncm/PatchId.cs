namespace LibHac.Ncm;

public readonly struct PatchId
{
	public readonly ulong Value;

	public PatchId(ulong value)
	{
		Value = value;
	}

	public static implicit operator ProgramId(PatchId id)
	{
		return new ProgramId(id.Value);
	}
}
