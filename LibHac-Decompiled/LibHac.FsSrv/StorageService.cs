namespace LibHac.FsSrv;

public readonly struct StorageService
{
	internal readonly FileSystemServer FsSrv;

	internal HorizonClient Hos => FsSrv.Hos;

	internal ref FileSystemServerGlobals Globals => ref FsSrv.Globals;

	internal StorageService(FileSystemServer parentServer)
	{
		FsSrv = parentServer;
	}
}
