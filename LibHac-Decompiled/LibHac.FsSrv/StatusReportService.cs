using LibHac.Fs;

namespace LibHac.FsSrv;

/// <summary>
/// Handles status-report-related calls for <see cref="T:LibHac.FsSrv.FileSystemProxyImpl" />.
/// </summary>
/// <remarks><para>This struct handles forwarding calls to the <see cref="T:LibHac.FsSrv.StatusReportServiceImpl" /> object.
/// No permissions are needed to call any of this struct's functions.</para>
/// <para>Based on nnSdk 14.3.0 (FS 14.1.0)</para></remarks>
public readonly struct StatusReportService
{
	private readonly StatusReportServiceImpl _serviceImpl;

	public StatusReportService(StatusReportServiceImpl serviceImpl)
	{
		_serviceImpl = serviceImpl;
	}

	public Result GetAndClearFileSystemProxyErrorInfo(out FileSystemProxyErrorInfo errorInfo)
	{
		return _serviceImpl.GetAndClearFileSystemProxyErrorInfo(out errorInfo);
	}

	public Result GetAndClearMemoryReportInfo(out MemoryReportInfo reportInfo)
	{
		return _serviceImpl.GetAndClearMemoryReportInfo(out reportInfo);
	}

	public Result GetFsStackUsage(out uint stackUsage, FsStackUsageThreadType threadType)
	{
		stackUsage = _serviceImpl.ReportStackUsage(threadType);
		return Result.Success;
	}
}
