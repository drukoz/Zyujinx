using LibHac.Common.FixedArrays;

namespace LibHac.Gc.Impl;

public struct T1CardCertificate
{
	public Array256<byte> Signature;

	public uint Magic;

	public uint Version;

	public byte KekIndex;

	public Array7<byte> Flags;

	public Array16<byte> T1CardDeviceId;

	public Array16<byte> Iv;

	public Array16<byte> HwKey;

	public Array192<byte> Reserved;

	public Array512<byte> Padding;

	public static uint CertMagic => 1414677827u;
}
