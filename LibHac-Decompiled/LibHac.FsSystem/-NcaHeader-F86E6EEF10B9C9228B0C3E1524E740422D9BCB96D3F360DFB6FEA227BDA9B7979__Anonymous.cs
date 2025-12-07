using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Crypto;

namespace LibHac.FsSystem;

internal static class _003CNcaHeader_003EF86E6EEF10B9C9228B0C3E1524E740422D9BCB96D3F360DFB6FEA227BDA9B7979__Anonymous
{
	public static bool IsZero<T>(global::System.ReadOnlySpan<T> value) where T : unmanaged
	{
		global::System.ReadOnlySpan<byte> buffer = MemoryMarshal.Cast<T, byte>(value);
		global::System.Span<byte> span = stackalloc byte[buffer.Length];
		span.Clear();
		return CryptoUtil.IsSameBytes(buffer, global::System.Span<byte>.op_Implicit(span), buffer.Length);
	}

	public static bool IsZero<T>(in T value) where T : unmanaged
	{
		global::System.ReadOnlySpan<byte> buffer = SpanHelpers.AsReadOnlyByteSpan(ref value);
		global::System.Span<byte> span = stackalloc byte[global::System.Runtime.CompilerServices.Unsafe.SizeOf<T>()];
		span.Clear();
		return CryptoUtil.IsSameBytes(buffer, global::System.Span<byte>.op_Implicit(span), global::System.Runtime.CompilerServices.Unsafe.SizeOf<T>());
	}

	public static bool IsZero<T>(in T value, int startOffset) where T : unmanaged
	{
		global::System.ReadOnlySpan<byte> buffer = SpanHelpers.AsReadOnlyByteSpan(ref value).Slice(startOffset);
		global::System.Span<byte> span = stackalloc byte[global::System.Runtime.CompilerServices.Unsafe.SizeOf<T>() - startOffset];
		span.Clear();
		return CryptoUtil.IsSameBytes(buffer, global::System.Span<byte>.op_Implicit(span), global::System.Runtime.CompilerServices.Unsafe.SizeOf<T>() - startOffset);
	}

	public static bool IsIncluded<T>(T value, T min, T max) where T : IComparisonOperators<T, T, bool>
	{
		if (min <= value)
		{
			return value <= max;
		}
		return false;
	}
}
