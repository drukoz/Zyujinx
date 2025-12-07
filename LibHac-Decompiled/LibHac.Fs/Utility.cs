using System;
using LibHac.Account;
using LibHac.Os;

namespace LibHac.Fs;

/// <summary>
/// Contains various utility functions used by FS client code.
/// </summary>
/// <remarks>Based on nnSdk 13.4.0</remarks>
public static class Utility
{
	public static UserId ConvertAccountUidToFsUserId(Uid uid)
	{
		return new UserId(uid.Id.High, uid.Id.Low);
	}

	public static Result CheckUid(HorizonClient hos, Uid uid)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result DoContinuouslyUntilSaveDataListFetched(HorizonClient hos, Func<Result> listGetter)
	{
		Result result = Result.Success;
		long num = 5L;
		for (int i = 0; i < 5; i++)
		{
			Result result2 = listGetter.Invoke();
			if (result2.IsSuccess())
			{
				return result2;
			}
			if (!ResultFs.InvalidHandle.Includes(result2))
			{
				return result2.Miss();
			}
			result = result2;
			hos.Os.SleepThread(TimeSpan.FromMilliSeconds(num));
			num *= 2;
		}
		return result.Log();
	}
}
