using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Util;

namespace LibHac.Crypto;

[StructLayout(2, Size = 16)]
public struct AesCmac
{
	private const int Size = 16;

	[FieldOffset(0)]
	private byte _byte;

	[FieldOffset(0)]
	private ulong _ulong;

	[UnscopedRef]
	public global::System.Span<byte> Data => SpanHelpers.CreateSpan(ref _byte, 16);

	[UnscopedRef]
	public readonly global::System.ReadOnlySpan<byte> DataRo => SpanHelpers.CreateReadOnlySpan(ref _byte, 16);

	[UnscopedRef]
	public global::System.Span<ulong> Data64 => SpanHelpers.CreateSpan(ref _ulong, 2);

	[UnscopedRef]
	public readonly global::System.ReadOnlySpan<ulong> DataRo64 => SpanHelpers.CreateReadOnlySpan(ref _ulong, 2);

	[MethodImpl(256)]
	public unsafe readonly bool IsZeros()
	{
		return (*(long*)DataRo64[0] | *(long*)DataRo64[1]) == 0;
	}

	public static implicit operator global::System.Span<byte>(in AesCmac value)
	{
		return global::System.Runtime.CompilerServices.Unsafe.AsRef<AesCmac>(ref value).Data;
	}

	public static implicit operator global::System.ReadOnlySpan<byte>(in AesCmac value)
	{
		return value.DataRo;
	}

	public readonly string ToString()
	{
		return DataRo.ToHexString();
	}
}
