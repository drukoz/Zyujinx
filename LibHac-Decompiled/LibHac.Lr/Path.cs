using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.Util;

namespace LibHac.Lr;

public struct Path
{
	public Array768<byte> Value;

	[MethodImpl(256)]
	public static void InitEmpty(out Path path)
	{
		UnsafeHelpers.SkipParamInit<Path>(out path);
		SpanHelpers.AsByteSpan(ref path)[0] = 0;
	}

	[MethodImpl(256)]
	public static implicit operator U8Span(in Path value)
	{
		return new U8Span(SpanHelpers.AsReadOnlyByteSpan(ref value));
	}

	public readonly string ToString()
	{
		return StringUtils.Utf8ZToString(_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array768<byte>, byte>(in Value, 768));
	}
}
