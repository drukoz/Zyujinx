using System;

namespace LibHac.Fs;

[Flags]
public enum SimulatingDeviceTargetOperation
{
	None = 0,
	Read = 1,
	Write = 2
}
