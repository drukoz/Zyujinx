using LibHac.Diag;
using LibHac.Os.Impl;

namespace LibHac.Os;

public struct SdkMutexType : ILockable, IBasicLockable
{
	private InternalCriticalSection _cs;

	public SdkMutexType()
	{
		_cs = new InternalCriticalSection();
	}

	public void Initialize()
	{
		_cs.Initialize();
	}

	public void Lock()
	{
		Abort.DoAbortUnless(!IsLockedByCurrentThread());
		_cs.Enter();
	}

	public bool TryLock()
	{
		Abort.DoAbortUnless(!IsLockedByCurrentThread());
		return _cs.TryEnter();
	}

	public void Unlock()
	{
		Abort.DoAbortUnless(IsLockedByCurrentThread());
		_cs.Leave();
	}

	public bool IsLockedByCurrentThread()
	{
		return _cs.IsLockedByCurrentThread();
	}
}
