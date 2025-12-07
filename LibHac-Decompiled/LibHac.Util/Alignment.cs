using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace LibHac.Util;

public static class Alignment
{
	public static T AlignUp<T>(T value, ulong alignment) where T : IBinaryNumber<T>
	{
		ulong num = alignment - 1;
		return ((INumberBase<ulong>)T).CreateTruncating<ulong>((ulong.CreateTruncating<T>(value) + num) & ~num);
	}

	public static T AlignDown<T>(T value, ulong alignment) where T : IBinaryNumber<T>
	{
		ulong num = alignment - 1;
		return ((INumberBase<ulong>)T).CreateTruncating<ulong>(ulong.CreateTruncating<T>(value) & ~num);
	}

	public static T AlignDown<T>(T value, long alignment) where T : IBinaryNumber<T>
	{
		return AlignDown(value, (ulong)alignment);
	}

	public static bool IsAligned<T>(T value, ulong alignment) where T : IBinaryNumber<T>
	{
		ulong num = alignment - 1;
		return (ulong.CreateTruncating<T>(value) & num) == 0;
	}

	public static bool IsAligned<T>(global::System.ReadOnlySpan<T> buffer, ulong alignment)
	{
		return IsAligned(ref MemoryMarshal.GetReference<T>(buffer), alignment);
	}

	public unsafe static bool IsAligned<T>(ref T pointer, ulong alignment)
	{
		return Alignment.IsAligned<ulong>((ulong)global::System.Runtime.CompilerServices.Unsafe.AsPointer<T>(ref pointer), alignment);
	}

	public static T GetAlignment<T>(T value) where T : IUnsignedNumber<T>, IBinaryInteger<T>
	{
		return value & -value;
	}
}
