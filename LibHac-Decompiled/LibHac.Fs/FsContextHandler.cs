using System;

namespace LibHac.Fs;

public static class FsContextHandler
{
	[ThreadStatic]
	private static FsContext _currentThreadContext;

	internal static AbortSpecifier DefaultResultHandler(FileSystemClient fs, Result result)
	{
		if (fs.Globals.FsContextHandler.IsAutoAbortEnabled)
		{
			return AbortSpecifier.Default;
		}
		return AbortSpecifier.Return;
	}

	internal static AbortSpecifier AllReturnResultHandler(FileSystemClient fs, Result result)
	{
		return AbortSpecifier.Return;
	}

	public static void SetEnabledAutoAbort(this FileSystemClient fs, bool isEnabled)
	{
		fs.Globals.FsContextHandler.IsAutoAbortEnabled = isEnabled;
	}

	public static void SetDefaultFsContextResultHandler(this FileSystemClient fs, ResultHandler resultHandler)
	{
		fs.Globals.FsContextHandler.DefaultContext.SetHandler(resultHandler ?? new ResultHandler(DefaultResultHandler));
	}

	public static ref FsContext GetCurrentThreadFsContext(this FileSystemClient fs)
	{
		if (_currentThreadContext.IsValid)
		{
			return ref _currentThreadContext;
		}
		return ref fs.Globals.FsContextHandler.DefaultContext;
	}

	public static void SetCurrentThreadFsContext(this FileSystemClient fs, FsContext context)
	{
		_currentThreadContext = context;
	}

	public static bool IsResolubleAccessFailureResult(Result result)
	{
		return ResultFs.GameCardAccessFailed.Includes(result);
	}

	public static bool IsAutoAbortPolicyCustomized(this FileSystemClient fs)
	{
		if (fs.Globals.FsContextHandler.IsAutoAbortEnabled)
		{
			return (global::System.Delegate)fs.GetCurrentThreadFsContext().GetHandler() != (global::System.Delegate)new ResultHandler(DefaultResultHandler);
		}
		return true;
	}
}
