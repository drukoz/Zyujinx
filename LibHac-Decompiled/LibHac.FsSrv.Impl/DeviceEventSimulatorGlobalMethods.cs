using LibHac.Common;

namespace LibHac.FsSrv.Impl;

internal static class DeviceEventSimulatorGlobalMethods
{
	public static SdCardEventSimulator GetSdCardEventSimulator(this FileSystemServerImpl fs)
	{
		ref DeviceEventSimulatorGlobals deviceEventSimulator = ref fs.Globals.DeviceEventSimulator;
		using InitializationGuard initializationGuard = new InitializationGuard(ref deviceEventSimulator.SdCardEventSimulatorInit, fs.Globals.InitMutex);
		if (initializationGuard.IsInitialized)
		{
			return deviceEventSimulator.SdCardEventSimulator;
		}
		deviceEventSimulator.SdCardEventSimulator = new SdCardEventSimulator(fs.Hos.Os);
		return deviceEventSimulator.SdCardEventSimulator;
	}

	public static GameCardEventSimulator GetGameCardEventSimulator(this FileSystemServerImpl fs)
	{
		ref DeviceEventSimulatorGlobals deviceEventSimulator = ref fs.Globals.DeviceEventSimulator;
		using InitializationGuard initializationGuard = new InitializationGuard(ref deviceEventSimulator.GameCardEventSimulatorInit, fs.Globals.InitMutex);
		if (initializationGuard.IsInitialized)
		{
			return deviceEventSimulator.GameCardEventSimulator;
		}
		deviceEventSimulator.GameCardEventSimulator = new GameCardEventSimulator(fs.Hos.Os);
		return deviceEventSimulator.GameCardEventSimulator;
	}
}
