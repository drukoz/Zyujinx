using System;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using LibHac.Common;

namespace LibHac.Account;

[StructLayout(0, Size = 16)]
[DebuggerDisplay("0x{ToString(),nq}")]
public struct Uid : IEquatable<Uid>, IComparable<Uid>, IComparable
{
	public readonly Id128 Id;

	public static Uid InvalidUid => default(Uid);

	public Uid(ulong high, ulong low)
	{
		Id = new Id128(high, low);
	}

	public Uid(global::System.ReadOnlySpan<byte> uid)
	{
		Id = new Id128(uid);
	}

	public override string ToString()
	{
		return $"{Id.High:X16}{Id.Low:X16}";
	}

	public bool Equals(Uid other)
	{
		return Id == other.Id;
	}

	public override bool Equals(object obj)
	{
		if (obj is Uid other)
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

	public int CompareTo(Uid other)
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
		if (!(obj is Uid other))
		{
			throw new ArgumentException("Object must be of type Uid");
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
		return SpanHelpers.AsReadOnlyByteSpan(ref this);
	}

	public static bool operator ==(Uid left, Uid right)
	{
		return left.Equals(right);
	}

	public static bool operator !=(Uid left, Uid right)
	{
		return !left.Equals(right);
	}

	public static bool operator <(Uid left, Uid right)
	{
		return left.CompareTo(right) < 0;
	}

	public static bool operator >(Uid left, Uid right)
	{
		return left.CompareTo(right) > 0;
	}

	public static bool operator <=(Uid left, Uid right)
	{
		return left.CompareTo(right) <= 0;
	}

	public static bool operator >=(Uid left, Uid right)
	{
		return left.CompareTo(right) >= 0;
	}
}
