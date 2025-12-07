namespace LibHac.Kvdb;

internal struct KeyValueArchiveEntryHeader
{
	public static readonly uint ExpectedMagic = 1313164617u;

	public uint Magic;

	public int KeySize;

	public int ValueSize;

	public bool IsValid()
	{
		return Magic == ExpectedMagic;
	}

	public KeyValueArchiveEntryHeader(int keySize, int valueSize)
	{
		Magic = ExpectedMagic;
		KeySize = keySize;
		ValueSize = valueSize;
	}
}
