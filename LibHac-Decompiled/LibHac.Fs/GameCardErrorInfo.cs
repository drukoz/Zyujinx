namespace LibHac.Fs;

public struct GameCardErrorInfo
{
	public ushort GameCardCrcErrorNum;

	public ushort Reserved2;

	public ushort AsicCrcErrorNum;

	public ushort Reserved6;

	public ushort RefreshNum;

	public ushort ReservedA;

	public ushort RetryLimitOutNum;

	public ushort TimeoutRetryNum;
}
