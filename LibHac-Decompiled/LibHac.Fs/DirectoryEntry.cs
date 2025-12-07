using LibHac.Common.FixedArrays;

namespace LibHac.Fs;

public struct DirectoryEntry
{
	public Array769<byte> Name;

	public NxFileAttributes Attributes;

	public Array2<byte> Reserved302;

	public DirectoryEntryType Type;

	public Array3<byte> Reserved305;

	public long Size;
}
