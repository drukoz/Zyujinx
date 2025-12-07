namespace LibHac.FsSystem;

internal static class _003CNcaFileSystemDriver_003EF748D776FE5739D69E3325C99713D5E3CCE331E2770DF6337657F69B0EDED0EF2__Anonymous
{
	public static long GetFsOffset(NcaReader reader, int index)
	{
		return (long)reader.GetFsOffset(index);
	}

	public static long GetFsEndOffset(NcaReader reader, int index)
	{
		return (long)reader.GetFsEndOffset(index);
	}
}
