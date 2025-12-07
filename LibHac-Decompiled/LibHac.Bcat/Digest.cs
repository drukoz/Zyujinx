using LibHac.Common.FixedArrays;
using LibHac.Util;

namespace LibHac.Bcat;

public struct Digest
{
	public Array16<byte> Value;

	public readonly string ToString()
	{
		return _003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array16<byte>, byte>(in Value, 16).ToHexString();
	}
}
