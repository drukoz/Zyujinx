namespace LibHac.FsSystem.Save;

public interface IInternalStorageFileSystem
{
	Result AcceptVisitor(IInternalStorageFileSystemVisitor visitor);

	Result WriteExtraData(in JournalIntegritySaveDataFileSystem.ExtraData extraData);

	void ReadExtraData(out JournalIntegritySaveDataFileSystem.ExtraData outExtraData);

	Result CommitFileSystem();

	Result UpdateMac(IMacGenerator macGenerator);
}
