namespace LibHac.Fs;

public readonly struct MountHostOption
{
	public readonly MountHostOptionFlag Flags;

	public static MountHostOption None => new MountHostOption(MountHostOptionFlag.None);

	public static MountHostOption PseudoCaseSensitive => new MountHostOption(MountHostOptionFlag.PseudoCaseSensitive);

	public MountHostOption(int flags)
	{
		Flags = (MountHostOptionFlag)flags;
	}

	public MountHostOption(MountHostOptionFlag flags)
	{
		Flags = flags;
	}
}
