using System;

namespace LibHac;

public readonly struct TimeSpanType : IEquatable<TimeSpanType>, IComparable<TimeSpanType>
{
	private readonly long _nanoSeconds;

	private TimeSpanType(long nanoSeconds)
	{
		_nanoSeconds = nanoSeconds;
	}

	public static TimeSpanType FromNanoSeconds(long nanoSeconds)
	{
		return new TimeSpanType(nanoSeconds);
	}

	public static TimeSpanType FromMicroSeconds(long microSeconds)
	{
		return new TimeSpanType(microSeconds * 1000);
	}

	public static TimeSpanType FromMilliSeconds(long milliSeconds)
	{
		return new TimeSpanType(milliSeconds * 1000000);
	}

	public static TimeSpanType FromSeconds(long seconds)
	{
		return new TimeSpanType(seconds * 1000000000);
	}

	public static TimeSpanType FromMinutes(long minutes)
	{
		return new TimeSpanType(minutes * 60000000000L);
	}

	public static TimeSpanType FromHours(long hours)
	{
		return new TimeSpanType(hours * 3600000000000L);
	}

	public static TimeSpanType FromDays(long days)
	{
		return new TimeSpanType(days * 86400000000000L);
	}

	public long GetNanoSeconds()
	{
		return _nanoSeconds;
	}

	public long GetMicroSeconds()
	{
		return _nanoSeconds / 1000;
	}

	public long GetMilliSeconds()
	{
		return _nanoSeconds / 1000000;
	}

	public long GetSeconds()
	{
		return _nanoSeconds / 1000000000;
	}

	public long GetMinutes()
	{
		return _nanoSeconds / 60000000000L;
	}

	public long GetHours()
	{
		return _nanoSeconds / 3600000000000L;
	}

	public long GetDays()
	{
		return _nanoSeconds / 86400000000000L;
	}

	public static bool operator ==(TimeSpanType left, TimeSpanType right)
	{
		return left._nanoSeconds == right._nanoSeconds;
	}

	public static bool operator !=(TimeSpanType left, TimeSpanType right)
	{
		return left._nanoSeconds != right._nanoSeconds;
	}

	public static bool operator <(TimeSpanType left, TimeSpanType right)
	{
		return left._nanoSeconds < right._nanoSeconds;
	}

	public static bool operator >(TimeSpanType left, TimeSpanType right)
	{
		return left._nanoSeconds > right._nanoSeconds;
	}

	public static bool operator <=(TimeSpanType left, TimeSpanType right)
	{
		return left._nanoSeconds <= right._nanoSeconds;
	}

	public static bool operator >=(TimeSpanType left, TimeSpanType right)
	{
		return left._nanoSeconds >= right._nanoSeconds;
	}

	public static TimeSpanType operator +(TimeSpanType left, TimeSpanType right)
	{
		return new TimeSpanType(left._nanoSeconds + right._nanoSeconds);
	}

	public static TimeSpanType operator -(TimeSpanType left, TimeSpanType right)
	{
		return new TimeSpanType(left._nanoSeconds - right._nanoSeconds);
	}

	public override bool Equals(object obj)
	{
		if (obj is TimeSpanType other)
		{
			return Equals(other);
		}
		return false;
	}

	public bool Equals(TimeSpanType other)
	{
		return _nanoSeconds == other._nanoSeconds;
	}

	public override int GetHashCode()
	{
		return (int)_nanoSeconds;
	}

	public int CompareTo(TimeSpanType other)
	{
		return _nanoSeconds.CompareTo(other._nanoSeconds);
	}

	public override string ToString()
	{
		return _nanoSeconds.ToString();
	}
}
