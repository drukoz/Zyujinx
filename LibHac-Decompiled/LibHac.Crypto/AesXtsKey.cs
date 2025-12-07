using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Util;

namespace LibHac.Crypto;

[StructLayout(2, Size = 32)]
public struct AesXtsKey
{
	private const int Size = 32;

	[FieldOffset(0)]
	private byte _byte;

	[FieldOffset(0)]
	private ulong _ulong;

	[FieldOffset(0)]
	public AesKey DataKey;

	[FieldOffset(16)]
	public AesKey TweakKey;

	[UnscopedRef]
	public global::System.Span<byte> Data => SpanHelpers.CreateSpan(ref _byte, 32);

	[UnscopedRef]
	public readonly global::System.ReadOnlySpan<byte> DataRo => SpanHelpers.CreateReadOnlySpan(ref _byte, 32);

	[UnscopedRef]
	public global::System.Span<ulong> Data64 => SpanHelpers.CreateSpan(ref _ulong, 4);

	[UnscopedRef]
	public readonly global::System.ReadOnlySpan<ulong> DataRo64 => SpanHelpers.CreateReadOnlySpan(ref _ulong, 4);

	[UnscopedRef]
	public global::System.Span<AesKey> SubKeys => SpanHelpers.CreateSpan(ref DataKey, 32 / global::System.Runtime.CompilerServices.Unsafe.SizeOf<AesKey>());

	public static implicit operator global::System.Span<byte>(in AesXtsKey value)
	{
		return global::System.Runtime.CompilerServices.Unsafe.AsRef<AesXtsKey>(ref value).Data;
	}

	public static implicit operator global::System.ReadOnlySpan<byte>(in AesXtsKey value)
	{
		return value.DataRo;
	}

	[MethodImpl(256)]
	public unsafe readonly bool IsZeros()
	{
		return (*(long*)DataRo64[0] | *(long*)DataRo64[1] | *(long*)DataRo64[2] | *(long*)DataRo64[3]) == 0;
	}

	public readonly string ToString()
	{
		return DataRo.ToHexString();
	}
}
