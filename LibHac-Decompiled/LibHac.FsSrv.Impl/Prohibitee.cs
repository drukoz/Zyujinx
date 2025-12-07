using System;

namespace LibHac.FsSrv.Impl;

public abstract class Prohibitee : global::System.IDisposable
{
	private bool _isRegistered;

	private SaveDataPorterManager _porterManager;

	public Prohibitee(SaveDataPorterManager porterManager)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public virtual void Dispose()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result Initialize()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void Unregister()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public abstract void Invalidate();

	public abstract ApplicationId GetApplicationId();
}
