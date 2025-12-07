using System.Runtime.CompilerServices;
using System.Threading;

namespace LibHac.Os.Impl;

public abstract class MultiWaitHolderBase
{
	private MultiWaitImpl _multiWait;

	[field: CompilerGenerated]
	public MultiWaitHolderType Holder
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		protected set;
	}

	public abstract TriBool IsSignaled();

	public abstract TriBool AddToObjectList();

	public abstract void RemoveFromObjectList();

	public abstract bool GetNativeHandle(out WaitHandle handle);

	public virtual TimeSpan GetAbsoluteTimeToWakeup()
	{
		return TimeSpan.FromNanoSeconds(9223372036854775807L);
	}

	public void SetMultiWait(MultiWaitImpl multiWait)
	{
		_multiWait = multiWait;
	}

	public MultiWaitImpl GetMultiWait()
	{
		return _multiWait;
	}

	public bool IsLinked()
	{
		return _multiWait != null;
	}

	public bool IsNotLinked()
	{
		return _multiWait == null;
	}
}
