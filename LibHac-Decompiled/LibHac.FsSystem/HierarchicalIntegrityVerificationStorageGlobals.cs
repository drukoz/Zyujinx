using LibHac.FsSrv;
using LibHac.Os;

namespace LibHac.FsSystem;

internal struct HierarchicalIntegrityVerificationStorageGlobals
{
	public RandomDataGenerator GenerateRandom;

	public Semaphore GlobalWriteSemaphore;

	public Semaphore GlobalReadSemaphore;

	public void Initialize(FileSystemServer fsServer)
	{
		GlobalWriteSemaphore = new Semaphore(fsServer.Hos.Os, 5, 5);
		GlobalReadSemaphore = new Semaphore(fsServer.Hos.Os, 5, 5);
	}

	public void Dispose()
	{
		GlobalReadSemaphore.Dispose();
	}
}
