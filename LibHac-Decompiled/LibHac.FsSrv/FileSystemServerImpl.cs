namespace LibHac.FsSrv;

public readonly struct FileSystemServerImpl
{
	internal readonly FileSystemServer FsSrv;

	internal HorizonClient Hos => FsSrv.Hos;

	internal ref FileSystemServerGlobals Globals => ref FsSrv.Globals;

	internal FileSystemServerImpl(FileSystemServer parentServer)
	{
		FsSrv = parentServer;
	}
}
