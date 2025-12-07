using LibHac.Common;
using LibHac.FsSrv.Sf;

namespace LibHac.Fs.Shim;

/// <summary>
/// Contains functions for suspending, resuming, and checking sdmmc status.
/// </summary>
/// <remarks>Based on nnSdk 14.3.0</remarks>
public static class SdmmcControl
{
	public static Result GetSdmmcConnectionStatus(this FileSystemClient fs, out SdmmcSpeedMode outSpeedMode, out SdmmcBusWidth outBusWidth, SdmmcPort port)
	{
		UnsafeHelpers.SkipParamInit<SdmmcSpeedMode, SdmmcBusWidth>(out outSpeedMode, out outBusWidth);
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		using SharedRef<IDeviceOperator> sharedRef2 = default(SharedRef<IDeviceOperator>);
		Result result = sharedRef.Get.OpenDeviceOperator(ref sharedRef2.Ref);
		fs.Impl.AbortIfNeeded(result, "GetSdmmcConnectionStatus");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = sharedRef2.Get.GetSdmmcConnectionStatus(out var outSpeedMode2, out var outBusWidth2, (int)port);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		outSpeedMode = (SdmmcSpeedMode)outSpeedMode2;
		outBusWidth = (SdmmcBusWidth)outBusWidth2;
		return Result.Success;
	}

	public static Result SuspendSdmmcControl(this FileSystemClient fs)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		using SharedRef<IDeviceOperator> sharedRef2 = default(SharedRef<IDeviceOperator>);
		Result result = sharedRef.Get.OpenDeviceOperator(ref sharedRef2.Ref);
		fs.Impl.AbortIfNeeded(result, "SuspendSdmmcControl");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = sharedRef2.Get.SuspendSdmmcControl();
		fs.Impl.AbortIfNeeded(result, "SuspendSdmmcControl");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result ResumeSdmmcControl(this FileSystemClient fs)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		using SharedRef<IDeviceOperator> sharedRef2 = default(SharedRef<IDeviceOperator>);
		Result result = sharedRef.Get.OpenDeviceOperator(ref sharedRef2.Ref);
		fs.Impl.AbortIfNeeded(result, "ResumeSdmmcControl");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = sharedRef2.Get.ResumeSdmmcControl();
		fs.Impl.AbortIfNeeded(result, "ResumeSdmmcControl");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}
}
