using LibHac.Common;
using LibHac.Fs.Impl;

namespace LibHac.Fs.Fsa;

/// <summary>
/// Contains functions meant for debug use for interacting with mounted file systems.
/// </summary>
/// <remarks>Based on nnSdk 13.4.0 (FS 13.1.0)</remarks>
public static class UserFileSystemForDebug
{
	internal static Result GetFileTimeStampRawForDebug(this FileSystemClientImpl fs, out FileTimeStampRaw timeStamp, U8Span path)
	{
		UnsafeHelpers.SkipParamInit<FileTimeStampRaw>(out timeStamp);
		FileSystemAccessor fileSystem;
		U8Span subPath;
		Result result = fs.FindFileSystem(out fileSystem, out subPath, path);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return fileSystem.GetFileTimeStampRaw(out timeStamp, subPath);
	}

	public static Result GetFileTimeStampRawForDebug(this FileSystemClient fs, out FileTimeStampRaw timeStamp, U8Span path)
	{
		Result fileTimeStampRawForDebug = fs.Impl.GetFileTimeStampRawForDebug(out timeStamp, path);
		fs.Impl.AbortIfNeeded(fileTimeStampRawForDebug, "GetFileTimeStampRawForDebug");
		return fileTimeStampRawForDebug;
	}
}
