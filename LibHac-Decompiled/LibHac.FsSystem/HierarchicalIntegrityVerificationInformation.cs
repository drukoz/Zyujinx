using LibHac.Common.FixedArrays;
using LibHac.Fs;

namespace LibHac.FsSystem;

public struct HierarchicalIntegrityVerificationInformation
{
	public uint MaxLayers;

	public Array6<HierarchicalIntegrityVerificationLevelInformation> Layers;

	public HashSalt HashSalt;
}
