using LibHac.Common.FixedArrays;

namespace LibHac.Crypto;

public struct RsaKeyPair
{
	public Array256<byte> PrivateExponent;

	public Array256<byte> Modulus;

	public Array4<byte> PublicExponent;

	public Array12<byte> Reserved;
}
