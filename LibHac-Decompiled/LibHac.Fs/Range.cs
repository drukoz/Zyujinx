using System;

namespace LibHac.Fs;

/// <summary>
/// Represents a contiguous range of offsets in a piece of data.
/// </summary>
/// <remarks>Based on nnSdk 13.4.0 (FS 13.1.0)</remarks>
public readonly struct Range : IEquatable<Range>, IComparable<Range>
{
	public readonly long Offset;

	public readonly long Size;

	public Range(long offset, long size)
	{
		Offset = offset;
		Size = size;
	}

	public bool Contains(Range range)
	{
		if (Offset <= range.Offset)
		{
			return range.Offset + range.Size <= Offset + Size;
		}
		return false;
	}

	public bool HasIntersection(Range range)
	{
		if (Offset + Size > range.Offset)
		{
			return range.Offset + range.Size > Offset;
		}
		return false;
	}

	public bool IsAdjacent(Range range)
	{
		if (Offset + Size != range.Offset)
		{
			return range.Offset + range.Size == Offset;
		}
		return true;
	}

	public Range MakeMerge(Range range)
	{
		long num = Offset + Size;
		long num2 = range.Offset + range.Size;
		long num3 = Math.Min(Offset, range.Offset);
		long num4 = Math.Max(num, num2);
		return new Range(num3, num4 - num3);
	}

	public static bool operator <(Range lhs, Range rhs)
	{
		return lhs.Offset < rhs.Offset;
	}

	public static bool operator >(Range lhs, Range rhs)
	{
		return lhs.Offset > rhs.Offset;
	}

	public static bool operator ==(Range lhs, Range rhs)
	{
		return lhs.Offset == rhs.Offset;
	}

	public static bool operator !=(Range lhs, Range rhs)
	{
		return lhs.Offset != rhs.Offset;
	}

	public bool Equals(Range other)
	{
		return Offset == other.Offset;
	}

	public override bool Equals(object obj)
	{
		if (obj is Range other)
		{
			return Equals(other);
		}
		return false;
	}

	public int CompareTo(Range other)
	{
		return Offset.CompareTo(other.Offset);
	}

	public override int GetHashCode()
	{
		return Offset.GetHashCode();
	}
}
