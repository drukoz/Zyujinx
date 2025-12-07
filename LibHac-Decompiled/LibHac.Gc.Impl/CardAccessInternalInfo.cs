namespace LibHac.Gc.Impl;

public struct CardAccessInternalInfo
{
	public ushort RetryLimitOutNum;

	public ushort AsicReinitializeCount;

	public ushort AsicReinitializeFailureNum;

	public ushort RefreshSuccessCount;

	public uint LastReadErrorPageAddress;

	public uint LastReadErrorPageCount;

	public uint ReadCountFromInsert;

	public uint ReadCountFromAwaken;

	public Result LastAsicReinitializeFailureResult;
}
