using System;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.FsSrv.Sf;
using LibHac.FsSrv.Storage.Sf;
using LibHac.Os;
using LibHac.Sdmmc;
using LibHac.Sf;
using LibHac.Util;

namespace LibHac.SdmmcSrv;

/// <summary>
/// Manages the state of the SD card and allows reading and writing the SD card storage.
/// </summary>
/// <remarks><para>This class implements the <see cref="T:LibHac.FsSrv.Storage.Sf.IStorageDeviceOperator" /> interface, and all available
/// operations are listed in <see cref="T:LibHac.SdmmcSrv.SdCardManagerOperationIdValue" />.</para>
/// <para>Based on nnSdk 16.2.0 (FS 16.0.0)</para></remarks>
public class SdCardManager : IStorageDeviceManager, global::System.IDisposable, IStorageDeviceOperator, ISdmmcDeviceManager
{
	private const uint InvalidHandle = 0u;

	private const int OpenCountFinalized = -1;

	private readonly Port _port;

	private bool _isInitialized;

	/// <summary>
	/// Tracks how many storage devices are open. A value of -1 indicates that the SD card device
	/// has been shut down and won't be opened again.
	/// </summary>
	private int _openCount;

	private SdkMutexType _mutex;

	private readonly SdmmcStorage _sdStorage;

	private uint _handle;

	private Optional<SdCardDetectionEventManager> _detectionEventManager;

	private WeakRef<SdCardManager> _selfReference;

	private readonly SdmmcApi _sdmmc;

	private SdCardManager(SdmmcApi sdmmc)
	{
		_port = Port.SdCard0;
		_mutex = new SdkMutexType();
		_sdStorage = new SdmmcStorage(_port, sdmmc);
		_sdmmc = sdmmc;
	}

	public static SharedRef<SdCardManager> CreateShared(SdmmcApi sdmmc)
	{
		SdCardManager sdCardManager = new SdCardManager(sdmmc);
		SharedRef<SdCardManager> other = new SharedRef<SdCardManager>(sdCardManager);
		try
		{
			sdCardManager._selfReference.Set(ref other);
			return SharedRef<SdCardManager>.CreateMove(ref other.Ref);
		}
		finally
		{
			((global::System.IDisposable)other).Dispose();
		}
	}

	public void Dispose()
	{
		if (_detectionEventManager.HasValue)
		{
			_detectionEventManager.Value.Dispose();
			_detectionEventManager.Clear();
		}
		_selfReference.Destroy();
	}

	private void DeactivateIfCardRemoved()
	{
		if (_openCount > 0 && _sdmmc.IsSdCardRemoved(_port))
		{
			_sdmmc.Deactivate(_port);
			_handle++;
			_openCount = 0;
		}
	}

	private bool IsShutDown()
	{
		return _openCount < 0;
	}

