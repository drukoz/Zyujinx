using System.Numerics;
using System.Runtime.CompilerServices;

namespace LibHac.Util;

public static class IntUtil
{
	private static bool IsSignedType<T>() where T : INumber<T>
	{
		return ((INumberBase<T>)T).IsNegative(((INumberBase<T>)T).Zero - ((INumberBase<T>)T).One);
	}

	[MethodImpl(8)]
	public static bool IsIntValueRepresentable<TTo, TFrom>(TFrom value) where TTo : IMinMaxValue<TTo>, INumber<TTo> where TFrom : IMinMaxValue<TFrom>, INumber<TFrom>
	{
		if (IsSignedType<TFrom>())
		{
			if (IsSignedType<TTo>())
			{
				return IsIntValueRepresentableImplSToS<TTo, TFrom>(value);
			}
			return IsIntValueRepresentableImplSToU<TTo, TFrom>(value);
		}
		if (IsSignedType<TTo>())
		{
			return IsIntValueRepresentableImplUToS<TTo, TFrom>(value);
		}
		return IsIntValueRepresentableImplUToU<TTo, TFrom>(value);
	}

	[MethodImpl(256)]
	private static bool IsIntValueRepresentableImplSToS<TTo, TFrom>(TFrom value) where TTo : IMinMaxValue<TTo>, INumber<TTo> where TFrom : IMinMaxValue<TFrom>, INumber<TFrom>
	{
		if (long.CreateTruncating<TTo>(((IMinMaxValue<TTo>)TTo).MinValue) <= long.CreateTruncating<TFrom>(((IMinMaxValue<TFrom>)TFrom).MinValue) && long.CreateTruncating<TFrom>(((IMinMaxValue<TFrom>)TFrom).MaxValue) <= long.CreateTruncating<TTo>(((IMinMaxValue<TTo>)TTo).MaxValue))
		{
			return true;
		}
		if (long.CreateTruncating<TTo>(((IMinMaxValue<TTo>)TTo).MinValue) <= long.CreateTruncating<TFrom>(value))
		{
			return long.CreateTruncating<TFrom>(value) <= long.CreateTruncating<TTo>(((IMinMaxValue<TTo>)TTo).MaxValue);
		}
		return false;
	}

	[MethodImpl(256)]
	private static bool IsIntValueRepresentableImplUToU<TTo, TFrom>(TFrom value) where TTo : IMinMaxValue<TTo>, INumber<TTo> where TFrom : IMinMaxValue<TFrom>, INumber<TFrom>
	{
		if (ulong.CreateTruncating<TTo>(((IMinMaxValue<TTo>)TTo).MinValue) <= ulong.CreateTruncating<TFrom>(((IMinMaxValue<TFrom>)TFrom).MinValue) && ulong.CreateTruncating<TFrom>(((IMinMaxValue<TFrom>)TFrom).MaxValue) <= ulong.CreateTruncating<TTo>(((IMinMaxValue<TTo>)TTo).MaxValue))
		{
			return true;
		}
		if (ulong.CreateTruncating<TTo>(((IMinMaxValue<TTo>)TTo).MinValue) <= ulong.CreateTruncating<TFrom>(value))
		{
			return ulong.CreateTruncating<TFrom>(value) <= ulong.CreateTruncating<TTo>(((IMinMaxValue<TTo>)TTo).MaxValue);
		}
		return false;
	}

	[MethodImpl(256)]
	private static bool IsIntValueRepresentableImplSToU<TTo, TFrom>(TFrom value) where TTo : IMinMaxValue<TTo>, INumber<TTo> where TFrom : IMinMaxValue<TFrom>, INumber<TFrom>, IComparisonOperators<TFrom, TFrom, bool>
	{
		if (value < ((INumberBase<TFrom>)TFrom).Zero)
		{
			return false;
		}
		return IsIntValueRepresentableImplUToU<TTo, TFrom>(value);
	}

	[MethodImpl(256)]
	private static bool IsIntValueRepresentableImplUToS<TTo, TFrom>(TFrom value) where TTo : IMinMaxValue<TTo>, INumber<TTo> where TFrom : IMinMaxValue<TFrom>, INumber<TFrom>
	{
		return ulong.CreateTruncating<TFrom>(value) <= ulong.CreateTruncating<TTo>(((IMinMaxValue<TTo>)TTo).MaxValue);
	}

	[MethodImpl(256)]
	public static bool CanAddWithoutOverflow<T>(T x, T y) where T : IMinMaxValue<T>, INumber<T>
	{
		if (y >= ((INumberBase<T>)T).Zero)
		{
			return x <= ((IMinMaxValue<T>)T).MaxValue - y;
		}
		return x >= ((IMinMaxValue<T>)T).MinValue - y;
	}

	[MethodImpl(256)]
	public static bool CanSubtractWithoutOverflow<T>(T x, T y) where T : IMinMaxValue<T>, INumber<T>
	{
		if (y >= ((INumberBase<T>)T).Zero)
		{
			return x >= ((IMinMaxValue<T>)T).MinValue + y;
		}
		return x <= ((IMinMaxValue<T>)T).MaxValue + y;
	}

	[MethodImpl(256)]
	public static bool CanMultiplyWithoutOverflow<T>(T x, T y) where T : IMinMaxValue<T>, INumber<T>
	{
		if (x == ((INumberBase<T>)T).Zero || y == ((INumberBase<T>)T).Zero)
		{
			return true;
		}
		if (x > ((INumberBase<T>)T).Zero)
		{
			if (y > ((INumberBase<T>)T).Zero)
			{
				return y <= ((IMinMaxValue<T>)T).MaxValue / x;
			}
			return y >= ((IMinMaxValue<T>)T).MinValue / x;
		}
		if (y > ((INumberBase<T>)T).Zero)
		{
			return x >= ((IMinMaxValue<T>)T).MinValue / y;
		}
		return y >= ((IMinMaxValue<T>)T).MaxValue / x;
	}

	public static bool TryAddWithoutOverflow<T>(out T value, T x, T y) where T : IMinMaxValue<T>, INumber<T>
	{
		if (CanAddWithoutOverflow(x, y))
		{
			value = x + y;
			return true;
		}
		value = default(T);
		return false;
	}

	public static bool TrySubtractWithoutOverflow<T>(out T value, T x, T y) where T : IMinMaxValue<T>, INumber<T>
	{
		if (CanSubtractWithoutOverflow(x, y))
		{
			value = x - y;
			return true;
		}
		value = default(T);
		return false;
	}

	public static bool TryMultiplyWithoutOverflow<T>(out T value, T x, T y) where T : IMinMaxValue<T>, INumber<T>
	{
		if (CanMultiplyWithoutOverflow(x, y))
		{
			value = x * y;
			return true;
		}
		value = default(T);
		return false;
	}
}
