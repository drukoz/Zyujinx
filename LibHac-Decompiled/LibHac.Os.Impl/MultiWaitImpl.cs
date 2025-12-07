using System;
using System.Collections.Generic;
using System.Threading;
using LibHac.Diag;

namespace LibHac.Os.Impl;

public class MultiWaitImpl : global::System.IDisposable
{
	public const int MaximumHandleCount = 64;

	public const int WaitInvalid = -3;

	public const int WaitCancelled = -2;

	public const int WaitTimedOut = -1;

	private LinkedList<MultiWaitHolderBase> _multiWaitList;

	private MultiWaitHolderBase _signaledHolder;

	private TimeSpan _currentTime;

	private InternalCriticalSection _csWait;

	private MultiWaitTargetImpl _targetImpl;

	private OsState _os;

	private MultiWaitType _parent;

	public MultiWaitType GetMultiWaitType()
	{
		return _parent;
	}

	public MultiWaitImpl(OsState os, MultiWaitType parent)
	{
		_multiWaitList = new LinkedList<MultiWaitHolderBase>();
		_currentTime = new TimeSpan((global::System.IntPtr)0);
		_csWait = new InternalCriticalSection();
		_targetImpl = new MultiWaitTargetImpl(os);
		_os = os;
		_parent = parent;
	}

	public void Dispose()
	{
		_csWait.Dispose();
		_targetImpl.Dispose();
	}

	public MultiWaitHolderBase WaitAny()
	{
		return WaitAnyImpl(infinite: true, TimeSpan.FromNanoSeconds(9223372036854775807L));
	}

	public MultiWaitHolderBase TryWaitAny()
	{
		return WaitAnyImpl(infinite: false, new TimeSpan((global::System.IntPtr)0));
	}

	public MultiWaitHolderBase TimedWaitAny(TimeSpan timeout)
	{
		return WaitAnyImpl(infinite: false, timeout);
	}

	public Result ReplyAndReceive(out MultiWaitHolderBase outHolder, WaitHandle replyTarget)
	{
		return WaitAnyImpl(out outHolder, infinite: true, TimeSpan.FromNanoSeconds(9223372036854775807L), reply: true, replyTarget);
	}

	public bool IsListEmpty()
	{
		return _multiWaitList.Count == 0;
	}

	public bool IsListNotEmpty()
	{
		return _multiWaitList.Count != 0;
	}

	public void PushBackToList(MultiWaitHolderBase holder)
	{
		_multiWaitList.AddLast(holder);
	}

	public void EraseFromList(MultiWaitHolderBase holder)
	{
		_multiWaitList.Remove(holder);
	}

	public void EraseAllFromList()
	{
		_multiWaitList.Clear();
	}

