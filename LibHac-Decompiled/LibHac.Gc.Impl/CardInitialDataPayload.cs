using LibHac.Common.FixedArrays;

namespace LibHac.Gc.Impl;

public struct CardInitialDataPayload
{
	public Array8<byte> PackageId;

	public Array8<byte> Reserved;

	public Array16<byte> AuthData;

	public Array16<byte> AuthMac;

	public Array12<byte> AuthNonce;
}
