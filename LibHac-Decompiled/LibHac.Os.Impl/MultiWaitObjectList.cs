using System;
using System.Collections.Generic;

namespace LibHac.Os.Impl;

public class MultiWaitObjectList
{
	private LinkedList<MultiWaitHolderBase> _objectList;

	public MultiWaitObjectList()
	{
		_objectList = new LinkedList<MultiWaitHolderBase>();
	}

	public void WakeupAllMultiWaitThreadsUnsafe()
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		Enumerator<MultiWaitHolderBase> enumerator = _objectList.GetEnumerator();
		try
		{
			while (enumerator.MoveNext())
			{
				MultiWaitHolderBase current = enumerator.Current;
				current.GetMultiWait().NotifyAndWakeupThread(current);
			}
		}
		finally
		{
			((global::System.IDisposable)enumerator).Dispose();
		}
	}

	public void BroadcastToUpdateObjectStateUnsafe()
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		Enumerator<MultiWaitHolderBase> enumerator = _objectList.GetEnumerator();
		try
		{
			while (enumerator.MoveNext())
			{
				enumerator.Current.GetMultiWait().NotifyAndWakeupThread(null);
			}
		}
		finally
		{
			((global::System.IDisposable)enumerator).Dispose();
		}
	}

	public bool IsEmpty()
	{
		return _objectList.Count == 0;
	}

	public void PushBackToList(MultiWaitHolderBase holderBase)
	{
		_objectList.AddLast(holderBase);
	}

	public void EraseFromList(MultiWaitHolderBase holderBase)
	{
		_objectList.Remove(holderBase);
	}
}
