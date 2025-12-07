using System;
using LibHac.Common;
using LibHac.FsSrv.Sf;
using LibHac.Svc;

namespace LibHac.FsSrv.Impl;

public class AccessFailureDetectionEventManager
{
	public Result CreateNotifier(ref UniqueRef<IEventNotifier> notifier, ulong processId, bool notifyOnDeepRetry)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void NotifyAccessFailureDetection(ulong processId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void ResetAccessFailureDetection(ulong processId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void DisableAccessFailureDetection(ulong processId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public bool IsAccessFailureDetectionNotified(ulong processId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Handle GetEvent()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
