namespace LibHac.Fs;

public struct ScopedAutoAbortDisabler
{
	private FileSystemClient _fsClient;

	private FsContext _prevContext;

	public ScopedAutoAbortDisabler(FileSystemClient fs)
	{
		_fsClient = fs;
		_prevContext = fs.GetCurrentThreadFsContext();
		fs.SetCurrentThreadFsContext(fs.Globals.FsContextHandler.AllReturnContext);
	}

	public void Dispose()
	{
		_fsClient.SetCurrentThreadFsContext(_prevContext);
	}
}
