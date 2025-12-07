using LibHac.Ncm;

namespace LibHac.Arp;

public struct ApplicationLaunchProperty
{
	public ApplicationId ApplicationId;

	public uint Version;

	public StorageId StorageId;

	public StorageId PatchStorageId;

	public ApplicationKind ApplicationKind;
}
