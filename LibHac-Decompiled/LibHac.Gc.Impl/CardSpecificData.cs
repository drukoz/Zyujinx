using LibHac.Common.FixedArrays;

namespace LibHac.Gc.Impl;

public struct CardSpecificData
{
	public uint AsicSecurityMode;

	public uint AsicStatus;

	public CardId1 CardId1;

	public CardId2 CardId2;

	public Array64<byte> CardUid;

	public Array400<byte> Reserved;

	public Array32<byte> Mac;
}
