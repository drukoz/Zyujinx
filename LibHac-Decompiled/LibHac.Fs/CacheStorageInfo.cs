using LibHac.Common.FixedArrays;

namespace LibHac.Fs;

public struct CacheStorageInfo
{
	public int Index;

	public Array28<byte> Reserved;
}
