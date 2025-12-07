using LibHac.Common.FixedArrays;

namespace LibHac.Fs;

public struct GameCardErrorReportInfo
{
	public ushort GameCardCrcErrorNum;

	public byte LastDeactivateReason;

	public byte Reserved3;

	public ushort AsicCrcErrorNum;

	public ushort Reserved6;

	public ushort RefreshNum;

	public ushort ReservedA;

	public ushort RetryLimitOutNum;

	public ushort TimeoutRetryNum;

	public ushort AsicReinitializeFailureDetail;

	public ushort InsertionCount;

	public ushort RemovalCount;

	public ushort AsicReinitializeNum;

	public uint AsicInitializeNum;

	public ushort AsicReinitializeFailureNum;

	public ushort AwakenFailureNum;

	public ushort Reserved20;

	public ushort RefreshSucceededCount;

	public uint LastReadErrorPageAddress;

	public uint LastReadErrorPageCount;

	public uint AwakenCount;

	public uint ReadCountFromInsert;

	public uint ReadCountFromAwaken;

	public uint LastDeactivateReasonResult;

	public Array4<byte> Reserved3C;
}
