using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;

namespace LibHac.FsSrv.Impl;

/// <summary>
/// An <see cref="T:LibHac.Fs.IStorage" /> for simulating device failures
/// </summary>
/// <remarks>Based on nnSdk 13.4.0 (FS 13.1.0)</remarks>
internal class DeviceEventSimulationStorage : IStorage
{
	private SharedRef<IStorage> _baseStorage;

	private IDeviceEventSimulator _deviceEventSimulator;

	public DeviceEventSimulationStorage([In][RequiresLocation] ref SharedRef<IStorage> baseStorage, IDeviceEventSimulator deviceEventSimulator)
	{
		_baseStorage = SharedRef<IStorage>.CreateCopy(ref baseStorage);
		_deviceEventSimulator = deviceEventSimulator;
	}

	public override void Dispose()
	{
		_baseStorage.Destroy();
		base.Dispose();
	}

	public override Result Read(long offset, global::System.Span<byte> destination)
	{
		Result result = _deviceEventSimulator.CheckSimulatedAccessFailureEvent(SimulatingDeviceTargetOperation.Read);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return _baseStorage.Get.Read(offset, destination);
	}

	public override Result Write(long offset, global::System.ReadOnlySpan<byte> source)
	{
		Result result = _deviceEventSimulator.CheckSimulatedAccessFailureEvent(SimulatingDeviceTargetOperation.Write);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return _baseStorage.Get.Write(offset, source);
	}

	public override Result Flush()
	{
		return _baseStorage.Get.Flush();
	}

	public override Result SetSize(long size)
	{
		return _baseStorage.Get.SetSize(size);
	}

	public override Result GetSize(out long size)
	{
		return _baseStorage.Get.GetSize(out size);
	}

	public override Result OperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
	{
		return _baseStorage.Get.OperateRange(outBuffer, operationId, offset, size, inBuffer);
	}
}
