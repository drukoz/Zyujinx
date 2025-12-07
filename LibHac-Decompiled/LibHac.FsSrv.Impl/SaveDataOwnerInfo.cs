namespace LibHac.FsSrv.Impl;

internal readonly struct SaveDataOwnerInfo
{
	public readonly ulong Id;

	public readonly Accessibility Accessibility;

	public SaveDataOwnerInfo(ulong id, Accessibility accessibility)
	{
		Id = id;
		Accessibility = accessibility;
	}
}
