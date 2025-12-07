using System;
using System.Diagnostics;

namespace LibHac.Ncm;

[DebuggerDisplay("{Value}")]
public readonly struct ProgramId : IEquatable<ProgramId>, IComparable<ProgramId>
{
	public readonly ulong Value;

	public static ProgramId InvalidId => default(ProgramId);

	public ProgramId(ulong value)
	{
		Value = value;
	}

	public override string ToString()
	{
		return $"{Value:X16}";
	}

	public override bool Equals(object obj)
	{
		if (obj is ProgramId other)
		{
			return Equals(other);
		}
		return false;
	}

	public bool Equals(ProgramId other)
	{
		return Value == other.Value;
	}

	public int CompareTo(ProgramId other)
	{
		return Value.CompareTo(other.Value);
	}

	public override int GetHashCode()
	{
		return Value.GetHashCode();
	}

	public static bool operator ==(ProgramId left, ProgramId right)
	{
		return left.Equals(right);
	}

	public static bool operator !=(ProgramId left, ProgramId right)
	{
		return !(left == right);
	}

	public static bool operator <(ProgramId left, ProgramId right)
	{
		return left.CompareTo(right) < 0;
	}

	public static bool operator >(ProgramId left, ProgramId right)
	{
		return left.CompareTo(right) > 0;
	}

	public static bool operator <=(ProgramId left, ProgramId right)
	{
		return left.CompareTo(right) <= 0;
	}

	public static bool operator >=(ProgramId left, ProgramId right)
	{
		return left.CompareTo(right) >= 0;
	}
}
