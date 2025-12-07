using System;

namespace LibHac.FsSrv;

public class FileSystemServer : global::System.IDisposable
{
	internal FileSystemServerGlobals Globals;

	public FileSystemServerImpl Impl => new FileSystemServerImpl(this);

	public StorageService Storage => new StorageService(this);

	internal HorizonClient Hos => Globals.Hos;

	/// <summary>
	/// Creates a new <see cref="T:LibHac.FsSrv.FileSystemServer" /> and registers its services using the provided HOS client.
	/// </summary>
	/// <param name="horizonClient">The <see cref="T:LibHac.HorizonClient" /> that will be used by this server.</param>
	public FileSystemServer(HorizonClient horizonClient)
	{
		Globals.Initialize(horizonClient, this);
	}

	public void Dispose()
	{
		Globals.Dispose();
	}
}
