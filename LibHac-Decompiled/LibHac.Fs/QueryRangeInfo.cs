using LibHac.Common.FixedArrays;

namespace LibHac.Fs;

public struct QueryRangeInfo
{
	public int AesCtrKeyType;

	public int SpeedEmulationType;

	public Array56<byte> Reserved;

	public void Clear()
	{
		this = default(QueryRangeInfo);
	}

	public void Merge(in QueryRangeInfo other)
	{
		AesCtrKeyType |= other.AesCtrKeyType;
		SpeedEmulationType |= other.SpeedEmulationType;
	}
}
