using LibHac.Fs;
using LibHac.Os;

namespace LibHac.FsSrv.Impl;

public class GameCardEventSimulator : IDeviceEventSimulator
{
	public GameCardEventSimulator(OsState os)
		: base(os, 2000)
	{
	}

	public override Result GetCorrespondingResult(SimulatingDeviceAccessFailureEventType eventType)
	{
		return eventType switch
		{
			SimulatingDeviceAccessFailureEventType.None => Result.Success, 
			SimulatingDeviceAccessFailureEventType.AccessTimeoutFailure => ResultFs.GameCardCardAccessTimeout.Log(), 
			SimulatingDeviceAccessFailureEventType.AccessFailure => ResultFs.GameCardAccessFailed.Log(), 
			SimulatingDeviceAccessFailureEventType.DataCorruption => ResultFs.SimulatedDeviceDataCorrupted.Log(), 
			_ => ResultFs.InvalidArgument.Log(), 
		};
	}
}
