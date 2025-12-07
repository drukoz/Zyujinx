using LibHac.Fs;

namespace LibHac.FsSystem;

public struct HierarchicalIntegrityVerificationLevelInformation
{
	public Int64 Offset;

	public Int64 Size;

	public int BlockOrder;

	public uint Reserved;
}
