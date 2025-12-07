using LibHac.Common.FixedArrays;

namespace LibHac.FsSystem;

internal struct JournalStorageControlArea
{
	public uint Magic;

	public uint Version;

	public long TotalSize;

	public long JournalSize;

	public long SizeBlock;

	public MappingTableControlArea MappingTableControlArea;

	public Array464<byte> Reserved;
}
