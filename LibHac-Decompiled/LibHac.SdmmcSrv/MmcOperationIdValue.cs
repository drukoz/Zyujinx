namespace LibHac.SdmmcSrv;

/// <summary>
/// The operations that <see cref="T:LibHac.SdmmcSrv.MmcDeviceOperator" /> can perform on the internal MMC storage.
/// </summary>
/// <remarks>Based on nnSdk 16.2.0 (FS 16.0.0)</remarks>
public enum MmcOperationIdValue
{
	GetSpeedMode = 1,
	GetCid,
	GetPartitionSize,
	GetExtendedCsd,
	Erase
}
