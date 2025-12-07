using LibHac.Common;
using LibHac.Fs.Impl;
using LibHac.Fs.Shim;
using LibHac.FsSrv.Sf;

namespace LibHac.Fs;

public static class AccessLog
{
	public static Result GetGlobalAccessLogMode(this FileSystemClient fs, out GlobalAccessLogMode mode)
	{
		if (fs.Globals.AccessLog.IsServerless)
		{
			mode = fs.Globals.AccessLog.GlobalAccessLogMode;
			return Result.Success;
		}
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		Result globalAccessLogMode = sharedRef.Get.GetGlobalAccessLogMode(out mode);
		fs.Impl.AbortIfNeeded(globalAccessLogMode, "GetGlobalAccessLogMode");
		return globalAccessLogMode;
	}

	public static Result SetGlobalAccessLogMode(this FileSystemClient fs, GlobalAccessLogMode mode)
	{
		if (fs.Globals.AccessLog.IsServerless)
		{
			fs.Globals.AccessLog.GlobalAccessLogMode = mode;
			return Result.Success;
		}
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		Result result = sharedRef.Get.SetGlobalAccessLogMode(mode);
		fs.Impl.AbortIfNeeded(result, "SetGlobalAccessLogMode");
		return result;
	}

	public static void SetLocalAccessLog(this FileSystemClient fs, bool enabled)
	{
		SetLocalAccessLogImpl(fs, enabled);
	}

	public static void SetLocalApplicationAccessLog(this FileSystemClient fs, bool enabled)
	{
		SetLocalAccessLogImpl(fs, enabled);
	}

	public static void SetLocalSystemAccessLogForDebug(this FileSystemClient fs, bool enabled)
	{
		if (enabled)
		{
			fs.Globals.AccessLog.LocalAccessLogTarget |= AccessLogTarget.All;
		}
		else
		{
			fs.Globals.AccessLog.LocalAccessLogTarget &= ~AccessLogTarget.All;
		}
	}

	/// <summary>
	/// Sets whether the FS access log should call the FS service when getting or setting the
	/// global access log mode. This allows the access log to be used when using an FS client without a server.
	/// </summary>
	/// <param name="fs">The <see cref="T:LibHac.Fs.FileSystemClient" /> to use.</param>
	/// <param name="isServerless">Does this client lack an FS server?</param>
	public static void SetServerlessAccessLog(this FileSystemClient fs, bool isServerless)
	{
		fs.Globals.AccessLog.IsServerless = isServerless;
	}

	private static void SetLocalAccessLogImpl(FileSystemClient fs, bool enabled)
	{
		if (enabled)
		{
			fs.Globals.AccessLog.LocalAccessLogTarget |= AccessLogTarget.Application;
		}
		else
		{
			fs.Globals.AccessLog.LocalAccessLogTarget &= ~AccessLogTarget.Application;
		}
	}

	public static void OutputApplicationInfoAccessLog(this FileSystemClient fs, in ApplicationInfo applicationInfo)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		sharedRef.Get.OutputApplicationInfoAccessLog(in applicationInfo).IgnoreResult();
	}
}
