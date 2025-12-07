using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Util;

namespace LibHac.Kvdb;

public struct BoundedString<TSize> where TSize : unmanaged
{
	private TSize _string;

	[UnscopedRef]
	public global::System.Span<byte> Get()
	{
		return SpanHelpers.AsByteSpan(ref _string);
	}

	public int GetLength()
	{
		return StringUtils.GetLength(SpanHelpers.AsReadOnlyByteSpan(ref _string), global::System.Runtime.CompilerServices.Unsafe.SizeOf<TSize>());
	}
}
