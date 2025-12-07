using LibHac.Common;
using LibHac.FsSrv.Sf;
using LibHac.Os;

namespace LibHac.Fs.Shim;

/// <summary>
/// Contains functions for use by the Loader service.
/// </summary>
/// <remarks>Based on nnSdk 14.3.0</remarks>
public static class LoaderApi
{
	public static Result IsArchivedProgram(this FileSystemClient fs, out bool isArchived, ProcessId processId)
	{
		using SharedRef<IFileSystemProxyForLoader> sharedRef = fs.Impl.GetFileSystemProxyForLoaderServiceObject();
		Result result = sharedRef.Get.IsArchivedProgram(out isArchived, processId.Value);
		fs.Impl.AbortIfNeeded(result, "IsArchivedProgram");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}
}
