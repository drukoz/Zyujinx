namespace LibHac.Os;

public interface ILockable : IBasicLockable
{
	bool TryLock();
}
