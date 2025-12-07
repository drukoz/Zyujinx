using LibHac.Os;

namespace LibHac.FsSrv.Impl;

internal struct MultiCommitManagerGlobals
{
	public SdkMutexType MultiCommitMutex;

	public void Initialize()
	{
		MultiCommitMutex = new SdkMutexType();
	}
}
