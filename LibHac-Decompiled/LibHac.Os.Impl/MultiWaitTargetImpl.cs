using System;
using System.Threading;
using LibHac.Common;
using LibHac.Diag;
using LibHac.Fs;

namespace LibHac.Os.Impl;

public class MultiWaitTargetImpl : global::System.IDisposable
{
	private EventWaitHandle _cancelEvent;

	private OsState _os;

	public MultiWaitTargetImpl(OsState os)
	{
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Expected O, but got Unknown
		_cancelEvent = new EventWaitHandle(false, (EventResetMode)0);
		_os = os;
	}

	public void Dispose()
	{
		((WaitHandle)_cancelEvent).Dispose();
	}

	public void CancelWait()
	{
		_cancelEvent.Set();
	}

	public Result WaitAny(out int index, global::System.Span<WaitHandle> handles, int num)
	{
		return WaitForAnyObjects(out index, num, handles, 2147483647);
	}

	public Result TimedWaitAny(out int outIndex, global::System.Span<WaitHandle> handles, int num, TimeSpan timeout)
	{
		UnsafeHelpers.SkipParamInit<int>(out outIndex);
		TimeoutHelper timeoutHelper = new TimeoutHelper(_os, timeout);
		do
		{
			int outIndex2;
			Result result = WaitForAnyObjects(out outIndex2, num, handles, (int)timeoutHelper.GetTimeLeftOnTarget().GetMilliSeconds());
			if (result.IsFailure())
			{
				return result.Miss();
			}
			if (outIndex2 == -1)
			{
				outIndex = outIndex2;
				return Result.Success;
			}
		}
		while (!timeoutHelper.TimedOut());
		outIndex = -1;
		return Result.Success;
	}

	public Result ReplyAndReceive(out int index, global::System.Span<WaitHandle> handles, int num, WaitHandle replyTarget)
	{
		return ReplyAndReceiveImpl(out index, handles, num, replyTarget, TimeSpan.FromNanoSeconds(9223372036854775807L));
	}

	public Result TimedReplyAndReceive(out int index, global::System.Span<WaitHandle> handles, int num, WaitHandle replyTarget, TimeSpan timeout)
	{
		return ReplyAndReceiveImpl(out index, handles, num, replyTarget, timeout);
	}

	public void SetCurrentThreadHandleForCancelWait()
	{
	}

	public void ClearCurrentThreadHandleForCancelWait()
	{
	}

	private Result WaitForAnyObjects(out int outIndex, int num, global::System.Span<WaitHandle> handles, int timeoutMs)
	{
		Abort.DoAbortUnless(num + 1 < handles.Length);
		handles[num] = (WaitHandle)(object)_cancelEvent;
		int num2 = WaitHandle.WaitAny(handles.Slice(0, num + 1).ToArray(), timeoutMs);
		if (num2 == 258)
		{
			outIndex = -1;
			return Result.Success;
		}
		if (num2 == num)
		{
			outIndex = -2;
			return Result.Success;
		}
		outIndex = num2;
		return Result.Success;
	}

	private Result ReplyAndReceiveImpl(out int outIndex, global::System.Span<WaitHandle> handles, int num, WaitHandle replyTarget, TimeSpan timeout)
	{
		UnsafeHelpers.SkipParamInit<int>(out outIndex);
		Abort.DoAbortUnlessSuccess(ResultFs.NotImplemented.Value);
		return ResultFs.NotImplemented.Log();
	}
}
