using LibHac.Common.FixedArrays;

namespace LibHac.Gc.Impl;

public struct TotalAsicInfo
{
	public uint InitializeCount;

	public uint AwakenCount;

	public ushort AwakenFailureCount;

	public Array2<byte> Reserved;
}
