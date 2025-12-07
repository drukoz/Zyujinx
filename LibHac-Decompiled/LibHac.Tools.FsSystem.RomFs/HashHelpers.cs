using System;
using System.Runtime.CompilerServices;

namespace LibHac.Tools.FsSystem.RomFs;

internal static class HashHelpers
{
	public const int HashCollisionThreshold = 100;

	public const int MaxPrimeArrayLength = 2146435069;

	public const int HashPrime = 101;

	public static global::System.ReadOnlySpan<int> Primes => RuntimeHelpers.CreateSpan<int>((RuntimeFieldHandle)/*OpCode not supported: LdMemberToken*/);

	public static bool IsPrime(int candidate)
	{
		if (((uint)candidate & (true ? 1u : 0u)) != 0)
		{
			int num = (int)Math.Sqrt((double)candidate);
			for (int i = 3; i <= num; i += 2)
			{
				if (candidate % i == 0)
				{
					return false;
				}
			}
			return true;
		}
		return candidate == 2;
	}

	public unsafe static int GetPrime(int min)
	{
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		if (min < 0)
		{
			throw new ArgumentException("min");
		}
		for (int i = 0; i < Primes.Length; i++)
		{
			int num = *(int*)Primes[i];
			if (num >= min)
			{
				return num;
			}
		}
		for (int j = min | 1; j < 2147483647; j += 2)
		{
			if (IsPrime(j) && (j - 1) % 101 != 0)
			{
				return j;
			}
		}
		return min;
	}

	public static int ExpandPrime(int oldSize)
	{
		int num = 2 * oldSize;
		if ((uint)num > 2146435069u && 2146435069 > oldSize)
		{
			return 2146435069;
		}
		return GetPrime(num);
	}

	public static int GetRomFsPrime(int min)
	{
		if (min < 3)
		{
			return 3;
		}
		if (min < 19)
		{
			return min | 1;
		}
		for (int i = min | 1; i < 2147483647; i += 2)
		{
			if (i % 2 != 0 && i % 3 != 0 && i % 5 != 0 && i % 7 != 0 && i % 11 != 0 && i % 13 != 0 && i % 17 != 0)
			{
				return i;
			}
		}
		return min;
	}
}
