using System;
using System.Threading;
using LibHac.Diag;

namespace LibHac.Os.Impl;

internal struct InternalConditionVariableImpl : global::System.IDisposable
{
	private object _obj;

	public InternalConditionVariableImpl()
	{
		_obj = new object();
	}

	public void Dispose()
	{
	}

	public void Initialize()
	{
		_obj = new object();
	}

	public void Signal()
	{
		Monitor.Enter(_obj);
		Monitor.Pulse(_obj);
		Monitor.Exit(_obj);
	}

	public void Broadcast()
	{
		Monitor.Enter(_obj);
		Monitor.PulseAll(_obj);
		Monitor.Exit(_obj);
	}

	public void Wait(ref InternalCriticalSection cs)
	{
		Abort.DoAbortUnless(cs.IsLockedByCurrentThread());
		cs.Leave();
		Monitor.Enter(_obj);
		Monitor.Wait(_obj);
		Monitor.Exit(_obj);
		cs.Enter();
	}

	public ConditionVariableStatus TimedWait(ref InternalCriticalSection cs, in TimeoutHelper timeoutHelper)
	{
		Abort.DoAbortUnless(cs.IsLockedByCurrentThread());
		TimeSpan timeLeftOnTarget = timeoutHelper.GetTimeLeftOnTarget();
		if (timeLeftOnTarget <= new TimeSpan((global::System.IntPtr)0))
		{
			return ConditionVariableStatus.TimedOut;
		}
		int num = (int)timeLeftOnTarget.GetMilliSeconds();
		cs.Leave();
		Monitor.Enter(_obj);
		bool num2 = Monitor.Wait(_obj, num);
		Monitor.Exit(_obj);
		cs.Enter();
		if (!num2)
		{
			return ConditionVariableStatus.TimedOut;
		}
		if (timeoutHelper.GetTimeLeftOnTarget() <= new TimeSpan((global::System.IntPtr)0))
		{
			return ConditionVariableStatus.TimedOut;
		}
		return ConditionVariableStatus.Success;
	}
}
