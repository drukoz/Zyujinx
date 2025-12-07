using LibHac.Common.FixedArrays;

namespace LibHac.Gc.Impl;

public struct Ca10Certificate
{
	public Array256<byte> Signature;

	public Array48<byte> Unk100;

	public Array256<byte> Modulus;

	public Array464<byte> Unk230;
}
