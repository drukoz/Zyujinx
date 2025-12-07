namespace LibHac.Sdmmc;

public struct ErrorInfo
{
	public uint NumActivationFailures;

	public uint NumActivationErrorCorrections;

	public uint NumReadWriteFailures;

	public uint NumReadWriteErrorCorrections;
}
