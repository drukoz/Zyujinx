using System.Runtime.CompilerServices;

namespace LibHac.Common;

public static class Shared
{
	[MethodImpl(256)]
	public static T Move<T>(ref T value)
	{
		T result = value;
		value = default(T);
		return result;
	}

	[MethodImpl(256)]
	public static void Move<T>(out T dest, ref T value)
	{
		dest = value;
		value = default(T);
	}
}
