using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;

namespace LibHac.Diag;

public static class Abort
{
	internal static void InvokeAbortObserver([In][RequiresLocation] ref AbortInfo abortInfo)
	{
	}

	[DoesNotReturn]
	public static void DoAbort(Result result, string message = null)
	{
		if (string.IsNullOrWhiteSpace(message))
		{
			throw new HorizonResultException(result, "Abort.");
		}
		throw new LibHacException("Abort: " + message);
	}

	[DoesNotReturn]
	public static void DoAbort(string message = null)
	{
		if (string.IsNullOrWhiteSpace(message))
		{
			throw new LibHacException("Abort.");
		}
		throw new LibHacException("Abort: " + message);
	}

	public static void DoAbortUnless([DoesNotReturnIf(false)] bool condition, string message = null)
	{
		if (!condition)
		{
			DoAbort(default(Result), message);
		}
	}

	public static void DoAbortUnless([DoesNotReturnIf(false)] bool condition, Result result, string message = null)
	{
		if (!condition)
		{
			result.Log();
			DoAbort(result, message);
		}
	}

	public static void DoAbortUnlessSuccess(Result result, string message = null)
	{
		if (!result.IsSuccess())
		{
			DoAbort(result, message);
		}
	}

	[DoesNotReturn]
	public static void UnexpectedDefault([CallerMemberName] string caller = "")
	{
		throw new LibHacException("Unexpected value passed to switch statement in " + caller);
	}
}
