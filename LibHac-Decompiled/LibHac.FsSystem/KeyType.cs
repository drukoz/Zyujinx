namespace LibHac.FsSystem;

public enum KeyType
{
	ZeroKey = -2,
	InvalidKey = -1,
	NcaHeaderKey1 = 96,
	NcaHeaderKey2 = 97,
	NcaExternalKey = 98,
	SaveDataDeviceUniqueMac = 99,
	SaveDataSeedUniqueMac = 100,
	SaveDataTransferMac = 101
}
