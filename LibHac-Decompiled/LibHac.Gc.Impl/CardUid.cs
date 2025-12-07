using LibHac.Common.FixedArrays;

namespace LibHac.Gc.Impl;

public struct CardUid
{
	public MakerCodeForCardUid MakerCode;

	public byte Version;

	public CardTypeForUid CardType;

	public Array9<byte> UniqueData;

	public uint Random;

	public byte PlatformFlag;

	public Array11<byte> Reserved;

	public CardId1 CardId1;

	public Array32<byte> Mac;
}
