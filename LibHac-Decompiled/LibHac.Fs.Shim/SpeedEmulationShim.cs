using LibHac.Common;
using LibHac.FsSrv.Sf;

namespace LibHac.Fs.Shim;

public static class SpeedEmulationShim
{
	public static Result SetSpeedEmulationMode(this FileSystemClient fs, SpeedEmulationMode mode)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		using SharedRef<IDeviceOperator> sharedRef2 = default(SharedRef<IDeviceOperator>);
		Result result = sharedRef.Get.OpenDeviceOperator(ref sharedRef2.Ref);
		fs.Impl.AbortIfNeeded(result, "SetSpeedEmulationMode");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = sharedRef2.Get.SetSpeedEmulationMode((int)mode);
		fs.Impl.AbortIfNeeded(result, "SetSpeedEmulationMode");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result GetSpeedEmulationMode(this FileSystemClient fs, out SpeedEmulationMode outMode)
	{
		UnsafeHelpers.SkipParamInit<SpeedEmulationMode>(out outMode);
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		using SharedRef<IDeviceOperator> sharedRef2 = default(SharedRef<IDeviceOperator>);
		Result result = sharedRef.Get.OpenDeviceOperator(ref sharedRef2.Ref);
		fs.Impl.AbortIfNeeded(result, "GetSpeedEmulationMode");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = sharedRef2.Get.GetSpeedEmulationMode(out var outMode2);
		fs.Impl.AbortIfNeeded(result, "GetSpeedEmulationMode");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		outMode = (SpeedEmulationMode)outMode2;
		return Result.Success;
	}
}
