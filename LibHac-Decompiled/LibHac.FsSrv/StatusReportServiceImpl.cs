using LibHac.Fs;
using LibHac.FsSrv.FsCreator;
using LibHac.FsSystem;
using LibHac.Os;

namespace LibHac.FsSrv;

/// <summary>
/// Manages getting and resetting various status reports and statistics about parts of the FS service.
/// </summary>
/// <remarks>Based on nnSdk 14.3.0 (FS 14.1.0)</remarks>
public class StatusReportServiceImpl
{
	public struct Configuration
	{
		public NcaFileSystemServiceImpl NcaFileSystemServiceImpl;

		public SaveDataFileSystemServiceImpl SaveDataFileSystemServiceImpl;

		public FatFileSystemCreator FatFileSystemCreator;

		public MemoryReport BufferManagerMemoryReport;

		public MemoryReport ExpHeapMemoryReport;

		public MemoryReport BufferPoolMemoryReport;

		public PatrolAllocateCountGetter GetPatrolAllocateCounts;

		public IStackUsageReporter MainThreadStackUsageReporter;

		public IStackUsageReporter IpcWorkerThreadStackUsageReporter;

		public IStackUsageReporter PipeLineWorkerThreadStackUsageReporter;

		public FileSystemServer FsServer;
	}

	private Configuration _config;

	private SdkMutexType _mutex;

	public StatusReportServiceImpl(in Configuration configuration)
	{
		_config = configuration;
		_mutex = new SdkMutexType();
	}

	public Result GetAndClearFileSystemProxyErrorInfo(out FileSystemProxyErrorInfo errorInfo)
	{
		errorInfo = default(FileSystemProxyErrorInfo);
		_config.NcaFileSystemServiceImpl.GetAndClearRomFsErrorInfo(out errorInfo.DeepRetryStartCount, out errorInfo.RemountForDataCorruptionCount, out errorInfo.UnrecoverableDataCorruptionByRemountCount, out errorInfo.RecoveredByInvalidateCacheCount, out errorInfo.UnrecoverableByGameCardAccessFailedCount);
		if (_config.FatFileSystemCreator != null)
		{
			_config.FatFileSystemCreator.GetAndClearFatFsError(out errorInfo.FatFsError);
			_config.FatFileSystemCreator.GetAndClearFatReportInfo(out errorInfo.BisSystemFatReportInfo1, out errorInfo.BisUserFatReport1, out errorInfo.SdCardFatReport1);
		}
		int count;
		Result saveDataIndexCount = _config.SaveDataFileSystemServiceImpl.GetSaveDataIndexCount(out count);
		if (saveDataIndexCount.IsFailure())
		{
			return saveDataIndexCount.Miss();
		}
		errorInfo.SaveDataIndexCount = count;
		return Result.Success;
	}

	public Result GetAndClearMemoryReportInfo(out MemoryReportInfo reportInfo)
	{
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			reportInfo = default(MemoryReportInfo);
			reportInfo.PooledBufferFreeSizePeak = _config.FsServer.GetPooledBufferFreeSizePeak();
			reportInfo.PooledBufferRetriedCount = _config.FsServer.GetPooledBufferRetriedCount();
			reportInfo.PooledBufferReduceAllocationCount = _config.FsServer.GetPooledBufferReduceAllocationCount();
			reportInfo.PooledBufferFailedIdealAllocationCountOnAsyncAccess = _config.FsServer.GetPooledBufferFailedIdealAllocationCountOnAsyncAccess();
			_config.FsServer.ClearPooledBufferPeak();
			if (_config.BufferManagerMemoryReport != null)
			{
				reportInfo.BufferManagerFreeSizePeak = _config.BufferManagerMemoryReport.GetFreeSizePeak();
				reportInfo.BufferManagerTotalAllocatableSizePeak = _config.BufferManagerMemoryReport.GetTotalAllocatableSizePeak();
				reportInfo.BufferManagerRetriedCount = _config.BufferManagerMemoryReport.GetRetriedCount();
				_config.BufferManagerMemoryReport.Clear();
			}
			if (_config.ExpHeapMemoryReport != null)
			{
				reportInfo.ExpHeapFreeSizePeak = _config.ExpHeapMemoryReport.GetFreeSizePeak();
				_config.ExpHeapMemoryReport.Clear();
			}
			if (_config.BufferPoolMemoryReport != null)
			{
				reportInfo.BufferPoolFreeSizePeak = _config.BufferPoolMemoryReport.GetFreeSizePeak();
				reportInfo.BufferPoolAllocateSizeMax = _config.BufferPoolMemoryReport.GetAllocateSizeMax();
				_config.BufferPoolMemoryReport.Clear();
			}
			if (_config.GetPatrolAllocateCounts != null)
			{
				_config.GetPatrolAllocateCounts(out reportInfo.PatrolReadAllocateBufferSuccessCount, out reportInfo.PatrolReadAllocateBufferFailureCount);
			}
			return Result.Success;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public uint ReportStackUsage(FsStackUsageThreadType threadType)
	{
		return threadType switch
		{
			FsStackUsageThreadType.MainThread => _config.MainThreadStackUsageReporter.GetStackUsage(), 
			FsStackUsageThreadType.IpcWorker => _config.IpcWorkerThreadStackUsageReporter.GetStackUsage(), 
			FsStackUsageThreadType.PipelineWorker => _config.PipeLineWorkerThreadStackUsageReporter.GetStackUsage(), 
			_ => 0u, 
		};
	}
}
