using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.FsSrv.Storage.Sf;
using LibHac.Os;
using LibHac.Sdmmc;
using LibHac.Sf;

namespace LibHac.SdmmcSrv;

/// <summary>
/// Performs various operations on the inserted SD card.
/// All available operations are listed in <see cref="T:LibHac.SdmmcSrv.SdCardOperationIdValue" />.
/// </summary>
/// <remarks>Based on nnSdk 16.2.0 (FS 16.0.0)</remarks>
internal class SdCardDeviceOperator : IStorageDeviceOperator, global::System.IDisposable
{
	private SharedRef<SdCardStorageDevice> _storageDevice;

	private readonly SdmmcApi _sdmmc;

	public SdCardDeviceOperator([In][RequiresLocation] ref SharedRef<SdCardStorageDevice> storageDevice, SdmmcApi sdmmc)
	{
		_storageDevice = SharedRef<SdCardStorageDevice>.CreateCopy(ref storageDevice);
		_sdmmc = sdmmc;
	}

	public void Dispose()
	{
		_storageDevice.Destroy();
	}

	public Result Operate(int operationId)
	{
		return ResultFs.NotImplemented.Log();
	}

	public Result OperateIn(InBuffer buffer, long offset, long size, int operationId)
	{
		return ResultFs.NotImplemented.Log();
	}

	public Result OperateOut(out long bytesWritten, OutBuffer buffer, int operationId)
	{
		bytesWritten = 0L;
		UniqueLockRef<SdkMutexType> value = default(UniqueLockRef<SdkMutexType>);
		try
		{
			Result result = _storageDevice.Get.Lock(ref UniqueLock.Ref(in value));
			if (result.IsFailure())
			{
				return result.Miss();
			}
			Port port = _storageDevice.Get.GetPort();
			switch (operationId)
			{
			case 1:
				if (buffer.Size < 4)
				{
					return ResultFs.InvalidArgument.Log();
				}
				result = SdmmcResultConverter.GetFsResult(port, _sdmmc.GetDeviceSpeedMode(out buffer.As<SpeedMode>(), port));
				if (result.IsFailure())
				{
					return result.Miss();
				}
				bytesWritten = 4L;
				return Result.Success;
			case 2:
				if (buffer.Size < 16)
				{
					return ResultFs.InvalidSize.Log();
				}
				result = SdmmcResultConverter.GetFsResult(port, _sdmmc.GetDeviceCid(buffer.Buffer.Slice(0, 16), port));
				if (result.IsFailure())
				{
					return result.Miss();
				}
				bytesWritten = 16L;
				return Result.Success;
			case 3:
				if (buffer.Size < 4)
				{
					return ResultFs.InvalidArgument.Log();
				}
				result = SdmmcResultConverter.GetFsResult(port, _sdmmc.GetDeviceMemoryCapacity(out buffer.As<uint>(), port));
				if (result.IsFailure())
				{
					return result.Miss();
				}
				bytesWritten = 4L;
				return Result.Success;
			case 4:
			{
				if (buffer.Size < 8)
				{
					return ResultFs.InvalidArgument.Log();
				}
				result = SdmmcResultConverter.GetFsResult(port, _sdmmc.GetDeviceMemoryCapacity(out var outNumSectors2, port));
				if (result.IsFailure())
				{
					return result.Miss();
				}
				buffer.As<long>() = outNumSectors2 * 512;
				bytesWritten = 8L;
				return Result.Success;
			}
			case 5:
				if (buffer.Size < 4)
				{
					return ResultFs.InvalidArgument.Log();
				}
				result = SdmmcResultConverter.GetFsResult(port, _sdmmc.GetSdCardProtectedAreaCapacity(out buffer.As<uint>(), port));
				if (result.IsFailure())
				{
					return result.Miss();
				}
				bytesWritten = 4L;
				return Result.Success;
			case 6:
			{
				if (buffer.Size < 8)
				{
					return ResultFs.InvalidArgument.Log();
				}
				result = SdmmcResultConverter.GetFsResult(port, _sdmmc.GetSdCardProtectedAreaCapacity(out var outNumSectors, port));
				if (result.IsFailure())
				{
					return result.Miss();
				}
				buffer.As<long>() = outNumSectors * 512;
				bytesWritten = 8L;
				return Result.Success;
			}
			default:
				return ResultFs.InvalidArgument.Log();
			}
		}
		finally
		{
			value.Dispose();
		}
	}

	public Result OperateOut2(out long bytesWrittenBuffer1, OutBuffer buffer1, out long bytesWrittenBuffer2, OutBuffer buffer2, int operationId)
	{
		UnsafeHelpers.SkipParamInit<long, long>(out bytesWrittenBuffer1, out bytesWrittenBuffer2);
		return ResultFs.NotImplemented.Log();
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
