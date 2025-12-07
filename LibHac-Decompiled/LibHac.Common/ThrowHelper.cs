using System;

namespace LibHac.Common;

internal static class ThrowHelper
{
	public static void ThrowResult(Result result)
	{
		throw new HorizonResultException(result);
	}

	public static void ThrowResult(Result result, global::System.Exception innerException)
	{
		throw new HorizonResultException(result, string.Empty, innerException);
	}

	public static void ThrowResult(Result result, string message)
	{
		throw new HorizonResultException(result, message);
	}

	public static void ThrowResult(Result result, string message, global::System.Exception innerException)
	{
		throw new HorizonResultException(result, message, innerException);
	}

	internal static void ThrowArgumentOutOfRangeException()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new ArgumentOutOfRangeException();
	}
}
