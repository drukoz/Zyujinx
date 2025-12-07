namespace LibHac.Fs;

public static class GameCard
{
	public static long GetGameCardSizeBytes(GameCardSizeInternal size)
	{
		return size switch
		{
			GameCardSizeInternal.Size1Gb => 998244352L, 
			GameCardSizeInternal.Size2Gb => 1996488704L, 
			GameCardSizeInternal.Size4Gb => 3992977408L, 
			GameCardSizeInternal.Size8Gb => 7985954816L, 
			GameCardSizeInternal.Size16Gb => 15971909632L, 
			GameCardSizeInternal.Size32Gb => 31943819264L, 
			_ => 0L, 
		};
	}

	public static long CardPageToOffset(int page)
	{
		return (long)page << 9;
	}
}
