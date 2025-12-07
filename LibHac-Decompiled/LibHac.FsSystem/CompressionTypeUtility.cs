namespace LibHac.FsSystem;

public static class CompressionTypeUtility
{
	public static bool IsBlockAlignmentRequired(CompressionType type)
	{
		if (type != 0)
		{
			return type != CompressionType.Zeroed;
		}
		return false;
	}

	public static bool IsDataStorageAccessRequired(CompressionType type)
	{
		return type != CompressionType.Zeroed;
	}

	public static bool IsRandomAccessible(CompressionType type)
	{
		return type == CompressionType.None;
	}

	public static bool IsUnknownType(CompressionType type)
	{
		return (int)type >= 4;
	}
}
