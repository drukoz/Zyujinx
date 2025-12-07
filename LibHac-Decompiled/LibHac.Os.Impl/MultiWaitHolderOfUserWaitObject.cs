using System.Threading;

namespace LibHac.Os.Impl;

public abstract class MultiWaitHolderOfUserWaitObject : MultiWaitHolderBase
{
	public override bool GetNativeHandle(out WaitHandle handle)
	{
		handle = null;
		return false;
	}
}
