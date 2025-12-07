using System.Runtime.CompilerServices;

namespace LibHac.Sf;

public static class ResultSf
{
	public const int ModuleSf = 10;

	/// <summary>Error code: 2010-0001; Inner value: 0x20a</summary>
	public static Result.Base NotSupported => new Result.Base(10, 1);

	/// <summary>Error code: 2010-0003; Inner value: 0x60a</summary>
	public static Result.Base PreconditionViolation => new Result.Base(10, 3);

	/// <summary>Error code: 2010-0010; Range: 10-19; Inner value: 0x140a</summary>
	public static Result.Base MemoryAllocationFailed => new Result.Base(10, 10, 19);

	/// <summary>Error code: 2010-0811; Range: 811-819</summary>
	public static Result.Base.Abstract RequestDeferred
	{
		[MethodImpl(256)]
		get
		{
			return new Result.Base.Abstract(10, 811, 819);
		}
	}

	/// <summary>Error code: 2010-0812; Inner value: 0x6580a</summary>
	public static Result.Base RequestDeferredByUser => new Result.Base(10, 812);
}
