using LibHac.Common.FixedArrays;

namespace LibHac.Boot;

public struct Package1Stage1Footer
{
	public int Pk11Size;

	public Array12<byte> Reserved;

	public Array16<byte> Iv;
}
