using System;

namespace LibHac.Fs;

[Flags]
public enum GameCardAttribute : byte
{
	None = 0,
	AutoBootFlag = 1,
	HistoryEraseFlag = 2,
	RepairToolFlag = 4,
	DifferentRegionCupToTerraDeviceFlag = 8,
	DifferentRegionCupToGlobalDeviceFlag = 0x10,
	HasCa10CertificateFlag = 0x80
}
