namespace LibHac.Fs;

public struct StorageErrorInfo
{
	public uint NumActivationFailures;

	public uint NumActivationErrorCorrections;

	public uint NumReadWriteFailures;

	public uint NumReadWriteErrorCorrections;
}
