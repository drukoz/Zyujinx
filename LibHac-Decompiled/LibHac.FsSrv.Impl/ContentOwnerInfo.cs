namespace LibHac.FsSrv.Impl;

internal readonly struct ContentOwnerInfo
{
	public readonly ulong Id;

	public ContentOwnerInfo(ulong id)
	{
		Id = id;
	}
}
