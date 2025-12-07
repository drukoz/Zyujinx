using System;

namespace LibHac.Os;

public readonly struct Tick : IEquatable<Tick>
{
	private readonly long _ticks;

	public Tick(long ticks)
	{
		_ticks = ticks;
	}

	public long GetInt64Value()
	{
		return _ticks;
	}

	public TimeSpan ToTimeSpan(OsState os)
	{
		return os.ConvertToTimeSpan(this);
	}

	public static Tick operator +(Tick left, Tick right)
	{
		return new Tick(left._ticks + right._ticks);
	}

	public static Tick operator -(Tick left, Tick right)
	{
		return new Tick(left._ticks - right._ticks);
	}

	public static bool operator ==(Tick left, Tick right)
	{
		return left._ticks == right._ticks;
	}

	public static bool operator !=(Tick left, Tick right)
	{
		return left._ticks != right._ticks;
	}

	public static bool operator <(Tick left, Tick right)
	{
		return left._ticks < right._ticks;
	}

	public static bool operator >(Tick left, Tick right)
	{
		return left._ticks > right._ticks;
	}

	public static bool operator <=(Tick left, Tick right)
	{
		return left._ticks <= right._ticks;
	}

	public static bool operator >=(Tick left, Tick right)
	{
		return left._ticks >= right._ticks;
	}

	public override bool Equals(object obj)
	{
		if (obj is Tick other)
		{
			return Equals(other);
		}
		return false;
	}

	public bool Equals(Tick other)
	{
		return _ticks == other._ticks;
	}

	public override int GetHashCode()
	{
		return _ticks.GetHashCode();
	}

	public override string ToString()
	{
		return _ticks.ToString();
	}
}
