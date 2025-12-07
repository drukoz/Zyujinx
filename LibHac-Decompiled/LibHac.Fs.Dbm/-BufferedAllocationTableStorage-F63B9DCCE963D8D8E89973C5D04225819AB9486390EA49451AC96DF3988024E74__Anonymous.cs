namespace LibHac.Fs.Dbm;

internal static class _003CBufferedAllocationTableStorage_003EF63B9DCCE963D8D8E89973C5D04225819AB9486390EA49451AC96DF3988024E74__Anonymous
{
	public static bool Overlaps(long offset1, long size1, long offset2, long size2)
	{
		if (offset1 < offset2 + size2)
		{
			return offset2 < offset1 + size1;
		}
		return false;
	}
}
