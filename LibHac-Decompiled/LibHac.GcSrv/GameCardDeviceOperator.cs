using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.FsSrv.Storage.Sf;
using LibHac.Gc;
using LibHac.Gc.Writer;
using LibHac.Os;
using LibHac.Sf;

namespace LibHac.GcSrv;

/// <summary>
/// Performs various operations on the inserted game card.
/// All available operations are listed in <see cref="T:LibHac.GcSrv.GameCardOperationIdValue" />.
/// </summary>
/// <remarks>Based on nnSdk 16.2.0 (FS 16.0.0)</remarks>
internal class GameCardDeviceOperator : IStorageDeviceOperator, global::System.IDisposable
{
	private SharedRef<GameCardStorageDevice> _storageDevice;

	private readonly IGcApi _gc;

	public static uint BytesToPages(long byteCount)
	{
		return (uint)((ulong)byteCount / 512uL);
	}

	public GameCardDeviceOperator([In][RequiresLocation] ref SharedRef<GameCardStorageDevice> storageDevice, IGcApi gc)
	{
		_storageDevice = SharedRef<GameCardStorageDevice>.CreateCopy(ref storageDevice);
		_gc = gc;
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
		if (operationId == 1)
		{
			SharedLock<ReaderWriterLock> value = default(SharedLock<ReaderWriterLock>);
			Result result2;
			try
			{
				Result result = _storageDevice.Get.AcquireReadLock(ref SharedLock.Ref(in value));
				if (result.IsFailure())
				{
					return result.Miss();
				}
				if (buffer.Size != 8)
				{
					return ResultFs.InvalidArgument.Log();
				}
				result2 = _gc.Writer.EraseAndWriteParameter((MemorySize)size, BytesToPages(buffer.As<long>()));
			}
			finally
			{
				((global::System.IDisposable)value).Dispose();
			}
			return _storageDevice.Get.HandleGameCardAccessResult(result2).Ret();
		}
		return ResultFs.InvalidArgument.Log();
	}

	public Result OperateOut(out long bytesWritten, OutBuffer buffer, int operationId)
	{
		bytesWritten = 0L;
		SharedLock<ReaderWriterLock> value = default(SharedLock<ReaderWriterLock>);
		Result result2;
		try
		{
			switch (operationId)
			{
			case 2:
			{
				Result result4 = _storageDevice.Get.AcquireReadLock(ref SharedLock.Ref(in value));
				if (result4.IsFailure())
				{
					return result4.Miss();
				}
				if (buffer.Size < global::System.Runtime.CompilerServices.Unsafe.SizeOf<GameCardIdSet>())
				{
					return ResultFs.InvalidArgument.Log();
				}
				result2 = _gc.GetGameCardIdSet(out buffer.As<GameCardIdSet>());
				bytesWritten = global::System.Runtime.CompilerServices.Unsafe.SizeOf<GameCardIdSet>();
				break;
			}
			case 3:
			{
				Result result6 = _storageDevice.Get.AcquireReadLock(ref SharedLock.Ref(in value));
				if (result6.IsFailure())
				{
					return result6.Miss();
				}
				if (buffer.Size < 16)
				{
					return ResultFs.InvalidArgument.Log();
				}
				result2 = _gc.GetCardDeviceId(buffer.Buffer);
				bytesWritten = 16L;
				break;
			}
			case 4:
			{
				Result result5 = _storageDevice.Get.AcquireReadLock(ref SharedLock.Ref(in value));
				if (result5.IsFailure())
				{
					return result5.Miss();
				}
				if (buffer.Size < 32)
				{
					return ResultFs.InvalidArgument.Log();
				}
				result2 = _gc.GetCardImageHash(buffer.Buffer);
				bytesWritten = 32L;
				break;
			}
			case 5:
			{
				Result result3 = _storageDevice.Get.AcquireReadLock(ref SharedLock.Ref(in value));
				if (result3.IsFailure())
				{
					return result3.Miss();
				}
				if (buffer.Size < 512)
				{
					return ResultFs.InvalidArgument.Log();
				}
				result2 = _gc.GetCardDeviceCertificate(buffer.Buffer);
				bytesWritten = 512L;
				break;
			}
			case 7:
			{
				Result result = _storageDevice.Get.AcquireReadLock(ref SharedLock.Ref(in value));
				if (result.IsFailure())
				{
					return result.Miss();
				}
				if (buffer.Size < global::System.Runtime.CompilerServices.Unsafe.SizeOf<GameCardStatus>())
				{
					return ResultFs.InvalidArgument.Log();
				}
				result2 = _gc.GetCardStatus(out buffer.As<GameCardStatus>());
				bytesWritten = global::System.Runtime.CompilerServices.Unsafe.SizeOf<GameCardStatus>();
				break;
			}
			default:
				return ResultFs.InvalidArgument.Log();
			}
		}
		finally
		{
			((global::System.IDisposable)value).Dispose();
		}
		return _storageDevice.Get.HandleGameCardAccessResult(result2).Ret();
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
		bytesWritten = 0L;
		if (operationId == 6)
		{
			SharedLock<ReaderWriterLock> value = default(SharedLock<ReaderWriterLock>);
			Result result2;
			try
			{
				Result result = _storageDevice.Get.AcquireReadLock(ref SharedLock.Ref(in value));
				if (result.IsFailure())
				{
					return result.Miss();
				}
				if (outBuffer.Size < 88)
				{
					return ResultFs.InvalidArgument.Log();
				}
				result2 = _gc.ChallengeCardExistence(outBuffer.Buffer, inBuffer1.Buffer, inBuffer2.Buffer);
				bytesWritten = 88L;
			}
			finally
			{
				((global::System.IDisposable)value).Dispose();
			}
			return _storageDevice.Get.HandleGameCardAccessResult(result2).Ret();
		}
		return ResultFs.InvalidArgument.Log();
	}
}
