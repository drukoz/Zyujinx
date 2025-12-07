using System;

namespace LibHac.FsSrv.Impl;

internal struct DeviceEventSimulatorGlobals
{
	public GameCardEventSimulator GameCardEventSimulator;

	public SdCardEventSimulator SdCardEventSimulator;

	public global::System.IntPtr GameCardEventSimulatorInit;

	public global::System.IntPtr SdCardEventSimulatorInit;
}
