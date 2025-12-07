using System;
using LibHac.Fs;
using LibHac.Sdmmc;

namespace LibHac.SdmmcSrv;

internal static class Common
{
	public static Result CheckConnection(out SpeedMode outSpeedMode, out BusWidth outBusWidth, Port port)
	{
		outSpeedMode = SpeedMode.MmcIdentification;
		outBusWidth = BusWidth.Width1Bit;
		return Result.Success;
	}

	public static Result GetAndClearSdmmcStorageErrorInfo(out StorageErrorInfo outStorageErrorInfo, out long outLogSize, global::System.Span<byte> logBuffer, SdmmcApi sdmmc)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static uint BytesToSectors(long byteCount)
	{
		return (uint)((ulong)byteCount / 512uL);
	}
}
