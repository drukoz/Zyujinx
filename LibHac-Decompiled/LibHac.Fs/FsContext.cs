namespace LibHac.Fs;

public struct FsContext
{
	private readonly FileSystemClient _fsClient;

	private ResultHandler _resultHandler;

	internal bool IsValid => _fsClient != null;

	public FsContext(FileSystemClient fsClient, ResultHandler resultHandler)
	{
		_fsClient = fsClient;
		_resultHandler = resultHandler;
	}

	public AbortSpecifier HandleResult(Result result)
	{
		return _resultHandler(_fsClient, result);
	}

	public ResultHandler GetHandler()
	{
		return _resultHandler;
	}

	public void SetHandler(ResultHandler handler)
	{
		_resultHandler = handler;
	}
}
