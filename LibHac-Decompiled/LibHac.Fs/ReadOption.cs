namespace LibHac.Fs;

public readonly struct ReadOption
{
	public readonly int Value;

	public static ReadOption None => default(ReadOption);

	public ReadOption(int value)
	{
		Value = value;
	}
}
