using LibHac.Fs.Impl;
using LibHac.Os;

namespace LibHac.Fs;

internal struct AccessLogGlobals
{
	public GlobalAccessLogMode GlobalAccessLogMode;

	public AccessLogTarget LocalAccessLogTarget;

	public bool IsServerless;

	public bool IsAccessLogInitialized;

	public SdkMutexType MutexForAccessLogInitialization;

	public AccessLogImpl.AccessLogPrinterCallbackManager CallbackManager;

	public void Initialize(FileSystemClient _)
	{
		MutexForAccessLogInitialization.Initialize();
	}
}
