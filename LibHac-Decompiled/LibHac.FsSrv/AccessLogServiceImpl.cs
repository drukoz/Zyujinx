using System;
using LibHac.Fs;
using LibHac.FsSrv.Impl;

namespace LibHac.FsSrv;

public class AccessLogServiceImpl : global::System.IDisposable
{
	public struct Configuration
	{
		public ulong MinimumProgramIdForSdCardLog;

		public FileSystemServer FsServer;
	}

	private Configuration _config;

	private GlobalAccessLogMode _accessLogMode;

	public AccessLogServiceImpl(in Configuration configuration)
	{
		_config = configuration;
	}

	public void Dispose()
	{
	}

	public void SetAccessLogMode(GlobalAccessLogMode mode)
	{
		_accessLogMode = mode;
	}

	public GlobalAccessLogMode GetAccessLogMode()
	{
		return _accessLogMode;
	}

	public Result OutputAccessLogToSdCard(global::System.ReadOnlySpan<byte> text, ulong processId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result OutputAccessLogToSdCard(global::System.ReadOnlySpan<byte> text, ulong programId, ulong processId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result FlushAccessLogSdCardWriter()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result FinalizeAccessLogSdCardWriter()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	internal Result GetProgramInfo(out ProgramInfo programInfo, ulong processId)
	{
		return new ProgramRegistryImpl(_config.FsServer).GetProgramInfo(out programInfo, processId);
	}
}
