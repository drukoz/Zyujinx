using System;
using System.Diagnostics.CodeAnalysis;
using LibHac.Common.FixedArrays;

namespace LibHac.Fs;

public struct HashSalt
{
	private Array32<byte> _value;

	[UnscopedRef]
	public global::System.Span<byte> Hash => _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array32<byte>, byte>(ref _value, 32);

	[UnscopedRef]
	public readonly global::System.ReadOnlySpan<byte> HashRo => _003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array32<byte>, byte>(in _value, 32);
}
