using System;
using System.Collections.Generic;
using LibHac.Os;

namespace LibHac.FsSrv.Impl;

public class SaveDataPorterManager
{
	private LinkedList<Prohibitee> _prohibiteeList;

	private LinkedList<SaveDataPorterProhibiter> _porterProhibiterList;

	private SdkMutex _mutex;

	public SaveDataPorterManager()
	{
		_prohibiteeList = new LinkedList<Prohibitee>();
		_porterProhibiterList = new LinkedList<SaveDataPorterProhibiter>();
		_mutex = new SdkMutex();
	}

	public bool IsProhibited(ref UniqueLock<SdkMutex> refLock, ApplicationId applicationId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public bool RegisterPorter(Prohibitee prohibitee, ApplicationId applicationId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void UnregisterPorter(Prohibitee prohibitee)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void RegisterProhibiter(SaveDataPorterProhibiter porterProhibiter)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void UnregisterProhibiter(SaveDataPorterProhibiter porterProhibiter)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
