using System;
using System.Threading;
using LibHac.Fs;
using LibHac.Os;

namespace LibHac.FsSystem.Impl;

internal static class TargetLockedAvoidance
{
	private const int RetryCount = 25;

	private const int SleepTimeMs = 2;

	public static Result RetryToAvoidTargetLocked(Func<Result> func, FileSystemClient? fs = null)
	{
		Result result = func.Invoke();
		for (int i = 0; i < 25; i++)
		{
			if (!ResultFs.TargetLocked.Includes(result))
			{
				break;
			}
			if (fs == null)
			{
				Thread.Sleep(2);
			}
			else
			{
				fs.Hos.Os.SleepThread(TimeSpan.FromMilliSeconds(2L));
			}
			result = func.Invoke();
		}
		return result;
	}
}
