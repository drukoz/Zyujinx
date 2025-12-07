namespace LibHac.Os;

public interface ISharedMutex : ILockable, IBasicLockable
{
	void LockShared();

	bool TryLockShared();

	void UnlockShared();
}
