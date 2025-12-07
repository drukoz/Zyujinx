using LibHac.Os;

namespace LibHac.FsSrv;

internal struct SaveDataSharedFileStorageGlobals
{
	public SdkMutexType Mutex;

	public SaveDataFileStorageHolder SaveDataFileStorageHolder;

	public void Initialize(FileSystemServer fsServer)
	{
		Mutex.Initialize();
		SaveDataFileStorageHolder = new SaveDataFileStorageHolder(fsServer);
	}
}
