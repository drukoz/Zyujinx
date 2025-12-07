using LibHac.Common.FixedArrays;

namespace LibHac.Crypto;

public struct RsaFullKey
{
	public Array256<byte> PrivateExponent;

	public Array256<byte> Modulus;

	public Array4<byte> PublicExponent;

	public Array128<byte> Dp;

	public Array128<byte> Dq;

	public Array128<byte> InverseQ;

	public Array128<byte> P;

	public Array128<byte> Q;
}
