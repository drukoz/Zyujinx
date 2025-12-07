using LibHac.Common.FixedArrays;

namespace LibHac.Gc;

public struct GameCardAsicCertificateSet
{
	public Array1024<byte> Certificate;

	public Array16<byte> SerialNumber;

	public Array256<byte> PublicKeyModulus;

	public Array3<byte> PublicKeyExponent;
}
