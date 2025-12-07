using LibHac.Common.FixedArrays;

namespace LibHac.Gc.Impl;

public struct CardInitialData
{
	public CardInitialDataPayload Payload;

	public Array452<byte> Padding;
}
