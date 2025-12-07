namespace LibHac.Os;

public class SdkRecursiveMutex : IBasicLockable
{
	private SdkRecursiveMutexType _impl;

	public SdkRecursiveMutex()
	{
		_impl.Initialize();
	}

	public void Lock()
	{
		_impl.Lock();
	}

	public void Unlock()
	{
		_impl.Unlock();
	}

	public bool IsLockedByCurrentThread()
	{
		return _impl.IsLockedByCurrentThread();
	}
}
