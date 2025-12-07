using LibHac.Common.FixedArrays;

namespace LibHac.FsSystem;

public struct HierarchicalIntegrityVerificationSizeSet
{
	public long ControlSize;

	public long MasterHashSize;

	public Array5<long> LayeredHashSizes;
}
