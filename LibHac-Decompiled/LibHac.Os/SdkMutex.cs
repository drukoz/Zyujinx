namespace LibHac.Os;

public class SdkMutex : ILockable, IBasicLockable
{
	private SdkMutexType _mutex;

	public SdkMutex()
	{
		_mutex.Initialize();
	}

	public void Initialize()
	{
		_mutex.Initialize();
	}

	public void Lock()
	{
		_mutex.Lock();
	}

	public bool TryLock()
	{
		return _mutex.TryLock();
	}

	public void Unlock()
	{
		_mutex.Unlock();
	}

	public bool IsLockedByCurrentThread()
	{
		return _mutex.IsLockedByCurrentThread();
	}

	public ref SdkMutexType GetBase()
	{
		return ref _mutex;
	}
}
