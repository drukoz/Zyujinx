using System;
using System.Diagnostics.CodeAnalysis;
using LibHac.Common;
using LibHac.Common.FixedArrays;

namespace LibHac.Fs;

internal struct MountName
{
	private Array16<byte> _nameArray;

	[UnscopedRef]
	public global::System.Span<byte> Name => _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array16<byte>, byte>(ref _nameArray, 16);

	public string ToString()
	{
		return ((object)new U8Span(global::System.Span<byte>.op_Implicit(Name))).ToString();
	}
}
