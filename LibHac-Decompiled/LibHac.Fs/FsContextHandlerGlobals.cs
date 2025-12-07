namespace LibHac.Fs;

internal struct FsContextHandlerGlobals
{
	public bool IsAutoAbortEnabled;

	public FsContext DefaultContext;

	public FsContext AllReturnContext;

	public void Initialize(FileSystemClient fsClient)
	{
		DefaultContext = new FsContext(fsClient, FsContextHandler.DefaultResultHandler);
		AllReturnContext = new FsContext(fsClient, FsContextHandler.AllReturnResultHandler);
	}
}
