namespace LibHac.Os;

public readonly struct ProcessId
{
	public readonly ulong Value;

	public static ProcessId InvalidId => new ProcessId(18446744073709551615uL);

	public ProcessId(ulong value)
	{
		Value = value;
	}
}
