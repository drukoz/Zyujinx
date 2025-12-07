using System;
using System.Diagnostics.CodeAnalysis;
using LibHac.Common;
using LibHac.Common.FixedArrays;

namespace LibHac.FsSrv.Sf;

public readonly struct Path
{
	private readonly Array769<byte> _value;

	[UnscopedRef]
	public global::System.ReadOnlySpan<byte> Str => SpanHelpers.AsReadOnlyByteSpan(ref _value);
}
