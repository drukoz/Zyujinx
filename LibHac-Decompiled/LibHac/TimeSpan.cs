using System;

namespace LibHac;

public readonly struct TimeSpan : IEquatable<TimeSpan>, IComparable<TimeSpan>
{
	private readonly TimeSpanType _ts;

	public TimeSpan(global::System.IntPtr _)
	{
		_ts = default(TimeSpanType);
	}

	public TimeSpan(TimeSpanType ts)
	{
		_ts = ts;
	}

	public static TimeSpan FromNanoSeconds(long nanoSeconds)
	{
		return new TimeSpan(TimeSpanType.FromNanoSeconds(nanoSeconds));
	}

	public static TimeSpan FromMicroSeconds(long microSeconds)
	{
		return new TimeSpan(TimeSpanType.FromMicroSeconds(microSeconds));
	}

	public static TimeSpan FromMilliSeconds(long milliSeconds)
	{
		return new TimeSpan(TimeSpanType.FromMilliSeconds(milliSeconds));
	}

	public static TimeSpan FromSeconds(long seconds)
	{
		return new TimeSpan(TimeSpanType.FromSeconds(seconds));
	}

	public static TimeSpan FromMinutes(long minutes)
	{
		return new TimeSpan(TimeSpanType.FromMinutes(minutes));
	}

	public static TimeSpan FromHours(long hours)
	{
		return new TimeSpan(TimeSpanType.FromHours(hours));
	}

	public static TimeSpan FromDays(long days)
	{
		return new TimeSpan(TimeSpanType.FromDays(days));
	}

	public long GetNanoSeconds()
	{
		return _ts.GetNanoSeconds();
	}

	public long GetMicroSeconds()
	{
		return _ts.GetMicroSeconds();
	}

	public long GetMilliSeconds()
	{
		return _ts.GetMilliSeconds();
	}

	public long GetSeconds()
	{
		return _ts.GetSeconds();
	}

	public long GetMinutes()
	{
		return _ts.GetMinutes();
	}

	public long GetHours()
	{
		return _ts.GetHours();
	}

	public long GetDays()
	{
		return _ts.GetDays();
	}

	public static bool operator ==(TimeSpan left, TimeSpan right)
	{
		return left.Equals(right);
	}

	public static bool operator !=(TimeSpan left, TimeSpan right)
	{
		return !(left == right);
	}

	public static bool operator <(TimeSpan left, TimeSpan right)
	{
		return left._ts < right._ts;
	}

	public static bool operator >(TimeSpan left, TimeSpan right)
	{
		return left._ts > right._ts;
	}

	public static bool operator <=(TimeSpan left, TimeSpan right)
	{
		return left._ts <= right._ts;
	}

	public static bool operator >=(TimeSpan left, TimeSpan right)
	{
		return left._ts >= right._ts;
	}

	public static TimeSpan operator +(TimeSpan left, TimeSpan right)
	{
		return new TimeSpan(left._ts + right._ts);
	}

	public static TimeSpan operator -(TimeSpan left, TimeSpan right)
	{
		return new TimeSpan(left._ts - right._ts);
	}

	public static implicit operator TimeSpanType(TimeSpan ts)
	{
		return ts._ts;
	}

	public override bool Equals(object obj)
	{
		if (obj is TimeSpan other)
		{
			return Equals(other);
		}
		return false;
	}

	public bool Equals(TimeSpan other)
	{
		return _ts == other._ts;
	}

	public override int GetHashCode()
	{
		return ((object)_ts).GetHashCode();
	}

	public int CompareTo(TimeSpan other)
	{
		return _ts.CompareTo(other._ts);
	}

	public override string ToString()
	{
		return ((object)_ts).ToString();
	}
}
