using LibHac.Common.FixedArrays;

namespace LibHac.FsSrv.Impl;

public struct AesGcmStreamTail
{
	public Array16<byte> Mac;
}
