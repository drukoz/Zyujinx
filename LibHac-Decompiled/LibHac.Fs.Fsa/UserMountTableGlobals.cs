using LibHac.Fs.Impl;

namespace LibHac.Fs.Fsa;

internal struct UserMountTableGlobals
{
	public MountTable MountTable;

	public void Initialize(FileSystemClient fsClient)
	{
		MountTable = new MountTable(fsClient);
	}
}
