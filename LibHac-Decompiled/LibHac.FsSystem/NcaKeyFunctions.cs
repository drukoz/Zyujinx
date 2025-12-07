namespace LibHac.FsSystem;

public static class NcaKeyFunctions
{
	public static bool IsInvalidKeyTypeValue(int keyType)
	{
		return keyType < 0;
	}

	public static int GetKeyTypeValue(byte keyIndex, byte keyGeneration)
	{
		if (keyIndex == 255)
		{
			return -2;
		}
		if (keyIndex < 3)
		{
			return 3 * keyGeneration + keyIndex;
		}
		return -1;
	}
}
