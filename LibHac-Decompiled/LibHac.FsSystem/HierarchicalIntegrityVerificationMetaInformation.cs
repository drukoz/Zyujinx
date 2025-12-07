using LibHac.Fs;
using LibHac.Util;

namespace LibHac.FsSystem;

public struct HierarchicalIntegrityVerificationMetaInformation
{
	public uint Magic;

	public uint Version;

	public uint MasterHashSize;

	public HierarchicalIntegrityVerificationInformation LevelHashInfo;

	public void Format()
	{
		Optional<HashSalt> hashSalt = default(Optional<HashSalt>);
		Format(in hashSalt);
	}

	public void Format(in Optional<HashSalt> hashSalt)
	{
		Magic = 1128683081u;
		Version = 131072u;
		MasterHashSize = 0u;
		LevelHashInfo = default(HierarchicalIntegrityVerificationInformation);
		if (hashSalt.HasValue)
		{
			LevelHashInfo.HashSalt = hashSalt.ValueRo;
		}
	}
}
