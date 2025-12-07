namespace LibHac.Fs;

public readonly struct FileSystemClientImpl
{
	internal readonly FileSystemClient Fs;

	internal HorizonClient Hos => Fs.Hos;

	internal ref FileSystemClientGlobals Globals => ref Fs.Globals;

	internal FileSystemClientImpl(FileSystemClient parentClient)
	{
		Fs = parentClient;
	}
}
