namespace LibHac.SdmmcSrv;

/// <summary>
/// The operations that <see cref="T:LibHac.SdmmcSrv.MmcManager" /> can perform on the internal MMC device.
/// </summary>
/// <remarks>Based on nnSdk 16.2.0 (FS 16.0.0)</remarks>
public enum MmcManagerOperationIdValue
{
	GetAndClearErrorInfo = 1,
	SuspendControl,
	ResumeControl,
	GetAndClearPatrolReadAllocateBufferCount,
	GetPatrolCount,
	SuspendPatrol,
	ResumePatrol
}
