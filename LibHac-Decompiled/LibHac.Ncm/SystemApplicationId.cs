namespace LibHac.Ncm;

public readonly struct SystemApplicationId
{
	public readonly ulong Value;

	public SystemApplicationId(ulong value)
	{
		Value = value;
	}

	public static implicit operator ProgramId(SystemApplicationId id)
	{
		return new ProgramId(id.Value);
	}
}
