using System;
using System.Diagnostics;

namespace LibHac.Ncm;

[DebuggerDisplay("{Value}")]
public readonly struct DataId : IEquatable<DataId>, IComparable<DataId>
{
	public readonly ulong Value;

	public static DataId InvalidId => default(DataId);

	public DataId(ulong value)
	{
		Value = value;
	}

	public override string ToString()
	{
		return $"{Value:X16}";
	}

	public override bool Equals(object obj)
	{
		if (obj is DataId other)
		{
			return Equals(other);
		}
		return false;
	}

	public bool Equals(DataId other)
	{
		return Value == other.Value;
	}

	public int CompareTo(DataId other)
	{
		return Value.CompareTo(other.Value);
	}

	public override int GetHashCode()
	{
		return Value.GetHashCode();
	}

	public static bool operator ==(DataId left, DataId right)
	{
		return left.Equals(right);
	}

	public static bool operator !=(DataId left, DataId right)
	{
		return !(left == right);
	}

	public static bool operator <(DataId left, DataId right)
	{
		return left.CompareTo(right) < 0;
	}

	public static bool operator >(DataId left, DataId right)
	{
		return left.CompareTo(right) > 0;
	}

	public static bool operator <=(DataId left, DataId right)
	{
		return left.CompareTo(right) <= 0;
	}

	public static bool operator >=(DataId left, DataId right)
	{
		return left.CompareTo(right) >= 0;
	}
}
