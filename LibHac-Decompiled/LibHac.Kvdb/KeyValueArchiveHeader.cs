namespace LibHac.Kvdb;

public struct KeyValueArchiveHeader
{
	public static readonly uint ExpectedMagic = 1447775561u;

	public uint Magic;

	public int Reserved;

	public int EntryCount;

	public bool IsValid()
	{
		return Magic == ExpectedMagic;
	}

	public KeyValueArchiveHeader(int entryCount)
	{
		Magic = ExpectedMagic;
		Reserved = 0;
		EntryCount = entryCount;
	}
}
