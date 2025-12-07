using System;

namespace LibHac.Fs;

public class FileSystemClient : global::System.IDisposable
{
	internal FileSystemClientGlobals Globals;

	public FileSystemClientImpl Impl => new FileSystemClientImpl(this);

	internal HorizonClient Hos => Globals.Hos;

	public FileSystemClient(HorizonClient horizonClient)
	{
		Globals.Initialize(this, horizonClient);
	}

	public void Dispose()
	{
		Globals.Dispose();
	}
}
