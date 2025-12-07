using LibHac.Common.FixedArrays;

namespace LibHac.FsSystem;

public struct MappingTableControlArea
{
	public uint Version;

	public uint AvailableBlockCount;

	public uint ReservedBlockCount;

	public Array4<byte> Reserved;
}
