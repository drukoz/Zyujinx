using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using LibHac.Common;

namespace LibHac.Ncm;

[StructLayout(0, Size = 16)]
public struct ContentId : IEquatable<ContentId>, IComparable<ContentId>, IComparable
{
	public readonly Id128 Id;

	public ContentId(ulong high, ulong low)
	{
		Id = new Id128(high, low);
	}

	public ContentId(global::System.ReadOnlySpan<byte> uid)
	{
		Id = new Id128(uid);
	}

	public override string ToString()
	{
		Id128 id = Id;
		return ((object)id).ToString();
	}

	public bool Equals(ContentId other)
	{
		return Id == other.Id;
	}

	public override bool Equals(object obj)
	{
		if (obj is ContentId other)
		{
			return Equals(other);
		}
		return false;
	}

	public override int GetHashCode()
	{
		Id128 id = Id;
		return ((object)id).GetHashCode();
	}

	public int CompareTo(ContentId other)
	{
		return Id.CompareTo(other.Id);
	}

	public int CompareTo(object obj)
	{
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		if (obj == null)
		{
			return 1;
		}
		if (!(obj is ContentId other))
		{
			throw new ArgumentException("Object must be of type ContentId");
		}
		return CompareTo(other);
	}

	public void ToBytes(global::System.Span<byte> output)
	{
		Id.ToBytes(output);
	}

	[UnscopedRef]
	public global::System.ReadOnlySpan<byte> AsBytes()
	{
		return global::System.Span<byte>.op_Implicit(SpanHelpers.AsByteSpan(ref this));
	}

	public static bool operator ==(ContentId left, ContentId right)
	{
		return left.Equals(right);
	}

	public static bool operator !=(ContentId left, ContentId right)
	{
		return !left.Equals(right);
	}

	public static bool operator <(ContentId left, ContentId right)
	{
		return left.CompareTo(right) < 0;
	}

	public static bool operator >(ContentId left, ContentId right)
	{
		return left.CompareTo(right) > 0;
	}

	public static bool operator <=(ContentId left, ContentId right)
	{
		return left.CompareTo(right) <= 0;
	}

	public static bool operator >=(ContentId left, ContentId right)
	{
		return left.CompareTo(right) >= 0;
	}
}
