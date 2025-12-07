using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Os;

namespace LibHac.FsSrv;

/// <summary>
/// Manages the current time used by the FS service.
/// </summary>
/// <remarks>Based on nnSdk 13.4.0 (FS 13.1.0)</remarks>
public class TimeServiceImpl
{
	private long _basePosixTime;

	private int _timeDifferenceSeconds;

	private SdkMutexType _mutex;

	[field: CompilerGenerated]
	internal FileSystemServer FsServer
	{
		[CompilerGenerated]
		get;
	}

	public TimeServiceImpl(FileSystemServer fsServer)
	{
		_basePosixTime = 0L;
		_timeDifferenceSeconds = 0;
		_mutex = new SdkMutexType();
		FsServer = fsServer;
	}

	private long GetSystemSeconds()
	{
		OsState os = FsServer.Hos.Os;
		Tick systemTick = os.GetSystemTick();
		return os.ConvertToTimeSpan(systemTick).GetSeconds();
	}

	public Result GetCurrentPosixTime(out long currentTime)
	{
		int timeDifference;
		return GetCurrentPosixTimeWithTimeDifference(out currentTime, out timeDifference);
	}

	public Result GetCurrentPosixTimeWithTimeDifference(out long currentTime, out int timeDifference)
	{
		UnsafeHelpers.SkipParamInit<long, int>(out currentTime, out timeDifference);
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			if (_basePosixTime == 0L)
			{
				return ResultFs.NotInitialized.Log();
			}
			if (!global::System.Runtime.CompilerServices.Unsafe.IsNullRef<long>(ref currentTime))
			{
				currentTime = _basePosixTime + GetSystemSeconds();
			}
			if (!global::System.Runtime.CompilerServices.Unsafe.IsNullRef<int>(ref timeDifference))
			{
				timeDifference = _timeDifferenceSeconds;
			}
			return Result.Success;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public void SetCurrentPosixTimeWithTimeDifference(long currentTime, int timeDifference)
	{
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			_basePosixTime = currentTime - GetSystemSeconds();
			_timeDifferenceSeconds = timeDifference;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}
}
