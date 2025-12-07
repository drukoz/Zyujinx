using System;
using LibHac.FsSrv.Sf;
using LibHac.Ncm;

namespace LibHac.FsSrv.Impl;

public class SaveDataPorterProhibiter : ISaveDataTransferProhibiter, global::System.IDisposable
{
	private SaveDataPorterManager _porterManager;

	private LibHac.Ncm.ApplicationId _applicationId;

	public SaveDataPorterProhibiter(SaveDataPorterManager porterManager, LibHac.Ncm.ApplicationId applicationId)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void Dispose()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public LibHac.Ncm.ApplicationId GetApplicationId()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
