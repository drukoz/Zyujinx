using System.Runtime.CompilerServices;

namespace LibHac.Sf.Impl;

public static class ResultSfImpl
{
	public const int ModuleSf = 10;

	/// <summary>Error code: 2010-0800; Range: 800-899</summary>
	public static Result.Base.Abstract RequestContextChanged
	{
		[MethodImpl(256)]
		get
		{
			return new Result.Base.Abstract(10, 800, 899);
		}
	}

	/// <summary>Error code: 2010-0801; Range: 801-809</summary>
	public static Result.Base.Abstract RequestInvalidated
	{
		[MethodImpl(256)]
		get
		{
			return new Result.Base.Abstract(10, 801, 809);
		}
	}

	/// <summary>Error code: 2010-0802; Inner value: 0x6440a</summary>
	public static Result.Base RequestInvalidatedByUser => new Result.Base(10, 802);
}
