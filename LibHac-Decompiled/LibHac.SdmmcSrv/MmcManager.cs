using System;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.FsSrv.Sf;
using LibHac.FsSrv.Storage.Sf;
using LibHac.Os;
using LibHac.Sdmmc;
using LibHac.Sf;

namespace LibHac.SdmmcSrv;

/// <summary>
/// Manages the state of the internal MMC and allows reading and writing the MMC storage.
/// </summary>
/// <remarks><para>This class implements the <see cref="T:LibHac.FsSrv.Storage.Sf.IStorageDeviceOperator" /> interface, and all available
/// operations are listed in <see cref="T:LibHac.SdmmcSrv.MmcManagerOperationIdValue" />.</para>
/// <para>Based on nnSdk 16.2.0 (FS 16.0.0)</para></remarks>
internal class MmcManager : IStorageDeviceManager, global::System.IDisposable, IStorageDeviceOperator, ISdmmcDeviceManager
{
	private const uint MmcHandle = 1u;

	private readonly Port _port;

	private bool _isInitialized;

	private bool _isActivated;

	private SdkMutex _mutex;

	private readonly SdmmcStorage _sdmmcStorage;

	private PatrolReader _patrolReader;

	private WeakRef<MmcManager> _selfReference;

	private readonly SdmmcApi _sdmmc;

	private MmcManager(SdmmcApi sdmmc)
	{
		_port = Port.Mmc0;
		_mutex = new SdkMutex();
		_sdmmcStorage = new SdmmcStorage(_port, sdmmc);
		_patrolReader = new PatrolReader(_mutex, sdmmc);
		_isInitialized = false;
		_isActivated = false;
		_sdmmc = sdmmc;
	}

	public static SharedRef<MmcManager> CreateShared(SdmmcApi sdmmc)
	{
		MmcManager mmcManager = new MmcManager(sdmmc);
		SharedRef<MmcManager> other = new SharedRef<MmcManager>(mmcManager);
		try
		{
			mmcManager._selfReference.Set(ref other);
			return SharedRef<MmcManager>.CreateMove(ref other.Ref);
		}
		finally
		{
			((global::System.IDisposable)other).Dispose();
		}
	}

	public void Dispose()
	{
		_patrolReader?.Dispose();
		_patrolReader = null;
		_selfReference.Destroy();
	}

