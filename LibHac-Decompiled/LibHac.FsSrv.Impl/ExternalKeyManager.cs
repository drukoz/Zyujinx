using System;
using LibHac.Fs;
using LibHac.Os;
using LibHac.Spl;

namespace LibHac.FsSrv.Impl;

public class ExternalKeyManager
{
	private SdkMutexType _mutex;

	public ExternalKeyManager()
	{
		_mutex = new SdkMutexType();
	}

	public Result Register(in RightsId rightsId, in AccessKey accessKey)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result Unregister(in RightsId rightsId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result UnregisterAll()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public bool IsAvailableKeySource(global::System.ReadOnlySpan<byte> keySource)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result Find(out AccessKey outAccessKey, RightsId rightsId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result FindCore(out AccessKey outAccessKey, RightsId rightsId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
