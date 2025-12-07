using LibHac.Common.FixedArrays;

namespace LibHac.FsSystem;

public struct NcaCompressionInfo
{
	public long TableOffset;

	public long TableSize;

	public Array16<byte> TableHeader;

	public ulong Reserved;
}