	private Result ActivateMmc()
	{
		InitializeMmc();
		ScopedLock<SdkMutex> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			if (_isActivated)
			{
				return Result.Success;
			}
			Result fsResult = SdmmcResultConverter.GetFsResult(_port, _sdmmc.Activate(_port));
			if (fsResult.IsFailure())
			{
				return fsResult.Miss();
			}
			_patrolReader.Start();
			_isActivated = true;
			return Result.Success;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	private void FinalizeMmc()
	{
		ScopedLock<SdkMutex> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			if (_isInitialized)
			{
				_sdmmc.Finalize(_port);
			}
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	private void InitializeMmc()
	{
		ScopedLock<SdkMutex> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			if (!_isInitialized)
			{
				_sdmmc.Initialize(_port);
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
		isInserted = true;
		return Result.Success;
	}

	public Result IsHandleValid(out bool isValid, uint handle)
	{
		UnsafeHelpers.SkipParamInit<bool>(out isValid);
		UniqueLockRef<SdkMutexType> value = default(UniqueLockRef<SdkMutexType>);
		try
		{
			isValid = Lock(ref UniqueLock.Ref(in value), handle).IsSuccess();
			return Result.Success;
		}
		finally
		{
			value.Dispose();
		}
	}

	public Result OpenDetectionEvent(ref SharedRef<IEventNotifier> outDetectionEvent)
	{
		return ResultFs.UnsupportedOperation.Log();
	}

	public Result OpenOperator(ref SharedRef<IStorageDeviceOperator> outDeviceOperator)
	{
		Result result = ActivateMmc();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		using SharedRef<MmcManager> sharedRef = SharedRef<MmcManager>.Create(ref _selfReference);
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
		Result result = OpenDeviceImpl(ref sharedRef.Ref, attribute);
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
		Result result = OpenDeviceImpl(ref sharedRef.Ref, attribute);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		outStorage.SetByMove(ref sharedRef.Ref);
		return Result.Success;
	}

	private Result OpenDeviceImpl(ref SharedRef<IStorageDevice> outStorageDevice, ulong attribute)
	{
		Result result = ActivateMmc();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		using SharedRef<IStorageDevice> sharedRef = default(SharedRef<IStorageDevice>);
		switch ((LibHac.Fs.MmcPartition)attribute)
		{
		case LibHac.Fs.MmcPartition.UserData:
			OpenDeviceUserDataPartition(ref sharedRef.Ref);
			break;
		case LibHac.Fs.MmcPartition.BootPartition1:
			OpenDeviceBootPartition(LibHac.Fs.MmcPartition.BootPartition1, ref sharedRef.Ref);
			break;
		case LibHac.Fs.MmcPartition.BootPartition2:
			OpenDeviceBootPartition(LibHac.Fs.MmcPartition.BootPartition2, ref sharedRef.Ref);
			break;
		default:
			return ResultFs.InvalidArgument.Log();
		}
		if (!sharedRef.HasValue)
		{
			return ResultFs.AllocationMemoryFailedInSdmmcStorageServiceA.Log();
		}
		outStorageDevice.SetByMove(ref sharedRef.Ref);
		return Result.Success;
	}

	private void OpenDeviceUserDataPartition(ref SharedRef<IStorageDevice> outStorageDevice)
	{
		SharedRef<ISdmmcDeviceManager> manager = SharedRef<ISdmmcDeviceManager>.Create(ref _selfReference);
		try
		{
			using SharedRef<MmcUserDataPartitionStorageDevice> sharedRef = MmcUserDataPartitionStorageDevice.CreateShared(ref manager, 1u, _sdmmc);
			outStorageDevice.SetByMove(ref sharedRef.Ref);
		}
		finally
		{
			((global::System.IDisposable)manager).Dispose();
		}
	}

	private void OpenDeviceBootPartition(LibHac.Fs.MmcPartition partition, ref SharedRef<IStorageDevice> outStorageDevice)
	{
		SharedRef<ISdmmcDeviceManager> manager = SharedRef<ISdmmcDeviceManager>.Create(ref _selfReference);
		try
		{
			using SharedRef<MmcBootPartitionStorageDevice> sharedRef = MmcBootPartitionStorageDevice.CreateShared(partition, ref manager, 1u, _sdmmc);
			outStorageDevice.SetByMove(ref sharedRef.Ref);
		}
		finally
		{
			((global::System.IDisposable)manager).Dispose();
		}
	}

	public Result PutToSleep()
	{
		if (_isInitialized)
		{
			_patrolReader.Sleep();
		}
		ScopedLock<SdkMutex> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			if (_isInitialized)
			{
				_sdmmc.PutMmcToSleep(_port);
			}
			return Result.Success;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public Result Awaken()
	{
		ScopedLock<SdkMutex> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			if (_isInitialized)
			{
				_sdmmc.AwakenMmc(_port);
				_patrolReader.Resume();
			}
			return Result.Success;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public Result Shutdown()
	{
		if (_isInitialized)
		{
			_patrolReader.Stop();
		}
		FinalizeMmc();
		return Result.Success;
	}

	public Result Invalidate()
	{
		return ResultFs.UnsupportedOperation.Log();
	}

	public Result Lock(ref UniqueLockRef<SdkMutexType> outLock, uint handle)
	{
		UniqueLockRef<SdkMutexType> value = new UniqueLockRef<SdkMutexType>(ref _mutex.GetBase());
		try
		{
			if (handle != 1)
			{
				return ResultFs.PortMmcStorageDeviceInvalidated.Log();
			}
			outLock.Set(ref UniqueLock.Ref(in value));
			return Result.Success;
		}
		finally
		{
			value.Dispose();
		}
	}

	public LibHac.Fs.IStorage GetStorage()
	{
		return _sdmmcStorage;
	}

	public Port GetPort()
	{
		return _port;
	}

	public void NotifyCloseStorageDevice(uint handle)
	{
	}

	public Result Operate(int operationId)
	{
		switch ((MmcManagerOperationIdValue)operationId)
		{
		case MmcManagerOperationIdValue.SuspendControl:
		case MmcManagerOperationIdValue.ResumeControl:
			return ResultFs.StorageDeviceInvalidOperation.Log();
		case MmcManagerOperationIdValue.SuspendPatrol:
			_patrolReader.Sleep();
			return Result.Success;
		case MmcManagerOperationIdValue.ResumePatrol:
		{
			ScopedLock<SdkMutex> scopedLock = ScopedLock.Lock(ref _mutex);
			try
			{
				_patrolReader.Resume();
				return Result.Success;
			}
			finally
			{
				scopedLock.Dispose();
			}
		}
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
		bytesWritten = 0L;
		if (operationId == 5)
		{
			if (buffer.Size < 4)
			{
				return ResultFs.InvalidArgument.Log();
			}
			Result patrolCount = _patrolReader.GetPatrolCount(out buffer.As<uint>());
			if (patrolCount.IsFailure())
			{
				return patrolCount.Miss();
			}
			bytesWritten = 4L;
			return Result.Success;
		}
		return ResultFs.InvalidArgument.Log();
	}

	public Result OperateOut2(out long bytesWrittenBuffer1, OutBuffer buffer1, out long bytesWrittenBuffer2, OutBuffer buffer2, int operationId)
	{
		bytesWrittenBuffer1 = 0L;
		bytesWrittenBuffer2 = 0L;
		switch ((MmcManagerOperationIdValue)operationId)
		{
		case MmcManagerOperationIdValue.GetAndClearErrorInfo:
		{
			if (buffer1.Size < global::System.Runtime.CompilerServices.Unsafe.SizeOf<StorageErrorInfo>())
			{
				return ResultFs.InvalidArgument.Log();
			}
			ScopedLock<SdkMutex> scopedLock = ScopedLock.Lock(ref _mutex);
			try
			{
				Result andClearSdmmcStorageErrorInfo = Common.GetAndClearSdmmcStorageErrorInfo(out buffer1.As<StorageErrorInfo>(), out bytesWrittenBuffer2, buffer2.Buffer, _sdmmc);
				if (andClearSdmmcStorageErrorInfo.IsFailure())
				{
					return andClearSdmmcStorageErrorInfo.Miss();
				}
				bytesWrittenBuffer1 = global::System.Runtime.CompilerServices.Unsafe.SizeOf<StorageErrorInfo>();
				return Result.Success;
			}
			finally
			{
				scopedLock.Dispose();
			}
		}
		case MmcManagerOperationIdValue.GetAndClearPatrolReadAllocateBufferCount:
			if (buffer1.Size < 8)
			{
				return ResultFs.InvalidArgument.Log();
			}
			if (buffer2.Size < 8)
			{
				return ResultFs.InvalidArgument.Log();
			}
			_patrolReader.GetAndClearAllocateCount(out buffer1.As<ulong>(), out buffer2.As<ulong>());
			bytesWrittenBuffer1 = 8L;
			bytesWrittenBuffer2 = 8L;
			return Result.Success;
		default:
			return ResultFs.InvalidArgument.Log();
		}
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
}
