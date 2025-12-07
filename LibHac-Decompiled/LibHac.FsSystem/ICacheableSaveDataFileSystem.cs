namespace LibHac.FsSystem;

public interface ICacheableSaveDataFileSystem
{
	bool IsSaveDataFileSystemCacheEnabled();

	Result RollbackOnlyModified();
}
