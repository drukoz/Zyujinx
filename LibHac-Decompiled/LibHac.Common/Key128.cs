using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using LibHac.Util;

namespace LibHac.Common;

[StructLayout(0, Size = 16)]
public struct Key128 : IEquatable<Key128>
{
	private readonly ulong _dummy1;

	private readonly ulong _dummy2;

	[UnscopedRef]
	public global::System.Span<byte> Value => SpanHelpers.AsByteSpan(ref this);

	public unsafe Key128(global::System.ReadOnlySpan<byte> bytes)
	{
		global::System.ReadOnlySpan<ulong> readOnlySpan = MemoryMarshal.Cast<byte, ulong>(bytes);
		_dummy1 = *(ulong*)readOnlySpan[0];
		_dummy2 = *(ulong*)readOnlySpan[1];
	}

	public override string ToString()
	{
		return Value.ToHexString();
	}

	public override bool Equals(object obj)
	{
		if (obj is Key128 other)
		{
			return Equals(other);
		}
		return false;
	}

	public bool Equals(Key128 other)
	{
		if (_dummy1 == other._dummy1)
		{
			return _dummy2 == other._dummy2;
		}
		return false;
	}

	public override int GetHashCode()
	{
		return HashCode.Combine<ulong, ulong>(_dummy1, _dummy2);
	}

	public static bool operator ==(Key128 left, Key128 right)
	{
		return left.Equals(right);
	}

	public static bool operator !=(Key128 left, Key128 right)
	{
		return !(left == right);
	}
}
