using System;

namespace LibHac.Fs;

public readonly struct WriteOption
{
	public readonly WriteOptionFlag Flags;

	public static WriteOption None => new WriteOption(WriteOptionFlag.None);

	public static WriteOption Flush => new WriteOption(WriteOptionFlag.Flush);

	public WriteOption(int flags)
	{
		Flags = (WriteOptionFlag)flags;
	}

	public WriteOption(WriteOptionFlag flags)
	{
		Flags = flags;
	}

	public bool HasFlushFlag()
	{
		return ((global::System.Enum)Flags).HasFlag((global::System.Enum)WriteOptionFlag.Flush);
	}
}
