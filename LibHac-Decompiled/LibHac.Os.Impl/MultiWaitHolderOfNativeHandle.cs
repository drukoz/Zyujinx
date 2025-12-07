using System.Threading;

namespace LibHac.Os.Impl;

public class MultiWaitHolderOfNativeHandle : MultiWaitHolderOfNativeWaitObject
{
	private WaitHandle _handle;

	internal MultiWaitHolderOfNativeHandle(WaitHandle handle)
	{
		_handle = handle;
	}

	public override TriBool IsSignaled()
	{
		return TriBool.Undefined;
	}

	public override bool GetNativeHandle(out WaitHandle handle)
	{
		handle = _handle;
		return false;
	}
}
