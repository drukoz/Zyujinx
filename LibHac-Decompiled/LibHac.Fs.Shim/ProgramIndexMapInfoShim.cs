using System;
using LibHac.Common;
using LibHac.FsSrv.Sf;
using LibHac.Sf;

namespace LibHac.Fs.Shim;

/// <summary>
/// Contains functions for registering multi-program application
/// information of the currently running application with FS.
/// </summary>
/// <remarks>Based on nnSdk 14.3.0</remarks>
public static class ProgramIndexMapInfoShim
{
	/// <summary>
	/// Unregisters any previously registered program index map info and registers the provided map info.
	/// </summary>
	/// <param name="fs">The <see cref="T:LibHac.Fs.FileSystemClient" /> to use.</param>
	/// <param name="mapInfo">The program index map info entries to register.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.PermissionDenied" />: Insufficient permissions.</returns>
	public static Result RegisterProgramIndexMapInfo(this FileSystemClient fs, global::System.ReadOnlySpan<ProgramIndexMapInfo> mapInfo)
	{
		if (mapInfo.IsEmpty)
		{
			return Result.Success;
		}
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		Result result = sharedRef.Get.RegisterProgramIndexMapInfo(InBuffer.FromSpan(mapInfo), mapInfo.Length);
		fs.Impl.AbortIfNeeded(result, "RegisterProgramIndexMapInfo");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}
}
