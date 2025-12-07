namespace LibHac.SdmmcSrv;

/// <summary>
/// The operations that <see cref="T:LibHac.SdmmcSrv.SdCardManager" /> can perform on the SD card device.
/// </summary>
/// <remarks>Based on nnSdk 16.2.0 (FS 16.0.0)</remarks>
public enum SdCardManagerOperationIdValue
{
	GetAndClearErrorInfo = 1,
	SuspendControl,
	ResumeControl,
	SimulateDetectionEventSignaled
}
