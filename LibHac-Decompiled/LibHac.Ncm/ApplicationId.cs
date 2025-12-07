using System;

namespace LibHac.Ncm;

public readonly struct ApplicationId : IEquatable<ApplicationId>
{
	public readonly ulong Value;

	public static ApplicationId InvalidId => default(ApplicationId);

	public static ApplicationId Start => new ApplicationId(72057594037993472uL);

	public static ApplicationId End => new ApplicationId(144115188075855871uL);

	public ApplicationId(ulong value)
	{
		Value = value;
	}

	public static implicit operator ProgramId(ApplicationId id)
	{
		return new ProgramId(id.Value);
	}

	public static bool IsApplicationId(ProgramId programId)
	{
		if (Start <= programId)
		{
			return programId <= End;
		}
		return false;
	}

	public bool Equals(ApplicationId other)
	{
		return Value == other.Value;
	}

	public override bool Equals(object obj)
	{
		if (obj is ApplicationId other)
		{
			return Equals(other);
		}
		return false;
	}

	public override int GetHashCode()
	{
		return Value.GetHashCode();
	}

	public static bool operator ==(ApplicationId left, ApplicationId right)
	{
		return left.Equals(right);
	}

	public static bool operator !=(ApplicationId left, ApplicationId right)
	{
		return !left.Equals(right);
	}
}
