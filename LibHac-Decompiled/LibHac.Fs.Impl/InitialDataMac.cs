using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using LibHac.Common.FixedArrays;

namespace LibHac.Fs.Impl;

public struct InitialDataMac
{
	private Array2<ulong> _value;

	[UnscopedRef]
	public global::System.Span<byte> Value => MemoryMarshal.Cast<ulong, byte>(_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array2<ulong>, ulong>(ref _value, 2));
}
