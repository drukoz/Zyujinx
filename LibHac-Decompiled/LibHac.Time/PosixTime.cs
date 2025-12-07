using System;

namespace LibHac.Time;

public readonly struct PosixTime : IComparable<PosixTime>, IEquatable<PosixTime>
{
	public readonly long Value;

	public PosixTime(long value)
	{
		Value = value;
	}

	public static PosixTime operator +(PosixTime left, TimeSpan right)
	{
		return new PosixTime(left.Value + right.GetSeconds());
	}

	public static PosixTime operator -(PosixTime left, TimeSpan right)
	{
		return new PosixTime(left.Value - right.GetSeconds());
	}

	public static TimeSpan operator -(PosixTime left, PosixTime right)
	{
		return TimeSpan.FromSeconds(left.Value - right.Value);
	}

	public static bool operator ==(PosixTime left, PosixTime right)
	{
		return left.Value == right.Value;
	}

	public static bool operator !=(PosixTime left, PosixTime right)
	{
		return left.Value != right.Value;
	}

	public static bool operator <=(PosixTime left, PosixTime right)
	{
		return left.Value <= right.Value;
	}

	public static bool operator >=(PosixTime left, PosixTime right)
	{
		return left.Value >= right.Value;
	}

	public static bool operator <(PosixTime left, PosixTime right)
	{
		return left.Value < right.Value;
	}

	public static bool operator >(PosixTime left, PosixTime right)
	{
		return left.Value > right.Value;
	}

	public bool Equals(PosixTime other)
	{
		return Value == other.Value;
	}

	public int CompareTo(PosixTime other)
	{
		return Value.CompareTo(other.Value);
	}

	public override bool Equals(object obj)
	{
		if (obj is PosixTime other)
		{
			return Equals(other);
		}
		return false;
	}

	public override int GetHashCode()
	{
		return Value.GetHashCode();
	}
}
