using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using LibHac.Util;

namespace LibHac.Common;

/// <summary>
/// A generic 128-bit ID value.
/// </summary>
[StructLayout(0, Size = 16)]
public struct Id128 : IEquatable<Id128>, IComparable<Id128>, IComparable
{
	public readonly ulong High;

	public readonly ulong Low;

	public static Id128 Zero => default(Id128);

	public Id128(ulong high, ulong low)
	{
		High = high;
		Low = low;
	}

	public unsafe Id128(global::System.ReadOnlySpan<byte> uid)
	{
		global::System.ReadOnlySpan<ulong> readOnlySpan = MemoryMarshal.Cast<byte, ulong>(uid);
		High = *(ulong*)readOnlySpan[0];
		Low = *(ulong*)readOnlySpan[1];
	}

	public override string ToString()
	{
		return AsBytes().ToHexString();
	}

	public bool Equals(Id128 other)
	{
		if (High == other.High)
		{
			return Low == other.Low;
		}
		return false;
	}

	public override bool Equals(object obj)
	{
		if (obj is Id128 other)
		{
			return Equals(other);
		}
		return false;
	}

	public override int GetHashCode()
	{
		return HashCode.Combine<ulong, ulong>(High, Low);
	}

	public int CompareTo(Id128 other)
	{
		int num = High.CompareTo(other.High);
		if (num != 0)
		{
			return num;
		}
		return Low.CompareTo(other.Low);
	}

	public int CompareTo(object obj)
	{
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		if (obj == null)
		{
			return 1;
		}
		if (!(obj is Id128 other))
		{
			throw new ArgumentException("Object must be of type Id128");
		}
		return CompareTo(other);
	}

	public readonly void ToBytes(global::System.Span<byte> output)
	{
		global::System.Span<ulong> span = MemoryMarshal.Cast<byte, ulong>(output);
		span[0] = High;
		span[1] = Low;
	}

	[UnscopedRef]
	public global::System.ReadOnlySpan<byte> AsBytes()
	{
		return global::System.Span<byte>.op_Implicit(SpanHelpers.AsByteSpan(ref this));
	}

	public static bool operator ==(Id128 left, Id128 right)
	{
		return left.Equals(right);
	}

	public static bool operator !=(Id128 left, Id128 right)
	{
		return !left.Equals(right);
	}

	public static bool operator <(Id128 left, Id128 right)
	{
		return left.CompareTo(right) < 0;
	}

	public static bool operator >(Id128 left, Id128 right)
	{
		return left.CompareTo(right) > 0;
	}

	public static bool operator <=(Id128 left, Id128 right)
	{
		return left.CompareTo(right) <= 0;
	}

	public static bool operator >=(Id128 left, Id128 right)
	{
		return left.CompareTo(right) >= 0;
	}
}
