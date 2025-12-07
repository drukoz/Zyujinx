using LibHac.Fs;
using LibHac.Os;

namespace LibHac.FsSrv.Impl;

public class SdCardEventSimulator : IDeviceEventSimulator
{
	public SdCardEventSimulator(OsState os)
		: base(os, 2000)
	{
	}

	public override Result GetCorrespondingResult(SimulatingDeviceAccessFailureEventType eventType)
	{
		return eventType switch
		{
			SimulatingDeviceAccessFailureEventType.None => Result.Success, 
			SimulatingDeviceAccessFailureEventType.AccessTimeoutFailure => ResultFs.PortSdCardResponseTimeoutError.Log(), 
			SimulatingDeviceAccessFailureEventType.AccessFailure => ResultFs.SdCardAccessFailed.Log(), 
			SimulatingDeviceAccessFailureEventType.DataCorruption => ResultFs.SimulatedDeviceDataCorrupted.Log(), 
			_ => ResultFs.InvalidArgument.Log(), 
		};
	}
}
