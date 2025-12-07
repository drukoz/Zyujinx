using System;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.FsSrv.Sf;
using LibHac.FsSrv.Storage.Sf;
using LibHac.FsSystem;
using LibHac.Sf;

namespace LibHac.GcSrv;

/// <summary>
/// The game card manager used on consoles without a game card slot.
/// </summary>
/// <remarks>Based on nnSdk 16.2.0 (FS 16.0.0)</remarks>
public class DummyGameCardManager : IStorageDeviceManager, global::System.IDisposable, IStorageDeviceOperator, IGameCardKeyManager
{
	private SharedRef<DummyEventNotifier> _eventNotifier;

	private WeakRef<DummyGameCardManager> _selfReference;

	private DummyGameCardManager()
	{
		_eventNotifier = new SharedRef<DummyEventNotifier>(new DummyEventNotifier());
	}

	public static SharedRef<DummyGameCardManager> CreateShared()
	{
		DummyGameCardManager dummyGameCardManager = new DummyGameCardManager();
		SharedRef<DummyGameCardManager> other = new SharedRef<DummyGameCardManager>(dummyGameCardManager);
		try
		{
			dummyGameCardManager._selfReference.Set(ref other);
			return SharedRef<DummyGameCardManager>.CreateMove(ref other.Ref);
		}
		finally
		{
			((global::System.IDisposable)other).Dispose();
		}
	}

	public void Dispose()
	{
		_eventNotifier.Destroy();
		_selfReference.Destroy();
	}

	public Result IsInserted(out bool isInserted)
	{
		isInserted = false;
		return Result.Success;
	}

	public Result IsHandleValid(out bool isValid, uint handle)
	{
		isValid = false;
		return Result.Success;
	}

	public Result OpenDetectionEvent(ref SharedRef<IEventNotifier> outDetectionEvent)
	{
		outDetectionEvent.SetByCopy(ref _eventNotifier);
		return Result.Success;
	}

	public Result OpenOperator(ref SharedRef<IStorageDeviceOperator> outDeviceOperator)
	{
		using SharedRef<DummyGameCardManager> sharedRef = SharedRef<DummyGameCardManager>.Create(ref _selfReference);
		if (!sharedRef.HasValue)
		{
			return ResultFs.AllocationMemoryFailedInGameCardManagerG.Log();
		}
		outDeviceOperator.SetByMove(ref sharedRef.Ref);
		return Result.Success;
	}

	public Result OpenDevice(ref SharedRef<IStorageDevice> outStorageDevice, ulong attribute)
	{
		return ResultFs.GameCardCardNotInserted.Log();
	}

	public Result OpenStorage(ref SharedRef<LibHac.FsSrv.Sf.IStorage> outStorage, ulong attribute)
	{
		return ResultFs.GameCardCardNotInserted.Log();
	}

	public Result Invalidate()
	{
		return Result.Success;
	}

	public Result Operate(int operationId)
	{
		return (GameCardManagerOperationIdValue)operationId switch
		{
			GameCardManagerOperationIdValue.Finalize => Result.Success, 
			GameCardManagerOperationIdValue.GetInitializationResult => Result.Success, 
			GameCardManagerOperationIdValue.ForceErase => ResultFs.GameCardCardNotInserted.Log(), 
			GameCardManagerOperationIdValue.SimulateDetectionEventSignaled => ResultFs.GameCardNotSupportedOnDeviceModel.Log(), 
			_ => ResultFs.InvalidArgument.Log(), 
		};
	}

	public Result OperateIn(InBuffer buffer, long offset, long size, int operationId)
	{
		return (GameCardManagerOperationIdValue)operationId switch
		{
			GameCardManagerOperationIdValue.SetVerifyEnableFlag => Result.Success, 
			GameCardManagerOperationIdValue.EraseAndWriteParamDirectly => ResultFs.GameCardCardNotInserted.Log(), 
			_ => ResultFs.InvalidArgument.Log(), 
		};
	}

	public Result OperateOut(out long bytesWritten, OutBuffer buffer, int operationId)
	{
		bytesWritten = 0L;
		switch (operationId)
		{
		case 2:
			return ResultFs.GameCardCardNotInserted.Log();
		case 5:
			if (buffer.Size < global::System.Runtime.CompilerServices.Unsafe.SizeOf<GameCardErrorInfo>())
			{
				return ResultFs.InvalidArgument.Log();
			}
			buffer.As<GameCardErrorInfo>() = default(GameCardErrorInfo);
			bytesWritten = global::System.Runtime.CompilerServices.Unsafe.SizeOf<GameCardErrorInfo>();
			return Result.Success;
		case 6:
			if (buffer.Size < global::System.Runtime.CompilerServices.Unsafe.SizeOf<GameCardErrorReportInfo>())
			{
				return ResultFs.InvalidArgument.Log();
			}
			buffer.As<GameCardErrorReportInfo>() = default(GameCardErrorReportInfo);
			bytesWritten = global::System.Runtime.CompilerServices.Unsafe.SizeOf<GameCardErrorReportInfo>();
			return Result.Success;
		case 11:
			return ResultFs.GameCardCardNotInserted.Log();
		default:
			return ResultFs.InvalidArgument.Log();
		}
	}

	public Result OperateOut2(out long bytesWrittenBuffer1, OutBuffer buffer1, out long bytesWrittenBuffer2, OutBuffer buffer2, int operationId)
	{
		bytesWrittenBuffer1 = 0L;
		bytesWrittenBuffer2 = 0L;
		return ResultFs.NotImplemented.Log();
	}

	public Result OperateInOut(out long bytesWritten, OutBuffer outBuffer, InBuffer inBuffer, long offset, long size, int operationId)
	{
		bytesWritten = 0L;
		switch (operationId)
		{
		case 3:
			if (outBuffer.Size < 1)
			{
				return ResultFs.InvalidArgument.Log();
			}
			outBuffer.As<bool>() = false;
			bytesWritten = 1L;
			return Result.Success;
		case 8:
			return ResultFs.GameCardAccessFailed.Log();
		case 9:
			return ResultFs.GameCardCardNotInserted.Log();
		case 12:
			return ResultFs.GameCardCardNotInserted.Log();
		default:
			return ResultFs.InvalidArgument.Log();
		}
	}

	public Result OperateIn2Out(out long bytesWritten, OutBuffer outBuffer, InBuffer inBuffer1, InBuffer inBuffer2, long offset, long size, int operationId)
	{
		bytesWritten = 0L;
		return ResultFs.NotImplemented.Log();
	}

	public void PresetInternalKeys(global::System.ReadOnlySpan<byte> gameCardKey, global::System.ReadOnlySpan<byte> gameCardCertificate)
	{
	}
}
