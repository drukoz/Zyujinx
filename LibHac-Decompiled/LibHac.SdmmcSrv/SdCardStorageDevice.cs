using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.FsSrv.Sf;
using LibHac.FsSrv.Storage.Sf;
using LibHac.Os;
using LibHac.Sdmmc;
using LibHac.Sf;

namespace LibHac.SdmmcSrv;

/// <summary>
/// An <see cref="T:LibHac.FsSrv.Storage.Sf.IStorageDevice" /> that handles interacting with the currently inserted game card.
/// </summary>
/// <remarks>Based on nnSdk 16.2.0 (FS 16.0.0)</remarks>
internal class SdCardStorageDevice : SdmmcStorageInterfaceAdapter, IStorageDevice, LibHac.FsSrv.Sf.IStorage, global::System.IDisposable
{
	private SharedRef<ISdmmcDeviceManager> _manager;

	private readonly uint _handle;

	private WeakRef<SdCardStorageDevice> _selfReference;

	private readonly SdmmcApi _sdmmc;

	private SdCardStorageDevice([In][RequiresLocation] ref SharedRef<ISdmmcDeviceManager> manager, uint handle, SdmmcApi sdmmc)
		: base(manager.Get.GetStorage())
	{
		_manager = SharedRef<ISdmmcDeviceManager>.CreateCopy(ref manager);
		_handle = handle;
		_sdmmc = sdmmc;
	}

	public static SharedRef<SdCardStorageDevice> CreateShared([In][RequiresLocation] ref SharedRef<ISdmmcDeviceManager> manager, uint handle, SdmmcApi sdmmc)
	{
		SdCardStorageDevice sdCardStorageDevice = new SdCardStorageDevice(ref manager, handle, sdmmc);
		SharedRef<SdCardStorageDevice> other = new SharedRef<SdCardStorageDevice>(sdCardStorageDevice);
		try
		{
			sdCardStorageDevice._selfReference.Set(ref other);
			return SharedRef<SdCardStorageDevice>.CreateMove(ref other.Ref);
		}
		finally
		{
			((global::System.IDisposable)other).Dispose();
		}
	}

	public override void Dispose()
	{
		_manager.Get.NotifyCloseStorageDevice(_handle);
		_manager.Destroy();
		_selfReference.Destroy();
		base.Dispose();
	}

	public Port GetPort()
	{
		return _manager.Get.GetPort();
	}

	public Result GetHandle(out uint handle)
	{
		handle = _handle;
		return Result.Success;
	}

	public Result IsHandleValid(out bool isValid)
	{
		UniqueLockRef<SdkMutexType> value = default(UniqueLockRef<SdkMutexType>);
		try
		{
			isValid = Lock(ref UniqueLock.Ref(in value)).IsSuccess();
			return Result.Success;
		}
		finally
		{
			value.Dispose();
		}
	}

	public Result OpenOperator(ref SharedRef<IStorageDeviceOperator> outDeviceOperator)
	{
		SharedRef<SdCardStorageDevice> storageDevice = SharedRef<SdCardStorageDevice>.Create(ref _selfReference);
		try
		{
			using SharedRef<SdCardDeviceOperator> sharedRef = new SharedRef<SdCardDeviceOperator>(new SdCardDeviceOperator(ref storageDevice, _sdmmc));
			if (!sharedRef.HasValue)
			{
				return ResultFs.AllocationMemoryFailedInSdmmcStorageServiceA.Log();
			}
			outDeviceOperator.SetByMove(ref sharedRef.Ref);
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)storageDevice).Dispose();
		}
	}

	public Result Lock(ref UniqueLockRef<SdkMutexType> outLock)
	{
		Result result = _manager.Get.Lock(ref outLock, _handle);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public override Result Read(long offset, OutBuffer destination, long size)
	{
		UniqueLockRef<SdkMutexType> value = default(UniqueLockRef<SdkMutexType>);
		try
		{
			Result result = Lock(ref UniqueLock.Ref(in value));
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return base.Read(offset, destination, size).Ret();
		}
		finally
		{
			value.Dispose();
		}
	}

	public override Result Write(long offset, InBuffer source, long size)
	{
		UniqueLockRef<SdkMutexType> value = default(UniqueLockRef<SdkMutexType>);
		try
		{
			Result result = Lock(ref UniqueLock.Ref(in value));
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return base.Write(offset, source, size).Ret();
		}
		finally
		{
			value.Dispose();
		}
	}

	public override Result GetSize(out long size)
	{
		UnsafeHelpers.SkipParamInit<long>(out size);
		UniqueLockRef<SdkMutexType> value = default(UniqueLockRef<SdkMutexType>);
		try
		{
			Result result = Lock(ref UniqueLock.Ref(in value));
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return base.GetSize(out size).Ret();
		}
		finally
		{
			value.Dispose();
		}
	}
}
