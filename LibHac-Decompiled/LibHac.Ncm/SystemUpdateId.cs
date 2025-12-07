namespace LibHac.Ncm;

public readonly struct SystemUpdateId
{
	public readonly ulong Value;

	public SystemUpdateId(ulong value)
	{
		Value = value;
	}

	public static implicit operator DataId(SystemUpdateId id)
	{
		return new DataId(id.Value);
	}
}
