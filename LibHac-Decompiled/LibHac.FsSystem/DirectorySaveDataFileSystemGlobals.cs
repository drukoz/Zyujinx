using LibHac.Fs;
using LibHac.Os;

namespace LibHac.FsSystem;

internal struct DirectorySaveDataFileSystemGlobals
{
	public SdkMutexType SynchronizeDirectoryMutex;

	public void Initialize(FileSystemClient fsClient)
	{
		SynchronizeDirectoryMutex = new SdkMutexType();
	}
}
