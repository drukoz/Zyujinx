using System;

namespace LibHac.Fs;

[Flags]
public enum AesCtrKeyTypeFlag
{
	InternalKeyForSoftwareAes = 1,
	InternalKeyForHardwareAes = 2,
	ExternalKeyForHardwareAes = 4
}