	private void InitializeSd()
	{
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			if (!_isInitialized)
			{
				_sdmmc.Initialize(_port);
				if (_detectionEventManager.HasValue)
				{
					_detectionEventManager.Value.Dispose();
					_detectionEventManager.Clear();
				}
				_detectionEventManager.Set(new SdCardDetectionEventManager(_port, _sdmmc));
				_isInitialized = true;
			}
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public Result IsInserted(out bool isInserted)
	{
		InitializeSd();
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			DeactivateIfCardRemoved();
			isInserted = _sdmmc.IsSdCardInserted(_port);
			return Result.Success;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public Result IsHandleValid(out bool isValid, uint handle)
	{
		UniqueLockRef<SdkMutexType> value = default(UniqueLockRef<SdkMutexType>);
		try
		{
			isValid = Lock(ref LibHac.Os.UniqueLock.Ref(in value), handle).IsSuccess();
			return Result.Success;
		}
		finally
		{
			value.Dispose();
		}
	}

	public Result OpenDetectionEvent(ref SharedRef<IEventNotifier> outDetectionEvent)
	{
		InitializeSd();
		Result result = _detectionEventManager.Value.CreateDetectionEvent(ref outDetectionEvent);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public Result OpenOperator(ref SharedRef<IStorageDeviceOperator> outDeviceOperator)
	{
		InitializeSd();
		using SharedRef<SdCardManager> sharedRef = SharedRef<SdCardManager>.Create(ref _selfReference);
		if (!sharedRef.HasValue)
		{
			return ResultFs.AllocationMemoryFailedInSdmmcStorageServiceA.Log();
		}
		outDeviceOperator.SetByMove(ref sharedRef.Ref);
		return Result.Success;
	}

	public Result OpenDevice(ref SharedRef<IStorageDevice> outStorageDevice, ulong attribute)
	{
		using SharedRef<IStorageDevice> sharedRef = default(SharedRef<IStorageDevice>);
		Result result = OpenDeviceImpl(ref sharedRef.Ref);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		outStorageDevice.SetByMove(ref sharedRef.Ref);
		return Result.Success;
	}

	public Result OpenStorage(ref SharedRef<LibHac.FsSrv.Sf.IStorage> outStorage, ulong attribute)
	{
		using SharedRef<IStorageDevice> sharedRef = default(SharedRef<IStorageDevice>);
		Result result = OpenDeviceImpl(ref sharedRef.Ref);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		outStorage.SetByMove(ref sharedRef.Ref);
		return Result.Success;
	}

	private Result OpenDeviceImpl(ref SharedRef<IStorageDevice> outStorageDevice)
	{
		InitializeSd();
		uint outHandle;
		Result result = EnsureActivated(out outHandle);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		SharedRef<ISdmmcDeviceManager> manager = SharedRef<ISdmmcDeviceManager>.Create(ref _selfReference);
		try
		{
			using SharedRef<SdCardStorageDevice> sharedRef = SdCardStorageDevice.CreateShared(ref manager, outHandle, _sdmmc);
			if (!sharedRef.HasValue)
			{
				return ResultFs.AllocationMemoryFailedInSdmmcStorageServiceA.Log();
			}
			outStorageDevice.SetByMove(ref sharedRef.Ref);
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)manager).Dispose();
		}
	}

	private Result EnsureActivated(out uint outHandle)
	{
		UnsafeHelpers.SkipParamInit<uint>(out outHandle);
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			DeactivateIfCardRemoved();
			if (IsShutDown())
			{
				outHandle = 0u;
				return Result.Success;
			}
			if (_openCount == 0)
			{
				Result fsResult = SdmmcResultConverter.GetFsResult(_port, _sdmmc.Activate(_port));
				if (fsResult.IsFailure())
				{
					return fsResult.Miss();
				}
				if (_handle == 0)
				{
					_handle++;
				}
				if (_openCount++ >= 0)
				{
					outHandle = _handle;
					return Result.Success;
				}
				outHandle = 0u;
				return Result.Success;
			}
			_openCount++;
			outHandle = _handle;
			return Result.Success;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public Result PutToSleep()
	{
		UniqueLockRef<SdkMutexType> uniqueLockRef = default(UniqueLockRef<SdkMutexType>);
		try
		{
			if (_isInitialized)
			{
				_sdmmc.PutSdCardToSleep(_port);
			}
			return Result.Success;
		}
		finally
		{
			uniqueLockRef.Dispose();
		}
	}

	public Result Awaken()
	{
		UniqueLockRef<SdkMutexType> uniqueLockRef = default(UniqueLockRef<SdkMutexType>);
		try
		{
			if (_isInitialized)
			{
				_sdmmc.AwakenSdCard(_port);
			}
			return Result.Success;
		}
		finally
		{
			uniqueLockRef.Dispose();
		}
	}

	public Result Shutdown()
	{
		UniqueLockRef<SdkMutexType> uniqueLockRef = default(UniqueLockRef<SdkMutexType>);
		try
		{
			if (_isInitialized)
			{
				_sdmmc.Deactivate(_port);
				_handle++;
				_openCount = -1;
			}
			return Result.Success;
		}
		finally
		{
			uniqueLockRef.Dispose();
		}
	}

	public Result Invalidate()
	{
		UniqueLockRef<SdkMutexType> uniqueLockRef = default(UniqueLockRef<SdkMutexType>);
		try
		{
			if (_openCount > 0)
			{
				_sdmmc.Deactivate(_port);
				_handle++;
				_openCount = 0;
			}
			return Result.Success;
		}
		finally
		{
			uniqueLockRef.Dispose();
		}
	}

	public Result Lock(ref UniqueLockRef<SdkMutexType> outLock, uint handle)
	{
		InitializeSd();
		UniqueLockRef<SdkMutexType> value = new UniqueLockRef<SdkMutexType>(ref _mutex);
		try
		{
			DeactivateIfCardRemoved();
			if (handle == 0 || _handle != handle)
			{
				return ResultFs.PortSdCardStorageDeviceInvalidated.Log();
			}
			outLock.Set(ref LibHac.Os.UniqueLock.Ref(in value));
			return Result.Success;
		}
		finally
		{
			value.Dispose();
		}
	}

	public LibHac.Fs.IStorage GetStorage()
	{
		return _sdStorage;
	}

	public Port GetPort()
	{
		return _port;
	}

	public void NotifyCloseStorageDevice(uint handle)
	{
		UniqueLockRef<SdkMutexType> uniqueLockRef = default(UniqueLockRef<SdkMutexType>);
		try
		{
			if (_handle == handle && _openCount > 0)
			{
				_openCount--;
				if (_openCount == 0)
				{
					_sdmmc.Deactivate(_port);
					_handle++;
				}
			}
		}
		finally
		{
			uniqueLockRef.Dispose();
		}
	}

	public Result Operate(int operationId)
	{
		switch ((SdCardManagerOperationIdValue)operationId)
		{
		case SdCardManagerOperationIdValue.SuspendControl:
		case SdCardManagerOperationIdValue.ResumeControl:
			return ResultFs.StorageDeviceInvalidOperation.Log();
		case SdCardManagerOperationIdValue.SimulateDetectionEventSignaled:
			_detectionEventManager.Value.SignalAll();
			return Result.Success;
		default:
			return ResultFs.InvalidArgument.Log();
		}
	}

	public Result OperateIn(InBuffer buffer, long offset, long size, int operationId)
	{
		return ResultFs.NotImplemented.Log();
	}

	public Result OperateOut(out long bytesWritten, OutBuffer buffer, int operationId)
	{
		UnsafeHelpers.SkipParamInit<long>(out bytesWritten);
		return ResultFs.NotImplemented.Log();
	}

	public Result OperateOut2(out long bytesWrittenBuffer1, OutBuffer buffer1, out long bytesWrittenBuffer2, OutBuffer buffer2, int operationId)
	{
		bytesWrittenBuffer1 = 0L;
		bytesWrittenBuffer2 = 0L;
		if (operationId == 1)
		{
			if (buffer1.Size < global::System.Runtime.CompilerServices.Unsafe.SizeOf<StorageErrorInfo>())
			{
				return ResultFs.InvalidArgument.Log();
			}
			Result andClearSdCardErrorInfo = GetAndClearSdCardErrorInfo(out buffer1.As<StorageErrorInfo>(), out bytesWrittenBuffer2, buffer2.Buffer);
			if (andClearSdCardErrorInfo.IsFailure())
			{
				return andClearSdCardErrorInfo.Miss();
			}
			bytesWrittenBuffer1 = global::System.Runtime.CompilerServices.Unsafe.SizeOf<StorageErrorInfo>();
			return Result.Success;
		}
		return ResultFs.InvalidArgument.Log();
	}

	public Result OperateInOut(out long bytesWritten, OutBuffer outBuffer, InBuffer inBuffer, long offset, long size, int operationId)
	{
		UnsafeHelpers.SkipParamInit<long>(out bytesWritten);
		return ResultFs.NotImplemented.Log();
	}

	public Result OperateIn2Out(out long bytesWritten, OutBuffer outBuffer, InBuffer inBuffer1, InBuffer inBuffer2, long offset, long size, int operationId)
	{
		UnsafeHelpers.SkipParamInit<long>(out bytesWritten);
		return ResultFs.NotImplemented.Log();
	}

	private Result GetAndClearSdCardErrorInfo(out StorageErrorInfo outStorageErrorInfo, out long outLogSize, global::System.Span<byte> logBuffer)
	{
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			Result andClearSdmmcStorageErrorInfo = Common.GetAndClearSdmmcStorageErrorInfo(out outStorageErrorInfo, out outLogSize, logBuffer, _sdmmc);
			if (andClearSdmmcStorageErrorInfo.IsFailure())
			{
				return andClearSdmmcStorageErrorInfo.Miss();
			}
			return Result.Success;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}
}
