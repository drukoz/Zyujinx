using LibHac.Common.FixedArrays;

namespace LibHac.Gc.Impl;

public struct CardId2
{
	public CardSecurityNumber CardSecurityNumber;

	public CardType CardType;

	public Array2<byte> Reserved;
}
