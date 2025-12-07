using LibHac.Diag;
using LibHac.Os.Impl;

namespace LibHac.Os;

public struct SdkRecursiveMutexType : ILockable, IBasicLockable
{
	private InternalCriticalSection _cs;

	private int _recursiveCount;

	public SdkRecursiveMutexType()
	{
		_cs = new InternalCriticalSection();
		_recursiveCount = 0;
	}

	public void Initialize()
	{
		_cs.Initialize();
		_recursiveCount = 0;
	}

	public void Lock()
	{
		if (!IsLockedByCurrentThread())
		{
			_cs.Enter();
		}
		_recursiveCount++;
		Abort.DoAbortUnless(_recursiveCount != 0);
	}

	public bool TryLock()
	{
		if (!IsLockedByCurrentThread() && !_cs.TryEnter())
		{
			return false;
		}
		_recursiveCount++;
		Abort.DoAbortUnless(_recursiveCount != 0);
		return true;
	}

	public void Unlock()
	{
		Abort.DoAbortUnless(IsLockedByCurrentThread());
		_recursiveCount--;
		if (_recursiveCount == 0)
		{
			_cs.Leave();
		}
	}

	public bool IsLockedByCurrentThread()
	{
		return _cs.IsLockedByCurrentThread();
	}
}
