using LibHac.Common.FixedArrays;

namespace LibHac.Gc.Impl;

public struct CardHeaderWithSignature
{
	public Array256<byte> Signature;

	public CardHeader Data;
}
