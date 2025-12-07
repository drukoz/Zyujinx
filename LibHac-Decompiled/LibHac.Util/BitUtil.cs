using System.Numerics;
using System.Runtime.CompilerServices;

namespace LibHac.Util;

public static class BitUtil
{
	[MethodImpl(256)]
	public static bool IsPowerOfTwo<T>(T value) where T : IBitwiseOperators<T, T, T>, INumberBase<T>
	{
		if (!((INumberBase<T>)T).IsNegative(value) && !((INumberBase<T>)T).IsZero(value))
		{
			return ((INumberBase<T>)T).IsZero(ResetLeastSignificantOneBit(value));
		}
		return false;
	}

	[MethodImpl(256)]
	public static T ResetLeastSignificantOneBit<T>(T value) where T : IBitwiseOperators<T, T, T>, INumberBase<T>
	{
		return value & (value - ((INumberBase<T>)T).One);
	}

	[MethodImpl(256)]
	public static int CountLeadingZeros<T>(T value) where T : IBinaryInteger<T>
	{
		return int.CreateTruncating<T>(((IBinaryInteger<T>)T).LeadingZeroCount(value));
	}

	[MethodImpl(256)]
	public static T DivideUp<T>(T value, T divisor) where T : INumberBase<T>
	{
		return (value + divisor - ((INumberBase<T>)T).One) / divisor;
	}
}
