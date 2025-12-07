using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using LibHac.Common;

namespace LibHac.Spl;

[StructLayout(0, Size = 16)]
public struct AccessKey : IEquatable<AccessKey>
{
	private readonly Key128 Key;

	[UnscopedRef]
	public global::System.ReadOnlySpan<byte> Value => global::System.Span<byte>.op_Implicit(SpanHelpers.AsByteSpan(ref this));

	public AccessKey(global::System.ReadOnlySpan<byte> bytes)
	{
		Key = new Key128(bytes);
	}

	public override string ToString()
	{
		Key128 key = Key;
		return ((object)key).ToString();
	}

	public override bool Equals(object obj)
	{
		if (obj is AccessKey other)
		{
			return Equals(other);
		}
		return false;
	}

	public bool Equals(AccessKey other)
	{
		return Key.Equals(other.Key);
	}

	public override int GetHashCode()
	{
		Key128 key = Key;
		return ((object)key).GetHashCode();
	}

	public static bool operator ==(AccessKey left, AccessKey right)
	{
		return left.Equals(right);
	}

	public static bool operator !=(AccessKey left, AccessKey right)
	{
		return !(left == right);
	}
}
