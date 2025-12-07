namespace LibHac.SdmmcSrv;

/// <summary>
/// The operations that <see cref="T:LibHac.SdmmcSrv.SdCardDeviceOperator" /> can perform on the inserted SD card.
/// </summary>
/// <remarks>Based on nnSdk 16.2.0 (FS 16.0.0)</remarks>
public enum SdCardOperationIdValue
{
	GetSpeedMode = 1,
	GetCid,
	GetUserAreaNumSectors,
	GetUserAreaSize,
	GetProtectedAreaNumSectors,
	GetProtectedAreaSize
}