	public void MoveAllFromOther(MultiWaitImpl other)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		Enumerator<MultiWaitHolderBase> enumerator = other._multiWaitList.GetEnumerator();
		try
		{
			while (enumerator.MoveNext())
			{
				enumerator.Current.SetMultiWait(this);
			}
		}
		finally
		{
			((global::System.IDisposable)enumerator).Dispose();
		}
		for (LinkedListNode<MultiWaitHolderBase> first = other._multiWaitList.First; first != null; first = other._multiWaitList.First)
		{
			other._multiWaitList.Remove(first);
			_multiWaitList.AddLast(first);
		}
	}

	public TimeSpan GetCurrentTime()
	{
		return _currentTime;
	}

	public void NotifyAndWakeupThread(MultiWaitHolderBase holder)
	{
		ScopedLock<InternalCriticalSection> scopedLock = ScopedLock.Lock(ref _csWait);
		try
		{
			if (_signaledHolder == null)
			{
				_signaledHolder = holder;
				_targetImpl.CancelWait();
			}
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	private MultiWaitHolderBase WaitAnyImpl(bool infinite, TimeSpan timeout)
	{
		WaitAnyImpl(out var outHolder, infinite, timeout, reply: false, OsTypes.InvalidNativeHandle);
		return outHolder;
	}

	private Result WaitAnyImpl(out MultiWaitHolderBase outHolder, bool infinite, TimeSpan timeout, bool reply, WaitHandle replyTarget)
	{
		_signaledHolder = null;
		_targetImpl.SetCurrentThreadHandleForCancelWait();
		MultiWaitHolderBase outHolder2 = AddToEachObjectListAndCheckObjectState();
		ScopedLock<InternalCriticalSection> scopedLock = ScopedLock.Lock(ref _csWait);
		try
		{
			if (_signaledHolder != null)
			{
				outHolder2 = _signaledHolder;
			}
		}
		finally
		{
			scopedLock.Dispose();
		}
		Result result = Result.Success;
		if (outHolder2 == null)
		{
			result = InternalWaitAnyImpl(out outHolder2, infinite, timeout, reply, replyTarget);
		}
		else if (reply && replyTarget != OsTypes.InvalidNativeHandle)
		{
			result = _targetImpl.TimedReplyAndReceive(out var _, global::System.Span<WaitHandle>.op_Implicit((WaitHandle[])null), 0, replyTarget, new TimeSpan((global::System.IntPtr)0));
			if (result.IsFailure())
			{
				outHolder2 = null;
			}
		}
		RemoveFromEachObjectList();
		_targetImpl.ClearCurrentThreadHandleForCancelWait();
		outHolder = outHolder2;
		return result;
	}

	private Result InternalWaitAnyImpl(out MultiWaitHolderBase outHolder, bool infinite, TimeSpan timeout, bool reply, WaitHandle replyTarget)
	{
		WaitHandle[] array = (WaitHandle[])(object)new WaitHandle[64];
		MultiWaitHolderBase[] array2 = new MultiWaitHolderBase[64];
		int num = ConstructObjectsArray(global::System.Span<WaitHandle>.op_Implicit(array), global::System.Span<MultiWaitHolderBase>.op_Implicit(array2), 64);
		TimeSpan endTime = (infinite ? TimeSpan.FromNanoSeconds(9223372036854775807L) : (_os.GetCurrentTick().ToTimeSpan(_os) + timeout));
		while (true)
		{
			_currentTime = _os.GetCurrentTick().ToTimeSpan(_os);
			TimeSpan outMinTimeout;
			MultiWaitHolderBase multiWaitHolderBase = RecalcMultiWaitTimeout(out outMinTimeout, endTime);
			Result result = Result.Success;
			int index;
			if (reply)
			{
				result = ((!infinite || multiWaitHolderBase != null) ? _targetImpl.TimedReplyAndReceive(out index, global::System.Span<WaitHandle>.op_Implicit(array), num, replyTarget, outMinTimeout) : _targetImpl.ReplyAndReceive(out index, global::System.Span<WaitHandle>.op_Implicit(array), num, replyTarget));
			}
			else if (infinite && multiWaitHolderBase == null)
			{
				result = _targetImpl.WaitAny(out index, global::System.Span<WaitHandle>.op_Implicit(array), num);
			}
			else if (num == 0 && outMinTimeout == new TimeSpan((global::System.IntPtr)0))
			{
				index = -1;
			}
			else
			{
				result = _targetImpl.TimedWaitAny(out index, global::System.Span<WaitHandle>.op_Implicit(array), num, outMinTimeout);
			}
			switch (index)
			{
			case -1:
				if (multiWaitHolderBase != null)
				{
					_currentTime = _os.GetCurrentTick().ToTimeSpan(_os);
					if (multiWaitHolderBase.IsSignaled() == TriBool.True)
					{
						ScopedLock<InternalCriticalSection> scopedLock3 = ScopedLock.Lock(ref _csWait);
						try
						{
							_signaledHolder = multiWaitHolderBase;
							outHolder = multiWaitHolderBase;
							return result;
						}
						finally
						{
							scopedLock3.Dispose();
						}
					}
					break;
				}
				outHolder = null;
				return result;
			case -2:
			{
				ScopedLock<InternalCriticalSection> scopedLock2 = ScopedLock.Lock(ref _csWait);
				try
				{
					if (_signaledHolder != null)
					{
						outHolder = _signaledHolder;
						return result;
					}
				}
				finally
				{
					scopedLock2.Dispose();
				}
				break;
			}
			case -3:
				outHolder = null;
				return result;
			default:
			{
				ScopedLock<InternalCriticalSection> scopedLock = ScopedLock.Lock(ref _csWait);
				try
				{
					_signaledHolder = array2[index];
					outHolder = _signaledHolder;
					return result;
				}
				finally
				{
					scopedLock.Dispose();
				}
			}
			}
			replyTarget = OsTypes.InvalidNativeHandle;
		}
	}

	public int ConstructObjectsArray(global::System.Span<WaitHandle> outHandles, global::System.Span<MultiWaitHolderBase> outObjects, int num)
	{
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		int num2 = 0;
		Enumerator<MultiWaitHolderBase> enumerator = _multiWaitList.GetEnumerator();
		try
		{
			while (enumerator.MoveNext())
			{
				MultiWaitHolderBase current = enumerator.Current;
				if (current.GetNativeHandle(out var handle))
				{
					Abort.DoAbortUnless(num2 < num);
					outHandles[num2] = handle;
					outObjects[num2] = current;
					num2++;
				}
			}
			return num2;
		}
		finally
		{
			((global::System.IDisposable)enumerator).Dispose();
		}
	}

	private MultiWaitHolderBase AddToEachObjectListAndCheckObjectState()
	{
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		MultiWaitHolderBase multiWaitHolderBase = null;
		Enumerator<MultiWaitHolderBase> enumerator = _multiWaitList.GetEnumerator();
		try
		{
			while (enumerator.MoveNext())
			{
				MultiWaitHolderBase current = enumerator.Current;
				TriBool triBool = current.AddToObjectList();
				if (multiWaitHolderBase == null && triBool == TriBool.True)
				{
					multiWaitHolderBase = current;
				}
			}
			return multiWaitHolderBase;
		}
		finally
		{
			((global::System.IDisposable)enumerator).Dispose();
		}
	}

	private void RemoveFromEachObjectList()
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		Enumerator<MultiWaitHolderBase> enumerator = _multiWaitList.GetEnumerator();
		try
		{
			while (enumerator.MoveNext())
			{
				enumerator.Current.RemoveFromObjectList();
			}
		}
		finally
		{
			((global::System.IDisposable)enumerator).Dispose();
		}
	}

	public MultiWaitHolderBase RecalcMultiWaitTimeout(out TimeSpan outMinTimeout, TimeSpan endTime)
	{
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		MultiWaitHolderBase result = null;
		TimeSpan timeSpan = endTime;
		Enumerator<MultiWaitHolderBase> enumerator = _multiWaitList.GetEnumerator();
		try
		{
			while (enumerator.MoveNext())
			{
				MultiWaitHolderBase current = enumerator.Current;
				TimeSpan absoluteTimeToWakeup = current.GetAbsoluteTimeToWakeup();
				if (absoluteTimeToWakeup < timeSpan)
				{
					timeSpan = absoluteTimeToWakeup;
					result = current;
				}
			}
		}
		finally
		{
			((global::System.IDisposable)enumerator).Dispose();
		}
		if (timeSpan < _currentTime)
		{
			outMinTimeout = new TimeSpan((global::System.IntPtr)0);
		}
		else
		{
			outMinTimeout = timeSpan - _currentTime;
		}
		return result;
	}
}
