using System;
using LibHac.FsSrv;

namespace LibHac.Sdmmc;

public class SdmmcApi
{
	public const int SectorSize = 512;

	public const int DeviceCidSize = 16;

	public const int DeviceCsdSize = 16;

	private FileSystemServer _fsServer;

	public const int GcAsicOperationSize = 64;

	public const int MmcExtendedCsdSize = 512;

	public const int MmcWorkBufferSize = 512;

	public const int SdCardScrSize = 8;

	public const int SdCardSwitchFunctionStatusSize = 64;

	public const int SdCardSdStatusSize = 64;

	public const int SdCardWorkBufferSize = 64;

	private bool _isSdCardInserted;

	private bool _isSdCardRemoved;

	internal HorizonClient Hos => _fsServer.Hos;

	public SdmmcApi(FileSystemServer fsServer)
	{
		_fsServer = fsServer;
	}

	public void SwitchToPcvClockResetControl()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void Initialize(Port port)
	{
	}

	public void Finalize(Port port)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void ChangeCheckTransferInterval(Port port, uint ms)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void SetDefaultCheckTransferInterval(Port port)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result Activate(Port port)
	{
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		if (port == Port.SdCard0)
		{
			_isSdCardRemoved = false;
			return Result.Success;
		}
		throw new NotImplementedException();
	}

	public void Deactivate(Port port)
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		if (port == Port.SdCard0)
		{
			return;
		}
		throw new NotImplementedException();
	}

	public Result Read(global::System.Span<byte> destination, Port port, uint sectorIndex, uint sectorCount)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result Write(Port port, uint sectorIndex, uint sectorCount, global::System.ReadOnlySpan<byte> source)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result CheckConnection(out SpeedMode outSpeedMode, out BusWidth outBusWidth, Port port)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result GetDeviceSpeedMode(out SpeedMode outSpeedMode, Port port)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result GetDeviceMemoryCapacity(out uint outNumSectors, Port port)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result GetDeviceStatus(out uint outDeviceStatus, Port port)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result GetDeviceCid(global::System.Span<byte> outBuffer, Port port)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result GetDeviceCsd(global::System.Span<byte> outBuffer, Port port)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void GetAndClearErrorInfo(out ErrorInfo outErrorInfo, out int outLogSize, global::System.Span<byte> outLogBuffer, Port port)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void RegisterDeviceVirtualAddress(Port port, global::System.Memory<byte> buffer, ulong bufferDeviceVirtualAddress)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void UnregisterDeviceVirtualAddress(Port port, global::System.Memory<byte> buffer, ulong bufferDeviceVirtualAddress)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void PutGcAsicToSleep(Port port)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result AwakenGcAsic(Port port)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result WriteGcAsicOperation(Port port, global::System.ReadOnlySpan<byte> operationBuffer)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result FinishGcAsicOperation(Port port)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result AbortGcAsicOperation(Port port)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result SleepGcAsic(Port port)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result UpdateGcAsicKey(Port port)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void SignalGcRemovedEvent(Port port)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void ClearGcRemovedEvent(Port port)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void SetMmcWorkBuffer(Port port, global::System.Memory<byte> workBuffer)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void PutMmcToSleep(Port port)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void AwakenMmc(Port port)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result SelectMmcPartition(Port port, MmcPartition mmcPartition)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result EraseMmc(Port port)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result GetMmcBootPartitionCapacity(out uint outNumSectors, Port port)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result GetMmcExtendedCsd(global::System.Span<byte> outBuffer, Port port)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result CheckMmcConnection(out SpeedMode outSpeedMode, out BusWidth outBusWidth, Port port)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void SetSdCardInserted(bool isInserted)
	{
		if (_isSdCardInserted && !isInserted)
		{
			_isSdCardRemoved = true;
		}
		_isSdCardInserted = isInserted;
	}

	public void SetSdCardWorkBuffer(Port port, global::System.Memory<byte> workBuffer)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void PutSdCardToSleep(Port port)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void AwakenSdCard(Port port)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result GetSdCardProtectedAreaCapacity(out uint outNumSectors, Port port)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result GetSdCardScr(global::System.Span<byte> outBuffer, Port port)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result GetSdCardSwitchFunctionStatus(global::System.Span<byte> outBuffer, Port port, SdCardSwitchFunction switchFunction)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result GetSdCardCurrentConsumption(out ushort outCurrentConsumption, Port port, SpeedMode speedMode)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result GetSdCardSdStatus(global::System.Span<byte> outBuffer, Port port)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result CheckSdCardConnection(out SpeedMode outSpeedMode, out BusWidth outBusWidth, Port port)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void RegisterSdCardDetectionEventCallback(Port port, DeviceDetectionEventCallback callback, object args)
	{
	}

	public void UnregisterSdCardDetectionEventCallback(Port port)
	{
	}

	public bool IsSdCardInserted(Port port)
	{
		return _isSdCardInserted;
	}

	public bool IsSdCardRemoved(Port port)
	{
		return _isSdCardRemoved;
	}
}
