using LibHac.Common.FixedArrays;

namespace LibHac.Boot;

public struct Package1MarikoOemHeader
{
	public Array16<byte> AesMac;

	public Array256<byte> RsaSig;

	public Array32<byte> Salt;

	public Array32<byte> Hash;

	public int Version;

	public int Size;

	public int LoadAddress;

	public int EntryPoint;

	public Array16<byte> Reserved;
}
