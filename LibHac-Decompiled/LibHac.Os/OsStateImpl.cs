namespace LibHac.Os;

public readonly struct OsStateImpl
{
	internal readonly OsState Os;

	internal HorizonClient Hos => Os.Hos;

	internal OsStateImpl(OsState parent)
	{
		Os = parent;
	}
}
