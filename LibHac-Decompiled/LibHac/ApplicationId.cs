using System;

namespace LibHac;

public readonly struct ApplicationId : IEquatable<ApplicationId>
{
	public readonly ulong Value;

	public static ApplicationId InvalidId => default(ApplicationId);

	public ApplicationId(ulong value)
	{
		Value = value;
	}

	public static bool operator ==(ApplicationId left, ApplicationId right)
	{
		return left.Value == right.Value;
	}

	public static bool operator !=(ApplicationId left, ApplicationId right)
	{
		return left.Value != right.Value;
	}

	public override bool Equals(object obj)
	{
		if (obj is ApplicationId other)
		{
			return Equals(other);
		}
		return false;
	}

	public bool Equals(ApplicationId other)
	{
		return Value == other.Value;
	}

	public override int GetHashCode()
	{
		return HashCode.Combine<ulong>(Value);
	}
}
