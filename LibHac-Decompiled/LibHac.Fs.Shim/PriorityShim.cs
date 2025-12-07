namespace LibHac.Fs.Shim;

public static class PriorityShim
{
	public static void SetPriorityOnCurrentThread(this FileSystemClient fs, Priority priority)
	{
	}

	public static Priority GetPriorityOnCurrentThread(this FileSystemClient fs)
	{
		return Priority.Normal;
	}

	public static void SetPriorityRawOnCurrentThread(this FileSystemClient fs, PriorityRaw priority)
	{
	}

	public static PriorityRaw GetPriorityRawOnCurrentThreadForInternalUse(this FileSystemClient fs)
	{
		return PriorityRaw.Normal;
	}

	public static PriorityRaw GetPriorityRawOnCurrentThread(this FileSystemClient fs)
	{
		return PriorityRaw.Normal;
	}
}
