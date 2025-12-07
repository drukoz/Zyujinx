using LibHac.Common.FixedArrays;

namespace LibHac.Crypto;

public struct RsaKey
{
	public Array256<byte> Modulus;

	public Array4<byte> PublicExponent;
}
