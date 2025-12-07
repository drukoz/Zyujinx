using LibHac.Common;
using LibHac.FsSrv.Sf;
using LibHac.Time;

namespace LibHac.Fs.Shim;

/// <summary>
/// Contains functions for setting the current time used by FS.
/// </summary>
/// <remarks>Based on nnSdk 14.3.0</remarks>
public static class PosixTimeShim
{
	public static Result SetCurrentPosixTime(this FileSystemClient fs, PosixTime currentPosixTime, int timeDifferenceSeconds)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		Result result = sharedRef.Get.SetCurrentPosixTimeWithTimeDifference(currentPosixTime.Value, timeDifferenceSeconds);
		fs.Impl.AbortIfNeeded(result, "SetCurrentPosixTime");
		return result;
	}
}
